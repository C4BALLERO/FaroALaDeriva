# Faro a la Deriva - Medusa Madre (Blender). Geometria low-poly parametrica (LOD0 y LOD1 con la misma forma).
#
# Color de vertice (lo lee el shader FaroALaDeriva/Eco Niebla): R = nucleo (nucleo 1; gonadas 0,8; nervios 0,55;
# puntas de puas y de los garfios 0,5; tallo 0,45; subumbrela y arranque de los brazos orales 0,3), G = deshilachado
# (lobulos, puntas de tentaculos y brazos). Cada vertice lleva pesos (como mucho 3 huesos).

import math
from mm_util import (MeshBuilder, horiz, lerp, smoothstep, vadd, vsub, vmul, vlen, vnorm, vcross, vdot)
import mm_rig as R

LOD0 = dict(bell_seg=64, out_phis=[0, 9, 18, 28, 38, 48, 58, 68, 78, 87, 95, R.RIM_PHI],
            in_phis=[R.RIM_PHI, 92, 80, 66, 52, 38, 24], rib_seg=11, core_sub=2, gonad=(10, 5),
            oral_sides=8, oral_seg=18, thin_sides=6, thin_seg=14, atk_sides=10, atk_seg=34, barbs=12,
            spike_sides=6, lobe=(3, 3), stalk_sides=6)
LOD1 = dict(bell_seg=32, out_phis=[0, 14, 30, 46, 62, 78, 92, R.RIM_PHI],
            in_phis=[R.RIM_PHI, 80, 55, 30], rib_seg=6, core_sub=1, gonad=(6, 3),
            oral_sides=4, oral_seg=9, thin_sides=4, thin_seg=7, atk_sides=6, atk_seg=14, barbs=6,
            spike_sides=4, lobe=(2, 2), stalk_sides=4)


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
    w = {names[seg]: 1.0}
    for idx, j in enumerate(joints):
        d = s - j
        if abs(d) < blend:
            a = smoothstep(-blend, blend, d)
            w = {names[idx]: 1.0 - a, names[idx + 1]: a}
    return {k: v for k, v in w.items() if v > 1e-4}


# ---------- Utilidades de tubos ----------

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
        if r <= 1e-5:
            rc, gc = color_fn(s)
            ring = [mb.v(c, rc, gc, weight_fn(s))]
        else:
            for k in range(sides):
                ang = 2.0 * math.pi * k / sides + twist * s
                rr = r * (star if (k % 2 == 1) else 1.0)
                p = vadd(c, vadd(vmul(side, math.cos(ang) * rr), vmul(up, math.sin(ang) * rr)))
                rc, gc = color_fn(s)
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


# ---------- Partes ----------

def build_bell(mb, res):
    seg = res["bell_seg"]
    phis = res["out_phis"]

    def rim_drop(theta):
        # borde lobulado: baja en el centro de cada lobulo (theta = 22,5 k)
        return 0.16 * (0.5 + 0.5 * math.cos(math.radians(theta * R.LOBES)))

    # Cara exterior
    apex = mb.v((0.0, R.BELL_CENTER_Y + R.BELL_B, 0.0), 0.0, 0.0, {"Bell": 1.0})
    rings = []
    for phi in phis[1:]:
        ring = []
        for s in range(seg):
            th = 360.0 * s / seg
            r, y = R.bell_profile(phi, th)
            if phi == R.RIM_PHI:
                y -= rim_drop(th)
            d = horiz(th)
            g = 0.3 if phi == R.RIM_PHI else 0.0
            ring.append(mb.v((d[0] * r, y, d[2] * r), 0.0, g, rim_weights(th, bell_f(phi))))
        rings.append(ring)
    center = (0.0, R.BELL_CENTER_Y, 0.0)
    for s in range(seg):
        idx = (apex, rings[0][s], rings[0][(s + 1) % seg])
        mb.face(idx, vsub(mb.face_center_u(idx), center))
    for j in range(len(rings) - 1):
        for s in range(seg):
            idx = (rings[j][s], rings[j][(s + 1) % seg], rings[j + 1][(s + 1) % seg], rings[j + 1][s])
            mb.face(idx, vsub(mb.face_center_u(idx), center))
    outer_rim = rings[-1]

    # Subumbrela (cara interior, se ve desde abajo)
    in_rings = []
    for n, phi in enumerate(res["in_phis"]):
        ring = []
        for s in range(seg):
            th = 360.0 * s / seg
            r, y = R.bell_profile(phi, th)
            if n == 0:
                r, y = r * 0.93, y - rim_drop(th) + 0.06
            else:
                r, y = r * 0.88, y - 0.5
            d = horiz(th)
            ring.append(mb.v((d[0] * r, y, d[2] * r), 0.3, 0.0, rim_weights(th, bell_f(phi))))
        in_rings.append(ring)
    in_apex_y = R.BELL_CENTER_Y + R.BELL_B * math.cos(math.radians(res["in_phis"][-1])) - 0.7
    in_apex = mb.v((0.0, in_apex_y, 0.0), 0.3, 0.0, {"Bell": 1.0})
    cavity = (0.0, 4.6, 0.0)
    for j in range(len(in_rings) - 1):
        for s in range(seg):
            idx = (in_rings[j][s], in_rings[j][(s + 1) % seg], in_rings[j + 1][(s + 1) % seg], in_rings[j + 1][s])
            mb.face(idx, vsub(cavity, mb.face_center_u(idx)))
    last = in_rings[-1]
    for s in range(seg):
        idx = (in_apex, last[s], last[(s + 1) % seg])
        mb.face(idx, (0.0, -1.0, 0.0))
    # Grosor del borde (une exterior e interior)
    for s in range(seg):
        idx = (outer_rim[s], outer_rim[(s + 1) % seg], in_rings[0][(s + 1) % seg], in_rings[0][s])
        th = 360.0 * (s + 0.5) / seg
        d = horiz(th)
        mb.face(idx, (d[0] * 0.4, -1.0, d[2] * 0.4))


