# Faro a la Deriva - Guardafaro (Blender). Abrigo: torso, faldon con abertura delantera y trasera y pliegues,
# cinturon, cuello alto con reborde, solapas abombadas, tapeta, botones, bolsillos con tapa y trabilla.
# Cuello, solapas, bolsillos, trabilla y forro usan la celda del sombrero (tono oscuro de la variante).

import math
from gf_util import lerp, smoothstep, vsub
from gf_parts import COAT, HAT, LEATHER, BRASS, se, ring, bridge, ledge, cap, loft, box, disc, slab
from gf_shape import (TORSO_RINGS, SKIRT_RINGS, SKIRT_EXP, w_torso, w_skirt, interp_rings, torso_front, skirt_frame)


def pleat(y, a, i):
    """Pliegues del faldon por detras: alternan hacia fuera y hacia dentro, mas marcados hacia el bajo."""
    aa = abs(((a + 180.0) % 360.0) - 180.0)
    k = smoothstep(105.0, 150.0, aa) * (1.0 - smoothstep(0.50, 0.84, y))
    return 0.030 * k * (1 if i % 2 else -1)


def vent(y):
    """Medio angulo (grados) de la abertura trasera: casi cerrada arriba (costura), abierta bajo 0,74 m."""
    return 0.3 + 3.4 * (1.0 - smoothstep(0.56, 0.74, y))


def skirt_arc(mb, res, y, rx, rz, a0, a1, side, i0, off):
    n = res.skirt // 2
    idx = []
    for i in range(n + 1):
        a = lerp(a0, a1, i / n)
        k = 1.0 + (pleat(y, a, i + i0) if res.details else 0.0)
        sx, sz = se(math.radians(a), SKIRT_EXP)
        p = ((rx + off) * sx * k, y, (rz + off) * sz * k)
        idx.append(mb.v(p, w_skirt(p, side)))
    return idx


def build_skirt(mb, res):
    n = res.skirt // 2
    for side in (1, -1):
        outer, inner = [], []
        for (y, rx, rz) in SKIRT_RINGS:
            gap = 9.0 * (1.0 - smoothstep(0.42, 0.78, y)) + 0.4
            v = vent(y) if res.details else 0.3
            a0, a1 = (gap, 180.0 - v) if side > 0 else (180.0 + v, 360.0 - gap)
            i0 = 0 if side > 0 else n
            outer.append(skirt_arc(mb, res, y, rx, rz, a0, a1, side, i0, 0.0))
            inner.append(skirt_arc(mb, res, y, rx, rz, a0, a1, side, i0, -0.018))
        for i in range(len(outer) - 1):
            bridge(mb, outer[i], outer[i + 1], COAT, closed=False)
            tag, mb.tag = mb.tag, "forro"
            bridge(mb, inner[i], inner[i + 1], HAT, closed=False, flip=True)
            mb.tag = tag
            for e in (0, -1):                                  # cantos de las aberturas
                mb.face([outer[i][e], outer[i + 1][e], inner[i + 1][e], inner[i][e]], COAT, (-side, 0, 0))
        ledge(mb, outer[-1], inner[-1], COAT, (0, -1, 0), closed=False)


def build_collar(mb, res):
    wt = {"Torso": 1.0}
    if res.details:
        # (y, rx, rz, abertura): sube, se abre y remata con un reborde enrollado
        outer = ((1.415, .150, .128, 30.0), (1.470, .158, .140, 34.0), (1.538, .184, .166, 40.0),
                 (1.552, .200, .182, 43.0), (1.580, .202, .184, 46.0))
        inner = ((1.415, .130, .108, 30.0), (1.470, .138, .120, 34.0), (1.538, .165, .147, 40.0),
                 (1.552, .171, .153, 43.0), (1.580, .182, .164, 46.0))
        nc = 10
    else:
        outer = ((1.415, .150, .128, 30.0), (1.470, .158, .140, 34.0), (1.565, .196, .178, 44.0))
        inner = tuple((y, rx - .02, rz - .02, g) for (y, rx, rz, g) in outer)
        nc = max(6, res.belt - 4)
    co = [ring(mb, nc, y, rx, rz, wt, a0=g, a1=360.0 - g) for (y, rx, rz, g) in outer]
    ci = [ring(mb, nc, y, rx, rz, wt, a0=g, a1=360.0 - g) for (y, rx, rz, g) in inner]
    for i in range(len(co) - 1):
        bridge(mb, co[i], co[i + 1], HAT, closed=False)
        tag, mb.tag = mb.tag, "forro"
        bridge(mb, ci[i], ci[i + 1], HAT, closed=False, flip=True)
        mb.tag = tag
        for e, sx in ((0, 1.0), (-1, -1.0)):
            mb.face([co[i][e], co[i + 1][e], ci[i + 1][e], ci[i][e]], HAT, (-sx, 0, 0.3))
    ledge(mb, co[-1], ci[-1], HAT, (0, 1, 0), closed=False)


