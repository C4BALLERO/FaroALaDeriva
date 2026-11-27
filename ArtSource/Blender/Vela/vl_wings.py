# Faro a la Deriva - Vela (Blender). Alas ovaladas de dos caras con nervios, borde y un poco de comba.
#
# Cada ala sale del hombro (dentro del cuerpo), estrecha en la raiz y redonda en la punta. El plano del ala mira hacia
# delante y afuera (barrido de 35 grados hacia atras, 12 de elevacion), como el placeholder: de frente se lee como
# dos "orejas" de luz. Dos caras separadas 1,4 mm con un canto que las une (Vela Luz es opaco y con Cull Back).
#   membrana 0,52/0,43/0,16 (ambar a media luz) | borde 0,74/0,62/0,26 | raiz 0,64/0,53/0,21 | nervios 0,92/0,80/0,38
#   (los nervios y el borde mas claros que la membrana para que se lean con el bloom de Unity)
# Pesos: Wing_* hasta el 45 % del largo; de ahi al 65 % pasa a Wing_*_Tip (la punta se dobla con retraso).

import math
import vl_rig as R
from vl_util import smoothstep, vadd, vmul, vsub

C_MEMBRANE = (0.52, 0.43, 0.16)
C_EDGE = (0.74, 0.62, 0.26)
C_ROOT = (0.64, 0.53, 0.21)
C_VEIN = (0.92, 0.80, 0.38)

THICK = 0.0007        # media separacion entre las dos caras
CAMBER = 0.0045       # comba de la membrana (hacia atras)
VEINS = (-0.50, 0.04, 0.52)   # donde acaba cada nervio (fraccion del semiancho)


def half_width(a):
    if a <= 0.0 or a >= 1.0:
        return 0.0
    return R.WING_HALF * math.sqrt(math.sin(math.pi * a ** 0.85)) * (0.30 + 0.70 * smoothstep(0.0, 0.35, a))


def wing_point(sx, a, b, side, extra=0.0):
    d, ch, n = R.wing_axes(sx)
    p = R.shoulder(sx)
    p = vadd(p, vmul(d, R.WING_LEN * a))
    p = vadd(p, vmul(ch, half_width(a) * b))
    off = -CAMBER * (1.0 - b * b) * math.sin(math.pi * a) + side * (THICK + extra)
    return vadd(p, vmul(n, off))


def wing_weights(sx, a):
    t = "L" if sx < 0 else "R"
    k = smoothstep(0.45, 0.65, a)
    w = {}
    if k < 1.0:
        w["Wing_" + t] = 1.0 - k
    if k > 0.0:
        w["Wing_%s_Tip" % t] = k
    return w


def build_wing(mb, res, sx):
    rows = res.wing_rows
    nb = res.wing_across
    _, _, n = R.wing_axes(sx)
    faces_side = {}
    for side in (1, -1):
        out = vmul(n, side)
        root = mb.v(wing_point(sx, 0.0, 0.0, side), wing_weights(sx, 0.0))
        tip = mb.v(wing_point(sx, 1.0, 0.0, side), wing_weights(sx, 1.0))
        grid = []
        for a in rows:
            grid.append([mb.v(wing_point(sx, a, -1.0 + 2.0 * j / nb, side), wing_weights(sx, a)) for j in range(nb + 1)])
        faces_side[side] = (root, tip, grid)

        def col(a, j0):
            if j0 == 0 or j0 == nb - 1:
                return C_EDGE
            if a < 0.16:
                return C_ROOT
            return C_MEMBRANE
        for j in range(nb):
            mb.face([root, grid[0][j], grid[0][j + 1]], C_ROOT, out)
            mb.face([tip, grid[-1][j + 1], grid[-1][j]], C_EDGE, out)
        for i in range(len(rows) - 1):
            a = 0.5 * (rows[i] + rows[i + 1])
            for j in range(nb):
                mb.face([grid[i][j], grid[i][j + 1], grid[i + 1][j + 1], grid[i + 1][j]], col(a, j), out)
        if res.veins:
            _veins(mb, res, sx, side, out)

    # Canto: une el contorno de las dos caras
    (r1, t1, g1), (r2, t2, g2) = faces_side[1], faces_side[-1]
    for j in (0, nb):
        outline1 = [r1] + [row[j] for row in g1] + [t1]
        outline2 = [r2] + [row[j] for row in g2] + [t2]
        for k in range(len(outline1) - 1):
            q = [outline1[k], outline1[k + 1], outline2[k + 1], outline2[k]]
            c = mb.center(q)
            a = rows[min(len(rows) - 1, max(0, k - 1))]
            mid = wing_point(sx, a, 0.0, 0)
            mb.face(q, C_EDGE, vsub(c, mid))


def _veins(mb, res, sx, side, out):
    """Nervios: tiras de 1,2 mm un poco por encima de la membrana, de la raiz hacia la punta."""
    _, ch, _ = R.wing_axes(sx)
    steps = [0.06, 0.18, 0.32, 0.48, 0.64, 0.78, 0.90]
    for bend in VEINS:
        left, right = [], []
        for a in steps:
            b = bend * smoothstep(0.0, 0.9, a) ** 0.8
            c = wing_point(sx, a, b, side, 0.00045)
            half = 0.0006 * (1.0 - 0.5 * a)
            left.append(mb.v(vsub(c, vmul(ch, half)), wing_weights(sx, a)))
            right.append(mb.v(vadd(c, vmul(ch, half)), wing_weights(sx, a)))
        for k in range(len(steps) - 1):
            mb.face([left[k], right[k], right[k + 1], left[k + 1]], C_VEIN, out)


def build_wings(mb, res):
    for sx in (-1, 1):
        build_wing(mb, res, sx)
