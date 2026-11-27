# Faro a la Deriva - Medusa Madre: render de la ficha (docs/adjuntos/medusa-madre-blender.png).
#
# Uso (despues de build_medusa_madre.py; unos 30 s):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background
#       ArtSource/Blender/MedusaMadre/MedusaMadre.blend --python ArtSource/Blender/MedusaMadre/render_medusa_madre.py
#   Opcion despues de "--": ruta de salida (por defecto docs/adjuntos/medusa-madre-blender.png)
#
# Tira de tres paneles: fase 1 en reposo (Idle), fase 2 en lo alto del ataque (Attack a 0,8 s) y el golpe sobre la
# cubierta (Attack a 1,0 s), de noche (#33445C) con un material que imita Eco_MedusaMadre (no se guarda en el .blend).

import os
import sys
import math

import bpy
sys.dont_write_bytecode = True
import numpy as np
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(bpy.data.filepath)) if bpy.data.filepath else os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
DETAIL = "--detalle" in argv          # primer plano del nucleo y de la campana (medusa-madre-detalle.png)
argv = [a for a in argv if a != "--detalle"]
OUT = argv[0] if argv else os.path.join(REPO, "docs", "adjuntos",
                                        "medusa-madre-detalle.png" if DETAIL else "medusa-madre-blender.png")


def U(x, y, z):
    return Vector((x, z, y))


def hexcol(h, a=1.0):
    h = h.lstrip("#")
    c = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    c = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
    return (c[0], c[1], c[2], a)


def make_material(core_hex, body_hex, name):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    attr = nt.nodes.new("ShaderNodeAttribute")
    attr.attribute_name = "Color"
    sep = nt.nodes.new("ShaderNodeSeparateColor")
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.2
    mul = nt.nodes.new("ShaderNodeMath")
    mul.operation = 'MULTIPLY'
    mul.inputs[1].default_value = 3.2
    fr = nt.nodes.new("ShaderNodeMath")
    fr.operation = 'MULTIPLY'
    fr.inputs[1].default_value = 0.45
    add = nt.nodes.new("ShaderNodeMath")
    add.operation = 'ADD'
    nt.links.new(attr.outputs["Color"], sep.inputs[0])
    nt.links.new(sep.outputs[0], mul.inputs[0])
    nt.links.new(lw.outputs["Facing"], fr.inputs[0])
    nt.links.new(mul.outputs[0], add.inputs[0])
    nt.links.new(fr.outputs[0], add.inputs[1])
    bsdf.inputs["Base Color"].default_value = hexcol(body_hex)
    bsdf.inputs["Roughness"].default_value = 0.85
    bsdf.inputs["Emission Color"].default_value = hexcol(core_hex)
    nt.links.new(add.outputs[0], bsdf.inputs["Emission Strength"])
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    return m


def set_pose(arm, action_name, frame):
    act = bpy.data.actions[action_name]
    arm.animation_data.action = act
    if hasattr(arm.animation_data, "action_slot") and len(act.slots) > 0:
        arm.animation_data.action_slot = act.slots[0]
    bpy.context.scene.frame_set(frame)


def set_spikes(action, scale):
    # Imita la capa Fase2 de Unity: escala de las puas sobre la accion de la capa base (solo en memoria)
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for fc in bag.fcurves:
                    if fc.data_path == 'pose.bones["Spikes"].scale':
                        for kp in fc.keyframe_points:
                            kp.co.y = scale
                        fc.update()


