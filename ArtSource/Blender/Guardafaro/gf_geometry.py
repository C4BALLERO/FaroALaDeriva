# Faro a la Deriva - Guardafaro (Blender). Malla low-poly con sombreado plano (una pieza, un material con paleta).
# Celdas de la paleta 4x4 (Guardafaro_Paleta_P*.png): abrigo, sombrero, pantalon, cuero, laton y piel.
# El cuello, los punos y las solapas usan la celda del sombrero (tono oscuro del mismo color): cada variante sigue
# cambiando solo abrigo y sombrero. Los ojos, las cejas y la boca usan pantalon y cuero.

import math
import bpy
from gf_util import U, MeshBuilder, lerp, smoothstep, vsub
import gf_rig as R
from gf_parts import (COAT, HAT, PANTS, LEATHER, BRASS, SKIN, cell_uv, se, ring, bridge, ledge, cap, loft, box, disc)


class Res:
    """Resolucion por LOD."""

    def __init__(self, name, body, skirt, belt, head, brim, crown, arm, hand, leg, details):
        self.name, self.body, self.skirt, self.belt, self.head = name, body, skirt, belt, head
        self.brim, self.crown, self.arm, self.hand, self.leg = brim, crown, arm, hand, leg
        self.details = details


LOD0 = Res("Guardafaro_LOD0", 14, 20, 16, 14, 24, 16, 10, 8, 10, True)
LOD1 = Res("Guardafaro_LOD1", 8, 12, 8, 8, 14, 8, 6, 5, 6, False)

# ---------- Abrigo ----------

TORSO_RINGS = [(0.90, .252, .205), (1.00, .243, .196), (1.14, .250, .196), (1.29, .250, .186),
               (1.380, .262, .168), (1.436, .222, .140), (1.480, .115, .104)]
SKIRT_RINGS = [(0.93, .262, .214), (0.82, .286, .237), (0.70, .317, .268), (0.56, .357, .308), (0.42, .402, .352)]


def mixw(a, b, t):
    d = {}
    if t < 0.999:
        d[a] = 1.0 - t
    if t > 0.001:
        d[b] = d.get(b, 0.0) + t
    return d


def w_torso(p):
    return mixw("Hips", "Torso", smoothstep(0.88, 1.02, p[1]))


def w_skirt(p):
    t = 1.0 - smoothstep(0.79, 0.92, p[1])
    if t < 0.001:
        return {"Hips": 1.0}
    f = smoothstep(-0.16, 0.16, p[2])
    r = smoothstep(-0.10, 0.10, p[0])
    d = {"Coat_FR": t * f * r, "Coat_FL": t * f * (1 - r), "Coat_BR": t * (1 - f) * r, "Coat_BL": t * (1 - f) * (1 - r)}
    if t < 0.999:
        d["Hips"] = 1.0 - t
    return {k: v for k, v in d.items() if v > 0.004}


def interp_rings(table, y):
    t = sorted(table)
    for i in range(len(t) - 1):
        if t[i][0] <= y <= t[i + 1][0]:
            u = (y - t[i][0]) / (t[i + 1][0] - t[i][0])
            return lerp(t[i][1], t[i + 1][1], u), lerp(t[i][2], t[i + 1][2], u)
    return (t[0][1], t[0][2]) if y < t[0][0] else (t[-1][1], t[-1][2])


def torso_front(x, y):
    """z del pecho a (x, y)."""
    rx, rz = interp_rings(TORSO_RINGS, y)
    return rz * (1.0 - min(0.98, abs(x / rx)) ** 2.35) ** (1 / 2.35)