def build_ribs(mb, res):
    n = res["rib_seg"]
    for k in range(R.RIBS):
        th = 45.0 * k
        rows = []
        for i in range(n + 1):
            phi = lerp(5.0, R.RIM_PHI - 2.0, i / n)
            r, y = R.bell_profile(phi, th)
            p = math.radians(phi)
            nrm = vnorm((math.sin(p) / R.BELL_A * horiz(th)[0], math.cos(p) / R.BELL_B, math.sin(p) / R.BELL_A * horiz(th)[2]))
            dth = min(math.degrees(0.17 / max(r, 0.2)), 9.0)
            h = 0.17 * (1.0 - 0.4 * (i / n))
            w = rim_weights(th, bell_f(phi))
            row = []
            for dd in (-dth, 0.0, dth):
                rr, yy = R.bell_profile(phi, th + dd)
                d = horiz(th + dd)
                q = (d[0] * rr, yy, d[2] * rr)
                # la base se hunde 5 cm: el bamboleo del shader no abre rendijas con la campana
                q = vadd(q, vmul(nrm, h if dd == 0.0 else -0.05))
                row.append(mb.v(q, 0.55, 0.0, rim_weights(th + dd, bell_f(phi))))
            rows.append((row, nrm))
        for i in range(n):
            (a, na), (b, nb) = rows[i], rows[i + 1]
            for c in range(2):
                idx = (a[c], a[c + 1], b[c + 1], b[c])
                mb.face(idx, vadd(na, nb))


def build_lobes(mb, res):
    cols, rows = res["lobe"]
    for k in range(R.LOBES):
        thc = 22.5 * k
        # Los 5 lobulos delanteros (hacia el faro) son cortos: desde la cubierta no tapan el nucleo (punto debil)
        off = min(thc, 360.0 - thc)
        length = 0.42 if off <= 23.0 else (0.6 if off <= 46.0 else 1.0)
        grid = []
        for j in range(rows + 1):
            v = j / rows
            half = 9.5 * (1.0 - 0.5 * v)
            line = []
            for i in range(cols + 1):
                u = i / cols
                th = thc + lerp(-half, half, u)
                r, y = R.bell_profile(R.RIM_PHI, th)
                bulge = 0.12 * math.sin(math.pi * u)
                rr = r - 0.04 + 0.28 * v + 0.2 * v * v + bulge * v
                yy = y - 0.08 - length * v
                d = horiz(th)
                line.append(mb.v((d[0] * rr, yy, d[2] * rr), 0.0, 0.35 + 0.65 * v, rim_weights(th, 1.0)))
            grid.append(line)
        for j in range(rows):
            for i in range(cols):
                idx = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
                d = horiz(thc)
                mb.double(idx, (d[0], -0.3, d[2]))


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


