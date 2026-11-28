# Faro a la Deriva - Entorno realista (Blender). Paso "models": monta los modelos del juego con piezas del kit y
# exporta un FBX por modelo con dos objetos, <Nombre>_LOD0 y <Nombre>_LOD1 (mismos materiales y en el mismo orden:
# submalla 0, 1...). Medidas en ejes de Unity; pivote como el prefab al que sustituye (suelo o línea de agua).
#
# Pieza: (kit, pieza, material, posición, euler, escala, pivote)
#   kit/pieza: kit/<kit>.blend, objeto <pieza>_LOD0 / _LOD1 (pieza None = el propio kit)
#   escala: (x, y, z) en ejes de Unity de la pieza antes de rotarla
#   pivote: "base" (centro de la base, como en el kit) o "center" (centro de la caja)
# tris: (LOD0, LOD1) reducción extra del conjunto ya unido (cascotes: muchas piezas pequeñas)
# fit: (min, max, fuerza) caja de Unity a la que se ajusta el conjunto; fuerza 0 = escala uniforme (media), 1 = exacta.
#      Las medidas salen de las mallas low-poly a las que sustituye (mismo collider, mismo PuntoGolpe).

import os

import bmesh
import bpy
from mathutils import Matrix, Vector

import ent_planks
import ent_util as U

ROCA07, ROCA09, PIEDRA, PENASCO = "M_Real_Roca07", "M_Real_Roca09", "M_Real_Piedra01", "M_Real_Penasco"
VETA, BARRIL, TABLON, CAJA = "M_Real_Veta", "M_Real_Barril", "M_Real_Tablones", "M_Real_Caja"
HELECHO, ALGA = "M_Real_Helecho", "M_Real_Alga"

