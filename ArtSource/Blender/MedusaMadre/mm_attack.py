# Faro a la Deriva - Medusa Madre (Blender). Los dos tentaculos de ataque.
#
# Misma cadena de 4 huesos que antes (TentacleL/R -> _1 -> _2 -> _Tip): la articulacion _Tip sigue cayendo en
# SlamTarget en el impacto. Detalle:
#   - placas: anillos en relieve a lo largo de los tres primeros tramos (la cresta brilla un poco, R 0,18);
#   - maza: engrosamiento del tramo de la punta con garfios curvos en espiral (base de 4 lados, codo y punta);
#   - "mano": 4 garras en ancla al final (salen hacia fuera y se vuelven hacia la raiz), para que el golpe se lea.

import math
from mm_util import horiz, lerp, smoothstep, vadd, vsub, vmul, vnorm, vcross
from mm_shapes import chain_weights, rim_weights, tube, rot_axis
import mm_rig as R


def _joints():
    lengths = R.attack_lengths()
    total = sum(lengths)
    joints, acc = [], 0.0
    for l in lengths[:-1]:
        acc += l
        joints.append(acc / total)
    return joints, total


def hook(mb, base_c, out, down, rad, size, color_tip, w, sides=4):
    """Garfio: base cuadrada sobre la superficie, codo hacia fuera y punta que se curva hacia la raiz."""
    tangent = vnorm(vcross(down, out))
    rings = []
    spec = [(0.0, 0.11 * size, 0.0), (0.5, 0.06 * size, 0.15), (1.0, 0.0, 0.32)]   # (avance, radio, curva)
    for (a, r, bend) in spec:
        c = vadd(vadd(base_c, vmul(out, a * 0.42 * size)), vmul(down, -bend * 0.42 * size))
        if r <= 0.0:
            rings.append([mb.v(c, color_tip, 0.2, w)])
            continue
        ring = []
        for k in range(sides):
            ang = 2.0 * math.pi * k / sides + math.pi / 4.0
            p = vadd(c, vadd(vmul(tangent, math.cos(ang) * r), vmul(down, math.sin(ang) * r)))
            ring.append(mb.v(p, 0.25 + 0.2 * a, 0.0, w))
        rings.append(ring)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(sides):
            if len(r1) == 1:
                idx = (r0[k], r0[(k + 1) % sides], r1[0])
            else:
                idx = (r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k])
            mb.face(idx, vsub(mb.face_center_u(idx), base_c))


