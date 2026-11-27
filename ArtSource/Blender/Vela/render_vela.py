# Faro a la Deriva - Vela: render de Blender para la ficha.
#
# Uso (despues de build_vela.py; menos de un minuto):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background
#       ArtSource/Blender/Vela/Vela.blend --python ArtSource/Blender/Vela/render_vela.py
#   Sin opciones: docs/adjuntos/vela-blender.png: a la izquierda, primer plano de noche (Idle, de tres cuartos, con su
#   luz sobre el suelo); a la derecha, seis poses: Talk, Point, Happy | Scared, Fly (de lado), Idle (de espaldas).
#   Opciones despues de "--": --out=<png> --res=<ancho>x<alto> --lod1 --day (fondo de dia)
#                             --sheet=Clip:t:yaw,Clip:t:yaw,...  (hoja de poses para revisar, en fila)
# Material de vista previa parecido a FaroALaDeriva/Vela Luz (emision = color de vertice x #FFF1B0, borde #FFD34D);
# no se guarda en el .blend.

import math
import os
import sys

import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))

opts = {}
for o in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []):
    k, _, v = o.lstrip("-").partition("=")
    opts[k] = v
DAY = "day" in opts


def hexcol(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c) + (1.0,)


def W(x, y, z):
    """Unity -> mundo de Blender."""
    return Vector((-x, -z, y))


def vela_material():
    m = bpy.data.materials.new("Vista_Vela")
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emi = nt.nodes.new("ShaderNodeEmission")
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "Color"
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.35
    mix_rim = nt.nodes.new("ShaderNodeMix")
    mix_rim.data_type = 'RGBA'
    mix_rim.inputs[6].default_value = hexcol("#FFF1B0")
    mix_rim.inputs[7].default_value = hexcol("#FFD34D")
    nt.links.new(lw.outputs["Facing"], mix_rim.inputs[0])
    mul = nt.nodes.new("ShaderNodeMix")
    mul.data_type = 'RGBA'
    mul.blend_type = 'MULTIPLY'
    mul.inputs[0].default_value = 1.0
    nt.links.new(mix_rim.outputs[2], mul.inputs[6])
    nt.links.new(attr.outputs["Color"], mul.inputs[7])
    nt.links.new(mul.outputs[2], emi.inputs["Color"])
    emi.inputs["Strength"].default_value = 1.15
    nt.links.new(emi.outputs[0], out.inputs["Surface"])
    return m


def spawn(clip, t, x, y, z, yaw, scale=1.0, light=True):
    src = bpy.data.objects["Model"]
    mesh = bpy.data.objects["Vela_LOD1" if "lod1" in opts else "Vela_LOD0"]
    scene = bpy.context.scene
    act = bpy.data.actions["Vela_" + clip]
    src.animation_data.action = act
    src.animation_data.action_slot = act.slots[0]
    f = t * scene.render.fps
    scene.frame_set(int(f), subframe=f - int(f))
    arm = src.copy()
    arm.data = src.data
    arm.animation_data_clear()
    scene.collection.objects.link(arm)
    for pb in src.pose.bones:
        d = arm.pose.bones[pb.name]
        d.rotation_quaternion, d.location, d.scale = pb.rotation_quaternion, pb.location, pb.scale
    arm.location = W(x, y, z)
    arm.rotation_euler = (math.radians(90), 0, math.radians(-yaw))
    arm.scale = (scale, scale, scale)
    obj = mesh.copy()
    obj.data = mesh.data.copy()
    obj.data.materials.clear()
    obj.data.materials.append(MAT)
    obj.hide_render = False
    obj.parent = arm
    for mod in obj.modifiers:
        mod.object = arm
    scene.collection.objects.link(obj)
    if light:
        # Luz puntual #FFD34D en el centro del cuerpo (en Unity: 3 m, intensidad 1,2 en reposo)
        L = bpy.data.lights.new("Luz_" + clip, 'POINT')
        L.color = hexcol("#FFD34D")[:3]
        L.energy = 2.2 * scale * scale
        L.shadow_soft_size = 0.02
        lo = bpy.data.objects.new("Luz_" + clip, L)
        lo.location = W(x, y, z)
        scene.collection.objects.link(lo)
    return arm


