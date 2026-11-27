# Faro a la Deriva - Entorno realista (Blender). Árbol tropical de copa ancha y su tocón.
#   Tronco con raíces en la base, cuatro ramas principales que se abren a 1,5-2 m, una guía central y ramillas;
#   corteza M_Real_ArbolCorteza (palm_bark de Poly Haven, parda y fibrosa).
#   Copa: tarjetas de ramilletes de hojas (T_ArbolHoja, alfa recortado) repartidas por la capa exterior de un
#   elipsoide; en el LOD0 cada tarjeta es de 2 x 2 con el centro levantado y la punta caída (volumen), en el LOD1 un
#   quad más grande. Normales propias esféricas (de la copa hacia fuera): se ilumina como un volumen.
#   Tocón: base con raíces, corte inclinado y astillado (disco de anillos del atlas).

import math
import random

from mathutils import Vector

import ent_leaf as L
import ent_veg as V

CORTEZA, HOJA = "M_Real_ArbolCorteza", "M_Real_ArbolHoja"

CANOPY_C = Vector((0.05, 3.1, 0.0))
CANOPY_R = Vector((1.4, 1.15, 1.4))


def _roots(ys, phase, amount=0.35, lobes=5):
    def fn(i, ang, r):
        lobe = max(0.0, math.cos(lobes * ang + phase)) ** 2
        return r * (1.0 + amount * lobe * math.exp(-max(ys[i], 0.0) / 0.2))
    return fn


def _bezier(a, b, c, t):
    return a * (1 - t) ** 2 + b * 2 * (1 - t) * t + c * t * t


def _branch(mesh, start, direction, length, r0, r1, lift, nrad, npts):
    end = start + direction * length + V.UP * lift * length
    mid = start + direction * length * 0.5 + V.UP * lift * length * 0.1
    pts = [_bezier(start, mid, end, i / (npts - 1)) for i in range(npts)]
    radii = [r0 + (r1 - r0) * (i / (npts - 1)) for i in range(npts)]
    mesh.tube(pts, radii, nrad, CORTEZA, u_rep=1.0, v_len=1.0, cap_end=True)
    return pts


def _dir(az, elev):
    return Vector((math.cos(elev) * math.cos(az), math.sin(elev), math.cos(elev) * math.sin(az)))


def _canopy_normal(p):
    d = Vector(((p.x - CANOPY_C.x) / CANOPY_R.x, (p.y - CANOPY_C.y) / CANOPY_R.y, (p.z - CANOPY_C.z) / CANOPY_R.z))
    if d.length < 1e-4:
        d = V.UP.copy()
    return (d.normalized() * 0.78 + V.UP * 0.22).normalized()


