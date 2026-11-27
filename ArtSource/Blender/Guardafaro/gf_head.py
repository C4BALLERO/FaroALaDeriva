# Faro a la Deriva - Guardafaro (Blender). Cuello y cabeza: mandibula marcada, arcos ciliares, nariz, ojos, cejas,
# orejas con concha, pelo bajo el sombrero con mechones en la nuca, patillas, barba corta y media sonrisa.

import math
from gf_util import lerp, smoothstep, vsub
from gf_parts import PANTS, LEATHER, SKIN, HAIR, SKIN2, ring, cap, loft, box, disc, cross, unit
from gf_shape import HEAD, head_pt, head_front


def rot_y(s, deg, tilt=0.0):
    """Base que sigue la curva de la cara (giro s*deg en Y) con el extremo exterior inclinado 'tilt' grados."""
    t, f = math.radians(deg), math.radians(tilt)
    ez = (s * math.sin(t), 0.0, math.cos(t))
    ex = (math.cos(t) * math.cos(f), -s * math.sin(f), -s * math.sin(t) * math.cos(f))
    ey = unit(cross(ez, ex))
    if ey[1] < 0:
        ey = tuple(-k for k in ey)
    return ex, ey, ez


def radial_band(mb, a, b, cell, cy):
    """Banda entre dos filas de puntos con la normal hacia fuera del eje vertical de la cabeza."""
    for i in range(len(a) - 1):
        q = [a[i], a[i + 1], b[i + 1], b[i]]
        c = mb.center(q)
        mb.face(q, cell, (c[0], 0.0, c[2] - cy))


def row(mb, angles, yfn, off, w):
    return [mb.v(head_pt(a, yfn(a, i), off), w) for i, a in enumerate(angles)]


def build_head(mb, res):
    w = {"Head": 1.0}
    neck = [ring(mb, max(6, res.head - 6), y, r, r, w2) for (y, r, w2) in
            ((1.43, .066, {"Torso": 1.0}), (1.49, .062, {"Torso": .5, "Head": .5}), (1.555, .064, w))]
    loft(mb, neck, SKIN)

    n = res.head
    table = HEAD if res.details else [HEAD[k] for k in (0, 2, 4, 6)]
    rings = [[mb.v(head_pt(360.0 * (i + .5) / n, t[0]), w) for i in range(n)] for t in table]
    cap(mb, rings[0], SKIN, (0, -1, 0))
    loft(mb, rings, SKIN)
    cap(mb, rings[-1], SKIN, (0, 1, 0))

    build_hair(mb, res, w)
    build_beard(mb, res, w)
    build_face(mb, res, w)


def build_hair(mb, res, w):
    """Pelo por detras y a los lados, entre el sombrero y las orejas; en la nuca acaba en mechones."""
    n = 12 if res.details else 6
    angles = [lerp(64.0, 296.0, i / n) for i in range(n + 1)]

    def aa(a):
        return abs(((a + 180.0) % 360.0) - 180.0)

    def ybot(a, i):
        k = smoothstep(100.0, 145.0, aa(a))
        jag = (-.012 if i % 2 else .004) * k if res.details else 0.0
        return lerp(1.668, 1.588, k) + jag
    top = row(mb, angles, lambda a, i: 1.716, .010, w)
    mid = row(mb, angles, lambda a, i: (1.716 + ybot(a, i)) / 2, .015, w)
    bot = row(mb, angles, ybot, .011, w)
    inn = row(mb, angles, lambda a, i: ybot(a, i) + .002, -.004, w)
    radial_band(mb, top, mid, HAIR, 0.0)
    radial_band(mb, mid, bot, HAIR, 0.0)
    for i in range(n):
        mb.face([bot[i], bot[i + 1], inn[i + 1], inn[i]], HAIR, (0, -1, 0))
    for e in (0, -1):
        mb.face([top[e], mid[e], bot[e], inn[e]], HAIR, (0, 0, 1))
    if not res.details:
        return
    # Patillas delante de las orejas, hasta la barba
    for s in (-1, 1):
        a = 76.0 * s
        c = head_pt(a, 1.630, .005)
        ez = unit((math.sin(math.radians(a)), 0.0, math.cos(math.radians(a))))
        ex = unit(cross((0, 1, 0), ez))
        box(mb, c, (.024, .074, .012), HAIR, w, basis=(ex, (0, 1, 0), ez), top=.85)