def build_coat(mb, res):
    rings = [ring(mb, res.body, y, rx, rz, w_torso, exp=2.35) for (y, rx, rz) in TORSO_RINGS]
    loft(mb, rings, COAT)
    cap(mb, rings[-1], COAT, (0, 1, 0))

    # Faldon: capa exterior e interior con abertura delantera que se abre hacia el bajo
    outer, inner = [], []
    for (y, rx, rz) in SKIRT_RINGS:
        gap = 9.0 * (1.0 - smoothstep(0.42, 0.78, y)) + 0.4
        outer.append(ring(mb, res.skirt, y, rx, rz, w_skirt, exp=2.15, a0=gap, a1=360.0 - gap))
        inner.append(ring(mb, res.skirt, y, rx - 0.018, rz - 0.018, w_skirt, exp=2.15, a0=gap, a1=360.0 - gap))
    for i in range(len(outer) - 1):
        bridge(mb, outer[i], outer[i + 1], COAT, closed=False)
        bridge(mb, inner[i], inner[i + 1], HAT, closed=False, flip=True)      # forro (tono oscuro)
        for e, sx in ((0, 1.0), (-1, -1.0)):                                   # cantos de la abertura
            mb.face([outer[i][e], outer[i + 1][e], inner[i + 1][e], inner[i][e]], COAT, (-sx, 0, 0))
    ledge(mb, outer[-1], inner[-1], COAT, (0, -1, 0), closed=False)            # bajo

    # Cinturon y hebilla
    wb = {"Hips": 0.5, "Torso": 0.5}
    b = [ring(mb, res.belt, y, rx, rz, wb, exp=2.25) for (y, rx, rz) in
         ((0.918, .258, .210), (0.925, .279, .231), (0.990, .273, .226), (0.998, .244, .197))]
    loft(mb, b, LEATHER)
    zb = 0.229
    if res.details:
        for (cx, cy, sx, sy) in ((0, .988, .112, .018), (0, .926, .112, .018),
                                 (-.047, .957, .018, .046), (.047, .957, .018, .046)):
            box(mb, (cx, cy, zb), (sx, sy, 0.030), BRASS, wb, top=0.92)
        box(mb, (0.006, .957, zb + 0.004), (.072, .012, 0.022), BRASS, wb)
    else:
        box(mb, (0, .957, zb), (.112, .080, 0.030), BRASS, wb)

    # Cuello alto (tono oscuro), abierto por delante
    wt = {"Torso": 1.0}
    gaps = ((1.415, .150, .128, 30.0), (1.470, .158, .140, 34.0), (1.565, .196, .178, 44.0))
    nc = max(6, res.belt - 4)
    co = [ring(mb, nc, y, rx, rz, wt, a0=g, a1=360.0 - g) for (y, rx, rz, g) in gaps]
    ci = [ring(mb, nc, y, rx - .020, rz - .020, wt, a0=g, a1=360.0 - g) for (y, rx, rz, g) in gaps]
    for i in range(2):
        bridge(mb, co[i], co[i + 1], HAT, closed=False)
        bridge(mb, ci[i], ci[i + 1], HAT, closed=False, flip=True)
        for e, sx in ((0, 1.0), (-1, -1.0)):
            mb.face([co[i][e], co[i + 1][e], ci[i + 1][e], ci[i][e]], HAT, (-sx, 0, 0.3))
    ledge(mb, co[-1], ci[-1], HAT, (0, 1, 0), closed=False)

    if not res.details:
        for s in (-1, 1):
            box(mb, (s * .085, 1.35, .165), (.085, .12, .04), HAT, wt)
        return
    # Solapas: V desde el cuello hasta el primer boton, siguiendo el pecho
    for s in (-1, 1):
        pts = [(s * x, y, torso_front(x, y) + dz) for (x, y, dz) in
               ((.030, 1.420, .030), (.150, 1.400, .012), (.165, 1.345, .016), (.118, 1.325, .016), (.012, 1.215, .012))]
        front = [mb.v(p, wt) for p in pts]
        back = [mb.v((p[0], p[1], p[2] - .035), wt) for p in pts]
        mb.face([front[0], front[1], front[2], front[3]], HAT, (0, .15, 1))
        mb.face([front[0], front[3], front[4]], HAT, (0, .15, 1))
        c = mb.center(front)
        for i in range(5):
            j = (i + 1) % 5
            q = [front[i], front[j], back[j], back[i]]
            d = vsub(mb.center(q), c)
            mb.face(q, HAT, (d[0], d[1], 0))
    # Doble botonadura de laton
    for s in (-1, 1):
        for y in (1.180, 1.110, 1.040):
            rx, rz = interp_rings(TORSO_RINGS, y)
            sx, sz = se(math.radians(21.0 * s), 2.35)
            disc(mb, (rx * sx, y, rz * sz - .002), (0.25 * s, 0.0, 1.0), .019, .019, 6, BRASS, wt, .014)
    # Bolsillos con tapa en el faldon
    for s in (-1, 1):
        y = 0.765
        rx, rz = interp_rings(SKIRT_RINGS, y)
        a = math.radians(48.0 * s)
        sx, sz = se(a, 2.15)
        ex = (math.cos(a), 0.0, -math.sin(a))
        ey = (-0.22 * math.sin(a), 0.976, -0.22 * math.cos(a))
        ez = (0.976 * math.sin(a), 0.215, 0.976 * math.cos(a))
        c = (rx * sx, y, rz * sz)
        box(mb, c, (.135, .062, .034), HAT, w_skirt(c), basis=(ex, ey, ez), top=0.9)
    # Trabilla trasera con dos botones
    box(mb, (0, 1.06, -.196), (.17, .045, .022), HAT, wt, top=0.95)
    for s in (-1, 1):
        disc(mb, (s * .062, 1.06, -.206), (0, 0, -1), .016, .016, 6, BRASS, wt, .010)


