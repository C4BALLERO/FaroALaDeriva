# Faro a la Deriva - Medusa Madre: modelo, rig y animaciones generados con Blender (reproducible).
#
# Uso (desde la raiz del repositorio; tarda menos de un minuto):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/MedusaMadre/build_medusa_madre.py
#   Opciones despues de "--": --no-fbx (solo el .blend), --no-blend (solo el FBX), --fbx=<ruta> (otra salida)
#
# Genera:
#   ArtSource/Blender/MedusaMadre/MedusaMadre.blend           (fuente editable: armature "Model", LOD0, LOD1, acciones)
#   Assets/_Game/Art/Characters/MedusaMadre/MedusaMadre.fbx   (lo importa Unity; +Y arriba, +Z adelante, 1 u = 1 m)
# Despues, en Unity: ArtSource/Characters/MedusaMadre/MedusaMadreBlenderSetup.cs (importacion, prefab y controller).
# Render de la ficha: render_medusa_madre.py.

import os
import sys
import time

import bpy

sys.dont_write_bytecode = True       # sin __pycache__ en el repositorio
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import importlib
import mm_util, mm_rig, mm_shapes, mm_bell, mm_veins, mm_core, mm_tentacles, mm_attack, mm_spikes  # noqa: E402
import mm_geometry, mm_anim   # noqa: E402
for m in (mm_util, mm_rig, mm_shapes, mm_bell, mm_veins, mm_core, mm_tentacles, mm_attack, mm_spikes,
          mm_geometry, mm_anim):
    importlib.reload(m)

REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
BLEND_PATH = os.path.join(HERE, "MedusaMadre.blend")
FBX_PATH = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "MedusaMadre", "MedusaMadre.fbx")


def log(msg):
    print("[MedusaMadre] " + msg, flush=True)


def args():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    return set(a)


def build():
    t0 = time.time()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = mm_anim.FPS
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0

    arm = mm_rig.build_armature(bpy, "Model")
    log("huesos: %d" % len(arm.data.bones))

    meshes = []
    for lod, res in (("MedusaMadre_LOD0", mm_geometry.LOD0), ("MedusaMadre_LOD1", mm_geometry.LOD1)):
        mb, parts = mm_geometry.build_all(res)
        obj = mm_geometry.make_mesh_object(bpy, mb, lod, arm)
        meshes.append(obj)
        log("%s: %d tris, %d vertices | %s" % (lod, mb.tris(), len(mb.verts),
                                              ", ".join("%s %d" % kv for kv in parts.items())))

    poser = mm_anim.Poser(arm)
    made = mm_anim.bake_actions(bpy, arm, poser)
    log("acciones: " + ", ".join("%s(%d)" % (n, f) for (n, f, _) in made))

    # Al abrir el .blend: Idle asignada y fotograma 0
    idle = bpy.data.actions["MedusaMadre_Idle"]
    arm.animation_data.action = idle
    if hasattr(arm.animation_data, "action_slot") and len(idle.slots) > 0:
        arm.animation_data.action_slot = idle.slots[0]
    scene.frame_start = 0
    scene.frame_end = made[0][1]
    scene.frame_set(0)
    log("construido en %.1f s" % (time.time() - t0))
    return arm, meshes


def export_fbx(arm, meshes):
    t0 = time.time()
    os.makedirs(os.path.dirname(FBX_PATH), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH, use_selection=True, object_types={'ARMATURE', 'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=False, mesh_smooth_type='OFF', colors_type='LINEAR', use_tspace=False,
        use_custom_props=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        use_armature_deform_only=False, armature_nodetype='NULL',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1.0,
        bake_anim_simplify_factor=1.0, path_mode='AUTO', embed_textures=False, use_metadata=True)
    log("FBX: %s (%.1f KB, %.1f s)" % (FBX_PATH, os.path.getsize(FBX_PATH) / 1024.0, time.time() - t0))


def main():
    global FBX_PATH
    a = args()
    for o in a:
        if o.startswith("--fbx="):
            FBX_PATH = o[len("--fbx="):]
    arm, meshes = build()
    if "--no-blend" not in a:
        bpy.context.preferences.filepaths.save_version = 0   # sin copias .blend1
        bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH, compress=True)
        if os.path.exists(BLEND_PATH + "1"):
            os.remove(BLEND_PATH + "1")
        log("blend: %s (%.1f KB)" % (BLEND_PATH, os.path.getsize(BLEND_PATH) / 1024.0))
    if "--no-fbx" not in a:
        # El FBX lleva el reposo como pose de los nodos (las acciones van aparte, una toma por accion)
        arm.animation_data.action = None
        for pb in arm.pose.bones:
            pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
            pb.location = (0.0, 0.0, 0.0)
            pb.scale = (1.0, 1.0, 1.0)
        bpy.context.view_layer.update()
        export_fbx(arm, meshes)
    log("OK")


main()
