# Faro a la Deriva - Medusa Madre (Blender). Campana: superficie lobulada, cara exterior, subumbrela, grosor del
# borde y lobulos con volantes.
#
# Superficie: elipsoide (mm_rig) con 16 lobulos que se hinchan entre los 8 nervios y los 8 surcos del centro de
# cada gajo; los nervios van en un canal algo mas hondo. En la cima, un pequeno pliegue (anillo hundido alrededor
# de un boton). El borde baja en el centro de cada lobulo (11,25 + 22,5 k).
#
# La "capa translucida" se imita sin coste de materiales: la parte baja de la cara exterior lleva G (deshilachado)
# en rampa, asi el contorno se deshace en tramado como una membrana fina; el shader es opaco (recorte + tramado) y
# no deja ver una capa a traves de otra. La capa interior densa es la subumbrela (R 0,3 con anillos musculares).

import math
from mm_util import horiz, lerp, smoothstep, vadd, vsub, vmul, vnorm, vcross, vdot
from mm_shapes import bell_f, rim_weights, sheet
import mm_rig as R

LOBE_OFF = 11.25        # centro del primer lobulo del borde


def _ang_dist(a, period):
    """Distancia angular (grados) al multiplo de 'period' mas cercano."""
    x = a % period
    return min(x, period - x)


def offset(phi, th):
    """Desplazamiento (m) sobre la normal del elipsoide: lobulos, canal de los nervios y pliegue de la cima."""
    u = (th / 22.5) % 1.0
    bump = math.sin(math.pi * u) ** 0.6                           # 0 en nervios y surcos, 1 en el lobulo
    amp = 0.13 * smoothstep(8.0, 50.0, phi) * (1.0 - 0.45 * smoothstep(85.0, R.RIM_PHI, phi))
    off = amp * (bump - 0.55)
    off -= 0.05 * math.exp(-(_ang_dist(th, 45.0) / 4.0) ** 2) * smoothstep(5.0, 25.0, phi)   # canal del nervio
    off -= 0.11 * math.exp(-((phi - 11.0) / 3.2) ** 2)            # pliegue de la cima
    off += 0.07 * math.exp(-(phi / 4.5) ** 2)                     # boton de la cima
    return off


def base_point(phi, th):
    p = math.radians(phi)
    r = R.BELL_A * math.sin(p) + 0.22 * (phi / R.RIM_PHI) ** 4
    y = R.BELL_CENTER_Y + R.BELL_B * math.cos(p)
    d = horiz(th)
    return (d[0] * r, y, d[2] * r)


def ell_normal(phi, th):
    p = math.radians(phi)
    d = horiz(th)
    return vnorm((math.sin(p) / R.BELL_A * d[0], math.cos(p) / R.BELL_B, math.sin(p) / R.BELL_A * d[2]))


def surf(phi, th):
    """Punto de la cara exterior (Unity)."""
    return vadd(base_point(phi, th), vmul(ell_normal(phi, th), offset(phi, th)))


def surf_normal(phi, th):
    """Normal (hacia fuera) de la cara exterior, por diferencias finitas."""
    ph = max(phi, 1.0)
    a = vsub(surf(ph + 0.4, th), surf(ph - 0.4, th))
    b = vsub(surf(ph, th + 0.4), surf(ph, th - 0.4))
    n = vnorm(vcross(a, b))
    if vdot(n, ell_normal(ph, th)) < 0.0:
        n = vmul(n, -1.0)
    return n


def rim_drop(th):
    """El borde baja en el centro de cada lobulo."""
    return 0.16 * (0.5 + 0.5 * math.cos(math.radians((th - LOBE_OFF) * R.LOBES)))


def _quad_ring(mb, a, b, seg, out_fn):
    for s in range(seg):
        idx = (a[s], a[(s + 1) % seg], b[(s + 1) % seg], b[s])
        mb.face(idx, out_fn(idx, s))


