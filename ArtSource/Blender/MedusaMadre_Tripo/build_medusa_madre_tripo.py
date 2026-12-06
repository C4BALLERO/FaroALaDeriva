# Faro a la Deriva - Medusa Madre: adapta la medusa rosa con espinas de Tripo (rigada y con preset:aquatic:march hechos
# en Tripo Studio, RH-06) al juego (ficha: docs/design/characters/Medusa Madre.md; decision: docs/decisiones/Modelos de
# Tripo para personajes y ecos.md). No modifica los originales de ArtSource/Tripo/.
#
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P ArtSource/Blender/MedusaMadre_Tripo/build_medusa_madre_tripo.py
#
# Opciones despues de "--": --no-blend (no guarda MedusaMadreTripo.blend).
# Fuente: ArtSource/Tripo/MedusaMadre_RH/MedusaMadre_Tripo_March.fbx (94 huesos de Tripo, preset:aquatic:march).
# Escribe:
#   Assets/_Game/Art/Characters/MedusaMadre/MedusaMadreTripo.fbx   armature "Model" (Root > Bell > esqueleto de Tripo, y
#                                                                  los huesos anadidos de mt_rig.py; Generic),
#                                                                  MedusaMadre_LOD0 / LOD1 (con los ojos), 11 clips
#   ArtSource/Blender/MedusaMadre_Tripo/medusa_madre_tripo.json    huesos, triangulos, clips, golpe y puntos
#   ArtSource/Blender/MedusaMadre_Tripo/MedusaMadreTripo.blend     para revisar (mt_check.py, mt_sheet.py)
# Despues, en Unity: ArtSource/Characters/MedusaMadre/MedusaMadreTripoSetup.cs, MedusaMadreTripoVerify.cs y
# MedusaMadreTripoCapture.cs.
import json
import math
import os
import sys

sys.dont_write_bytecode = True   # sin __pycache__ en el repositorio
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import mt_util as U
import mt_mesh
import mt_rig
import mt_anim
from mt_util import log, to_unity


