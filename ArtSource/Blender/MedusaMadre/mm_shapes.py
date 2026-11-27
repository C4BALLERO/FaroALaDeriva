# Faro a la Deriva - Medusa Madre (Blender). Formas basicas comunes a todas las piezas: pesos, curvas, tubos,
# laminas de doble cara, esferas y elipsoides. Todo en coordenadas de Unity (ver mm_util).

import math
from mm_util import horiz, lerp, smoothstep, vadd, vsub, vmul, vlen, vnorm, vcross, vdot
import mm_rig as R


# ---------- Pesos ----------

def bell_f(phi):
    """Cuanto sigue un punto de la campana al borde (0 en la cima, 1 en el borde)."""
    return smoothstep(45.0, 100.0, phi)


def rim_weights(theta, f, bell="Bell"):
    t = (theta % 360.0) / 45.0
    k0 = int(math.floor(t)) % 8
    k1 = (k0 + 1) % 8
    a = t - math.floor(t)
    w = {}
    if f < 1.0:
        w[bell] = 1.0 - f
    if f > 0.0:
        if (1.0 - a) > 1e-4:
            w["Bell_Rim_%d" % k0] = f * (1.0 - a)
        if a > 1e-4:
            w["Bell_Rim_%d" % k1] = w.get("Bell_Rim_%d" % k1, 0.0) + f * a
    return w


def chain_weights(s, joints, names, blend):
    """Pesos a lo largo de una cadena: joints = valores de s de las articulaciones (entre tramos)."""
    seg = 0
    for j in joints:
        if s >= j:
            seg += 1
    seg = min(seg, len(names) - 1)
    w = {names[seg]: 1.0}
    for idx, j in enumerate(joints):
        d = s - j
        if abs(d) < blend:
            a = smoothstep(-blend, blend, d)
            w = {names[idx]: 1.0 - a, names[idx + 1]: a}
    return {k: v for k, v in w.items() if v > 1e-4}


# ---------- Curvas ----------

def catmull(p0, p1, p2, p3, u):
    u2, u3 = u * u, u * u * u
    return tuple(0.5 * ((2 * p1[i]) + (-p0[i] + p2[i]) * u + (2 * p0[i] - 5 * p1[i] + 4 * p2[i] - p3[i]) * u2
                        + (-p0[i] + 3 * p1[i] - 3 * p2[i] + p3[i]) * u3) for i in range(3))


def polyline_point(pts, s):
    """Punto suave (Catmull-Rom) en una polilinea; s de 0 a 1 reparte los tramos por igual."""
    n = len(pts) - 1
    x = min(max(s, 0.0), 1.0) * n
    i = min(int(math.floor(x)), n - 1)
    u = x - i
    p0 = pts[i - 1] if i > 0 else vsub(vmul(pts[0], 2.0), pts[1])
    p3 = pts[i + 2] if i + 2 <= n else vsub(vmul(pts[n], 2.0), pts[n - 1])
    return catmull(p0, pts[i], pts[i + 1], p3, u)


def frame(tangent, ref):
    t = vnorm(tangent)
    side = vcross(t, ref)
    if vlen(side) < 1e-4:
        side = vcross(t, (1.0, 0.0, 0.0))
    side = vnorm(side)
    up = vnorm(vcross(side, t))
    return t, side, up


def rot_axis(v, axis, ang):
    """Gira v alrededor de axis (unitario) 'ang' radianes (Rodrigues)."""
    c, s = math.cos(ang), math.sin(ang)
    k = axis
    kv = vcross(k, v)
    kd = vdot(k, v)
    return tuple(v[i] * c + kv[i] * s + k[i] * kd * (1.0 - c) for i in range(3))


# ---------- Tubos ----------

def tube(mb, centers, radii, sides, ref, color_fn, weight_fn, twist=0.0, star=1.0, cap_start=True, tip=True):
    """Tubo low-poly a lo largo de 'centers' (lista de (s, punto)). Termina en punta si tip."""
    rings = []
    n = len(centers)
    for ci, (s, c) in enumerate(centers):
        a = centers[max(ci - 1, 0)][1]
        b = centers[min(ci + 1, n - 1)][1]
        t, side, up = frame(vsub(b, a), ref)
        ring = []
        r = radii[ci]
        if tip and ci == n - 1:
            r = 0.0
        rc, gc = color_fn(s)
        if r <= 1e-5:
            ring = [mb.v(c, rc, gc, weight_fn(s))]
        else:
            for k in range(sides):
                ang = 2.0 * math.pi * k / sides + twist * s
                rr = r * (star if (k % 2 == 1) else 1.0)
                p = vadd(c, vadd(vmul(side, math.cos(ang) * rr), vmul(up, math.sin(ang) * rr)))
                ring.append(mb.v(p, rc, gc, weight_fn(s)))
        rings.append((c, ring))
    for i in range(n - 1):
        c0, r0 = rings[i]
        c1, r1 = rings[i + 1]
        mid = vmul(vadd(c0, c1), 0.5)
        if len(r1) == 1:
            for k in range(len(r0)):
                idx = (r0[k], r0[(k + 1) % len(r0)], r1[0])
                mb.face(idx, vsub(mb.face_center_u(idx), mid))
        else:
            for k in range(len(r0)):
                idx = (r0[k], r0[(k + 1) % len(r0)], r1[(k + 1) % len(r1)], r1[k])
                mb.face(idx, vsub(mb.face_center_u(idx), mid))
    if cap_start and len(rings[0][1]) > 2:
        c0, r0 = rings[0]
        c1 = rings[1][0]
        mb.face(r0, vsub(c0, c1))


