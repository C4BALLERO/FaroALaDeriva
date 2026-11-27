# Faro a la Deriva - Guardafaro (Blender). Malla low-poly con sombreado plano (una pieza, un material con paleta).
# Junta las piezas de gf_coat, gf_head, gf_hat, gf_limbs y gf_accessories para cada LOD, con UV y pesos.
# Celdas de la paleta 4x4 (Guardafaro_Paleta_P*.png, ver gf_parts y paleta_guardafaro.py): 0 abrigo y 1 sombrero
# cambian por variante; 2-9 (pantalon, cuero, laton, piel, pelo, cuero claro, lana, piel en sombra) son comunes.

import bpy
from gf_util import U, MeshBuilder
from gf_parts import cell_uv
from gf_coat import build_coat
from gf_head import build_head
from gf_hat import build_hat
from gf_limbs import build_arm, build_leg
from gf_accessories import build_scarf, build_bag


class Res:
    """Resolucion por LOD."""

    def __init__(self, name, body, skirt, belt, head, brim, crown, arm, hand, leg, details):
        self.name, self.body, self.skirt, self.belt, self.head = name, body, skirt, belt, head
        self.brim, self.crown, self.arm, self.hand, self.leg = brim, crown, arm, hand, leg
        self.details = details


LOD0 = Res("Guardafaro_LOD0", 14, 24, 16, 16, 24, 16, 10, 8, 10, True)
LOD1 = Res("Guardafaro_LOD1", 8, 12, 8, 8, 14, 8, 6, 5, 6, False)


def build_all(res):
    """(MeshBuilder, tris por pieza, rango de vertices por pieza)."""
    mb = MeshBuilder()
    parts, ranges = {}, {}

    def add(name, fn, *a):
        t0, v0 = mb.tris(), len(mb.verts)
        mb.tag = name
        fn(mb, res, *a)
        parts[name] = mb.tris() - t0
        ranges[name] = (v0, len(mb.verts))
    add("abrigo", build_coat)
    add("cabeza", build_head)
    add("sombrero", build_hat)
    for s, tag in ((-1, "L"), (1, "R")):
        add("brazo_" + tag, build_arm, s, tag)
        add("pierna_" + tag, build_leg, s, tag)
    add("bufanda", build_scarf)
    add("morral", build_bag)          # con la llave
    mb.tag = None
    return mb, parts, ranges


def make_mesh_object(mb, name, arm):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(U(v)) for v in mb.verts], [], mb.faces)
    me.update()
    me.shade_flat()
    uv = me.uv_layers.new(name="UVMap")
    for poly, cell in zip(me.polygons, mb.cells):
        c = cell_uv(cell)
        for li in poly.loop_indices:
            uv.data[li].uv = c
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    groups = {}
    for i, w in enumerate(mb.weights):
        total = sum(w.values())
        for bname, val in w.items():
            if bname not in groups:
                groups[bname] = obj.vertex_groups.new(name=bname)
            groups[bname].add([i], val / total, 'REPLACE')
    obj.parent = arm
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    return obj
