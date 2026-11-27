# Faro a la Deriva - Entorno realista (Blender). Palmera cocotera procedural y su tocón.
#   Tronco: curvado hacia +Z (como la malla low-poly a la que sustituye), segmentado con un anillo en relieve cada
#           0,26 m y raíces en la base; corteza M_Real_PalmaTronco (palm_tree_bark de Poly Haven).
#   Corona: abultamiento de bases de hoja y hojas pinnadas como tiras plegadas en V (la textura T_PalmaHoja pone los
#           foliolos con alfa); las de arriba, cortas y erguidas; las de abajo, largas y caídas.
#   Cocos:  racimo bajo la corona (solo el nodo: los cocos distinguen la palmera recolectable de la decorativa).
#   Tocón:  base del tronco con corte inclinado (disco del atlas) y un coco caído.
# Normales del follaje propias (hacia arriba y hacia fuera): con la cara doble de URP Lit las dos caras se iluminan
# igual y la copa no se ve hecha de tiras planas.

import math
import random

from mathutils import Matrix, Vector

import ent_leaf as L
import ent_veg as V

TRONCO, HOJA = "M_Real_PalmaTronco", "M_Real_PalmaHoja"


def _lerp(a, b, t):
    return a + (b - a) * t


def _trunk_center(H, lean, y, phase):
    k = max(0.0, y / H) ** 1.8
    return Vector((lean.x * k + 0.025 * math.sin(y * 1.3 + phase), y, lean.y * k + 0.02 * math.cos(y * 1.1 + phase)))


def _trunk_radius(H, y):
    return 0.145 + 0.075 * max(0.0, 1.0 - y / H) ** 1.5 + 0.10 * math.exp(-max(y, 0.0) / 0.22)


def _roots(ys, phase, amount=0.2):
    def fn(i, ang, r):
        y = ys[i]
        lobe = max(0.0, math.cos(5 * ang + phase)) ** 2
        return r * (1.0 + amount * lobe * math.exp(-max(y, 0.0) / 0.16))
    return fn


def trunk(mesh, H, lean, lod, rng, top_extra=True):
    """Tronco de -0,15 a H más el abultamiento de la corona. Devuelve el punto de arranque de las hojas."""
    phase = rng.uniform(0, 6.28)
    ys, radii = [], []
    if lod == 0:
        y = -0.15
        ys.append(y); radii.append(_trunk_radius(H, y))
        y = 0.0
        while y < H - 0.05:
            # Anillo: un resalte y un estrechamiento (las cicatrices de las hojas caídas)
            ys.append(y); radii.append(_trunk_radius(H, y) * 1.045)
            ys.append(y + 0.07); radii.append(_trunk_radius(H, y + 0.07) * 0.985)
            y += 0.26 if y > 0.3 else 0.15
        nrad = 10
    else:
        n = 8
        for i in range(n + 1):
            y = -0.15 + (H + 0.15) * (i / n) ** 1.15
            ys.append(y); radii.append(_trunk_radius(H, y))
        nrad = 6
    if top_extra:
        # Corona: bases de las hojas
        for dy, r in ((0.12, 0.17), (0.3, 0.205), (0.48, 0.16), (0.6, 0.06)):
            ys.append(H + dy); radii.append(r)
    pts = [_trunk_center(H, lean, y, phase) for y in ys]
    mesh.tube(pts, radii, nrad, TRONCO, u_rep=1.0, v_len=2.0, radius_fn=_roots(ys, phase), cap_end=top_extra)
    return _trunk_center(H, lean, H + 0.42, phase)


