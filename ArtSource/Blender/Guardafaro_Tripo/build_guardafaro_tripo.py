# Faro a la Deriva - Guardafaro: adapta el naufrago de Tripo al juego (ficha: docs/design/characters/Guardafaro.md).
# Decision: docs/decisiones/Modelos de Tripo para personajes y ecos.md. No modifica los originales de ArtSource/Tripo/.
#
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/Guardafaro_Tripo/build_guardafaro_tripo.py
#
# Opciones despues de "--": --no-blend (no guarda GuardafaroTripo.blend), --no-bake (no rehace las texturas).
# Escribe:
#   Assets/_Game/Art/Characters/Guardafaro/GuardafaroTripo.fbx         armature "Model" (22 huesos), Guardafaro_LOD0/LOD1, 14 clips
#   Assets/_Game/Art/Characters/Guardafaro/Textures/GuardafaroTripo_Albedo.png (2048), _Normal.png (1024), _Mask.png (1024)
#   ArtSource/Blender/Guardafaro_Tripo/guardafaro_tripo.json           socket, referencias del tinte, velocidades de los clips
# Despues, en Unity: ArtSource/Characters/Guardafaro/GuardafaroTripoSetup.cs y GuardafaroTripoVerify.cs.
import json
import math
import os
import sys

sys.dont_write_bytecode = True   # sin __pycache__ en el repositorio
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import gt_util as U
import gt_rig
import gt_mesh
import gt_anim
from gt_util import log