# ---------- Cabeza y sombrero ----------

HEAD_RINGS = [(1.505, .050, .052, .030), (1.530, .085, .088, .020), (1.575, .110, .114, .010), (1.640, .122, .126, .004),
              (1.700, .121, .127, .000), (1.755, .100, .108, -.004), (1.792, .055, .060, -.006)]


def head_front(x, y):
    """z de la cara a (x, y)."""
    t = HEAD_RINGS
    for i in range(len(t) - 1):
        if t[i][0] <= y <= t[i + 1][0]:
            u = (y - t[i][0]) / (t[i + 1][0] - t[i][0])
            rx, rz, cz = (lerp(t[i][k], t[i + 1][k], u) for k in (1, 2, 3))
            return cz + rz * (1.0 - min(1.0, abs(x / rx)) ** 2.3) ** (1 / 2.3)
    return 0.0


def build_head(mb, res):
    w = {"Head": 1.0}
    neck = [ring(mb, max(6, res.head - 4), y, r, r, w2) for (y, r, w2) in
            ((1.43, .066, {"Torso": 1.0}), (1.49, .062, {"Torso": .5, "Head": .5}), (1.555, .064, w))]
    loft(mb, neck, SKIN)
    rings = [ring(mb, res.head, y, rx, rz, w, cz=cz, exp=2.3) for (y, rx, rz, cz) in HEAD_RINGS]
    cap(mb, rings[0], SKIN, (0, -1, 0))
    loft(mb, rings, SKIN)
    cap(mb, rings[-1], SKIN, (0, 1, 0), .01)

    # Pelo: banda detras y a los lados, por debajo del sombrero
    n = max(6, res.head - 4)
    ht = ((1.545, .098, .104, .004, 96.0), (1.600, .128, .134, -.004, 82.0), (1.720, .131, .136, -.006, 82.0))
    ho = [ring(mb, n, y, rx, rz, w, cz=cz, exp=2.3, a0=a, a1=360.0 - a) for (y, rx, rz, cz, a) in ht]
    hi = [ring(mb, n, y, rx - .03, rz - .03, w, cz=cz, exp=2.3, a0=a, a1=360.0 - a) for (y, rx, rz, cz, a) in ht]
    for i in range(2):
        bridge(mb, ho[i], ho[i + 1], LEATHER, closed=False)
        for e in (0, -1):
            mb.face([ho[i][e], ho[i + 1][e], hi[i + 1][e], hi[i][e]], LEATHER, (0, 0, 1))
    ledge(mb, ho[0], hi[0], LEATHER, (0, -1, 0), closed=False)

    # Cara: nariz, ojos, cejas y boca. Los rasgos sobresalen para leerse con sombreado plano.
    z = head_front(0, 1.60)
    nose = [mb.v(p, w) for p in ((0, 1.672, z - .002), (-.030, 1.592, z - .008), (.030, 1.592, z - .008),
                                 (0, 1.600, z + .052), (0, 1.582, z - .004))]
    mb.face([nose[0], nose[1], nose[3]], SKIN, (-1, .3, .6))
    mb.face([nose[0], nose[2], nose[3]], SKIN, (1, .3, .6))
    mb.face([nose[1], nose[4], nose[3]], SKIN, (-.3, -1, .2))
    mb.face([nose[2], nose[4], nose[3]], SKIN, (.3, -1, .2))
    for s in (-1, 1):
        x = s * .050
        disc(mb, (x, 1.645, head_front(x, 1.645) - .004), (s * .28, 0, 1), .017, .024, 6 if res.details else 4, PANTS, w, .013)
        if not res.details:
            continue
        c = (s * .052, 1.688, head_front(x, 1.688) + .001)
        box(mb, c, (.056, .015, .022), LEATHER, w,
            basis=((math.cos(.28), .0, -math.sin(.28) * s), (0, 1, 0), (math.sin(.28) * s, 0, math.cos(.28))))
        box(mb, (s * .126, 1.635, -.002), (.030, .062, .036), SKIN, w, top=.8)
    # Boca: dos trazos que suben hacia fuera (media sonrisa)
    for s in (-1, 1):
        x = s * .019
        box(mb, (x, 1.557, head_front(x, 1.557) + .001), (.042, .012, .014), LEATHER, w,
            basis=((.966, .20 * s, -.16 * s), (-.20 * s, .98, 0), (.16 * s, 0, .987)))


