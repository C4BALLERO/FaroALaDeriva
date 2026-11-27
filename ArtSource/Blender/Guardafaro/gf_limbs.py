# Faro a la Deriva - Guardafaro (Blender). Brazos (manga, puno vuelto con boton, mano en miton cerrada sobre el
# agarre de Hand_R_Socket: dorso, pulgar y dos bloques de dedos) y piernas (pantalon, bota con vuelta, lengueta,
# cordones, suela y tacon).

import math
from gf_util import smoothstep
from gf_parts import (COAT, HAT, PANTS, LEATHER, BRASS, SKIN, LEATHER2, ring, ledge, cap, loft, box, disc,
                      tube, rect)
from gf_shape import mixw
import gf_rig as R


def pick(prof, keep, details):
    return prof if details else [prof[k] for k in keep]


def build_hand(mb, res, s, x, hand):
    """Mano cerrada alrededor del mango: el mango pasa por (x, 0,74, 0,01) hacia delante y 30 grados abajo."""
    wh = {hand: 1.0}
    G = (x, R.GRIP_Y, R.GRIP_Z)
    A = (0.0, -0.5, 0.866)              # eje del mango (+Z del socket)
    X = (s, 0.0, 0.0)                   # lado de fuera (nudillos)
    V = (0.0, 0.866, 0.5)               # hacia la muneca

    def F(th, t, r):
        a = math.radians(th)
        return tuple(G[k] + A[k] * t + r * (math.cos(a) * X[k] + math.sin(a) * V[k]) for k in range(3))
    # Dorso y palma, desde la muneca hasta encima del mango
    prof = pick([(.822, .036, .040, 0.0, 0.0), (.792, .043, .051, .004, .008), (.762, .046, .056, .005, .014)],
                (0, 2), res.details)
    hr = [ring(mb, res.hand, y, rx, rz, wh, cx=x + s * dx, cz=cz, exp=2.6) for (y, rx, rz, dx, cz) in prof]
    loft(mb, hr, SKIN)
    cap(mb, hr[-1], SKIN, (0, -1, 0))
    # Dedos: indice-corazon delante y anular-menique detras; del nudillo (fuera) a la palma (dentro)
    groups = ((0.004, 0.048), (-0.044, -0.002)) if res.details else ((-0.044, 0.048),)
    ths = (18.0, -50.0, -120.0, -188.0) if res.details else (18.0, -85.0, -188.0)
    for (t0, t1) in groups:
        secs = []
        for i, th in enumerate(ths):
            ro = .050 - .005 * i / (len(ths) - 1)
            secs.append([F(th, t0, .026), F(th, t0, ro), F(th, t1, ro), F(th, t1, .026)])
        tube(mb, secs, SKIN, wh)
    # Pulgar: sale de la palma por dentro y se apoya sobre el mango delante de los dedos
    ex, ey = (1, 0, 0), (0, 1, 0)
    pts = [(x - s * .033, .790, .022), (x - s * .035, .768, .048), (x - s * .021, .754, .066)]
    if not res.details:
        pts = [pts[0], pts[2]]
    secs = [rect(p, ex, ey, .014 - .002 * i, .013 - .002 * i) for i, p in enumerate(pts)]
    tube(mb, secs, SKIN, wh)


def build_arm(mb, res, s, tag):
    x = s * R.SHOULDER[0]
    arm, fore, hand = "Arm_" + tag, "Forearm_" + tag, "Hand_" + tag

    def wa(p):
        return mixw(fore, arm, smoothstep(1.02, 1.14, p[1]))
    prof = pick([(1.446, .030, .040), (1.430, .066, .078), (1.380, .090, .096), (1.290, .092, .095), (1.170, .089, .090),
                 (1.110, .088, .089), (1.050, .087, .088), (0.955, .090, .091), (0.875, .094, .096)],
                (1, 2, 4, 5, 6, 8), res.details)
    rings = [ring(mb, res.arm, y, rx, rz, wa, cx=x) for (y, rx, rz) in prof]
    loft(mb, rings, COAT)
    cap(mb, rings[0], COAT, (0, 1, 0), .006)
    # Puno vuelto con boton por fuera
    wf = {fore: 1.0}
    cu = [ring(mb, res.arm, y, r, r, wf, cx=x) for (y, r) in ((.897, .094), (.892, .110), (.805, .104), (.800, .060))]
    ledge(mb, cu[0], cu[1], HAT, (0, 1, 0))
    loft(mb, cu[1:3], HAT)
    ledge(mb, cu[2], cu[3], HAT, (0, -1, 0))
    if res.details:
        disc(mb, (x + s * .104, .850, -.024), (s, 0, -.25), .013, .013, 6, BRASS, wf, .008)
    build_hand(mb, res, s, x, hand)