def build_core(mb, res):
    verts, faces = icosphere(res["core_sub"])
    idx = []
    for i, v in enumerate(verts):
        jitter = 1.0 + 0.06 * math.sin(i * 12.9898) * math.cos(i * 4.1414)
        p = vadd(R.CORE_CENTER, vmul(v, R.CORE_RADIUS * jitter))
        if v[1] < 0.0:
            p = (p[0], R.CORE_CENTER[1] + (p[1] - R.CORE_CENTER[1]) * 1.3, p[2])   # gota: asoma mas bajo el borde
        idx.append(mb.v(p, 1.0, 0.0, {"Core": 1.0}))
    for f in faces:
        ff = tuple(idx[i] for i in f)
        mb.face(ff, vsub(mb.face_center_u(ff), R.CORE_CENTER))
    # Tallo (manubrio) del nucleo a la cima de la subumbrela
    sides = res["stalk_sides"]
    centers = [(s, (0.0, lerp(6.0, 9.6, s), 0.0)) for s in (0.0, 0.5, 1.0)]
    radii = [0.5, 0.34, 0.24]
    tube(mb, centers, radii, sides, (0.0, 0.0, 1.0), lambda s: (0.45, 0.0),
         lambda s: {"Core": 1.0 - s, "Bell": s} if 0.0 < s < 1.0 else ({"Core": 1.0} if s == 0.0 else {"Bell": 1.0}),
         cap_start=False, tip=False)
    # 4 gonadas (herradura) bajo la cupula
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


def build_oral_arms(mb, res):
    sides, n = res["oral_sides"], res["oral_seg"]
    for k in range(R.ORAL_COUNT):
        pts = R.oral_points(k)
        names = ["OralArm_%d" % k, "OralArm_%d_1" % k, "OralArm_%d_2" % k]
        centers, radii = [], []
        for i in range(n + 1):
            s = i / n
            centers.append((s, polyline_point(pts, s)))
            w = 0.62 * (1.0 - 0.6 * s) + 0.1 * math.sin(s * 23.0 + k)
            radii.append(max(w, 0.06))
        ref = horiz(R.oral_theta(k))
        tube(mb, centers, radii, sides, ref,
             lambda s: (0.3 * (1.0 - smoothstep(0.0, 0.4, s)), smoothstep(0.55, 1.0, s)),
             lambda s, names=names: chain_weights(s, [1.0 / 3.0, 2.0 / 3.0], names, 0.07),
             twist=math.radians(260.0), star=0.42, cap_start=True, tip=True)


def build_thin_tentacles(mb, res):
    sides, n = res["thin_sides"], res["thin_seg"]
    for i in range(R.THIN_COUNT):
        p0, p1, p2 = R.thin_points(i)
        names = ["Tentacle_%02d" % i, "Tentacle_%02d_1" % i]
        centers, radii = [], []
        for j in range(n + 1):
            s = j / n
            centers.append((s, polyline_point([p0, p1, p2], s)))
            radii.append(0.14 * (1.0 - 0.75 * s) * (1.0 + 0.12 * math.sin(s * 31.0 + i)))
        tube(mb, centers, radii, sides, horiz(R.thin_theta(i)),
             lambda s: (0.0, smoothstep(0.5, 1.0, s)),
             lambda s, names=names: chain_weights(s, [0.5], names, 0.14),
             twist=0.0, cap_start=True, tip=True)


