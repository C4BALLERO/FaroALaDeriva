# Faro a la Deriva - Islas fijas de la Zona 2 (F4-05), Blender. Paso "z2": piezas realistas de la isla de las Ruinas
# y de la mina del Tío (decisión docs/decisiones/Entorno realista con texturas.md). Un FBX por pieza en
# Assets/_Game/Art/Environment/Realista/Meshes/Z2_*.fbx con <Nombre>_LOD0 y <Nombre>_LOD1 (mismos materiales, mismo
# orden de submallas). Después, en Unity: ArtSource/Environment/Islands/FixedIslandsZona2Builder.cs.
# Ejes de Unity; pivote en el suelo; frente de la pieza hacia -Z. Igual que ent_faro: el exportador de ent_models gira
# las mallas 180° en Y, así que se compensa girando 180° en el eje vertical de Blender antes de exportar.

import math
import os

from mathutils import Matrix, Vector

import ent_models as EM
import ent_util as U
import ent_veg as V
import ent_z2_mina as M
import ent_z2_ruinas as R

CAL, MUR, ROC = "M_Real_Z2_Caliza", "M_Real_Z2_Muro", "M_Real_Z2_RocaMina"
AGU, CER, LLA = "M_Real_Z2_Aguayo", "M_Real_Z2_Cera", "M_Real_Z2_Llama"
MAD, HIE = "M_Real_Tablones", "M_Real_FaroHierro"

# nombre: (materiales, función, tipo) — tipo "mesh": fn(m, lod, mats); "obj": fn(nombre, lod, mats) -> objeto
_MODELS = {
    "Z2_Columna_A": ([CAL], R.columna("A"), "mesh"),
    "Z2_Columna_B": ([CAL], R.columna("B"), "mesh"),
    "Z2_Columna_C": ([CAL], R.columna("C"), "mesh"),
    "Z2_Columna_Caida": ([CAL], R.columna_caida, "mesh"),
    "Z2_Muro_A": ([MUR], R.muro("A"), "mesh"),
    "Z2_Muro_B": ([MUR], R.muro("B"), "mesh"),
    "Z2_Arco": ([CAL], R.arco, "mesh"),
    "Z2_Estela": ([CAL], R.estela, "mesh"),
    "Z2_Losas": ([CAL], R.losas, "mesh"),
    "Z2_Boca_Mina": ([ROC, MAD], M.boca_mina, "obj"),
    "Z2_Altar_Tio": ([CAL, AGU, CER, LLA, ROC], M.altar_tio, "mesh"),
    "Z2_Railes": ([MAD, HIE], M.railes, "mesh"),
    "Z2_Vagoneta": ([HIE, MAD, ROC], M.vagoneta, "mesh"),
    "Z2_Vigas": ([MAD], M.vigas, "mesh"),
}

MODELS = list(_MODELS)


def build(name):
    mats, fn, kind = _MODELS[name]
    U.reset()
    objs = []
    for lod in (0, 1):
        lod_name = "%s_LOD%d" % (name, lod)
        if kind == "obj":
            obj = fn(lod_name, lod, mats)
            mesh = None
        else:
            mesh = V.Mesh(lod_name, mats)
            fn(mesh, lod, mats)
            obj = mesh.finish()
        obj.data.transform(Matrix.Rotation(math.pi, 4, 'Z'))       # compensa el giro del exportador (ver ent_faro)
        used = sorted({p.material_index for p in obj.data.polygons})
        if used != list(range(len(mats))):
            raise RuntimeError("%s: materiales sin caras (%s de %s)" % (lod_name, used, mats))
        EM._sort_by_material(obj)
        if mesh is not None:
            mesh.apply_normals(obj)
        objs.append(obj)
    path = EM._export(objs, name)
    lo, hi = V.unity_bounds([objs[0]])
    lo, hi = Vector((-hi.x, lo.y, -hi.z)), Vector((-lo.x, hi.y, -lo.z))
    U.log("%s: LOD0 %d tris, LOD1 %d tris | Unity min (%.2f, %.2f, %.2f) max (%.2f, %.2f, %.2f) -> %s"
          % (name, U.tris(objs[0]), U.tris(objs[1]), lo.x, lo.y, lo.z, hi.x, hi.y, hi.z,
             os.path.relpath(path, U.REPO)))