def build_hat(mb, res):
    w = {"Hat": 1.0}
    n, m = res.brim, res.crown

    def wave(k):
        return lambda a: k * (math.cos(2 * a) * 0.5)
    # Ala redonda de 0,76 m: cae un poco y levanta el borde
    top = [ring(mb, n, y, r, r, w, dy=wave(d)) for (y, r, d) in
           ((1.742, .150, 0.0), (1.722, .260, .006), (1.726, .350, .016), (1.742, .380, .020))]
    bot = [ring(mb, n, y, r, r, w, dy=wave(d)) for (y, r, d) in
           ((1.712, .120, 0.0), (1.700, .255, .006), (1.702, .352, .016), (1.722, .382, .020))]
    for i in range(3):
        ledge(mb, top[i], top[i + 1], HAT, (0, 1, 0))
        ledge(mb, bot[i], bot[i + 1], HAT, (0, -1, 0))
    bridge(mb, top[-1], bot[-1], HAT)
    cap(mb, bot[0], HAT, (0, -1, 0))
    # Cinta y copa
    band = [ring(mb, m, y, r, r, w) for (y, r) in ((1.728, .168), (1.742, .172), (1.788, .168), (1.792, .158))]
    loft(mb, band, LEATHER)
    crown = [ring(mb, m, y, r, rz, w) for (y, r, rz) in
             ((1.785, .160, .160), (1.842, .153, .155), (1.884, .132, .138), (1.908, .088, .096))]
    loft(mb, crown, HAT)
    cap(mb, crown[-1], HAT, (0, 1, 0), .010)
    if res.details:
        # Insignia de laton: rombo con forma de farol en la cinta
        disc(mb, (0, 1.765, .166), (0, .05, 1), .026, .030, 4, BRASS, w, .016)


# ---------- Extremidades ----------

def pick(prof, keep, details):
    return prof if details else [prof[k] for k in keep]