MODELS = {
    # ---------- Nodos de roca (Nodo_Roca_Veta / Nodo_Roca_Apilada) ----------
    "Roca_Veta": dict(
        mats=[PENASCO, VETA],
        parts=[("namaqualand_boulder_04", None, PENASCO, (0, 0, 0), (0, 35, 0), (1, 1, 1), "base")],
        fit=((-0.92, -0.12, -0.80), (0.90, 1.02, 0.80), 0.7),
        veins=[((0.0, 0.5, 0.0), (0.55, 0.25, 0.8), 0.085), ((0.25, 0.5, -0.1), (0.55, 0.25, 0.8), 0.035)]),
    "Roca_Apilada": dict(
        mats=[ROCA07, PIEDRA],
        parts=[("rock_07", None, ROCA07, (0, -0.15, 0), (0, 15, 0), (8.5, 5.6, 4.6), "base"),
               ("stone_01", None, PIEDRA, (0.1, 0.5, -0.05), (6, 40, -8), (6.0, 9.0, 9.0), "base")],
        fit=((-0.78, -0.15, -0.76), (0.78, 1.38, 0.78), 0.5)),
    # Agotado de las dos rocas: cascotes
    "Roca_Cascotes": dict(
        mats=[PIEDRA, ROCA09],
        parts=[("stone_01", None, PIEDRA, (0.0, -0.06, 0.0), (0, 20, 0), (3.6, 3.6, 3.6), "base"),
               ("stone_01", None, PIEDRA, (0.62, -0.05, 0.25), (8, 140, 0), (2.8, 2.6, 2.8), "base"),
               ("stone_01", None, PIEDRA, (-0.55, -0.05, -0.35), (-6, 260, 4), (2.6, 2.4, 2.6), "base"),
               ("rock_09", None, ROCA09, (-0.45, -0.04, 0.38), (0, 75, 0), (5.0, 5.0, 5.0), "base"),
               ("rock_09", None, ROCA09, (0.45, -0.04, -0.45), (4, 200, 0), (4.2, 4.2, 4.2), "base")],
        tris=(1400, 450),
        fit=((-0.95, -0.06, -0.78), (0.96, 0.36, 0.60), 0.3)),
    # ---------- Rocas decorativas de las islas fijas (Fija_Roca_A/B/C) ----------
    "Roca_Deco_A": dict(
        mats=[ROCA07],
        parts=[("rock_07", None, ROCA07, (0, 0, 0), (0, 90, 0), (1, 1, 1), "base")],
        fit=((-0.89, -0.04, -0.79), (0.91, 0.76, 0.71), 0.6)),
    "Roca_Deco_B": dict(
        mats=[PIEDRA],
        parts=[("stone_01", None, PIEDRA, (0, 0, 0), (0, 70, 0), (1, 1, 1), "base")],
        fit=((-0.41, -0.01, -0.52), (0.42, 0.68, 0.50), 0.6)),
    "Roca_Deco_C": dict(
        mats=[PENASCO],
        parts=[("namaqualand_boulder_04", None, PENASCO, (0, 0, 0), (0, 200, 0), (1, 1, 1), "base")],
        fit=((-1.00, -0.15, -0.91), (0.89, 0.96, 0.76), 0.6)),
    # ---------- Restos flotantes (pivote en la línea de agua) ----------
    "Restos_Barril": dict(
        mats=[BARRIL, TABLON],
        parts=[("barrel_03", None, BARRIL, (0.0, 0.12, 0.0), (8, 12, 90), (1, 1, 1), "center")],
        planks=[((0.1, 0.04, 0.6), (0.24, 0.07, 1.3), 102, 3), ((-0.15, 0.03, -0.6), (0.22, 0.07, 0.95), 70, -3)],
        fit=None),
    "Restos_Tablones": dict(
        mats=[TABLON, CAJA],
        parts=[("wooden_crate_02", None, CAJA, (0.08, 0.1, 0.12), (4, 72, 3), (0.5, 0.5, 0.5), "base")],
        planks=[((-0.465, 0.04, 0.0), (0.28, 0.08, 1.55), 2, 2), ((-0.155, 0.04, 0.08), (0.28, 0.08, 1.75), -3, -2),
                ((0.155, 0.04, -0.06), (0.28, 0.08, 1.45), 4, 1), ((0.465, 0.04, 0.1), (0.28, 0.08, 1.65), -1, -3),
                ((0.0, 0.12, -0.45), (0.2, 0.06, 1.35), 94, 0), ((0.0, 0.12, 0.5), (0.2, 0.06, 1.35), 84, 0)],
        fit=None),
    # ---------- Fibra (helecho de Poly Haven) ----------
    "Fibra_Planta": dict(
        mats=[HELECHO],
        parts=[("fern_02", "fern_02_a", HELECHO, (0.0, 0.0, 0.0), (0, 0, 0), (2.0, 2.2, 2.0), "base"),
               ("fern_02", "fern_02_d", HELECHO, (0.12, 0.0, -0.1), (0, 130, 0), (1.8, 2.0, 1.8), "base"),
               ("fern_02", "fern_02_c", HELECHO, (-0.1, 0.0, 0.12), (0, 250, 0), (1.3, 1.9, 1.3), "base")],
        fit=None),
    # Agotado: solo la base de las hojas (tallos cortados)
    "Fibra_Cortada": dict(
        mats=[HELECHO],
        parts=[("fern_02", "fern_02_a", HELECHO, (0.0, 0.0, 0.0), (0, 0, 0), (2.0, 2.2, 2.0), "base"),
               ("fern_02", "fern_02_d", HELECHO, (0.12, 0.0, -0.1), (0, 130, 0), (1.8, 2.0, 1.8), "base"),
               ("fern_02", "fern_02_c", HELECHO, (-0.1, 0.0, 0.12), (0, 250, 0), (1.3, 1.9, 1.3), "base")],
        clip=(0.24, 0.26),
        fit=None),
    # Alga: helecho aplastado a ras de agua con la textura teñida de alga parda (ent_tex)
    "Fibra_Alga": dict(
        mats=[ALGA],
        parts=[("fern_02", "fern_02_b", ALGA, (0.0, -0.02, 0.0), (0, 0, 0), (1.9, 0.45, 1.9), "base"),
               ("fern_02", "fern_02_c", ALGA, (0.2, -0.03, -0.15), (0, 150, 0), (1.8, 0.4, 1.8), "base"),
               ("fern_02", "fern_02_a", ALGA, (-0.25, -0.02, 0.2), (0, 260, 0), (1.9, 0.4, 1.9), "base")],
        fit=None),
}