def build_attack_tentacles(mb, res):
    sides, n, barbs = res["atk_sides"], res["atk_seg"], res["barbs"]
    lengths = R.attack_lengths()
    total = sum(lengths)
    joints = []
    acc = 0.0
    for l in lengths[:-1]:
        acc += l
        joints.append(acc / total)
    tip_start = joints[-1]
    for side, tag in ((-1, "L"), (1, "R")):
        pts = R.attack_rest_points(side)
        root, end = pts[0], pts[-1]
        names = ["Tentacle" + tag, "Tentacle%s_1" % tag, "Tentacle%s_2" % tag, "Tentacle%s_Tip" % tag]
        root_theta = math.degrees(math.atan2(root[0], root[2]))

        def wf(s, names=names, theta=root_theta):
            if s >= 0.0:
                return chain_weights(s, joints, names, 0.075)
            # Arranque (s < 0): sube hasta dentro de la campana y la sigue; asi el tentaculo no flota al girar
            a = smoothstep(-0.075, 0.0, s)
            w = {k: v * (1.0 - a) for k, v in rim_weights(theta, 0.75).items()}
            w[names[0]] = a
            return {k: v for k, v in w.items() if v > 1e-4}

        def radius(s):
            r = lerp(0.44, 0.27, smoothstep(0.0, 0.72, s)) - 0.24 * smoothstep(0.0, 0.10, -s)
            r += 0.1 * math.exp(-((s - 0.86) / 0.07) ** 2)      # maza de la punta
            return r * (1.0 - smoothstep(0.93, 1.0, s) * 0.75)
        # mas anillos en la maza
        ss = sorted(set([i / n for i in range(n + 1)] + [lerp(tip_start, 1.0, i / 8.0) for i in range(9)]
                        + [-0.10, -0.075, -0.05, -0.025]))
        inward = horiz(root_theta)   # el arranque se mete en la pared interior de la campana, sin asomar por fuera
        centers = [(s, vsub(vadd(root, vmul(vsub(end, root), s)), vmul(inward, 0.16 * smoothstep(0.0, 0.10, -s)))) for s in ss]
        radii = [radius(s) for s in ss]
        fwd = (0.0, 0.0, 1.0)
        tube(mb, centers, radii, sides, fwd,
             lambda s: (0.12 if s > tip_start else 0.0, smoothstep(0.9, 1.0, s) * 0.5),
             wf, twist=0.0, cap_start=True, tip=True)
        # Garfios: piramides de 3 caras en espiral sobre la maza, apuntando hacia fuera y hacia la raiz
        down = vnorm(vsub(end, root))
        for b in range(barbs):
            s = lerp(tip_start + 0.03, 0.97, (b + 0.5) / barbs)
            c = vadd(root, vmul(vsub(end, root), s))
            ang = math.radians(137.5 * b + (0 if side < 0 else 60))
            out = (math.sin(ang), 0.0, math.cos(ang))
            rad = radius(s)
            tangent = vnorm(vcross(down, out))
            base_c = vadd(c, vmul(out, rad * 0.8))
            bl = 0.13
            v0 = mb.v(vadd(base_c, vmul(tangent, bl)), 0.2, 0.0, wf(s))
            v1 = mb.v(vadd(base_c, vmul(tangent, -bl)), 0.2, 0.0, wf(s))
            v2 = mb.v(vadd(base_c, vmul(down, 0.2)), 0.2, 0.0, wf(s))
            apex_p = vadd(vadd(c, vmul(out, rad + 0.42)), vmul(down, -0.22))
            ap = mb.v(apex_p, 0.5, 0.2, wf(s))
            for tri in ((v0, v1, ap), (v1, v2, ap), (v2, v0, ap)):
                mb.face(tri, vsub(mb.face_center_u(tri), c))


def build_spikes(mb, res):
    sides = res["spike_sides"]
    for (phi, count, off, length, rb) in R.SPIKE_RINGS:
        for k in range(count):
            th = off + 360.0 * k / count
            r, y = R.bell_profile(phi, th)
            d = horiz(th)
            p = math.radians(phi)
            nrm = vnorm((math.sin(p) / R.BELL_A * d[0], math.cos(p) / R.BELL_B, math.sin(p) / R.BELL_A * d[2]))
            axis = vnorm(vadd(nrm, (0.0, 0.3, 0.0)))
            base = vadd((d[0] * r, y, d[2] * r), vmul(axis, -0.25))
            mid = vadd(base, vmul(axis, 0.25 + 0.45 * length))
            tipp = vadd(base, vmul(axis, 0.25 + length))
            centers = [(0.0, base), (0.5, mid), (1.0, tipp)]
            radii = [rb, rb * 0.5, 0.0]
            tube(mb, centers, radii, sides, (d[0], 0.0, d[2]),
                 lambda s: (0.5 * s, 0.3 * s), lambda s: {"Spikes": 1.0}, cap_start=False, tip=True)


def build_all(res):
    mb = MeshBuilder()
    parts = {}
    for name, fn in (("campana", build_bell), ("nervios", build_ribs), ("lobulos", build_lobes),
                     ("nucleo", build_core), ("brazos", build_oral_arms), ("tentaculos", build_thin_tentacles),
                     ("ataque", build_attack_tentacles), ("puas", build_spikes)):
        before = mb.tris()
        fn(mb, res)
        parts[name] = mb.tris() - before
    return mb, parts


def make_mesh_object(bpy, mb, name, arm):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in mb.verts], [], mb.faces)
    me.update()
    # Normales suaves dentro de cada pieza (las piezas no comparten vertices), como el placeholder: el shader desplaza
    # cada vertice por su normal (_WobbleAmount) y con normales por cara se abren rendijas entre caras.
    me.shade_smooth()
    col = me.color_attributes.new("Color", 'FLOAT_COLOR', 'POINT')
    for i, (r, g) in enumerate(mb.colors):
        col.data[i].color = (r, g, 0.0, 1.0)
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