def build_attack_tentacles(mb, res):
    sides, n, barbs = res["atk_sides"], res["atk_seg"], res["barbs"]
    plates, claws, tip_rings = res["plates"], res["claws"], res["tip_rings"]
    joints, total = _joints()
    tip_start = joints[-1]
    for side, tag in ((-1, "L"), (1, "R")):
        pts = R.attack_rest_points(side)
        root, end = pts[0], pts[-1]
        names = ["Tentacle" + tag, "Tentacle%s_1" % tag, "Tentacle%s_2" % tag, "Tentacle%s_Tip" % tag]
        root_theta = math.degrees(math.atan2(root[0], root[2]))

        def wf(s, names=names, theta=root_theta):
            if s >= 0.0:
                return chain_weights(min(s, 1.0), joints, names, 0.075)
            # Arranque (s < 0): sube hasta dentro de la campana y la sigue; asi el tentaculo no flota al girar
            a = smoothstep(-0.075, 0.0, s)
            w = {k: v * (1.0 - a) for k, v in rim_weights(theta, 0.75).items()}
            w[names[0]] = a
            return {k: v for k, v in w.items() if v > 1e-4}

        # Placas: cresta (s_r) y valle (s_v) repartidos por los tres primeros tramos
        p0, p1 = 0.05, tip_start - 0.02
        ridge_s = [lerp(p0, p1, (i + 0.5) / plates) for i in range(plates)]
        dv = (p1 - p0) / max(plates, 1)
        valley_s = [s + 0.45 * dv for s in ridge_s]

        def base_radius(s):
            r = lerp(0.44, 0.26, smoothstep(0.0, 0.72, s)) - 0.24 * smoothstep(0.0, 0.10, -s)
            r += 0.14 * math.exp(-((s - 0.88) / 0.06) ** 2)      # maza de la punta
            return r * (1.0 - smoothstep(0.95, 1.0, s) * 0.7)

        def radius(s):
            r = base_radius(s)
            for rs in ridge_s:
                if abs(s - rs) < 1e-7:
                    return r * 1.13
            for vs in valley_s:
                if abs(s - vs) < 1e-7:
                    return r * 0.93
            return r

        def col(s):
            g = smoothstep(0.92, 1.0, s) * 0.5
            if any(abs(s - rs) < 1e-7 for rs in ridge_s):
                return (0.18, g)
            return (0.12 if s > tip_start else 0.0, g)

        ss = set([i / n for i in range(n + 1)] + ridge_s + valley_s
                 + [lerp(tip_start, 1.0, i / float(tip_rings)) for i in range(tip_rings + 1)] + [-0.10, -0.075, -0.05, -0.025])
        ss = sorted(ss)
        # quita anillos casi duplicados (deja las crestas y los valles)
        keep = []
        special = set(ridge_s + valley_s)
        for s in ss:
            if keep and s - keep[-1] < 0.006 and s not in special:
                continue
            keep.append(s)
        ss = keep
        inward = horiz(root_theta)   # el arranque se mete en la pared interior de la campana, sin asomar por fuera
        centers = [(s, vsub(vadd(root, vmul(vsub(end, root), s)), vmul(inward, 0.16 * smoothstep(0.0, 0.10, -s))))
                   for s in ss]
        radii = [radius(s) for s in ss]
        tube(mb, centers, radii, sides, (0.0, 0.0, 1.0), col, wf, twist=0.0, cap_start=True, tip=True)

        down = vnorm(vsub(end, root))
        # Garfios curvos en espiral sobre la maza (los de en medio, mas grandes)
        for b in range(barbs):
            s = lerp(tip_start + 0.035, 0.95, (b + 0.5) / barbs)
            c = vadd(root, vmul(vsub(end, root), s))
            ang = math.radians(137.5 * b + (0 if side < 0 else 60))
            out = (math.sin(ang), 0.0, math.cos(ang))
            size = 0.85 + 0.45 * math.exp(-((s - 0.88) / 0.05) ** 2)
            hook(mb, vadd(c, vmul(out, base_radius(s) * 0.8)), out, down, base_radius(s), size, 0.5, wf(s))

        # Mano: garras al final que se abren hacia fuera y se curvan hacia dentro
        for cl in range(claws):
            s0 = 0.955
            c0 = vadd(root, vmul(vsub(end, root), s0))
            ang = math.radians(360.0 * cl / claws + 45.0 + (0 if side < 0 else 20))
            out = (math.sin(ang), 0.0, math.cos(ang))
            # garras en ancla: salen hacia fuera y se vuelven hacia la raiz (no alargan la punta: en el golpe la mano
            # no llega a la torre, a 2,6 m del centro del faro)
            L = 0.7
            p_a = vadd(c0, vmul(out, base_radius(s0) * 0.6))
            p_b = vadd(p_a, vadd(vmul(out, 0.38 * L), vmul(down, 0.22 * L)))
            p_c = vadd(p_a, vadd(vmul(out, 0.6 * L), vmul(down, 0.02 * L)))
            p_d = vadd(p_a, vadd(vmul(out, 0.5 * L), vmul(down, -0.3 * L)))
            cs = [(0.0, p_a), (0.4, p_b), (0.75, p_c), (1.0, p_d)]
            w = wf(1.0)
            tube(mb, cs, [0.1, 0.075, 0.045, 0.0], 4, out, lambda s: (lerp(0.15, 0.5, s), 0.15 * s),
                 lambda s, w=w: w, cap_start=False, tip=True)