def build_arm(mb, res, s, tag):
    x = s * R.SHOULDER[0]
    arm, fore, hand = "Arm_" + tag, "Forearm_" + tag, "Hand_" + tag

    def wa(p):
        return mixw(fore, arm, smoothstep(1.02, 1.14, p[1]))
    prof = pick([(1.446, .030, .040), (1.430, .066, .078), (1.380, .090, .096), (1.290, .092, .095), (1.170, .089, .090),
                 (1.110, .088, .089), (1.050, .087, .088), (0.955, .090, .091), (0.875, .094, .096)],
                (1, 2, 4, 5, 6, 8), res.details)
    rings = [ring(mb, res.arm, y, rx, rz, wa, cx=x) for (y, rx, rz) in prof]
    loft(mb, rings, COAT)
    cap(mb, rings[0], COAT, (0, 1, 0), .006)
    # Puno vuelto
    wf = {fore: 1.0}
    cu = [ring(mb, res.arm, y, r, r, wf, cx=x) for (y, r) in ((.895, .094), (.890, .108), (.805, .104), (.800, .060))]
    ledge(mb, cu[0], cu[1], HAT, (0, 1, 0))
    loft(mb, cu[1:3], HAT)
    ledge(mb, cu[2], cu[3], HAT, (0, -1, 0))
    # Mano cerrada sobre el agarre (0,74 m)
    wh = {hand: 1.0}
    prof = pick([(.822, .036, .040, .004), (.785, .040, .048, .006), (.755, .044, .058, .010), (.715, .045, .060, .012),
                 (.685, .040, .050, .012)], (0, 2, 3, 4), res.details)
    hr = [ring(mb, res.hand, y, rx, rz, wh, cx=x, cz=cz, exp=2.6) for (y, rx, rz, cz) in prof]
    loft(mb, hr, SKIN)
    cap(mb, hr[-1], SKIN, (0, -1, 0), -.008)
    # Pulgar por delante, hacia dentro
    box(mb, (x - s * .030, .742, .062), (.030, .058, .034), SKIN, wh, top=.8)


def build_leg(mb, res, s, tag):
    x = s * R.LEG_X
    leg, shin, foot = "Leg_" + tag, "Shin_" + tag, "Foot_" + tag

    def wl(p):
        if p[1] > 0.90:
            return mixw(leg, "Hips", smoothstep(0.90, 0.98, p[1]) * .5)
        return mixw(shin, leg, smoothstep(0.43, 0.53, p[1]))
    prof = pick([(0.965, .085, .100), (0.860, .104, .112), (0.700, .098, .102), (0.560, .088, .090), (0.505, .086, .092),
                 (0.455, .084, .090), (0.235, .076, .080)], (0, 2, 3, 5, 6), res.details)
    rings = [ring(mb, res.leg, y, rx, rz, wl, cx=x) for (y, rx, rz) in prof]
    loft(mb, rings, PANTS)
    cap(mb, rings[0], PANTS, (0, 1, 0))
    # Bota alta con vuelta
    ws = {shin: 1.0}

    def wb(p):
        return mixw(foot, shin, smoothstep(0.08, 0.17, p[1]))
    cuff = [ring(mb, res.leg, y, r, r, ws, cx=x) for (y, r) in ((.285, .078), (.288, .103), (.222, .100), (.218, .086))]
    ledge(mb, cuff[0], cuff[1], LEATHER, (0, 1, 0))
    loft(mb, cuff[1:], LEATHER)
    shaft = pick([(.240, .090, .092, 0.0, 2.0), (.180, .084, .090, .004, 2.1), (.130, .081, .098, .012, 2.3),
                  (.085, .082, .138, .046, 2.5), (.048, .088, .158, .058, 2.7), (.026, .090, .162, .060, 2.7)],
                 (0, 2, 3, 5), res.details)
    sr = [ring(mb, res.leg, y, rx, rz, wb, cx=x, cz=cz, exp=e) for (y, rx, rz, cz, e) in shaft]
    loft(mb, sr, LEATHER)
    wf = {foot: 1.0}
    sole = [ring(mb, res.leg, y, rx, rz, wf, cx=x, cz=.060, exp=2.7) for (y, rx, rz) in ((.026, .096, .168), (0.0, .094, .166))]
    ledge(mb, sr[-1], sole[0], PANTS, (0, 1, 0))
    loft(mb, sole, PANTS)
    cap(mb, sole[-1], PANTS, (0, -1, 0))


def build_all(res):
    mb = MeshBuilder()
    parts = {}

    def add(name, fn, *a):
        t0 = mb.tris()
        fn(mb, res, *a)
        parts[name] = mb.tris() - t0
    add("abrigo", build_coat)
    add("cabeza", build_head)
    add("sombrero", build_hat)
    for s, tag in ((-1, "L"), (1, "R")):
        add("brazo_" + tag, build_arm, s, tag)
        add("pierna_" + tag, build_leg, s, tag)
    return mb, parts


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