def eye_tris(seg, ring):
    return 2 * seg * (ring - 1)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=U.SRC_FBX)
    sc = bpy.context.scene
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    tripo_mesh = next(o for o in bpy.data.objects if o.type == 'MESH')
    n_tripo = len(arm.data.bones)
    log("Tripo: %d tris, %d vertices, %d huesos" % (U.tris(tripo_mesh), len(tripo_mesh.data.vertices), n_tripo))
    tripo_action = arm.animation_data.action if arm.animation_data else None

    # 1. onda del march de Tripo (antes de escalar y renombrar), malla colocada y partes
    march = mt_anim.March(mt_anim.sample_march(arm))
    s = mt_mesh.prepare(tripo_mesh, arm)
    lum = mt_mesh.texture_lum(tripo_mesh)

    # 2. LOD (los ojos van aparte) y color de vertice
    e0 = 2 * eye_tris(U.EYE_SEG0, U.EYE_RING0)
    e1 = 2 * eye_tris(U.EYE_SEG1, U.EYE_RING1)
    body0, body1 = mt_mesh.make_lods(s, e0, e1)
    near = {}
    for b in (body0, body1):
        co, nr = mt_mesh.classify(s, b)
        near[b.name] = nr
        mt_mesh.set_colors(s, b, nr, lum)

    # 3. esqueleto de Tripo + huesos anadidos y pesos
    arm.name = "Model"
    arm.data.name = "Model"
    rig = mt_rig.Rig(arm, s)
    rig.build()
    used = set()
    for b in (body0, body1):
        used |= set(rig.skin(b, near[b.name]))

    # 4. ojos
    eyes = mt_mesh.find_eyes(body0)
    mat = bpy.data.materials.new("Eco_MedusaMadre")
    lods = []
    for body, seg, ring in ((body0, U.EYE_SEG0, U.EYE_RING0), (body1, U.EYE_SEG1, U.EYE_RING1)):
        U.set_active(body)
        for k, eye in enumerate(eyes):
            e = mt_mesh.make_eye(body.name + "_Eye%d" % k, eye, seg, ring)
            mt_rig.eye_weights(e)
            e.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.join()
        body.data.materials.clear()
        body.data.materials.append(mat)
        lods.append(body)
    lod0, lod1 = lods
    vol = [U.signed_volume(b) for b in lods]
    log("LOD0 %d tris, LOD1 %d tris (con los ojos); volumen con signo %.1f / %.1f m3" % (U.tris(lod0), U.tris(lod1), vol[0], vol[1]))
    if min(vol) <= 0:
        raise RuntimeError("malla del reves")

    # 5. clips
    poser = mt_anim.Poser(arm, rig)
    clips = mt_anim.Clips(poser, march)
    made = mt_anim.bake_all(arm, poser, clips)

    # 6. limpieza (el march de Tripo se queda en el .blend como referencia, fuera del FBX)
    if tripo_action is not None:
        tripo_action.name = "Tripo_aquatic_march"
        tripo_action.use_fake_user = True
    bpy.data.objects.remove(s.obj, do_unlink=True)
    for m in list(bpy.data.materials):
        if m != mat:
            bpy.data.materials.remove(m)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)

    # 7. ejes de Unity (datos en Y arriba, objeto girado 90 grados en X, como el Trepador)
    sc.render.fps = U.FPS
    sc.render.fps_base = 1.0
    mt_anim.set_action(arm, None)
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
    if tripo_action is not None:
        bpy.data.actions.remove(tripo_action)
    # toma de reposo la primera por orden alfabetico: Unity coloca el modelo en el primer fotograma de la primera toma
    rest = bpy.data.actions.new(mt_anim.PREFIX + "ARest")
    rest.use_fake_user = True
    fcs = mt_anim._fcurves(rest, arm)
    for b in arm.data.bones:
        for path, vals in (("rotation_quaternion", (1, 0, 0, 0)), ("location", (0, 0, 0)), ("scale", (1, 1, 1))):
            for i, v in enumerate(vals):
                fc = fcs.new('pose.bones["%s"].%s' % (b.name, path), index=i, group_name=b.name)
                fc.keyframe_points.add(2)
                fc.keyframe_points[0].co = (0.0, float(v))
                fc.keyframe_points[1].co = (1.0, float(v))
    mt_anim.set_action(arm, rest)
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
        bake_anim_simplify_factor=0.5, path_mode='STRIP', embed_textures=False, use_metadata=True)
    log("FBX: %s (%.1f KB)" % (U.FBX_OUT, os.path.getsize(U.FBX_OUT) / 1024.0))

    # puntos (Unity, espacio de la raiz del prefab) del golpe: articulacion que cae en SlamTarget y centro del tramo
    # que queda sobre la cubierta (Hitbox_Tentacle) en reposo
    hit = {}
    for side, k in mt_mesh.ATTACK_WHIPS.items():
        js = clips.slam_joint[side]
        P = rig.whip_pts[k]
        tip = Vector(s.whip_tip[k].tolist())
        hit[side] = {"whip": k, "bone": rig.whips[k][js], "joint": to_unity(P[js]), "hitbox": to_unity((P[js] + tip) * 0.5)}
    names = [b.name for b in arm.data.bones]
    meta = {
        "source": "ArtSource/Tripo/MedusaMadre_RH/MedusaMadre_Tripo_March.fbx",
        "tripoModel": U.TRIPO_MODEL,
        "tripoImported": U.TRIPO_IMPORTED,
        "scale": U.SCALE,
        "z0": round(s.z0, 5),
        "fps": U.FPS,
        "bones": names,
        "tripoBones": n_tripo,
        "addedBones": rig.added,
        "deformBones": len(used),
        "whips": {k: rig.whips[k] for k in mt_mesh.WHIP_KEYS},
        "curtain": rig.curtain,
        "rim": [nm for nm, _, _ in rig.rim],
        "slam": hit,
        "tris": {"LOD0": U.tris(lod0), "LOD1": U.tris(lod1)},
        "eyes": [to_unity(e["center"]) for e in eyes],
        "eyeRadius": U.EYE_RADIUS,
        "spikes": {"fase1": mt_anim.SPIKES_F1, "fase2": list(mt_anim.SPIKES_F2)},
        "core": {"fase1": list(mt_anim.CORE_F1), "fase2": list(mt_anim.CORE_F2)},
        "clips": made,
        "attackImpact": U.ATTACK_IMPACT,
        "attackWindowEnd": U.ATTACK_WINDOW_END,
        "summonRelease": 1.0,
    }
    with open(U.JSON_OUT, "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=2)
    log("json: %s" % U.JSON_OUT)
    log("OK")


if __name__ == "__main__":
    main()
