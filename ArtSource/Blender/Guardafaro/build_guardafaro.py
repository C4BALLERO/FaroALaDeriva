# OBSOLETO como modelo (2026-11-29): el Guardafaro usa el de Tripo (ArtSource/Blender/Guardafaro_Tripo/). Guardafaro.blend
# sigue siendo la fuente de los clips Jump, Fall, Swim, SwimIdle, Attack, Row, RowIdle, Sit y Helm que se retargetean.
# Faro a la Deriva - Guardafaro: modelo, rig y animaciones generados con Blender (reproducible).
#
# Uso (desde la raiz del repositorio; tarda menos de un minuto):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/Guardafaro/build_guardafaro.py
#   Opciones despues de "--": --no-fbx (solo el .blend), --no-blend (solo el FBX), --fbx=<ruta>, --blend=<ruta>,
#   --no-check (sin la prueba de cruces de gf_check.py)
#
# Genera:
#   ArtSource/Blender/Guardafaro/Guardafaro.blend             (armature "Model", LOD0, LOD1, acciones)
#   Assets/_Game/Art/Characters/Guardafaro/Guardafaro.fbx     (lo importa Unity; +Y arriba, +Z adelante, 1 u = 1 m)
# Despues, en Unity: ArtSource/Characters/Guardafaro/GuardafaroBlenderSetup.cs (importacion, controller y prefabs).
# Render de la ficha: render_guardafaro.py.

import os
import sys
import time

import bpy

sys.dont_write_bytecode = True       # sin __pycache__ en el repositorio
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import gf_util, gf_rig, gf_geometry, gf_anim, gf_check   # noqa: E402

REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
BLEND_PATH = os.path.join(HERE, "Guardafaro.blend")
FBX_PATH = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "Guardafaro", "Guardafaro.fbx")


def log(msg):
    print("[Guardafaro] " + msg, flush=True)


def build():
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = gf_anim.FPS
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

    arm = gf_rig.build_armature("Model")
    log("huesos: %d" % len(arm.data.bones))
    meshes, lod0 = [], None
    for res in (gf_geometry.LOD0, gf_geometry.LOD1):
        mb, parts, ranges = gf_geometry.build_all(res)
        meshes.append(gf_geometry.make_mesh_object(mb, res.name, arm))
        cells = sorted(set(mb.cells))
        log("%s: %d tris, %d vertices, celdas %s | %s" % (res.name, mb.tris(), len(mb.verts), cells,
                                                         ", ".join("%s %d" % kv for kv in parts.items())))
        if lod0 is None:
            lod0 = (meshes[-1], mb, ranges)
    poser = gf_anim.Poser(arm)
    made = gf_anim.bake_actions(arm, poser)
    log("acciones: " + ", ".join("%s(%d)" % m for m in made))
    if "--no-check" not in sys.argv:
        t1 = time.time()
        lines, worst = gf_check.run(arm, *lod0)
        for ln in lines:
            log("cruces " + ln)
        log("cruces: peor %.1f mm (tolerancia %.0f mm) en %.1f s" % (worst * 1000, gf_check.TOL * 1000, time.time() - t1))

    idle = bpy.data.actions["Guardafaro_Idle"]
    arm.animation_data.action = idle
    if len(idle.slots) > 0:
        arm.animation_data.action_slot = idle.slots[0]
    scene.frame_start = 0
    scene.frame_end = made[0][1]
    scene.frame_set(0)
    log("construido en %.1f s" % (time.time() - t0))
    return arm, meshes


def export_fbx(arm, meshes, path):
    t0 = time.time()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False,
        use_custom_props=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        use_armature_deform_only=False, armature_nodetype='NULL',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0, path_mode='AUTO', embed_textures=False, use_metadata=True)
    log("FBX: %s (%.1f KB, %.1f s)" % (path, os.path.getsize(path) / 1024.0, time.time() - t0))


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    fbx, blend = FBX_PATH, BLEND_PATH
    for o in a:
        if o.startswith("--fbx="):
            fbx = o[6:]
        if o.startswith("--blend="):
            blend = o[8:]
    arm, meshes = build()
    if "--no-blend" not in a:
        bpy.context.preferences.filepaths.save_version = 0   # sin copias .blend1
        bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)
        log("blend: %s (%.1f KB)" % (blend, os.path.getsize(blend) / 1024.0))
    if "--no-fbx" not in a:
        # El FBX lleva el reposo como pose de los nodos (las acciones van aparte, una toma por accion)
        arm.animation_data.action = None
        for pb in arm.pose.bones:
            pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
            pb.location = (0.0, 0.0, 0.0)
            pb.scale = (1.0, 1.0, 1.0)
        bpy.context.view_layer.update()
        export_fbx(arm, meshes, fbx)
    log("OK")


main()