def build_bell(mb, res):
    seg = res["bell_seg"]
    phis = res["out_phis"]
    center = (0.0, R.BELL_CENTER_Y, 0.0)
    out = lambda idx, s: vsub(mb.face_center_u(idx), center)

    # Cara exterior. G en rampa en la parte baja: el contorno se deshilacha como una membrana fina.
    apex = mb.v(surf(0.0, 0.0), 0.0, 0.0, {"Bell": 1.0})
    rings = []
    for phi in phis[1:]:
        ring = []
        g = 0.45 * smoothstep(70.0, R.RIM_PHI, phi)
        for s in range(seg):
            th = 360.0 * s / seg
            p = surf(phi, th)
            if phi == R.RIM_PHI:
                p = (p[0], p[1] - rim_drop(th), p[2])
            ring.append(mb.v(p, 0.0, g, rim_weights(th, bell_f(phi))))
        rings.append(ring)
    for s in range(seg):
        idx = (apex, rings[0][s], rings[0][(s + 1) % seg])
        mb.face(idx, vsub(mb.face_center_u(idx), center))
    for j in range(len(rings) - 1):
        _quad_ring(mb, rings[j], rings[j + 1], seg, out)
    outer_rim = rings[-1]

    # Subumbrela: capa interior densa (se ve desde abajo). Anillos musculares: ondas en el radio y en el brillo.
    in_rings = []
    in_phis = res["in_phis"]
    for n, phi in enumerate(in_phis):
        ring = []
        wave = 0.5 + 0.5 * math.cos(math.pi * n)                     # 1, 0, 1, 0... anillo / valle
        for s in range(seg):
            th = 360.0 * s / seg
            p = base_point(phi, th)
            r = math.hypot(p[0], p[2])
            y = p[1]
            if n == 0:
                r, y = r * 0.93, y - rim_drop(th) + 0.06
            else:
                r, y = r * (0.88 - 0.025 * wave), y - 0.5
            d = horiz(th)
            ring.append(mb.v((d[0] * r, y, d[2] * r), 0.26 + 0.1 * wave, 0.0, rim_weights(th, bell_f(phi))))
        in_rings.append(ring)
    in_apex_y = R.BELL_CENTER_Y + R.BELL_B * math.cos(math.radians(in_phis[-1])) - 0.7
    in_apex = mb.v((0.0, in_apex_y, 0.0), 0.3, 0.0, {"Bell": 1.0})
    cavity = (0.0, 4.6, 0.0)
    for j in range(len(in_rings) - 1):
        _quad_ring(mb, in_rings[j], in_rings[j + 1], seg, lambda idx, s: vsub(cavity, mb.face_center_u(idx)))
    last = in_rings[-1]
    for s in range(seg):
        mb.face((in_apex, last[s], last[(s + 1) % seg]), (0.0, -1.0, 0.0))

    # Grosor del borde (une exterior e interior)
    def rim_out(idx, s):
        d = horiz(360.0 * (s + 0.5) / seg)
        return (d[0] * 0.4, -1.0, d[2] * 0.4)
    _quad_ring(mb, outer_rim, in_rings[0], seg, rim_out)


def build_lobes(mb, res):
    """16 lobulos del borde, laminas de doble cara con el borde en volantes (ondas)."""
    cols, rows = res["lobe"]
    waves = res.get("lobe_waves", 1.5)
    for k in range(R.LOBES):
        thc = LOBE_OFF + 22.5 * k
        # Los lobulos delanteros (hacia el faro) son cortos: desde la cubierta no tapan el nucleo (punto debil)
        off = min(thc, 360.0 - thc)
        length = 0.42 if off <= 23.0 else (0.62 if off <= 46.0 else 1.05)
        grid = []
        for j in range(rows + 1):
            v = j / rows
            half = 10.0 * (1.0 - 0.45 * v)
            line = []
            for i in range(cols + 1):
                u = i / cols
                th = thc + lerp(-half, half, u)
                b = surf(R.RIM_PHI, th)
                r0 = math.hypot(b[0], b[2])
                y0 = b[1] - rim_drop(th)
                bulge = 0.12 * math.sin(math.pi * u)
                ruffle = 0.13 * math.sin(2.0 * math.pi * waves * u + k * 1.7) * v * v
                rr = r0 - 0.06 + 0.3 * v + 0.2 * v * v + bulge * v + ruffle
                yy = y0 - 0.04 - length * v * (1.0 - 0.12 * math.sin(math.pi * u)) \
                    + 0.06 * math.cos(2.0 * math.pi * waves * u + k) * v * v
                d = horiz(th)
                line.append(((d[0] * rr, yy, d[2] * rr), 0.0, 0.35 + 0.65 * v, rim_weights(th, 1.0)))
            grid.append(line)
        d = horiz(thc)
        sheet(mb, grid, (d[0], -0.3, d[2]))
