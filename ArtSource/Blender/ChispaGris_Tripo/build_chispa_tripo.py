# Faro a la Deriva - Chispa Gris: adapta el perro fantasma ciclope de Tripo al juego (ficha:
# docs/design/characters/Chispa Gris.md; decision: docs/decisiones/Modelos de Tripo para personajes y ecos.md).
# No modifica los originales de ArtSource/Tripo/.
#
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/ChispaGris_Tripo/build_chispa_tripo.py
#
# Opciones despues de "--": --no-blend (no guarda ChispaGrisTripo.blend), --no-bake (no rehace la normal).
# Escribe:
#   Assets/_Game/Art/Characters/ChispaGris/ChispaGrisTripo.fbx            armature "Model" (20 huesos, Generic),
#                                                                         ChispaGris_LOD0 / LOD1 (con el ojo), 9 clips
#   Assets/_Game/Art/Characters/ChispaGris/Textures/ChispaGrisTripo_Normal.png   normal (tangente, OpenGL) 512
#   ArtSource/Blender/ChispaGris_Tripo/chispa_tripo.json                  ojo, triangulos, huesos, clips y velocidades
# Despues, en Unity: ArtSource/Characters/ChispaGris/ChispaGrisTripoSetup.cs y ChispaGrisTripoVerify.cs.
import json
import math
import os
import sys

sys.dont_write_bytecode = True   # sin __pycache__ en el repositorio
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import cg_util as U
import cg_mesh
import cg_rig
import cg_anim
from cg_util import log


def to_unity(v):
    """Blender (Z arriba, el perro mira a -Y) -> Unity (Y arriba, mira a +Z, mano izquierda)."""
    return [round(-v.x, 5), round(v.z, 5), round(-v.y, 5)]


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=U.SRC_FBX)
    sc = bpy.context.scene
    high = next(o for o in bpy.data.objects if o.type == 'MESH')
    high.name = "CG_High"
    log("Tripo: %d tris, %d vertices" % (U.tris(high), len(high.data.vertices)))

    # 1. malla de Tripo enderezada y a escala; ojo
    eye = cg_mesh.prepare(high)
    lm = cg_rig.landmarks(high)
    # 2. LOD (el ojo va aparte)
    e0 = U.EYE_SEG0 * 2 * (U.EYE_RING0 - 1)
    e1 = U.EYE_SEG1 * 2 * (U.EYE_RING1 - 1)
    body0, body1 = cg_mesh.make_body_lods(high, e0, e1)
    # 3. normal horneada de la malla de Tripo
    os.makedirs(U.TEX_DIR, exist_ok=True)
    if "--no-bake" not in args:
        cg_mesh.bake_normal(high, body0, U.NORMAL_RES, U.NORMAL_OUT)
    # 4. esqueleto y pesos
    arm = cg_rig.build_armature(lm)
    cg_rig.skin(arm, body0, lm)
    cg_rig.skin(arm, body1, lm)
    # 5. color de vertice y ojo
    fray = cg_mesh.fray_mask(lm)
    cg_mesh.set_colors(body0, fray, False, normal_map=True)
    cg_mesh.set_colors(body1, fray, False)
    mat = bpy.data.materials.new("Eco_ChispaGris")
    lods = []
    for body, seg, ring in ((body0, U.EYE_SEG0, U.EYE_RING0), (body1, U.EYE_SEG1, U.EYE_RING1)):
        e = cg_mesh.make_eye(body.name + "_Eye", eye, seg, ring)
        cg_mesh.set_colors(e, None, True)
        cg_rig.eye_weights(e)
        U.set_active(body)
        e.select_set(True)
        bpy.ops.object.join()
        body.data.materials.clear()
        body.data.materials.append(mat)
        lods.append(body)
    lod0, lod1 = lods
    log("LOD0 %d tris, LOD1 %d tris (con el ojo)" % (U.tris(lod0), U.tris(lod1)))

    # 6. clips
    made, speeds, rig = cg_anim.bake_all(arm)

    # 7. limpieza
    bpy.data.objects.remove(high, do_unlink=True)
    for m in list(bpy.data.materials):
        if m != mat:
            bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)

    # punto del nucleo (centro del ojo) en Unity, con el hueso que lo lleva
    core = eye["center"] + eye["normal"] * (0.35 * eye["radius"] * U.EYE_SCALE)

    # 8. ejes de Unity (datos en Y arriba, objeto girado 90 grados en X, como el Guardafaro)
    sc.render.fps = U.FPS
    sc.render.fps_base = 1.0
    cg_anim.set_action(arm, None)
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(o in (arm, lod0, lod1))
    bpy.context.view_layer.objects.active = arm
    arm.rotation_euler = (math.radians(-90), 0, 0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    arm.rotation_euler = (math.radians(90), 0, 0)
    bpy.context.view_layer.update()

    if "--no-blend" not in args:
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=U.BLEND_OUT, compress=True)
        log("blend: %s (%.1f KB)" % (U.BLEND_OUT, os.path.getsize(U.BLEND_OUT) / 1024.0))
    # toma de reposo la primera por orden alfabetico: Unity coloca el modelo en el primer fotograma de la primera toma
    rest = bpy.data.actions.new("ChispaGris_ARest")
    rest.use_fake_user = True
    fcs = cg_anim._fcurves(rest, arm)
    for b in arm.data.bones:
        for path, vals in (("rotation_quaternion", (1, 0, 0, 0)), ("location", (0, 0, 0)), ("scale", (1, 1, 1))):
            for i, v in enumerate(vals):
                fc = fcs.new('pose.bones["%s"].%s' % (b.name, path), index=i, group_name=b.name)
                fc.keyframe_points.add(2)
                fc.keyframe_points[0].co = (0.0, float(v))
                fc.keyframe_points[1].co = (1.0, float(v))
    cg_anim.set_action(arm, rest)
    sc.frame_set(0)
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(o in (arm, lod0, lod1))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=U.FBX_OUT, use_selection=True, object_types={'ARMATURE', 'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, colors_type='LINEAR',
        use_custom_props=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        use_armature_deform_only=False, armature_nodetype='NULL',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0, path_mode='STRIP', embed_textures=False, use_metadata=True)
    log("FBX: %s (%.1f KB)" % (U.FBX_OUT, os.path.getsize(U.FBX_OUT) / 1024.0))

    meta = {
        "scale": U.SCALE,
        "fps": U.FPS,
        "bones": [b.name for b in arm.data.bones],
        "tris": {"LOD0": U.tris(lod0), "LOD1": U.tris(lod1)},
        # centro del ojo (nucleo) en espacio de la raiz del prefab (Unity, metros) y hueso que lo lleva
        "core": {"bone": "Head", "position": to_unity(core)},
        "eyeRadius": round(eye["radius"] * U.EYE_SCALE, 5),
        # velocidad propia de los clips en el sitio (m/s), para el timeScale de los blend trees
        "clipSpeed": speeds,
        "clips": made,
        "attackImpact": cg_anim.ATTACK_IMPACT,
    }
    with open(U.JSON_OUT, "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=2)
    log("json: %s" % U.JSON_OUT)
    log("OK")


if __name__ == "__main__":
    main()