def build_beard(mb, res, w):
    """Barba corta: de patilla a patilla por la mandibula y bajo la barbilla; deja libre la boca."""
    n = 10 if res.details else 4
    angles = [lerp(-80.0, 80.0, i / n) for i in range(n + 1)]

    def ytop(a, i):
        return 1.556 + .040 * smoothstep(25.0, 72.0, abs(a))
    rows = [row(mb, angles, lambda a, i: 1.508, .007, w)]
    if res.details:
        rows.append(row(mb, angles, lambda a, i: 1.532, .011, w))
    rows.append(row(mb, angles, ytop, .009, w))
    top_in = row(mb, angles, ytop, -.004, w)
    bot_in = row(mb, angles, lambda a, i: 1.511, -.006, w)
    for k in range(len(rows) - 1):
        radial_band(mb, rows[k], rows[k + 1], HAIR, 0.02)
    for i in range(n):
        mb.face([rows[-1][i], rows[-1][i + 1], top_in[i + 1], top_in[i]], HAIR, (0, 1, 0))
        mb.face([rows[0][i], rows[0][i + 1], bot_in[i + 1], bot_in[i]], HAIR, (0, -1, 0))
    for e, s in ((0, -1), (-1, 1)):
        out = (s, 0.0, -0.4)
        mb.face([r[e] for r in rows] + [top_in[e], bot_in[e]], HAIR, out)


def build_face(mb, res, w):
    # Nariz: puente desde el entrecejo, punta y aletas
    def f(x, y, d):
        return (x, y, head_front(x, y) + d)
    T, P, Bm = f(0, 1.676, .006), f(0, 1.600, .046), f(0, 1.588, .012)
    BL, BR, WL, WR = f(-.014, 1.632, .010), f(.014, 1.632, .010), f(-.028, 1.596, .006), f(.028, 1.596, .006)
    k = {n: mb.v(p, w) for n, p in (("T", T), ("P", P), ("Bm", Bm), ("BL", BL), ("BR", BR), ("WL", WL), ("WR", WR))}
    for (a, b, c, out) in (("T", "BL", "P", (-1, .3, .8)), ("T", "P", "BR", (1, .3, .8)), ("BL", "WL", "P", (-1, 0, .5)),
                           ("BR", "P", "WR", (1, 0, .5)), ("WL", "Bm", "P", (-.4, -1, .3)), ("WR", "P", "Bm", (.4, -1, .3))):
        mb.face([k[a], k[b], k[c]], SKIN, out)
    for s in (-1, 1):
        x = s * .048
        # Ojos bajo el arco ciliar
        disc(mb, (x, 1.646, head_front(x, 1.646) - .001), (s * .28, 0, 1), .017, .022, 6 if res.details else 4, PANTS, w, .013)
        # Orejas con concha mas oscura
        c = (s * .118, 1.630, -.010)
        nz = unit((s, 0.0, -.25))
        if res.details:
            disc(mb, c, nz, .021, .034, 6, SKIN, w, .020)
            disc(mb, tuple(c[i] + nz[i] * .019 for i in range(3)), nz, .011, .020, 4, SKIN2, w, .003)
        else:
            box(mb, (s * .126, 1.632, -.008), (.030, .062, .036), SKIN, w, top=.8)
        if not res.details:
            continue
        # Arco ciliar (piel) y ceja encima, con el extremo exterior un poco caido
        box(mb, (s * .046, 1.684, head_front(s * .046, 1.684) - .002), (.070, .017, .016), SKIN, w,
            basis=rot_y(s, 18.0), top=.6)
        box(mb, (s * .050, 1.696, head_front(s * .050, 1.696) + .006), (.058, .014, .014), HAIR, w,
            basis=rot_y(s, 18.0, 9.0), top=.85)
        # Boca: media sonrisa, por encima de la barba
        bx = s * .019
        box(mb, (bx, 1.571, head_front(bx, 1.571) + .001), (.042, .011, .014), LEATHER, w,
            basis=((.966, .20 * s, -.16 * s), (-.20 * s, .98, 0), (.16 * s, 0, .987)))
