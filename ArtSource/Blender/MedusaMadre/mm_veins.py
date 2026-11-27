# Faro a la Deriva - Medusa Madre (Blender). Nervios luminosos de la campana.
#
# - 8 nervios principales de la cima al borde (R 0,55), en el canal de la superficie.
# - Venas secundarias: de cada nervio salen ramas a los dos lados que se curvan hacia el surco del gajo (R 0,42);
#   las mas altas se abren en dos ramitas al final.
# - Una vena fina baja por el surco de cada gajo (R 0,35) y un canal circular recorre el borde (R 0,5).
# Cada vena es una cresta de 3 vertices de ancho: el centro sube sobre la superficie y los lados se hunden 5 cm
# para que el bamboleo del shader no abra rendijas con la campana.

import math
from mm_util import lerp, smoothstep, vadd, vsub, vmul, vnorm, vcross
from mm_shapes import bell_f, rim_weights
from mm_bell import surf, surf_normal
import mm_rig as R


def ridge(mb, samples, r_col, closed=False):
    """samples = [(phi, th, medio ancho m, alto m)]. Cresta sobre la superficie de la campana."""
    rows = []
    n = len(samples)
    pts = [surf(phi, th) for (phi, th, _, _) in samples]
    for i, (phi, th, w, h) in enumerate(samples):
        if closed:
            a, b = pts[(i - 1) % n], pts[(i + 1) % n]
        else:
            a, b = pts[max(i - 1, 0)], pts[min(i + 1, n - 1)]
        nrm = surf_normal(phi, th)
        side = vnorm(vcross(nrm, vsub(b, a)))
        wts = rim_weights(th, bell_f(phi))
        p = pts[i]
        row = [mb.v(vadd(vadd(p, vmul(side, w)), vmul(nrm, -0.05)), r_col, 0.0, wts),
               mb.v(vadd(p, vmul(nrm, h)), r_col, 0.0, wts),
               mb.v(vadd(vadd(p, vmul(side, -w)), vmul(nrm, -0.05)), r_col, 0.0, wts)]
        rows.append((row, nrm))
    last = n if closed else n - 1
    for i in range(last):
        (a, na), (b, nb) = rows[i], rows[(i + 1) % n]
        for c in range(2):
            mb.face((a[c], a[c + 1], b[c + 1], b[c]), vadd(na, nb))


def build_ribs(mb, res):
    n = res["rib_seg"]
    for k in range(R.RIBS):
        th = 45.0 * k
        samples = []
        for i in range(n + 1):
            t = i / n
            phi = lerp(5.0, R.RIM_PHI - 2.0, t)
            w = 0.04 + 0.12 * smoothstep(4.0, 18.0, phi)
            samples.append((phi, th, w, 0.17 * (1.0 - 0.4 * t)))
        ridge(mb, samples, 0.55)


def build_branches(mb, res):
    """Ramas secundarias: (phi de salida, largo en phi, apertura hacia el surco en grados, ramitas)."""
    segs = res["branch_seg"]
    levels = res["branch_levels"]
    for k in range(R.RIBS):
        th0 = 45.0 * k
        for li, (phi0, dphi, spread, twigs) in enumerate(levels):
            for sgn in (-1.0, 1.0):
                # un poco de asimetria entre gajos para que no parezca estampado
                jit = 2.5 * math.sin(k * 2.3 + li * 1.1 + sgn)
                samples = []
                for i in range(segs + 1):
                    t = i / segs
                    phi = phi0 + jit + dphi * t
                    th = th0 + sgn * spread * (1.0 - (1.0 - t) ** 1.7)
                    samples.append((phi, th, lerp(0.10, 0.04, t), lerp(0.09, 0.035, t)))
                ridge(mb, samples, 0.42)
                if twigs:
                    # ramitas al final: una sigue bajando y otra se abre
                    phi_e, th_e = samples[-1][0], samples[-1][1]
                    for tw in (-1.0, 1.0):
                        tws = []
                        for i in range(3):
                            t = i / 2.0
                            tws.append((phi_e + 7.0 * t, th_e + sgn * tw * 4.0 * t, lerp(0.05, 0.025, t),
                                        lerp(0.04, 0.02, t)))
                        ridge(mb, tws, 0.38)


def build_furrow_veins(mb, res):
    n = res["furrow_seg"]
    if n <= 0:
        return
    for k in range(R.RIBS):
        th = 22.5 + 45.0 * k
        samples = []
        for i in range(n + 1):
            t = i / n
            samples.append((lerp(42.0, R.RIM_PHI - 3.0, t), th, 0.06, lerp(0.05, 0.07, t)))
        ridge(mb, samples, 0.35)


def build_ring_canal(mb, res):
    seg = res["ring_seg"]
    samples = [(R.RIM_PHI - 4.5, 360.0 * i / seg, 0.07, 0.08) for i in range(seg)]
    ridge(mb, samples, 0.5, closed=True)


def build_veins(mb, res):
    build_ribs(mb, res)
    build_branches(mb, res)
    build_furrow_veins(mb, res)
    build_ring_canal(mb, res)
