# Faro a la Deriva - Guardafaro (Blender). Accesorios: bufanda de lana (vuelta al cuello dentro del cuello alto,
# nudo y dos puntas sobre el pecho) y morral de cuero sobre el faldon, detras a la izquierda, colgado del cinturon,
# con la llave del faro en una anilla. Los pesos copian los del cuello, el pecho, el cinturon o el faldon que tienen
# debajo, para que se muevan con ellos y no los atraviesen (lo comprueba gf_check.py).

import math
from gf_util import lerp, smoothstep
from gf_parts import LEATHER, BRASS, LEATHER2, WOOL, se, ring, bridge, ledge, box, disc, tube, rect, at, unit
from gf_shape import w_neck, w_skirt, torso_front, skirt_frame


def w_scarf(p):
    """Abajo se apoya en el pecho (Torso); arriba se acerca a los pesos del cuello."""
    return w_neck((p[0], 1.43 + (p[1] - 1.486) * 3.0, p[2])) if p[1] > 1.486 else {"Torso": 1.0}


def build_scarf(mb, res):
    n = 10 if res.details else 6

    def dip(k):
        return lambda a: -k * max(0.0, math.cos(a)) ** 2       # por delante baja para pasar bajo la barbilla
    rows = [ring(mb, n, y, rx, rz, w_scarf, cz=cz, dy=dip(d)) for (y, rx, rz, cz, d) in
            ((1.486, .100, .094, .004, .0), (1.500, .106, .100, .006, .012), (1.514, .090, .086, .000, .024))]
    bridge(mb, rows[0], rows[1], WOOL)
    bridge(mb, rows[1], rows[2], WOOL)
    neck = ring(mb, n, 1.506, .072, .072, w_scarf, dy=dip(.014))
    ledge(mb, rows[2], neck, WOOL, (0, 1, 0))
    # Nudo apoyado en el pecho, siguiendo la pendiente del hombro
    wt = {"Torso": 1.0}
    ey = unit((0.0, 1.0, -.82))
    ez = unit((0.0, .82, 1.0))
    c = (0.0, 1.468, .112)
    c = tuple(c[k] + ez[k] * .022 for k in range(3))
    box(mb, c, (.054, .044, .036), WOOL, wt, basis=((1, 0, 0), ey, ez), top=.85)
    # Puntas: la izquierda mas larga por debajo, la derecha encima
    tails = (((-.010, 1.452, .034), (-.030, 1.380, .038), (-.042, 1.272, .034), .026, .030),
             ((.012, 1.452, .042), (.026, 1.390, .046), (.032, 1.302, .042), .024, .027))
    if not res.details:
        tails = tails[:1]
    for (*pts, w0, w1) in tails:
        if not res.details:
            pts = [pts[0], pts[-1]]
        secs = []
        for i, (x, y, off) in enumerate(pts):
            k = i / (len(pts) - 1)
            p = (x, y, torso_front(x, y) + off)
            secs.append(rect(p, (1, 0, 0), (0, 0, 1), lerp(w0, w1, k) * (.75 if i == len(pts) - 1 else 1.0), .006))
        tube(mb, secs, WOOL, wt)


def build_bag(mb, res):
    """Morral sobre el faldon, detras a la izquierda, colgado del cinturon por una correa. Va rigido con Coat_BL:
    cuando el faldon se levanta (correr, sentarse) el morral se levanta con el y no lo atraviesa."""
    d = .050
    s0, basis = skirt_frame(-148.0, .785)
    c = at(s0, basis, (0, 0, .006 + d / 2))
    w = w_skirt(s0, -1)
    box(mb, c, (.126, .100, d), LEATHER2, w, basis=basis, top=.92)
    box(mb, at(c, basis, (0, .022, d / 2 + .004)), (.132, .062, .010), LEATHER, w, basis=basis, top=.94)   # tapa
    if not res.details:
        return
    box(mb, at(c, basis, (0, -.006, d / 2 + .010)), (.022, .016, .006), BRASS, w, basis=basis)          # hebilla
    # Correa recta desde el morral hasta pasar por encima del cinturon: abajo pesos del morral, arriba los del
    # cinturon. Va por fuera de la bisagra del faldon (anillo de 0,93 m), asi que el faldon plegado queda debajo.
    fx, fz = se(math.radians(-148.0), 2.25)
    nb = unit((fx / .273, 0.0, fz / .226))
    top = (.273 * fx + nb[0] * .012, .975, .226 * fz + nb[2] * .012)
    q, (ex, ey, ez) = skirt_frame(-148.0, .815, .012)
    belt = {"Hips": 0.5, "Torso": 0.5}

    def ws(p):
        return w if p[1] < .9 else belt
    secs = [rect(q, ex, ez, .011, .004), rect(top, ex, nb, .011, .004)]
    tube(mb, secs, LEATHER, ws)
    # Llave del faro colgada de una anilla en la esquina del morral
    rc = at(c, basis, (.044, -.040, d / 2 + .004))
    disc(mb, rc, basis[2], .012, .012, 6, BRASS, w, .005)
    box(mb, at(rc, basis, (0, -.034, .003)), (.010, .052, .008), BRASS, w, basis=basis)                # cana
    box(mb, at(rc, basis, (.010, -.054, .003)), (.016, .014, .008), BRASS, w, basis=basis)             # paleton