def tree(name, lod, spec):
    rng = random.Random(spec["seed"])
    mesh = V.Mesh(name, [CORTEZA, HOJA])
    phase = rng.uniform(0, 6.28)
    # Tronco
    n = 9 if lod == 0 else 4
    trunk_top = 2.0
    ys = [-0.12 + (trunk_top + 0.12) * (i / (n - 1)) for i in range(n)]
    pts = [Vector((0.06 * math.sin(y * 1.4 + phase), y, 0.05 * math.sin(y * 1.1 + phase * 0.5))) for y in ys]
    radii = [0.17 + 0.09 * (1.0 - max(0.0, y) / trunk_top) ** 1.4 for y in ys]
    mesh.tube(pts, radii, 12 if lod == 0 else 7, CORTEZA, u_rep=1.0, v_len=1.0, radius_fn=_roots(ys, phase))
    top = pts[-1]
    # Guía central
    _branch(mesh, top - Vector((0, 0.1, 0)), _dir(rng.uniform(0, 6.28), math.radians(80)), 1.7, 0.13, 0.035, 0.0,
            7 if lod == 0 else 5, 6 if lod == 0 else 3)
    # Ramas principales y ramillas
    base_az = rng.uniform(0, 6.28)
    for k in range(4):
        az = base_az + k * math.pi / 2 + rng.uniform(-0.35, 0.35)
        elev = math.radians(rng.uniform(30, 48))
        y0 = 1.45 + 0.13 * k
        i = min(n - 2, int((y0 + 0.12) / (trunk_top + 0.12) * (n - 1)))
        start = pts[i] + (pts[i + 1] - pts[i]) * 0.5
        length = rng.uniform(1.45, 1.8)
        bp = _branch(mesh, start, _dir(az, elev), length, 0.11, 0.04, 0.25, 7 if lod == 0 else 5, 6 if lod == 0 else 3)
        subs = (1 if k % 2 else 2) if lod == 0 else 1
        for s in range(subs):
            sa = az + (1 if s == 0 else -1) * math.radians(rng.uniform(30, 50))
            sp = bp[len(bp) // 2]
            _branch(mesh, sp, _dir(sa, math.radians(rng.uniform(35, 55))), rng.uniform(0.7, 1.0), 0.045, 0.02, 0.15,
                    5 if lod == 0 else 4, 4 if lod == 0 else 2)
    # Copa: tarjetas en la capa exterior del elipsoide
    count, size, subdiv, rmin = (175, (0.9, 1.25), 2, 0.45) if lod == 0 else (60, (1.25, 1.6), 1, 0.68)
    crng = random.Random(spec["seed"] * 7 + lod)
    regions = [L.REGIONS["tree_leaf_a"], L.REGIONS["tree_leaf_b"], L.REGIONS["tree_leaf_c"]]
    pad = L.TREE_CARD_INSET
    for c in range(count):
        while True:
            d = Vector((crng.uniform(-1, 1), crng.uniform(-0.6, 1), crng.uniform(-1, 1)))
            if 0.05 < d.length <= 1.0:
                break
        d.normalize()
        r = crng.uniform(rmin, 1.0) ** 0.5
        p = CANOPY_C + Vector((d.x * CANOPY_R.x, d.y * CANOPY_R.y, d.z * CANOPY_R.z)) * r
        o = _canopy_normal(p)
        jitter = Vector((crng.uniform(-1, 1), crng.uniform(-1, 1), crng.uniform(-1, 1)))
        nrm = (o * 0.6 + V.UP * 0.4 + jitter * 0.35).normalized()
        up = o - nrm * o.dot(nrm)
        if up.length < 0.2:
            up = V._perp(nrm)
        w = crng.uniform(*size)
        u0, v0, u1, v1 = crng.choice(regions)
        V.card(mesh, p, nrm, up.normalized(), w, w, (u0 + pad, v0 + pad, u1 - pad, v1 - pad), HOJA, crng,
               _canopy_normal, bend=0.09 if subdiv > 1 else 0.0, droop=0.1 if subdiv > 1 else 0.0, subdiv=subdiv)
    return mesh


def stump(name, lod, spec):
    """Tocón del árbol: base con raíces, corte inclinado y astillado con los anillos del atlas."""
    rng = random.Random(spec["seed"])
    mesh = V.Mesh(name, [CORTEZA, HOJA])
    phase = rng.uniform(0, 6.28)
    nrad = 14 if lod == 0 else 7
    ys = [-0.12, 0.0, 0.12, 0.26, 0.38] if lod == 0 else [-0.12, 0.2]
    radii = [0.17 + 0.09 * (1.0 - max(0.0, y) / 2.0) ** 1.4 for y in ys]
    pts = [Vector((0.0, y, 0.0)) for y in ys]
    rings = mesh.tube(pts, radii, nrad, CORTEZA, u_rep=1.0, v_len=1.0, radius_fn=_roots(ys, phase))
    last = rings[-1]
    ring_ang = [math.atan2(V.U_co(v).z, V.U_co(v).x) % (2 * math.pi) for v in last]
    last = [last[j] for j in sorted(range(nrad), key=lambda j: ring_ang[j])]
    top_y, a0 = spec["cut"], rng.uniform(0, 6.28)
    rtop = 0.17 + 0.09 * (1.0 - top_y / 2.0) ** 1.4
    cut = []
    for j in range(nrad):
        ang = 2 * math.pi * j / nrad
        y = top_y + 0.07 * math.cos(ang - a0) + (rng.uniform(-0.03, 0.05) if lod == 0 else 0.0)
        cut.append(mesh.vert(Vector((math.cos(ang) * rtop, y, math.sin(ang) * rtop))))
    vb = ys[-1]
    for j in range(nrad):
        k = (j + 1) % nrad
        pa = V.U_co(last[j])
        u0, u1 = j / nrad, (j + 1) / nrad
        mesh.face([last[j], last[k], cut[k], cut[j]], [(u0, vb), (u1, vb), (u1, top_y), (u0, top_y)], CORTEZA,
                  Vector((pa.x, 0, pa.z)))
    cu, cv, r = L.TREE_CUT_DISC
    s = r / rtop * 0.97
    mesh.cap(cut, Vector((0.0, top_y, 0.0)), V.UP, HOJA, cap_uv=(cu, cv, s, s, Vector((1, 0, 0)), Vector((0, 0, 1))))
    if lod == 0:
        # Astilla que queda de pie en el lado alto del corte
        ang = a0
        base = Vector((math.cos(ang) * rtop * 0.75, top_y + 0.05, math.sin(ang) * rtop * 0.75))
        tang = Vector((-math.sin(ang), 0, math.cos(ang)))
        out = Vector((math.cos(ang), 0, math.sin(ang)))
        a = mesh.vert(base - tang * 0.08)
        b = mesh.vert(base + tang * 0.08)
        c = mesh.vert(base + V.UP * 0.22 + out * 0.03)
        d = mesh.vert(base - out * 0.06 + V.UP * 0.02)
        mesh.face([a, b, c], [(0.1, 0.4), (0.25, 0.4), (0.18, 0.62)], CORTEZA, out)
        mesh.face([b, d, c], [(0.25, 0.4), (0.35, 0.4), (0.3, 0.6)], CORTEZA, tang - out)
        mesh.face([d, a, c], [(0.35, 0.4), (0.45, 0.4), (0.4, 0.6)], CORTEZA, -tang - out)
    return mesh
