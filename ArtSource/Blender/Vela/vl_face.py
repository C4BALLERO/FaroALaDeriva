# Faro a la Deriva - Vela (Blender). Cara: ojos con brillo, boca con lengua y antenas con bombilla.
#
# Los ojos y la boca son "calcomanias" abombadas que siguen la superficie de la gota. Su hueso esta 0,9 mm por
# encima de la piel y girado con ella (vl_rig.ORIENT): al parpadear el clip escala su eje Y (por la piel hacia arriba)
# y el ojo se cierra en una linea pegada a la superficie. Con la escala Y de Unity la mitad de abajo saldria hacia
# fuera, porque la gota se estrecha hacia arriba.
#   ojos 0,045/0,032/0,025 (casi negro calido, lo unico que no brilla; x 2,4 del shader = 0,11) | brillos 1
#   boca 0,10/0,045/0,035 | lengua 0,62/0,30/0,20
#   antenas 0,42/0,33/0,14 (ambar oscuro) | bombillas 1/0,86/0,50 | mejillas 1/0,52/0,36 (ovalos, siguen al cuerpo)

import math
import vl_rig as R
from vl_util import TAU, smoothstep

C_EYE = (0.045, 0.032, 0.025)
C_SHINE = (1.0, 1.0, 1.0)
C_MOUTH = (0.10, 0.045, 0.035)
C_TONGUE = (0.62, 0.30, 0.20)
C_STALK = (0.42, 0.33, 0.14)
C_BULB = (1.0, 0.86, 0.50)
C_CHEEK = (1.0, 0.52, 0.36)

EYE_DOME = 0.0026      # cuanto sobresale el centro del ojo
EYE_SINK = 0.0008      # el borde queda un poco dentro de la piel (sin rendija)
EYE_TILT = 8.0         # grados: la esquina de fuera un poco arriba


def _decal(mb, cx, cy, ax, ay, tilt, rho, n_around, lift, color, w, shape=None):
    """Calcomania eliptica sobre la cara delantera: anillos 'rho' (0-1) y abanico central. lift(r) en metros."""
    ca, sa = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))

    def pt(r, th):
        u, v = (shape(r, th) if shape else (r * math.cos(th), r * math.sin(th)))
        x, y = u * ax, v * ay
        x, y = x * ca - y * sa, x * sa + y * ca
        return R.front_point(cx + x, cy + y, lift(r))

    center = mb.v(pt(0.0, 0.0), w)
    rings = []
    for r in rho:
        rings.append([mb.v(pt(r, TAU * k / n_around), w) for k in range(n_around)])
    out = R.front_normal(cx, cy)
    for k in range(n_around):
        k2 = (k + 1) % n_around
        mb.face([center, rings[0][k], rings[0][k2]], color, out)
        for a, b in zip(rings, rings[1:]):
            mb.face([a[k], a[k2], b[k2], b[k]], color, out)


def _eye_lift(r):
    return -EYE_SINK + (EYE_DOME + EYE_SINK) * (1.0 - r * r)


def build_eyes(mb, res):
    for sx, t in ((-1, "L"), (1, "R")):
        w = {"Eye_" + t: 1.0}
        cx, cy = sx * R.EYE[0], R.EYE[1]
        tilt = -sx * EYE_TILT
        _decal(mb, cx, cy, R.EYE_SIZE[0], R.EYE_SIZE[1], tilt, res.eye_rings, res.eye_around, _eye_lift, C_EYE, w)
        # Brillo grande arriba y hacia fuera, y otro pequeno abajo y hacia dentro: ojos vivos
        for (ux, uy, rad, n) in res.shines:
            ex, ey = cx + sx * ux * R.EYE_SIZE[0], cy + uy * R.EYE_SIZE[1]
            rr = math.sqrt(ux * ux + uy * uy)
            base = _eye_lift(min(1.0, rr)) + 0.0006
            _decal(mb, ex, ey, rad, rad * 1.15, 0.0, [1.0], n, lambda r, b=base: b + 0.0002 * (1.0 - r), C_SHINE, w)


def build_cheeks(mb, res):
    if not res.cheeks:
        return
    w = {"Body": 1.0}
    for sx in (-1, 1):
        _decal(mb, sx * R.CHEEK[0], R.CHEEK[1], 0.0072, 0.0046, sx * 10.0, [1.0], 10,
               lambda r: 0.0002 + 0.0002 * (1.0 - r), C_CHEEK, w)


def _mouth_shape(r, th):
    """Media luna: borde de arriba casi recto (sonrisa), de abajo redondo."""
    c, s = math.cos(th), math.sin(th)
    if s > 0.0:      # mitad de arriba: aplastada
        return r * c, r * (0.18 * s - 0.10 * (1.0 - c * c))
    return r * c, r * s


def build_mouth(mb, res):
    w = {"Mouth": 1.0}
    cx, cy = R.MOUTH
    _decal(mb, cx, cy + 0.0018, R.MOUTH_SIZE[0], R.MOUTH_SIZE[1], 0.0, res.mouth_rings, res.mouth_around,
           lambda r: -0.0006 + 0.0012 * (1.0 - r * r), C_MOUTH, w, _mouth_shape)
    if res.tongue:
        _decal(mb, cx + 0.0012, cy - 0.0016, 0.0034, 0.0019, 0.0, [1.0], 8,
               lambda r: 0.0008 + 0.0003 * (1.0 - r), C_TONGUE, w)


def antenna_path(sx, n):
    """Curva de la antena (Unity): sale de la frente, sube y se abre hacia fuera."""
    b = R.front_point(sx * R.ANTENNA_BASE[0], R.ANTENNA_BASE[1], -0.0025)
    tip = R.PIVOT["Antenna_%s_Tip" % ("L" if sx < 0 else "R")]
    end = (tip[0] + sx * 0.010, tip[1] + 0.012, tip[2] - 0.001)
    ctrl = (b[0] + sx * 0.001, b[1] + 0.024, b[2] + 0.010)
    pts = []
    for i in range(n):
        t = i / (n - 1)
        a, c2, d = (1 - t) ** 2, 2 * (1 - t) * t, t * t
        pts.append(tuple(a * b[k] + c2 * ctrl[k] + d * end[k] for k in range(3)))
    return pts


def build_antennae(mb, res):
    for sx, t in ((-1, "L"), (1, "R")):
        path = antenna_path(sx, res.antenna_seg)
        n = len(path)
        radii = [0.0019 - 0.0008 * i / (n - 1) for i in range(n)]

        def w(i, t=t, n=n):
            k = smoothstep(0.30, 0.70, i / (n - 1))
            d = {}
            if k < 1.0:
                d["Antenna_" + t] = 1.0 - k
            if k > 0.0:
                d["Antenna_%s_Tip" % t] = k
            return d
        mb.tube(path, radii, res.antenna_sides, C_STALK, w, cap_end=False)
        nu, nv = res.bulb
        tip_w = {"Antenna_%s_Tip" % t: 1.0}
        end = path[-1]
        mb.blob((end[0], end[1] + 0.0035, end[2]), (0.0050, 0.0060, 0.0050), nu, nv, C_BULB, tip_w)