def build_leg(mb, res, s, tag):
    x = s * R.LEG_X
    leg, shin, foot = "Leg_" + tag, "Shin_" + tag, "Foot_" + tag

    def wl(p):
        if p[1] > 0.90:
            return mixw(leg, "Hips", smoothstep(0.90, 0.98, p[1]) * .5)
        return mixw(shin, leg, smoothstep(0.43, 0.53, p[1]))
    prof = pick([(0.965, .085, .100), (0.860, .104, .112), (0.700, .098, .102), (0.560, .088, .090), (0.505, .086, .092),
                 (0.455, .084, .090), (0.235, .076, .080)], (0, 2, 3, 5, 6), res.details)
    rings = [ring(mb, res.leg, y, rx, rz, wl, cx=x) for (y, rx, rz) in prof]
    loft(mb, rings, PANTS)
    cap(mb, rings[0], PANTS, (0, 1, 0))
    # Bota alta con vuelta
    ws = {shin: 1.0}

    def wb(p):
        return mixw(foot, shin, smoothstep(0.08, 0.17, p[1]))
    cuff = [ring(mb, res.leg, y, r, r, ws, cx=x) for (y, r) in ((.285, .078), (.290, .104), (.218, .101), (.214, .086))]
    ledge(mb, cuff[0], cuff[1], LEATHER, (0, 1, 0))
    loft(mb, cuff[1:], LEATHER)
    shaft = pick([(.240, .090, .092, 0.0, 2.0), (.180, .084, .090, .004, 2.1), (.130, .081, .098, .012, 2.3),
                  (.085, .082, .138, .046, 2.5), (.048, .088, .158, .058, 2.7), (.026, .090, .162, .060, 2.7)],
                 (0, 2, 3, 5), res.details)
    sr = [ring(mb, res.leg, y, rx, rz, wb, cx=x, cz=cz, exp=e) for (y, rx, rz, cz, e) in shaft]
    loft(mb, sr, LEATHER)
    wf = {foot: 1.0}
    # Suela con canto que sobresale
    sole = [ring(mb, res.leg, y, rx, rz, wf, cx=x, cz=.060, exp=2.7) for (y, rx, rz) in ((.028, .099, .172), (0.0, .097, .170))]
    ledge(mb, sr[-1], sole[0], PANTS, (0, 1, 0))
    loft(mb, sole, PANTS)
    cap(mb, sole[-1], PANTS, (0, -1, 0))
    if not res.details:
        return
    # Tacon
    box(mb, (x, .022, -.074), (.186, .044, .080), PANTS, wf, top=.96)
    # Lengueta y cordones sobre el empeine (bajo la vuelta)
    path = [(.205, .094), (.150, .104), (.108, .146)]
    secs = [rect((x, y, z + .004), (1, 0, 0), (0, 0, 1), .019, .005) for (y, z) in path]
    tube(mb, secs, LEATHER, wb)
    for (y, z, tilt) in ((.192, .099, 0.0), (.158, .106, .15), (.124, .126, .55)):
        ez = (0.0, math.sin(tilt), math.cos(tilt))
        ey = (0.0, math.cos(tilt), -math.sin(tilt))
        box(mb, (x, y, z + .010), (.072, .010, .010), LEATHER2, wb, basis=((1, 0, 0), ey, ez))
