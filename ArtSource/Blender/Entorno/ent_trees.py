# Faro a la Deriva - Entorno realista (Blender). Paso "trees": palmeras, árbol tropical y tocones procedurales
# (decisión docs/decisiones/Entorno realista con texturas.md, paso 2: Poly Haven no tiene palmeras).
# Exporta un FBX por modelo con <Nombre>_LOD0 y <Nombre>_LOD1 (mismos materiales en el mismo orden), como ent_models.
# Medidas en ejes de Unity, pivote en el pie del tronco. Alturas y alcance parecidos a las mallas low-poly que
# sustituyen (Nodo_Palmera, Nodo_ArbolTropical, Nodo_Tocon, Fija_Palmera_A/B/C): mismos colliders de cápsula.
#   Palmera             nodo Nodo_Arbol_Palmera (con cocos)
#   Palmera_Deco_A/B/C  palmeras decorativas de las islas fijas (sin cocos: no se recolectan)
#   Tocon_Palmera       agotado de la palmera; su Visual_Agotado está a escala 0,8 en el prefab: se exporta a 1/0,8
#   Arbol_Tropical      nodo Nodo_Arbol_Tropical
#   Tocon_Arbol         agotado del árbol tropical

import os

import ent_palm
import ent_tree
import ent_util as U
import ent_veg as V

MODELS = {
    "Palmera": (ent_palm.palm, dict(seed=11, height=4.4, lean=(0.05, 0.42), fronds=14, frond_len=(2.25, 2.6),
                                    frond_w=0.8, coconuts=6)),
    "Palmera_Deco_A": (ent_palm.palm, dict(seed=21, height=4.7, lean=(0.1, 0.5), fronds=13, frond_len=(2.3, 2.7),
                                           frond_w=0.8)),
    "Palmera_Deco_B": (ent_palm.palm, dict(seed=22, height=3.8, lean=(-0.05, 0.4), fronds=12, frond_len=(2.1, 2.5),
                                           frond_w=0.78)),
    "Palmera_Deco_C": (ent_palm.palm, dict(seed=23, height=5.4, lean=(0.15, 0.6), fronds=14, frond_len=(2.4, 2.8),
                                           frond_w=0.82)),
    "Tocon_Palmera": (ent_palm.stump, dict(seed=31, cut=0.42, coconuts=2, out_scale=1.0 / 0.8)),
    "Arbol_Tropical": (ent_tree.tree, dict(seed=41)),
    "Tocon_Arbol": (ent_tree.stump, dict(seed=51, cut=0.5)),
}


def build(name):
    fn, spec = MODELS[name]
    U.reset()
    pairs = []
    for lod in (0, 1):
        mesh = fn(name + "_LOD%d" % lod, lod, spec)
        pairs.append((mesh.finish(), mesh))
    path = V.export(pairs, name)
    lo, hi = V.unity_bounds([pairs[0][0]])
    U.log("%s: LOD0 %d tris, LOD1 %d tris | Unity min (%.2f, %.2f, %.2f) max (%.2f, %.2f, %.2f) -> %s"
          % (name, U.tris(pairs[0][0]), U.tris(pairs[1][0]), lo.x, lo.y, lo.z, hi.x, hi.y, hi.z,
             os.path.relpath(path, U.REPO)))
