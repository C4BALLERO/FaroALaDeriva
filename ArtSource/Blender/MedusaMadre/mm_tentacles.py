# Faro a la Deriva - Medusa Madre (Blender). Brazos orales (cortinas con volantes) y tentaculos finos.
#
# Brazos orales: cada brazo son 3 aletas (laminas de doble cara) que salen del eje y giran a lo largo de el; el
# borde de cada aleta ondula en volantes. Arranque con brillo (R 0,3) y borde deshilachado hacia la punta (G).
# Tentaculos finos: 16 cadenas de huesos (2 tramos). Cada cadena lleva un tentaculo principal, con grosor que
# decrece y, en los pares, nodulos luminosos (R 0,4), y un filamento secundario mas fino y corto que comparte la
# cadena (no anade huesos). Delante (hacia el faro) queda un hueco de unos 60 grados: no tapan el nucleo.

import math
from mm_util import horiz, lerp, smoothstep, vadd, vsub, vmul, vnorm, vcross
from mm_shapes import chain_weights, polyline_point, frame, tube, sheet
import mm_rig as R


# ---------- Brazos orales ----------

def build_oral_arms(mb, res):
    n, cols, fins = res["oral_seg"], res["oral_cols"], res["oral_fins"]
    waves = 3.0
    for k in range(R.ORAL_COUNT):
        pts = R.oral_points(k)
        names = ["OralArm_%d" % k, "OralArm_%d_1" % k, "OralArm_%d_2" % k]
        ref = horiz(R.oral_theta(k))
        spine = [polyline_point(pts, i / n) for i in range(n + 1)]
        for f in range(fins):
            grid = []
            first_normal = None
            for i in range(n + 1):
                s = i / n
                a = spine[max(i - 1, 0)]
                b = spine[min(i + 1, n)]
                t, side, up = frame(vsub(b, a), ref)
                ang = 2.0 * math.pi * f / fins + math.radians(200.0) * s + k * 0.6
                d = vadd(vmul(side, math.cos(ang)), vmul(up, math.sin(ang)))
                fn = vnorm(vcross(t, d))
                if first_normal is None:
                    first_normal = fn
                w = 0.05 + 0.62 * math.sin(math.pi * min(1.0, s * 1.05)) ** 0.8 * (1.0 - 0.35 * s)
                w *= 1.0 + 0.12 * math.sin(s * 17.0 + f * 2.0 + k)
                wts = chain_weights(s, [1.0 / 3.0, 2.0 / 3.0], names, 0.07)
                row = []
                for c in range(cols + 1):
                    u = c / cols
                    ruffle = 0.24 * w * math.sin(2.0 * math.pi * waves * s + f * 2.1 + k) * u ** 1.5
                    ruffle += 0.07 * math.sin(2.0 * math.pi * 2.0 * waves * s + f) * u ** 3
                    p = vadd(vadd(spine[i], vmul(d, 0.03 + w * u)), vmul(fn, ruffle))
                    r = 0.3 * (1.0 - smoothstep(0.0, 0.4, s)) * (1.0 - u) + 0.16 * u * u
                    g = (0.25 + 0.75 * smoothstep(0.5, 1.0, s)) * u
                    row.append((p, r, g, wts))
                grid.append(row)
            sheet(mb, grid, first_normal)


# ---------- Tentaculos finos ----------

def _bead(s, n, beads):
    j = s * n
    return abs(j - round(j)) < 1e-6 and int(round(j)) in beads


def build_thin_tentacles(mb, res):
    sides, n = res["thin_sides"], res["thin_seg"]
    sides2, n2 = res["thin2_sides"], res["thin2_seg"]
    beads = res["beads"]
    for i in range(R.THIN_COUNT):
        pts = R.thin_points(i)
        names = ["Tentacle_%02d" % i, "Tentacle_%02d_1" % i]
        wf = lambda s, names=names: chain_weights(s, [0.5], names, 0.14)
        th = R.thin_theta(i)
        out = horiz(th)
        has_beads = (i % 2 == 0)

        # Principal: grosor decreciente y, en los pares, nodulos luminosos
        centers, radii = [], []
        for j in range(n + 1):
            s = j / n
            centers.append((s, polyline_point(pts, s)))
            r = 0.15 * (1.0 - s) ** 1.25 + 0.012
            r *= 1.0 + 0.1 * math.sin(s * 31.0 + i)
            if has_beads and j in beads:
                r *= 1.85
            radii.append(r)

        def col(s, nb=has_beads):
            if nb and _bead(s, n, beads):
                return (0.4, 0.0)
            return (0.0, smoothstep(0.5, 1.0, s))
        tube(mb, centers, radii, sides, out, col, wf, cap_start=True, tip=True)

        # Secundario: mas fino y corto, al lado (hacia atras en los dos de delante: no entra en el hueco)
        if sides2 <= 0:
            continue
        sgn = 1.0 if (i % 2 == 0) else -1.0
        if i == 0:
            sgn = 1.0
        if i == R.THIN_COUNT - 1:
            sgn = -1.0
        tang = horiz(th + 90.0)
        off = vadd(vmul(tang, 0.34 * sgn), vmul(out, -0.14))
        centers2, radii2 = [], []
        for j in range(n2 + 1):
            s = j / n2
            p = polyline_point(pts, s * 0.82)
            centers2.append((s * 0.82, vadd(p, vmul(off, 1.0 + 0.6 * s))))
            radii2.append(0.075 * (1.0 - s) ** 1.2 + 0.008)
        tube(mb, centers2, radii2, sides2, out, lambda s: (0.0, smoothstep(0.35, 0.82, s)), wf,
             cap_start=True, tip=True)