def to_unity(v):
    """Blender (Z arriba, el personaje mira a -Y) -> Unity (Y arriba, mira a +Z, mano izquierda)."""
    return [-v.x, v.z, -v.y]


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=U.SRC_FBX)
    sc = bpy.context.scene
    arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    high = next(o for o in bpy.data.objects if o.type == 'MESH')
    high.name = "GT_High"
    log("Tripo: %d huesos, %d tris, %d acciones" % (len(arm.data.bones), U.tris(high), len(bpy.data.actions)))

    # copia intacta del armature para leer los clips de Tripo
    src = arm.copy(); src.data = arm.data.copy(); src.name = "GT_Src"
    sc.collection.objects.link(src)

    # 1. manos (puno derecho) y punto de agarre
    gt_rig.curl_hands(arm)
    s_pos, s_fwd, s_up = gt_rig.socket_frame(arm)
    gt_rig.apply_pose_as_rest(arm, [high])
    # 2. mascara de tinte (zonas por cara) sobre la malla de Tripo
    rim = gt_mesh.build_zones(high)
    # 3. 22 huesos
    gt_rig.reduce_bones(arm, [high])
    # 4. LOD
    lod0, lod1 = gt_mesh.make_lods(high)
    # 5. texturas
    paths = (U.ALBEDO_OUT, U.NORMAL_OUT, U.MASK_OUT)
    os.makedirs(U.TEX_DIR, exist_ok=True)
    if "--no-bake" not in args:
        albedo, normal, mask = gt_mesh.bake_textures(high, lod0, rim, U.ALBEDO_RES, U.NORMAL_RES, U.MASK_RES, paths)
    else:
        albedo, normal, mask = [bpy.data.images.load(p) for p in paths]
    tint = gt_mesh.tint_reference(albedo, mask)
    log("tinte: luminancia lineal media abrigo %.4f (%d px), sombrero %.4f (%d px)" % (tint["coat"], tint["coat_px"], tint["hat"], tint["hat_px"]))
    for m in list(bpy.data.materials):
        if m.name.startswith("GT_"):
            bpy.data.materials.remove(m)
    bpy.data.images.remove(rim)
    mat = bpy.data.materials.new("Guardafaro_Tripo")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = albedo
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    for o in (lod0, lod1):
        o.data.materials.clear(); o.data.materials.append(mat)

    # 6. clips
    baker = gt_anim.Baker(arm)
    speeds = gt_anim.bake_tripo(baker, src)
    old = gt_anim.load_old(U.OLD_BLEND)
    gt_anim.bake_old(baker, old, arm, (s_fwd, s_up))

    # 7. limpieza: fuera la malla de Tripo, las copias y las acciones de origen
    keep_actions = {n for (n, _, _) in baker.made}
    for o in (high, src, old):
        bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.actions):
        if a.name not in keep_actions:
            bpy.data.actions.remove(a)
    for img in list(bpy.data.images):
        if img.users == 0:
            bpy.data.images.remove(img)

    # 8. escala (1,0 -> 1,92 m) y ejes de Unity (datos en Y arriba, objeto girado 90 grados en X, como el de Blender)
    sc.render.fps = U.FPS          # el FBX de Tripo dejo la escena a 24 fps; los clips van a 60
    sc.render.fps_base = 1.0
    gt_anim._set_action(arm, None)
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0); pb.location = (0, 0, 0); pb.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(o in (arm, lod0, lod1))
    bpy.context.view_layer.objects.active = arm
    arm.scale = (U.SCALE,) * 3
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    for a in bpy.data.actions:
        for layer in a.layers:
            for strip in layer.strips:
                for cb in strip.channelbags:
                    for fc in cb.fcurves:
                        if fc.data_path.endswith(".location"):
                            for kp in fc.keyframe_points:
                                kp.co.y *= U.SCALE
                                kp.handle_left.y *= U.SCALE
                                kp.handle_right.y *= U.SCALE
                            fc.update()
    arm.rotation_euler = (math.radians(-90), 0, 0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
    arm.rotation_euler = (math.radians(90), 0, 0)
    arm.name = "Model"; arm.data.name = "Model"
    bpy.context.view_layer.update()

    # comprobacion: limites en reposo (deben ir de 0 a 1,92 en Z)
    pts = [o.matrix_world @ v.co for o in (lod0,) for v in o.data.vertices]
    mn = Vector([min(p[i] for p in pts) for i in range(3)]); mx = Vector([max(p[i] for p in pts) for i in range(3)])
    log("limites LOD0 (Blender): %s a %s" % (tuple(round(v, 3) for v in mn), tuple(round(v, 3) for v in mx)))

    # 9. export
    if "--no-blend" not in args:
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=U.BLEND_OUT, compress=True)
        log("blend: %s (%.1f KB)" % (U.BLEND_OUT, os.path.getsize(U.BLEND_OUT) / 1024.0))
    # Unity (FBX SDK) coloca el modelo importado en el primer fotograma de la primera toma: una toma de reposo que va
    # la primera por orden alfabetico deja el esqueleto en el reposo real (lo necesita el Avatar Humanoid). El setup
    # de Unity la ignora.
    rest = bpy.data.actions.new("Guardafaro_ARest")
    rest.use_fake_user = True
    fcs = gt_anim._fcurves(rest, arm)
    for b in arm.data.bones:
        for path, vals in (("rotation_quaternion", (1, 0, 0, 0)), ("location", (0, 0, 0)), ("scale", (1, 1, 1))):
            for i, v in enumerate(vals):
                fc = fcs.new('pose.bones["%s"].%s' % (b.name, path), index=i, group_name=b.name)
                fc.keyframe_points.add(2)
                fc.keyframe_points[0].co = (0.0, float(v))
                fc.keyframe_points[1].co = (1.0, float(v))
    gt_anim._set_action(arm, rest)
    sc.frame_set(0)
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(o in (arm, lod0, lod1))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=U.FBX_OUT, use_selection=True, object_types={'ARMATURE', 'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False,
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
        # Hand_R_Socket en espacio de Model (Unity): centro del puno; +Z del mango hacia el indice, +Y hacia la muneca
        "socket": {"bone": "Right_Hand", "position": to_unity(s_pos * U.SCALE), "forward": to_unity(s_fwd), "up": to_unity(s_up)},
        "tint": tint,
        # velocidad propia de los clips en el sitio (m/s), para el timeScale de los blend trees
        "clipSpeed": {k: v * U.SCALE for k, v in speeds.items()},
        "clips": [{"name": n, "frames": f, "loop": l, "seconds": f / U.FPS} for (n, f, l) in baker.made],
        "attackImpact": gt_anim.ATTACK_MAP[2][1] / gt_anim.ATTACK_LEN,
    }
    with open(U.JSON_OUT, "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=2)
    log("json: %s" % U.JSON_OUT)
    log("OK")


if __name__ == "__main__":
    main()