_cache = {}


def _kit_object(kit, piece, lod):
    """Copia nueva del objeto <pieza>_LOD<n> del kit (se carga una vez por ejecución)."""
    name = (piece or kit) + "_" + lod
    if name not in _cache:
        path = os.path.join(U.KIT_DIR, kit + ".blend")
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = [n for n in src.objects if n == name]
        if not dst.objects:
            raise RuntimeError("falta %s en %s (paso kit)" % (name, path))
        _cache[name] = dst.objects[0]
    return U.duplicate(_cache[name], name + "_tmp")


def _place(obj, part, mats):
    kit, piece, mat, pos, euler, scale, pivot = part
    if pivot == "center":
        lo, hi = U.bounds([obj])
        obj.data.transform(Matrix.Translation(-(lo + hi) * 0.5))
    obj.data.transform(U.transform_matrix(pos, euler, scale))
    obj.data.materials.clear()
    for m in mats:
        obj.data.materials.append(U.mat_placeholder(m))
    index = mats.index(mat)
    for p in obj.data.polygons:
        p.material_index = index
    return obj


def _unity_bounds(objs):
    lo, hi = U.bounds(objs)
    # Blender (bx, by, bz) -> Unity (-bx, bz, -by)
    return Vector((-hi.x, lo.z, -hi.y)), Vector((-lo.x, hi.z, -lo.y))


def _fit(objs, fit, ref=None):
    """Ajusta los objetos a la caja de Unity; ref = objetos que miden (el LOD0, para que el LOD1 coincida)."""
    tmin, tmax, strength = fit
    lo, hi = _unity_bounds(ref or objs)
    size = hi - lo
    tsize = Vector(tmax) - Vector(tmin)
    ratios = [tsize[i] / size[i] for i in range(3)]
    uni = (ratios[0] * ratios[1] * ratios[2]) ** (1.0 / 3.0)
    s = [uni * (r / uni) ** strength for r in ratios]
    # Escala alrededor del centro en X/Z y de la base en Y; después lleva la base y el centro al objetivo
    pivot = Vector(((lo.x + hi.x) * 0.5, lo.y, (lo.z + hi.z) * 0.5))
    target = Vector(((tmin[0] + tmax[0]) * 0.5, tmin[1], (tmin[2] + tmax[2]) * 0.5))
    mu = Matrix.Translation(U.W(*target)) @ _scale_unity(s) @ Matrix.Translation(-U.W(*pivot))
    for o in objs:
        o.data.transform(mu)
    return s


def _scale_unity(s):
    # Escala en ejes de Unity expresada en Blender: X -> X, Y(Unity) -> Z, Z(Unity) -> Y
    return Matrix.Diagonal(Vector((s[0], s[2], s[1], 1.0)))


def _veins(obj, veins, mats):
    """Franja de mineral: caras cuyo centro queda a menos de 'media' del plano (punto, normal) en ejes de Unity."""
    index = mats.index(VETA)
    n = 0
    for point, normal, half in veins:
        p = U.W(*point)
        nn = U.W(*normal).normalized()
        for f in obj.data.polygons:
            c = obj.matrix_world @ f.center
            if abs((c - p).dot(nn)) < half:
                f.material_index = index
                n += 1
    return n


