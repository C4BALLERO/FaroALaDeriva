# Faro a la Deriva - Medusa Madre (Blender). Nucleo (punto debil) con estructura de organo, tallo y gonadas.
#
# Nucleo, todo con peso en el hueso Core (late y crece en la fase 2):
#   - esfera central (R 1) en forma de gota;
#   - 5 petalos (camaras) alrededor que se abren hacia abajo y hacia fuera, uno mirando al faro (R 0,8 -> 0,55:
#     menos brillo que la esfera central, para que se lean como piezas separadas);
#   - anillo inclinado 50 grados hacia el faro (R 0,7): desde la cubierta se ve casi de frente, como una diana;
#   - filamentos colgantes desde la punta de los petalos (R 0,6 -> 0,3, deshilachados al final).
# Tallo (manubrio) del nucleo a la cima de la subumbrela y 4 gonadas en herradura bajo la cupula (siguen a Bell).

import math
from mm_util import horiz, lerp, smoothstep, vadd, vsub, vmul, vnorm
from mm_shapes import tube, icosphere, ellipsoid, torus, polyline_point
import mm_rig as R

CORE = {"Core": 1.0}
PETALS = 5
RING_TILT = 50.0       # grados desde la horizontal; la parte de arriba se inclina hacia +Z (el faro)
RING_RADIUS = 1.32


def build_nucleus(mb, res):
    verts, faces = icosphere(res["core_sub"])
    idx = []
    rad = 0.74
    for i, v in enumerate(verts):
        jitter = 1.0 + 0.05 * math.sin(i * 12.9898) * math.cos(i * 4.1414)
        p = vadd(R.CORE_CENTER, vmul(v, rad * jitter))
        if v[1] < 0.0:
            p = (p[0], R.CORE_CENTER[1] + (p[1] - R.CORE_CENTER[1]) * 1.25, p[2])   # gota: asoma mas bajo el borde
        idx.append(mb.v(p, 1.0, 0.0, CORE))
    for f in faces:
        ff = tuple(idx[i] for i in f)
        mb.face(ff, vsub(mb.face_center_u(ff), R.CORE_CENTER))


def petal_axis(k):
    d = horiz(360.0 * k / PETALS)
    return vnorm((d[0] * 0.86, -0.5, d[2] * 0.86))


def build_petals(mb, res):
    lon, lat = res["petal"]
    for k in range(PETALS):
        ax = petal_axis(k)
        c = vadd(R.CORE_CENTER, vmul(ax, 0.68))
        ellipsoid(mb, c, ax, (0.6, 0.44, 0.32), lon, lat, lambda v: (lerp(0.8, 0.55, v), 0.0), CORE)


def build_ring(mb, res):
    a = math.radians(RING_TILT)
    normal = (0.0, math.cos(a), -math.sin(a))
    seg, sides = res["ring"]
    torus(mb, R.CORE_CENTER, normal, RING_RADIUS, 0.085, seg, sides, (0.7, 0.0), CORE)


def build_filaments(mb, res):
    count, sides, n = res["filaments"]
    for i in range(count):
        k = i % PETALS
        th = 360.0 * k / PETALS + (18.0 if i >= PETALS else -18.0)
        d = horiz(th)
        ax = petal_axis(k)
        p0 = vadd(R.CORE_CENTER, vadd(vmul(ax, 1.0), vmul(d, 0.08 if i >= PETALS else -0.08)))
        length = 1.25 + 0.35 * math.sin(i * 2.1)
        p1 = vadd(p0, (d[0] * 0.25, -length * 0.45, d[2] * 0.25))
        p2 = vadd(p0, (d[0] * 0.38 + 0.1 * math.sin(i), -length, d[2] * 0.38))
        centers = [(j / n, polyline_point([p0, p1, p2], j / n)) for j in range(n + 1)]
        radii = [0.06 * (1.0 - 0.8 * (j / n)) for j in range(n + 1)]
        tube(mb, centers, radii, sides, d, lambda s: (lerp(0.6, 0.3, s), smoothstep(0.5, 1.0, s)),
             lambda s: CORE, cap_start=False, tip=True)


def build_stalk(mb, res):
    sides = res["stalk_sides"]
    centers = [(s, (0.0, lerp(5.8, 9.6, s), 0.0)) for s in (0.0, 0.5, 1.0)]
    radii = [0.48, 0.34, 0.24]
    tube(mb, centers, radii, sides, (0.0, 0.0, 1.0), lambda s: (0.45, 0.0),
         lambda s: {"Core": 1.0 - s, "Bell": s} if 0.0 < s < 1.0 else ({"Core": 1.0} if s == 0.0 else {"Bell": 1.0}),
         cap_start=False, tip=False)


def build_gonads(mb, res):
    lon, lat = res["gonad"]
    for k in range(4):
        thc = 45.0 + 90.0 * k
        rows = []
        for j in range(lat + 1):
            v = math.pi * j / lat
            row = []
            for i in range(lon):
                u = 2.0 * math.pi * i / lon
                # elipsoide doblado en arco: tangencial 1,0 m, radial 0,35 m, vertical 0,45 m
                arc = math.degrees(0.95 * math.sin(v) * math.cos(u) / 1.7)
                th = thc + arc
                rr = 1.7 + 0.35 * math.sin(v) * math.sin(u)
                yy = 8.5 + 0.45 * math.cos(v) - 0.25 * (math.sin(v) * math.cos(u)) ** 2
                d = horiz(th)
                row.append(mb.v((d[0] * rr, yy, d[2] * rr), 0.8, 0.0, {"Bell": 1.0}))
                if j == 0 or j == lat:
                    break
            rows.append(row)
        c = (horiz(thc)[0] * 1.7, 8.5, horiz(thc)[2] * 1.7)
        for j in range(lat):
            a, b = rows[j], rows[j + 1]
            for i in range(lon):
                if len(a) == 1:
                    idx = (a[0], b[i], b[(i + 1) % lon])
                elif len(b) == 1:
                    idx = (a[i], b[0], a[(i + 1) % lon])
                else:
                    idx = (a[i], a[(i + 1) % lon], b[(i + 1) % lon], b[i])
                mb.face(idx, vsub(mb.face_center_u(idx), c))


def build_core(mb, res):
    build_nucleus(mb, res)
    build_petals(mb, res)
    build_ring(mb, res)
    build_filaments(mb, res)
    build_stalk(mb, res)
    build_gonads(mb, res)