def frond(mesh, origin, azim, elev, length, width, droop, roll, lod, rng):
    """Hoja pinnada: tira plegada en V a lo largo del raquis curvado."""
    d0 = Vector((math.cos(elev) * math.cos(azim), math.sin(elev), math.cos(elev) * math.sin(azim)))
    out = Vector((math.cos(azim), 0.0, math.sin(azim)))
    segs = 12 if lod == 0 else 5
    xs = (-1.0, -0.5, 0.0, 0.5, 1.0) if lod == 0 else (-1.0, 0.0, 1.0)
    u0, v0, u1, v1 = L.REGIONS["palm_frond"]
    cu, hu = (u0 + u1) * 0.5, (u1 - u0) * 0.5 * 0.985
    start = origin + out * 0.12
    pts = [start + d0 * length * (i / segs) + Vector((0, -1, 0)) * droop * length * (i / segs) ** 2 for i in range(segs + 1)]
    rows = []
    for i, p in enumerate(pts):
        s = i / segs
        t = (pts[min(segs, i + 1)] - pts[max(0, i - 1)]).normalized()
        side = t.cross(V.UP)
        side = side.normalized() if side.length > 1e-4 else out.cross(V.UP).normalized()
        nf = side.cross(t).normalized()
        if nf.y < 0:
            nf = -nf
            side = -side
        r = roll * s
        rot = Matrix.Rotation(r, 3, t)
        side, nf = rot @ side, rot @ nf
        prof = max(0.0, math.sin(math.pi * min(1.0, max(0.0, (s - 0.04) / 0.96)))) ** 0.7
        hw = width * (0.1 + 0.9 * prof)
        nrm = (nf * 0.55 + out * 0.3 + V.UP * 0.35).normalized()
        row = []
        for x in xs:
            fold = 0.32 * abs(x) + 0.38 * x * x
            q = p + side * (x * hw) - nf * (fold * hw)
            row.append((mesh.vert(q, nrm), (cu + x * hu, v0 + (v1 - v0) * (0.004 + 0.992 * s))))
        rows.append(row)
    for i in range(segs):
        for j in range(len(xs) - 1):
            a, b, c, d = rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]
            mesh.face([a[0], b[0], c[0], d[0]], [a[1], b[1], c[1], d[1]], HOJA, V.UP)


def coconut(mesh, center, axis, rad, lod):
    """Coco: elipsoide alargado en 'axis' (del pedúnculo a la punta); UV en la región del coco del atlas."""
    u0, v0, u1, v1 = L.REGIONS["coconut"]
    nlon, nlat = (8, 6) if lod == 0 else (5, 3)
    axis = axis.normalized()
    e1 = V._perp(axis)
    e2 = axis.cross(e1).normalized()
    stem = mesh.vert(center - axis * rad * 1.2)
    tip = mesh.vert(center + axis * rad * 1.25)
    rings = []
    for i in range(1, nlat):
        th = math.pi * i / nlat                     # 0 en el pedúnculo
        ring = []
        for j in range(nlon):
            ph = 2 * math.pi * j / nlon
            p = center + axis * (-math.cos(th) * rad * 1.2) + (e1 * math.cos(ph) + e2 * math.sin(ph)) * math.sin(th) * rad
            ring.append(mesh.vert(p))
        rings.append((ring, 1.0 - i / nlat))
    uv = lambda j, f: (u0 + (u1 - u0) * (j / nlon), v0 + (v1 - v0) * (0.02 + 0.96 * f))
    first, f0 = rings[0]
    for j in range(nlon):
        k = (j + 1) % nlon
        mesh.face([stem, first[j], first[k]], [uv(j + 0.5, 1.0), uv(j, f0), uv(j + 1, f0)], HOJA,
                  V.U_co(first[j]) / mesh.scale - center)
    for i in range(len(rings) - 1):
        (ra, fa), (rb, fb) = rings[i], rings[i + 1]
        for j in range(nlon):
            k = (j + 1) % nlon
            mesh.face([ra[j], ra[k], rb[k], rb[j]], [uv(j, fa), uv(j + 1, fa), uv(j + 1, fb), uv(j, fb)], HOJA,
                      V.U_co(ra[j]) / mesh.scale - center)
    last, fl = rings[-1]
    for j in range(nlon):
        k = (j + 1) % nlon
        mesh.face([last[j], last[k], tip], [uv(j, fl), uv(j + 1, fl), uv(j + 0.5, 0.0)], HOJA,
                  V.U_co(last[j]) / mesh.scale - center)


