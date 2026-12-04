# Faro a la Deriva - Trepador: adapta la arana de Tripo (rigada y con walk hechos en Tripo Studio, RH-06) al juego
# (ficha: docs/design/characters/Trepador.md; decision: docs/decisiones/Modelos de Tripo para personajes y ecos.md).
# No modifica los originales de ArtSource/Tripo/.
#
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P ArtSource/Blender/Trepador_Tripo/build_trepador_tripo.py
#
# Opciones despues de "--": --no-blend (no guarda TrepadorTripo.blend), --no-bake (no rehace la normal).
# Fuente: ArtSource/Tripo/Trepador_Arana_RH/Trepador_Arana_Tripo_Walk.fbx (34 huesos de Tripo, preset:octopod:walk).
# Escribe:
#   Assets/_Game/Art/Characters/Trepador/TrepadorTripo.fbx              armature "Model" (esqueleto de Tripo + 2 cadenas
#                                                                        de pata que le faltaban, Generic),
#                                                                        Trepador_LOD0 / LOD1 (con los ojos), 6 clips
#   Assets/_Game/Art/Characters/Trepador/Textures/TrepadorTripo_Normal.png   normal (tangente, OpenGL) 512
#   ArtSource/Blender/Trepador_Tripo/trepador_tripo.json                ojos, triangulos, huesos, clips y velocidad
# Despues, en Unity: ArtSource/Characters/Trepador/TrepadorTripoSetup.cs y TrepadorTripoVerify.cs.
import json
import math
import os
import sys

sys.dont_write_bytecode = True   # sin __pycache__ en el repositorio
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import tr_util as U
import tr_mesh
import tr_rig
import tr_anim
from tr_util import log