def setup(w, h):
    s = bpy.context.scene
    s.render.engine = 'BLENDER_EEVEE'
    s.render.resolution_x, s.render.resolution_y = w, h
    s.view_settings.view_transform = 'Standard'
    world = bpy.data.worlds.new("Fondo")
    world.use_nodes = True
    n = next(x for x in world.node_tree.nodes if x.type == 'BACKGROUND')
    n.inputs[0].default_value = hexcol("#9FC3C9" if DAY else "#0E1726")
    n.inputs[1].default_value = 0.6 if DAY else 1.0
    s.world = world
    moon = bpy.data.objects.new("Luna", bpy.data.lights.new("Luna", 'SUN'))
    moon.data.color = hexcol("#FFE2B8" if DAY else "#8FA8CC")[:3]
    moon.data.energy = 3.0 if DAY else 0.6
    moon.rotation_euler = (math.radians(50), 0, math.radians(30))
    s.collection.objects.link(moon)
    bpy.ops.mesh.primitive_plane_add(size=20, location=(0, 0, 0))
    g = bpy.context.active_object
    m = bpy.data.materials.new("Suelo")
    m.use_nodes = True
    b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
    b.inputs["Base Color"].default_value = hexcol("#8A5A3B" if DAY else "#4A5566")
    b.inputs["Roughness"].default_value = 1.0
    g.data.materials.append(m)
    for o in ("Vela_LOD0", "Vela_LOD1"):
        bpy.data.objects[o].hide_render = True
    glare(s)


def glare(s):
    """Brillo (como el bloom de Unity). La API del compositor cambia entre versiones: si falla, sin brillo."""
    try:
        ng = bpy.data.node_groups.new("Brillo", "CompositorNodeTree")
        ng.interface.new_socket("Image", in_out='OUTPUT', socket_type='NodeSocketColor')
        rl = ng.nodes.new("CompositorNodeRLayers")
        gl = ng.nodes.new("CompositorNodeGlare")
        out = ng.nodes.new("NodeGroupOutput")
        for name, val in (("Type", "Fog Glow"), ("Quality", "High"), ("Threshold", 0.85), ("Strength", 0.55),
                          ("Size", 0.55), ("Saturation", 1.0)):
            sock = gl.inputs.get(name)
            if sock is not None:
                try:
                    sock.default_value = val
                except Exception:
                    pass
        ng.links.new(rl.outputs["Image"], gl.inputs["Image"])
        ng.links.new(gl.outputs["Image"], out.inputs[0])
        s.compositing_node_group = ng
        print("[Vela] brillo: glare del compositor", flush=True)
    except Exception as e:
        print("[Vela] brillo: sin glare (%s)" % e, flush=True)


def camera(pos, look, lens):
    s = bpy.context.scene
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = lens
    cam.data.clip_start = 0.01
    s.collection.objects.link(cam)
    cam.location = pos
    cam.rotation_euler = (look - pos).to_track_quat('-Z', 'Y').to_euler()
    s.camera = cam


MAT = vela_material()
out = opts.get("out") or os.path.join(REPO, "docs", "adjuntos", "vela-blender.png")
w, h = (int(k) for k in opts.get("res", "1600x900").split("x"))
setup(w, h)
Y = 0.32    # altura del centro de Vela sobre el suelo
if "sheet" in opts:
    items = [s.split(":") for s in opts["sheet"].split(",")]
    gap = float(opts.get("gap", "0.34"))
    for i, it in enumerate(items):
        clip, t = it[0], float(it[1])
        yaw = float(it[2]) if len(it) > 2 else 0.0
        spawn(clip, t, ((len(items) - 1) / 2 - i) * -gap, Y, 0.0, yaw)
    camera(W(0, Y + 0.05, 1.2 + 0.32 * len(items)), W(0, Y, 0), 50)
else:
    # Izquierda: primer plano grande. Derecha: seis poses en dos filas.
    spawn("Idle", 0.3, 0.36, Y + 0.02, 0.25, -24.0, 1.9)
    # (clip, t, giro, desplazamiento x/z para compensar la estocada de Point)
    poses = [("Talk", 0.48, 0.0, 0.0, 0.0), ("Point", 0.62, 70.0, -0.2, -0.07), ("Happy", 0.88, 0.0, 0.0, 0.0),
             ("Scared", 0.2, 0.0, 0.0, 0.0), ("Fly", 0.12, 90.0, 0.0, 0.0), ("Idle", 1.2, 180.0, 0.0, 0.0)]
    for i, (clip, t, yaw, dx, dz) in enumerate(poses):
        col, row = i % 3, i // 3
        spawn(clip, t, -0.08 - col * 0.24 + dx, Y + 0.30 - row * 0.30, dz, yaw, 0.9, light=(row == 1))
    camera(W(0.0, Y + 0.18, 1.75), W(0.0, Y + 0.14, 0.0), 46)
bpy.context.scene.render.filepath = out
bpy.ops.render.render(write_still=True)
print("[Vela] render: " + out, flush=True)