def palm(name, lod, spec):
    rng = random.Random(spec["seed"])               # misma semilla en los dos LOD: misma palmera
    mesh = V.Mesh(name, [TRONCO, HOJA])
    H = spec["height"]
    lean = Vector(spec["lean"])
    top = trunk(mesh, H, lean, lod, rng)
    n = spec["fronds"]
    base_az = rng.uniform(0, 6.28)
    for i in range(n):
        f = i / (n - 1)
        az = base_az + i * math.radians(137.5) + rng.uniform(-0.15, 0.15)
        elev = math.radians(_lerp(58, -32, f) + rng.uniform(-6, 6))
        length = rng.uniform(*spec["frond_len"]) * (0.78 if f < 0.2 else 1.0)
        droop = 0.16 + 0.3 * f + rng.uniform(-0.04, 0.04)
        roll = math.radians(rng.uniform(-25, 25))
        frond(mesh, top + Vector((0, -0.04 * f, 0)), az, elev, length, spec["frond_w"] * rng.uniform(0.9, 1.05),
              droop, roll, lod, rng)
    for k in range(spec.get("coconuts", 0)):
        az = base_az + k * (2 * math.pi / spec["coconuts"]) + rng.uniform(-0.2, 0.2)
        out = Vector((math.cos(az), 0, math.sin(az)))
        c = top + out * rng.uniform(0.2, 0.25) + Vector((0, -0.28 - 0.1 * (k % 2), 0))
        coconut(mesh, c, out * 0.55 + Vector((0, -1, 0)), rng.uniform(0.115, 0.13), lod)
    return mesh


def stump(name, lod, spec):
    """Tocón de palmera: corte inclinado y algo astillado; un coco caído al lado."""
    rng = random.Random(spec["seed"])
    mesh = V.Mesh(name, [TRONCO, HOJA])
    mesh.scale = spec.get("out_scale", 1.0)
    H = 4.4                                          # mismo perfil que la base de la palmera del nodo
    phase = rng.uniform(0, 6.28)
    nrad = 14 if lod == 0 else 7
    ys = [-0.15, 0.0, 0.1, 0.22, 0.34] if lod == 0 else [-0.15, 0.12]
    top_y, tilt, a0 = spec["cut"], 0.06, rng.uniform(0, 6.28)
    radii = [_trunk_radius(H, y) for y in ys]
    pts = [Vector((0.0, y, 0.0)) for y in ys]
    rings = mesh.tube(pts, radii, nrad, TRONCO, u_rep=1.0, v_len=2.0, radius_fn=_roots(ys, phase))
    # Anillo del corte: alto inclinado con astillas
    last = rings[-1]
    rtop = _trunk_radius(H, top_y)
    cut = []
    for j in range(nrad):
        ang = 2 * math.pi * j / nrad
        y = top_y + tilt * math.cos(ang - a0) + (rng.uniform(-0.025, 0.03) if lod == 0 else 0.0)
        cut.append(mesh.vert(Vector((math.cos(ang) * rtop, y, math.sin(ang) * rtop)) * 1.0))
    # Ojo: los anillos de tube() usan su propio marco; se emparejan por ángulo
    ring_ang = [math.atan2(V.U_co(v).z / mesh.scale, V.U_co(v).x / mesh.scale) for v in last]
    order = sorted(range(nrad), key=lambda j: ring_ang[j] % (2 * math.pi))
    last = [last[j] for j in order]
    vb = ys[-1] / 2.0
    for j in range(nrad):
        k = (j + 1) % nrad
        pa = V.U_co(last[j]) / mesh.scale
        u0, u1 = j / nrad, (j + 1) / nrad
        vt = top_y / 2.0
        mesh.face([last[j], last[k], cut[k], cut[j]], [(u0, vb), (u1, vb), (u1, vt), (u0, vt)], TRONCO,
                  Vector((pa.x, 0, pa.z)))
    cu, cv, r = L.PALM_CUT_DISC
    s = r / rtop * 0.97
    mesh.cap(cut, Vector((0.0, top_y, 0.0)), V.UP, HOJA, cap_uv=(cu, cv, s, s, Vector((1, 0, 0)), Vector((0, 0, 1))),
             center_offset=Vector((0, -0.015, 0)))
    if spec.get("coconuts"):
        for k in range(spec["coconuts"] if lod == 0 else 1):
            az = a0 + 2.2 + k * 1.1
            c = Vector((math.cos(az) * 0.48, 0.09, math.sin(az) * 0.48))
            coconut(mesh, c, Vector((math.cos(az + 1.4), -0.15, math.sin(az + 1.4))), 0.12, lod)
    return mesh