def to_unity(v):
    """Blender (Z arriba, la arana mira a -Y) -> Unity (Y arriba, mira a +Z, mano izquierda)."""
    return [round(-v.x, 5), round(v.z, 5), round(-v.y, 5)]


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=U.SRC_FBX)
    sc = bpy.context.scene
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    tripo_mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
    log("Tripo: %d tris, %d vertices, %d huesos" % (U.tris(tripo_mesh), len(tripo_mesh.data.vertices), len(arm.data.bones)))
    tripo_action = arm.animation_data.action if arm.animation_data else None

    # 1. walk de Tripo (antes de escalar), malla escalada y centrada; partes y lineas de las patas
    frames = tr_anim.sample_tripo_walk(arm)
    high, src = tr_mesh.prepare(tripo_mesh, arm)
    src_w = tr_mesh.tripo_weights(src)
    parts = tr_mesh.Parts(high, src, src_w)

    # 2. LOD (los ojos van aparte) y normal horneada de la malla de Tripo
    e0 = 2 * U.EYE_SEG0 * 2 * (U.EYE_RING0 - 1)
    e1 = 2 * U.EYE_SEG1 * 2 * (U.EYE_RING1 - 1)
    body0, body1 = tr_mesh.make_body_lods(high, e0, e1)
    os.makedirs(U.TEX_DIR, exist_ok=True)
    if "--no-bake" not in args:
        tr_mesh.bake_normal(high, body0, U.NORMAL_RES, U.NORMAL_OUT)

    # apoyo de cada pata: el vertice mas bajo del LOD0 en su punta (el cierre por voxeles acorta la una de Tripo)
    tr_mesh.feet_from_lod(parts, body0)

    # 3. esqueleto de Tripo: cadenas por pata y las dos que faltan
    arm.name = "Model"
    arm.data.name = "Model"
    legs = tr_rig.Legs(arm, parts)
    legs.add_missing(arm)
    legs.finish(arm)

    # 4. pesos de Tripo transferidos y limpiados
    tr_rig.skin(arm, body0, legs, parts, src_w)
    tr_rig.skin(arm, body1, legs, parts, src_w)

    # 5. color de vertice y ojos
    fray = tr_mesh.fray_fn(parts)
    tr_mesh.set_colors(body0, fray, False, normal_map=True)
    tr_mesh.set_colors(body1, fray, False)
    eyes = tr_mesh.find_eyes(high, parts)
    mat = bpy.data.materials.new("Eco_Trepador")
    lods = []
    for body, seg, ring in ((body0, U.EYE_SEG0, U.EYE_RING0), (body1, U.EYE_SEG1, U.EYE_RING1)):
        U.set_active(body)
        for k, eye in enumerate(eyes):
            e = tr_mesh.make_eye(body.name + "_Eye%d" % k, eye, seg, ring)
            tr_mesh.set_colors(e, None, True)
            tr_rig.eye_weights(e)
            e.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.join()
        body.data.materials.clear()
        body.data.materials.append(mat)
        lods.append(body)
    lod0, lod1 = lods
    log("LOD0 %d tris, LOD1 %d tris (con los ojos)" % (U.tris(lod0), U.tris(lod1)))

    # 6. clips
    made, rig = tr_anim.bake_all(arm, legs, parts, frames)
    slip, near = tr_anim.measure_slip(rig, arm, lod0)
    log("Move: velocidad propia %.3f m/s, zancada %.2f m, apoyo %.0f %%; deslizamiento de los puntos de apoyo (claves horneadas) %.3f mm/fotograma"
        " (de %.1f mm por fotograma de avance); vertice del LOD a %.1f mm del apoyo" % (
            tr_anim.MOVE_SPEED, tr_anim.STRIDE, 100 * tr_anim.DUTY, slip, 1000 * tr_anim.MOVE_SPEED / U.FPS, near))

    # 7. limpieza (el walk de Tripo se queda en el .blend como referencia, fuera del FBX)
    if tripo_action is not None:
        tripo_action.name = "Tripo_octopod_walk"
        tripo_action.use_fake_user = True
    for o in (high, src):
        bpy.data.objects.remove(o, do_unlink=True)
    for m in list(bpy.data.materials):
        if m != mat:
            bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)

    core = (eyes[0]["center"] + eyes[1]["center"]) * 0.5 + eyes[0]["normal"].lerp(eyes[1]["normal"], 0.5) * (0.2 * U.EYE_RADIUS)

    # 8. ejes de Unity (datos en Y arriba, objeto girado 90 grados en X, como la Chispa)
    sc.render.fps = U.FPS
    sc.render.fps_base = 1.0
    tr_anim.set_action(arm, None)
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
    # el walk de Tripo no va al FBX (solo los clips del juego)
    if tripo_action is not None:
        bpy.data.actions.remove(tripo_action)
    # toma de reposo la primera por orden alfabetico: Unity coloca el modelo en el primer fotograma de la primera toma
    rest = bpy.data.actions.new("Trepador_ARest")
    rest.use_fake_user = True
    fcs = tr_anim._fcurves(rest, arm)
    for b in arm.data.bones:
        for path, vals in (("rotation_quaternion", (1, 0, 0, 0)), ("location", (0, 0, 0)), ("scale", (1, 1, 1))):
            for i, v in enumerate(vals):
                fc = fcs.new('pose.bones["%s"].%s' % (b.name, path), index=i, group_name=b.name)
                fc.keyframe_points.add(2)
                fc.keyframe_points[0].co = (0.0, float(v))
                fc.keyframe_points[1].co = (1.0, float(v))
    tr_anim.set_action(arm, rest)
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
        "source": "ArtSource/Tripo/Trepador_Arana_RH/Trepador_Arana_Tripo_Walk.fbx",
        "tripoModel": "01a242bc-e09e-7e23-89eb-bc3bc97e0169",
        "scale": U.SCALE,
        "fps": U.FPS,
        "bones": [b.name for b in arm.data.bones],
        "addedBones": [n for k in legs.missing for n in legs.bones[k]],
        "legs": {k: legs.bones[k] for k in tr_mesh.LEG_KEYS},
        # punto de apoyo de cada pata en reposo (Unity, espacio de la raiz; un vertice del LOD0)
        "feet": {k: to_unity(legs.foot[k]) for k in tr_mesh.LEG_KEYS},
        "tris": {"LOD0": U.tris(lod0), "LOD1": U.tris(lod1)},
        # centro de los dos ojos (nucleo) en espacio de la raiz del prefab (Unity, metros) y hueso que lo lleva
        "core": {"bone": tr_mesh.CEPH_BONE, "position": to_unity(core)},
        "eyeRadius": U.EYE_RADIUS,
        # velocidad propia del Move en el sitio (m/s), para el timeScale del blend tree
        "clipSpeed": {"Move": round(tr_anim.MOVE_SPEED, 4)},
        "moveSlipMmPerFrame": round(slip, 3),
        "clips": made,
        "attackImpact": tr_anim.ATTACK_IMPACT,
    }
    with open(U.JSON_OUT, "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=2)
    log("json: %s" % U.JSON_OUT)
    log("OK")


if __name__ == "__main__":
    main()