# ---------- Laminas de doble cara ----------

def sheet(mb, grid, ref_out, two_sided=True):
    """Rejilla grid[j][i] = (punto, r, g, pesos). Cada cara tiene sus propios vertices compartidos por toda la
    lamina (normales suaves en las dos caras; el shader corta las caras de atras). ref_out orienta la primera
    cara; las demas siguen el mismo orden de vertices."""
    rows, cols = len(grid), len(grid[0])
    for side in ((0, 1) if two_sided else (0,)):
        idx = [[mb.v(p, r, g, w) for (p, r, g, w) in row] for row in grid]
        flip = None
        for j in range(rows - 1):
            for i in range(cols - 1):
                q = (idx[j][i], idx[j][i + 1], idx[j + 1][i + 1], idx[j + 1][i])
                if flip is None:
                    mb.face(q, ref_out if side == 0 else vmul(ref_out, -1.0))
                    flip = mb.faces[-1] != q
                    continue
                mb.faces.append(tuple(reversed(q)) if flip else q)


# ---------- Esferas ----------

def icosphere(sub):
    t = (1.0 + math.sqrt(5.0)) / 2.0
    verts = [vnorm(v) for v in [(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t),
                                (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)]]
    faces = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6),
             (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10),
             (8, 6, 7), (9, 8, 1)]
    for _ in range(sub):
        cache = {}
        nf = []

        def mid(a, b):
            key = (min(a, b), max(a, b))
            if key not in cache:
                verts.append(vnorm(vmul(vadd(verts[a], verts[b]), 0.5)))
                cache[key] = len(verts) - 1
            return cache[key]
        for (a, b, c) in faces:
            ab, bc, ca = mid(a, b), mid(b, c), mid(c, a)
            nf += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        faces = nf
    return verts, faces


def ellipsoid(mb, center, axis, radii, lon, lat, color_fn, w):
    """Elipsoide UV orientado: axis = eje largo (radii[0]); radii = (largo, ancho, grueso). color_fn(v) con v de
    0 (polo de atras) a 1 (polo de delante, en la direccion de axis)."""
    a, side, up = frame(axis, (0.0, 1.0, 0.0) if abs(axis[1]) < 0.9 else (1.0, 0.0, 0.0))
    rows = []
    for j in range(lat + 1):
        v = math.pi * j / lat
        ca, sa = math.cos(v), math.sin(v)
        rc, gc = color_fn(0.5 - 0.5 * ca)
        if j == 0 or j == lat:
            rows.append([mb.v(vadd(center, vmul(a, -radii[0] * ca)), rc, gc, w)])
            continue
        row = []
        for i in range(lon):
            u = 2.0 * math.pi * i / lon
            p = vadd(center, vadd(vmul(a, -radii[0] * ca),
                                  vadd(vmul(side, radii[1] * sa * math.cos(u)), vmul(up, radii[2] * sa * math.sin(u)))))
            row.append(mb.v(p, rc, gc, w))
        rows.append(row)
    for j in range(lat):
        r0, r1 = rows[j], rows[j + 1]
        for i in range(lon):
            if len(r0) == 1:
                idx = (r0[0], r1[i], r1[(i + 1) % lon])
            elif len(r1) == 1:
                idx = (r0[i], r1[0], r0[(i + 1) % lon])
            else:
                idx = (r0[i], r0[(i + 1) % lon], r1[(i + 1) % lon], r1[i])
            mb.face(idx, vsub(mb.face_center_u(idx), center))


def torus(mb, center, normal, major, minor, seg, sides, color, w):
    """Anillo (toro) con el plano perpendicular a 'normal'."""
    n = vnorm(normal)
    e1 = vnorm(vcross(n, (1.0, 0.0, 0.0) if abs(n[0]) < 0.9 else (0.0, 1.0, 0.0)))
    e2 = vcross(n, e1)
    rings = []
    for i in range(seg):
        a = 2.0 * math.pi * i / seg
        radial = vadd(vmul(e1, math.cos(a)), vmul(e2, math.sin(a)))
        c = vadd(center, vmul(radial, major))
        ring = []
        for k in range(sides):
            b = 2.0 * math.pi * k / sides
            p = vadd(c, vadd(vmul(radial, minor * math.cos(b)), vmul(n, minor * math.sin(b))))
            ring.append(mb.v(p, color[0], color[1], w))
        rings.append((c, ring))
    for i in range(seg):
        c0, r0 = rings[i]
        c1, r1 = rings[(i + 1) % seg]
        mid = vmul(vadd(c0, c1), 0.5)
        for k in range(sides):
            idx = (r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k])
            mb.face(idx, vsub(mb.face_center_u(idx), mid))