def build_belt(mb, res):
    wb = {"Hips": 0.5, "Torso": 0.5}
    b = [ring(mb, res.belt, y, rx, rz, wb, exp=2.25) for (y, rx, rz) in
         ((0.918, .258, .210), (0.925, .279, .231), (0.990, .273, .226), (0.998, .244, .197))]
    loft(mb, b, LEATHER)
    zb = 0.229
    if res.details:
        for (cx, cy, sx, sy) in ((0, .988, .112, .018), (0, .926, .112, .018),
                                 (-.047, .957, .018, .046), (.047, .957, .018, .046)):
            box(mb, (cx, cy, zb), (sx, sy, 0.030), BRASS, wb, top=0.92)
        box(mb, (0.006, .957, zb + 0.004), (.072, .012, 0.022), BRASS, wb)          # pasador
        box(mb, (-.083, .957, zb - .002), (.050, .034, .012), LEATHER, wb, top=.9)   # punta del cinturon
    else:
        box(mb, (0, .957, zb), (.112, .080, 0.030), BRASS, wb)


def build_front(mb, res):
    """Solapas, tapeta, doble botonadura, bolsillos con tapa y trabilla trasera."""
    wt = {"Torso": 1.0}
    if not res.details:
        for s in (-1, 1):
            box(mb, (s * .085, 1.35, .165), (.085, .12, .04), HAT, wt)
        return
    # Solapas: V desde el cuello hasta el primer boton, abombadas hacia el borde (vuelta de la tela)
    for s in (-1, 1):
        pts = [(s * x, y, torso_front(x, y) + dz) for (x, y, dz) in
               ((.030, 1.420, .030), (.150, 1.400, .014), (.168, 1.345, .018), (.118, 1.322, .018), (.012, 1.215, .012))]
        slab(mb, pts, (0, 0, -.036), HAT, wt, bulge=.011)
    # Tapeta: borde del cruce delantero, en relieve
    for (y0, y1) in ((1.000, 1.215),):
        ym = (y0 + y1) / 2
        box(mb, (.046, ym, torso_front(.046, ym) + .003), (.016, y1 - y0, .012), COAT, wt, top=.85)
    # Doble botonadura de laton en relieve
    for s in (-1, 1):
        for y in (1.180, 1.110, 1.040):
            rx, rz = interp_rings(TORSO_RINGS, y)
            sx, sz = se(math.radians(21.0 * s), 2.35)
            disc(mb, (rx * sx, y, rz * sz - .002), (0.25 * s, 0.0, 1.0), .020, .020, 8, BRASS, wt, .016)
    # Bolsillos: tapa en punta con boton, sobre el faldon
    for s in (-1, 1):
        c, (ex, ey, ez) = skirt_frame(48.0 * s, 0.775, 0.004)

        def w(p, s=s):
            return w_skirt(p, s)
        pts = [tuple(c[k] + ex[k] * u + ey[k] * v + ez[k] * .014 for k in range(3))
               for (u, v) in ((-.070, .030), (.070, .030), (.070, -.012), (0, -.036), (-.070, -.012))]
        slab(mb, pts, tuple(-k * .024 for k in ez), HAT, w, bulge=.004)
        b = tuple(c[k] + ey[k] * -.018 + ez[k] * .018 for k in range(3))
        disc(mb, b, ez, .013, .013, 6, BRASS, w(b), .008)
    # Trabilla trasera con dos botones
    box(mb, (0, 1.06, -.196), (.17, .045, .022), HAT, wt, top=0.95)
    for s in (-1, 1):
        disc(mb, (s * .062, 1.06, -.206), (0, 0, -1), .016, .016, 6, BRASS, wt, .010)


def build_coat(mb, res):
    rings = [ring(mb, res.body, y, rx, rz, w_torso, exp=2.35) for (y, rx, rz) in TORSO_RINGS]
    loft(mb, rings, COAT)
    cap(mb, rings[-1], COAT, (0, 1, 0))
    build_skirt(mb, res)
    build_belt(mb, res)
    build_collar(mb, res)
    build_front(mb, res)
