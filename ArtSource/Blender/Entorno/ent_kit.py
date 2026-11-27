# Faro a la Deriva - Entorno realista (Blender). Paso "kit": reduce cada modelo de Poly Haven a LOD0/LOD1 y, en las
# rocas, hornea la normal del original (alta) sobre el LOD0 reducido (mismas UV, espacio tangente OpenGL, que es el que
# espera Unity). Guarda ArtSource/Blender/Entorno/kit/<id>.blend (objetos <pieza>_LOD0 / <pieza>_LOD1, centrados en
# X/Y y apoyados en Z=0, en metros reales) y kit/<id>_nor_bake.png.

import os
import time

import bpy
from mathutils import Vector

import ent_util as U

# id -> (piezas, tris LOD0, tris LOD1, hornear normal, sombreado)
#   piezas: None = todas las mallas unidas en una; lista = cada malla por separado (variantes del helecho)
#   sombreado: "smooth" (rocas, plantas) o un ángulo en grados (madera, metal: aristas duras)
KIT = {
    "rock_07": (None, 1300, 380, True, "smooth"),
    "rock_09": (None, 1100, 330, True, "smooth"),
    "stone_01": (None, 1000, 300, True, "smooth"),
    "namaqualand_boulder_04": (None, 1450, 420, True, "smooth"),
    "barrel_03": (None, 900, 260, False, 40),
    "wooden_crate_02": (None, 650, 200, False, 40),
    "fern_02": (["fern_02_a", "fern_02_b", "fern_02_c", "fern_02_d"], 600, 200, False, "smooth"),
}


def _center_on_ground(objs):
    lo, hi = U.bounds(objs)
    off = Vector(((lo.x + hi.x) * -0.5, (lo.y + hi.y) * -0.5, -lo.z))
    for o in objs:
        o.location += off
        U.apply_transform(o)


def _bake_normal(high, low, path, size=1024):
    sc = bpy.context.scene
    try:
        sc.render.engine = 'CYCLES'
    except TypeError as e:
        raise RuntimeError("Sin Cycles: " + str(e))
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 8
    lo, hi = U.bounds([high])
    diag = (hi - lo).length
    img = bpy.data.images.new(os.path.basename(path), size, size, alpha=False)
    img.colorspace_settings.name = 'Non-Color'
    mat = bpy.data.materials.new("bake_tmp")
    mat.use_nodes = True
    node = mat.node_tree.nodes.new('ShaderNodeTexImage')
    node.image = img
    mat.node_tree.nodes.active = node
    saved = [s.material for s in low.material_slots]
    low.data.materials.clear()
    low.data.materials.append(mat)
    U.select_only([high, low], low)
    t0 = time.time()
    bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', normal_r='POS_X', normal_g='POS_Y', normal_b='POS_Z',
                        use_selected_to_active=True, cage_extrusion=diag * 0.02, max_ray_distance=diag * 0.06,
                        margin=16, margin_type='EXTEND', use_clear=True)
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    low.data.materials.clear()
    for m in saved:
        low.data.materials.append(m)
    bpy.data.materials.remove(mat)
    U.log("  normal horneada %s (%.1f s)" % (os.path.basename(path), time.time() - t0))


def build(model_id):
    pieces, t0, t1, bake, shading = KIT[model_id]
    U.reset()
    objs = U.import_gltf(model_id)
    if pieces is None:
        objs = [U.join(objs, model_id)] if len(objs) > 1 else objs
        objs[0].name = model_id
        _center_on_ground(objs)
        groups = [(model_id, objs[0])]
    else:
        by_name = {o.name: o for o in objs}
        groups = []
        for p in pieces:
            o = by_name[p]
            _center_on_ground([o])
            groups.append((p, o))
    keep = []
    for name, high in groups:
        src = U.tris(high)
        lod0 = U.duplicate(high, name + "_LOD0")
        n0 = U.decimate_to(lod0, t0)
        lod1 = U.duplicate(lod0, name + "_LOD1")
        n1 = U.decimate_to(lod1, t1)
        for o in (lod0, lod1):
            if shading == "smooth":
                U.shade(o, smooth=True)
            else:
                U.shade(o, angle=shading)
        lo, hi = U.bounds([lod0])
        U.log("%s: original %d tris -> LOD0 %d, LOD1 %d | tamaño %.3f x %.3f x %.3f m"
              % (name, src, n0, n1, hi.x - lo.x, hi.y - lo.y, hi.z - lo.z))
        if bake:
            _bake_normal(high, lod0, os.path.join(U.KIT_DIR, model_id + "_nor_bake.png"))
        keep += [lod0, lod1]
    # Solo quedan los LOD en el .blend del kit, sin materiales ni imágenes (el paso models pone los suyos)
    for o in list(bpy.data.objects):
        if o not in keep:
            bpy.data.objects.remove(o, do_unlink=True)
    for o in keep:
        o.data.materials.clear()
    bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
    U.ensure_dir(U.KIT_DIR)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(U.KIT_DIR, model_id + ".blend"), compress=True)
    U.log("kit/%s.blend guardado" % model_id)