def main():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 760
    scene.render.resolution_y = 1080
    scene.render.film_transparent = False
    try:
        scene.view_settings.view_transform = 'Standard'
    except TypeError:
        pass
    world = bpy.data.worlds.new("Noche")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = hexcol("#33445C")
    bg.inputs[1].default_value = 1.0
    scene.world = world

    arm = bpy.data.objects["Model"]
    lod0 = bpy.data.objects["MedusaMadre_LOD0"]
    lod1 = bpy.data.objects["MedusaMadre_LOD1"]
    lod1.hide_render = True
    lod1.hide_viewport = True
    m1 = make_material("#C77DFF", "#161C28", "Preview_Fase1")
    m2 = make_material("#FF5FA2", "#1C1626", "Preview_Fase2")

    sun = bpy.data.objects.new("Luna", bpy.data.lights.new("Luna", 'SUN'))
    sun.data.color = hexcol("#8FA8CC")[:3]
    sun.data.energy = 2.2
    sun.rotation_euler = (math.radians(50), 0.0, math.radians(-30))
    scene.collection.objects.link(sun)
    fill = bpy.data.objects.new("Haz", bpy.data.lights.new("Haz", 'SPOT'))
    fill.data.color = hexcol("#FFD34D")[:3]
    fill.data.energy = 2500.0
    fill.data.spot_size = math.radians(25)
    fill.location = U(0.0, 3.0, 16.0)
    scene.collection.objects.link(fill)
    aim = bpy.data.objects.new("Mira", None)
    aim.location = U(0.0, 7.0, 0.0)
    scene.collection.objects.link(aim)
    tr = fill.constraints.new('TRACK_TO')
    tr.target = aim
    tr.track_axis = 'TRACK_NEGATIVE_Z'
    tr.up_axis = 'UP_Y'

    # Cubierta del faro de prueba (disco a 1,2 m, centro a 13,5 m) para ver el golpe
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=6.5, depth=0.3, location=U(0.0, 1.05, 13.5))
    deck = bpy.context.active_object
    dm = bpy.data.materials.new("Cubierta")
    dm.use_nodes = True
    dm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = hexcol("#6B5A49")
    deck.data.materials.append(dm)
    bpy.ops.mesh.primitive_plane_add(size=200, location=U(0.0, 0.0, 0.0))
    sea = bpy.context.active_object
    sm = bpy.data.materials.new("Mar")
    sm.use_nodes = True
    p = sm.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = hexcol("#1B2A3D")
    p.inputs["Roughness"].default_value = 0.35
    sea.data.materials.append(sm)

    cam = bpy.data.objects.new("Camara", bpy.data.cameras.new("Camara"))
    cam.data.lens = 30
    scene.collection.objects.link(cam)
    scene.camera = cam
    look = bpy.data.objects.new("MiraCam", None)
    look.location = U(0.0, 4.6, 2.0)
    scene.collection.objects.link(look)
    ct = cam.constraints.new('TRACK_TO')
    ct.target = look
    ct.track_axis = 'TRACK_NEGATIVE_Z'
    ct.up_axis = 'UP_Y'

    panels = [
        ("Idle", "MedusaMadre_Idle", 0, 0.0, m1, U(-12.0, 4.0, 15.0), U(0.0, 4.6, 2.0)),
        ("Alto", "MedusaMadre_Attack", 24, 1.0, m2, U(-12.0, 4.0, 15.0), U(0.0, 5.2, 2.0)),
        ("Golpe", "MedusaMadre_Attack", 30, 1.0, m2, U(-20.0, 6.0, -1.0), U(0.0, 5.0, 4.5)),
    ]
    if DETAIL:
        # Nucleo visto desde la borda de la cubierta (fase 1 y fase 2) y la campana desde arriba en tres cuartos
        cam.data.lens = 38
        panels = [
            ("Nucleo", "MedusaMadre_Idle", 0, 0.0, m1, U(-1.2, 2.8, 8.0), U(0.0, 5.0, 0.0)),
            ("Nucleo F2", "MedusaMadre_Idle", 0, 1.0, m2, U(1.2, 2.8, 8.0), U(0.0, 5.0, 0.0)),
            ("Campana", "MedusaMadre_Idle", 0, 0.0, m1, U(-7.5, 13.5, 8.5), U(0.0, 7.6, 0.0)),
        ]
    files = []
    tmp = os.path.join(bpy.app.tempdir or HERE, "medusa_panel_%d.png")
    for i, (label, act, frame, spikes, mat, campos, target) in enumerate(panels):
        look.location = target
        lod0.data.materials.clear()
        lod0.data.materials.append(mat)
        set_spikes(bpy.data.actions[act], spikes)
        set_pose(arm, act, frame)
        cam.location = campos
        path = tmp % i
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        files.append(path)
        print("[MedusaMadre] panel %s -> %s" % (label, path), flush=True)

    imgs = [bpy.data.images.load(f) for f in files]
    w, h = imgs[0].size
    gap = 6
    sheet = np.ones((h, w * len(imgs) + gap * (len(imgs) - 1), 4), dtype=np.float32)
    sheet[:, :, :3] = 0.08
    for i, im in enumerate(imgs):
        px = np.array(im.pixels[:], dtype=np.float32).reshape(h, w, 4)
        x0 = i * (w + gap)
        sheet[:, x0:x0 + w, :] = px
    out = bpy.data.images.new("Hoja", width=sheet.shape[1], height=h, alpha=False)
    out.pixels = sheet.ravel()
    out.filepath_raw = OUT
    out.file_format = 'PNG'
    out.save()
    for f in files:
        try:
            os.remove(f)
        except OSError:
            pass
    print("[MedusaMadre] render: %s" % OUT, flush=True)


main()
