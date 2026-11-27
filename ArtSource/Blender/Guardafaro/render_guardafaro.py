# Faro a la Deriva - Guardafaro: renders de Blender.
#
# Uso (despues de build_guardafaro.py; menos de un minuto):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background
#       ArtSource/Blender/Guardafaro/Guardafaro.blend --python ArtSource/Blender/Guardafaro/render_guardafaro.py
#   Sin opciones: docs/adjuntos/guardafaro-blender.png (cuatro variantes y poses).
#   --detail: docs/adjuntos/guardafaro-detalle.png (primer plano de cara y torso: de frente, de perfil y de espaldas).
#   Opciones despues de "--":  --out=<png>   --sheet=Clip:t,Clip:t,...  (hoja de poses para revisar)
#                              --yaw=<grados> --lod1 --res=<ancho>x<alto> --cam=<distancia>,<altura>,<alturaObjetivo>,<lente>
# Los materiales de vista previa usan las paletas de Unity y no se guardan en el .blend.

import math
import os
import sys

import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
TEX = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "Guardafaro", "Textures")
IDS = ["P1_Rojo", "P2_Verde", "P3_Violeta", "P4_Hueso"]

opts = {}
for o in (sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []):
    k, _, v = o.lstrip("-").partition("=")
    opts[k] = v


def hexcol(h):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c) + (1.0,)


def W(x, y, z):
    """Unity -> mundo de Blender."""
    return Vector((-x, -z, y))


def material(vid):
    m = bpy.data.materials.new("Vista_" + vid)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    img = nt.nodes.new("ShaderNodeTexImage")
    img.image = bpy.data.images.load(os.path.join(TEX, "Guardafaro_Paleta_%s.png" % vid))
    img.interpolation = 'Closest'
    nt.links.new(img.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.95
    bsdf.inputs["Specular IOR Level"].default_value = 0.0
    return m


def spawn(vid, clip, t, x, yaw, z=0.0):
    src = bpy.data.objects["Model"]
    mesh = bpy.data.objects["Guardafaro_LOD1" if "lod1" in opts else "Guardafaro_LOD0"]
    scene = bpy.context.scene
    act = bpy.data.actions["Guardafaro_" + clip]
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
    arm.location = W(x, 0, z)
    arm.rotation_euler = (math.radians(90), 0, math.radians(-yaw))
    obj = mesh.copy()
    obj.data = mesh.data.copy()
    obj.data.materials.clear()
    obj.data.materials.append(MATS[vid])
    obj.hide_render = False
    obj.parent = arm
    for mod in obj.modifiers:
        mod.object = arm
    bpy.context.scene.collection.objects.link(obj)
    return arm


def setup(bg="#5FB4C9", ground="#E9D3A6", w=1600, h=900):
    s = bpy.context.scene
    s.render.engine = 'BLENDER_EEVEE'
    s.render.resolution_x, s.render.resolution_y = w, h
    s.view_settings.view_transform = 'Standard'
    world = bpy.data.worlds.new("Dia")
    world.use_nodes = True
    n = next(x for x in world.node_tree.nodes if x.type == 'BACKGROUND')
    n.inputs[0].default_value = hexcol("#9FC3C9")
    n.inputs[1].default_value = 0.55
    s.world = world
    sun = bpy.data.objects.new("Sol", bpy.data.lights.new("Sol", 'SUN'))
    sun.data.color = hexcol("#FFE2B8")[:3]
    sun.data.energy = 3.0
    sun.rotation_euler = (math.radians(48), 0, math.radians(-32))
    s.collection.objects.link(sun)
    bpy.ops.mesh.primitive_plane_add(size=80, location=(0, 0, 0))
    g = bpy.context.active_object
    m = bpy.data.materials.new("Suelo")
    m.use_nodes = True
    b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
    b.inputs["Base Color"].default_value = hexcol(ground)
    b.inputs["Roughness"].default_value = 1.0
    g.data.materials.append(m)
    for o in ("Guardafaro_LOD0", "Guardafaro_LOD1"):
        bpy.data.objects[o].hide_render = True


def camera(pos, look, lens):
    s = bpy.context.scene
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.lens = lens
    s.collection.objects.link(cam)
    cam.location = pos
    cam.rotation_euler = (look - pos).to_track_quat('-Z', 'Y').to_euler()
    s.camera = cam


MATS = {v: material(v) for v in IDS}
default = "guardafaro-detalle.png" if "detail" in opts else "guardafaro-blender.png"
out = opts.get("out") or os.path.join(REPO, "docs", "adjuntos", default)
w, h = (int(k) for k in opts.get("res", "1600x900").split("x"))
setup(w=w, h=h)
if "sheet" in opts:
    items = [s.split(":") for s in opts["sheet"].split(",")]
    gap = float(opts.get("gap", "1.3"))
    for i, (clip, t) in enumerate(items):
        spawn(IDS[i % 4], clip, float(t), ((len(items) - 1) / 2 - i) * gap, float(opts.get("yaw", "0")))
    d, ch, ly, lens = (float(k) for k in opts.get("cam", "8,1.6,0.95,50").split(","))
    camera(W(0, ch, d), W(0, ly, 0), lens)
elif "detail" in opts:
    # Primer plano: de frente (3/4), de perfil y de espaldas (3/4), con la camara a la altura del pecho
    for (vid, x, yaw) in (("P1_Rojo", 1.12, 24.0), ("P3_Violeta", 0.0, 90.0), ("P2_Verde", -1.12, 205.0)):
        spawn(vid, "Idle", 0.5, x, yaw)
    camera(W(0, 1.75, 4.3), W(0, 1.27, 0), 50)
else:
    # Delante: las cuatro variantes en reposo; detras: poses (caminar, correr, golpe, remar, timon)
    for i, vid in enumerate(IDS):
        spawn(vid, "Idle", 0.5, (1.5 - i) * 1.15, (i - 1.5) * 10.0, 1.2)
    back = [("P2_Verde", "Walk", 0.02, 35), ("P1_Rojo", "Run", 0.02, 40), ("P4_Hueso", "Attack", 0.19, 10),
            ("P3_Violeta", "Helm", 0.4, -35), ("P1_Rojo", "Sit", 0.4, -30), ("P2_Verde", "Row", 0.28, -40)]
    # La fila de atras va lejos y la camara alta, para que las poses se vean por encima de los sombreros
    for i, (vid, clip, t, yaw) in enumerate(back):
        spawn(vid, clip, t, (2.5 - i) * 1.5, yaw, -3.4)
    camera(W(0, 3.7, 9.6), W(0, 0.8, -1.1), 47)
bpy.context.scene.render.filepath = out
bpy.ops.render.render(write_still=True)
print("[Guardafaro] render: " + out, flush=True)
