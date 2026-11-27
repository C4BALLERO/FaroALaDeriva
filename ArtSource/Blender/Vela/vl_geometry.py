# Faro a la Deriva - Vela (Blender). Junta las piezas de cada LOD y crea los objetos de malla.
#
# Piezas: vl_body (gota, surco, llama), vl_face (mejillas, ojos, brillos, boca, antenas), vl_wings (alas con nervios)
# y las motas de aqui. Sombreado plano (normales por cara, style.md 2.3) y color por esquina de cara ("Color", RGB =
# cuanto brilla cada zona; lo lee el shader FaroALaDeriva/Vela Luz). Sin UV ni textura: un solo material (Vela.mat).

import math
import bpy
import vl_rig as R
from vl_util import U, MeshBuilder, TAU
from vl_body import build_body
from vl_face import build_eyes, build_cheeks, build_mouth, build_antennae
from vl_wings import build_wings

C_MOTE = (1.0, 0.90, 0.55)


class Res:
    def __init__(self, name, **kw):
        self.name = name
        self.__dict__.update(kw)


LOD0 = Res("Vela_LOD0",
           body_around=24,
           body_rings=[0.025, 0.06, 0.095, 0.13, 0.16, 0.175, 0.19, 0.23, 0.27, 0.31, 0.36, 0.41, 0.46, 0.51,
                       0.56, 0.61, 0.66, 0.71, 0.76, 0.81, 0.855, 0.895, 0.93, 0.96, 0.985],
           grooves=True, cheeks=True,
           eye_rings=[0.4, 0.75, 1.0], eye_around=14, shines=[(0.32, 0.38, 0.0030, 7), (-0.30, -0.42, 0.0014, 5)],
           mouth_rings=[0.55, 1.0], mouth_around=12, tongue=True,
           antenna_seg=8, antenna_sides=5, bulb=(8, 5),
           wing_rows=[0.04, 0.09, 0.16, 0.24, 0.33, 0.43, 0.53, 0.63, 0.72, 0.80, 0.87, 0.93, 0.975], wing_across=6,
           veins=True, motes=True)

LOD1 = Res("Vela_LOD1",
           body_around=12,
           body_rings=[0.05, 0.14, 0.26, 0.38, 0.52, 0.66, 0.80, 0.92],
           grooves=False, cheeks=False,
           eye_rings=[1.0], eye_around=7, shines=[(0.32, 0.38, 0.0034, 4)],
           mouth_rings=[1.0], mouth_around=6, tongue=False,
           antenna_seg=4, antenna_sides=3, bulb=(5, 3),
           wing_rows=[0.10, 0.30, 0.55, 0.78, 0.94], wing_across=4,
           veins=False, motes=False)


def build_motes(mb, res):
    """Tres motas en rombo (8 tris) repartidas a 120 grados: girar el hueso un tercio de vuelta deja todo igual."""
    if not res.motes:
        return
    w = {"Motes": 1.0}
    for i in range(R.MOTE_COUNT):
        a = TAU * i / R.MOTE_COUNT
        c = (R.MOTE_ORBIT * math.sin(a), R.MOTE_Y, R.MOTE_ORBIT * math.cos(a))
        rx, ry = 0.0042, 0.0072
        pts = [(c[0] + rx * math.cos(TAU * k / 4 + a), c[1], c[2] - rx * math.sin(TAU * k / 4 + a)) for k in range(4)]
        ring = [mb.v(p, w) for p in pts]
        top = mb.v((c[0], c[1] + ry, c[2]), w)
        bot = mb.v((c[0], c[1] - ry, c[2]), w)
        for k in range(4):
            k2 = (k + 1) % 4
            for pole, sy in ((top, 1.0), (bot, -1.0)):
                f = [ring[k], ring[k2], pole]
                cc = mb.center(f)
                mb.face(f, C_MOTE, (cc[0] - c[0], sy * 0.004, cc[2] - c[2]))


PARTS = (("cuerpo", build_body), ("mejillas", build_cheeks), ("ojos", build_eyes), ("boca", build_mouth), ("antenas", build_antennae),
         ("alas", build_wings), ("motas", build_motes))


def build_all(res):
    """(MeshBuilder, tris por pieza, rango de vertices por pieza)."""
    mb = MeshBuilder()
    parts, ranges = {}, {}
    for name, fn in PARTS:
        t0, v0 = mb.tris(), len(mb.verts)
        mb.tag = name
        fn(mb, res)
        parts[name] = mb.tris() - t0
        ranges[name] = (v0, len(mb.verts))
    mb.tag = None
    return mb, parts, ranges


def make_mesh_object(mb, name, arm):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(U(v)) for v in mb.verts], [], mb.faces)
    me.update()
    me.shade_flat()
    col = me.color_attributes.new("Color", 'FLOAT_COLOR', 'CORNER')
    for poly, c in zip(me.polygons, mb.colors):
        for li in poly.loop_indices:
            col.data[li].color = (c[0], c[1], c[2], 1.0)
    me.color_attributes.active_color = col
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