def _clip(obj, height, radius):
    """Deja solo lo que queda por debajo de 'height' y dentro de 'radius' (en Unity) del eje: tallos cortados."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    kill = [v for v in bm.verts if v.co.z > height or (v.co.x ** 2 + v.co.y ** 2) ** 0.5 > radius]
    bmesh.ops.delete(bm, geom=kill, context='VERTS')
    bm.to_mesh(obj.data)
    bm.free()


def _sort_by_material(obj):
    """Caras ordenadas por material: Unity numera las submallas por orden de aparición, no por hueco de material."""
    U.select_only([obj])
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.sort_elements(type='MATERIAL', elements={'FACE'})
    bpy.ops.object.mode_set(mode='OBJECT')


def _export(objs, name, out_dir=None):
    out_dir = out_dir or U.OUT_MESH          # herramientas (paso 4): Assets/_Game/Art/Tools/Realista/Meshes
    U.ensure_dir(out_dir)
    path = os.path.join(out_dir, name + ".fbx")
    U.select_only(objs)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        # bake_space_transform: el cambio de ejes va a los vértices (malla +Y arriba en Unity, nodos sin rotación)
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        use_mesh_modifiers=False, mesh_smooth_type='OFF', use_tspace=False, use_triangles=True,
        use_custom_props=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False,
        use_metadata=True)
    return path


def build(name):
    spec = MODELS[name]
    U.reset()
    _cache.clear()
    mats = spec["mats"]
    lods = []
    scale = None
    for lod in ("LOD0", "LOD1"):
        pieces = [_place(_kit_object(p[0], p[1], lod), p, mats) for p in spec.get("parts", [])]
        if spec.get("planks"):
            pieces.append(ent_planks.build(name + "_tablas_" + lod, spec["planks"], TABLON, seed=len(name)))
            pl = pieces[-1]
            pl.data.materials.clear()
            for m in mats:
                pl.data.materials.append(U.mat_placeholder(m))
            for p in pl.data.polygons:
                p.material_index = mats.index(TABLON)
        obj = U.join(pieces, name + "_" + lod) if len(pieces) > 1 else pieces[0]
        obj.name = obj.data.name = name + "_" + lod
        if spec.get("tris"):
            U.decimate_to(obj, spec["tris"][0 if lod == "LOD0" else 1])
            U.shade(obj, smooth=True)
        if spec.get("clip"):
            _clip(obj, spec["clip"][0], spec["clip"][1])
        lods.append(obj)
    if spec.get("fit"):
        lo0 = lods[0]
        ref_lo, ref_hi = _unity_bounds([lo0])
        scale = _fit([lods[0]], spec["fit"])
        # LOD1 con la misma transformación que el LOD0 (mismo pivote y escala)
        tmin, tmax, _ = spec["fit"]
        pivot = Vector(((ref_lo.x + ref_hi.x) * 0.5, ref_lo.y, (ref_lo.z + ref_hi.z) * 0.5))
        target = Vector(((tmin[0] + tmax[0]) * 0.5, tmin[1], (tmin[2] + tmax[2]) * 0.5))
        lods[1].data.transform(Matrix.Translation(U.W(*target)) @ _scale_unity(scale)
                               @ Matrix.Translation(-U.W(*pivot)))
    if spec.get("veins"):
        for o in lods:
            U.log("  %s: %d caras de veta" % (o.name, _veins(o, spec["veins"], mats)))
    for o in lods:
        _sort_by_material(o)
        o.data.update()
    path = _export(lods, name)
    lo, hi = _unity_bounds([lods[0]])
    U.log("%s: LOD0 %d tris, LOD1 %d tris | Unity min (%.2f, %.2f, %.2f) max (%.2f, %.2f, %.2f)%s -> %s"
          % (name, U.tris(lods[0]), U.tris(lods[1]), lo.x, lo.y, lo.z, hi.x, hi.y, hi.z,
             "" if scale is None else " | escala %.2f/%.2f/%.2f" % tuple(scale), os.path.relpath(path, U.REPO)))
