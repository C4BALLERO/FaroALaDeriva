# Faro a la Deriva - Guardafaro (Blender). Sombrero: ala de 0,76 m ondulada (cae un poco por delante) con
# reborde enrollado, cinta de cuero con hebilla lateral, insignia de laton y copa con hendidura y pellizcos.

import math
from gf_parts import HAT, LEATHER, BRASS, se, ring, bridge, ledge, cap, loft, box, disc


def ring_fn(mb, n, fn, w):
    """Anillo cerrado de n puntos; fn(a en radianes desde +Z hacia +X) -> punto."""
    return [mb.v(fn(2.0 * math.pi * (i + 0.5) / n), w) for i in range(n)]


def build_hat(mb, res):
    w = {"Hat": 1.0}
    n, m = res.brim, res.crown

    def wave(k, dip):
        return lambda a: k * 0.5 * math.cos(2 * a) - dip * max(0.0, math.cos(a)) ** 2
    top = [ring(mb, n, y, r, r, w, dy=wave(d, p)) for (y, r, d, p) in
           ((1.742, .150, 0.0, 0.0), (1.722, .260, .006, .002), (1.726, .350, .016, .005), (1.742, .380, .020, .006))]
    bot = [ring(mb, n, y, r, r, w, dy=wave(d, p)) for (y, r, d, p) in
           ((1.712, .120, 0.0, 0.0), (1.700, .255, .006, .002), (1.702, .352, .016, .005), (1.722, .382, .020, .006))]
    for i in range(3):
        ledge(mb, top[i], top[i + 1], HAT, (0, 1, 0))
        ledge(mb, bot[i], bot[i + 1], HAT, (0, -1, 0))
    if res.details:
        # Reborde enrollado del ala
        l1 = ring(mb, n, 1.746, .387, .387, w, dy=wave(.020, .006))
        l2 = ring(mb, n, 1.733, .393, .393, w, dy=wave(.020, .006))
        ledge(mb, top[-1], l1, HAT, (0, 1, 0))
        bridge(mb, l1, l2, HAT)
        bridge(mb, l2, bot[-1], HAT)
    else:
        bridge(mb, top[-1], bot[-1], HAT)
    cap(mb, bot[0], HAT, (0, -1, 0))

    # Cinta de cuero
    band = [ring(mb, m, y, r, r, w) for (y, r) in ((1.728, .168), (1.742, .172), (1.788, .168), (1.792, .158))]
    loft(mb, band, LEATHER)

    # Copa: se estrecha, pellizcos delante (a +-38 grados) y hendidura a lo largo de arriba
    def pinch(a, k):
        aa = abs(((math.degrees(a) + 180.0) % 360.0) - 180.0)
        return 1.0 - k * math.exp(-((aa - 38.0) / 20.0) ** 2)

    def cr(y, rx, rz, k):
        def fn(a):
            sx, sz = se(a, 2.0)
            f = pinch(a, k) if res.details else 1.0
            return (rx * sx * f, y, rz * sz * f)
        return fn
    crown = [ring_fn(mb, m, cr(y, rx, rz, k), w) for (y, rx, rz, k) in
             ((1.785, .160, .160, 0.0), (1.842, .153, .156, .04), (1.888, .136, .142, .08), (1.918, .110, .120, .10))]
    loft(mb, crown, HAT)
    dent = ring_fn(mb, m, cr(1.902, .034, .082, 0.0), w)
    ledge(mb, crown[-1], dent, HAT, (0, 1, 0))
    cap(mb, dent, HAT, (0, 1, 0), -.008)

    if res.details:
        # Insignia de laton con forma de farol en la cinta
        disc(mb, (0, 1.765, .166), (0, .05, 1), .026, .030, 4, BRASS, w, .016)
        # Hebilla en el lado izquierdo, con la punta de la cinta hacia atras
        b = ((0, 0, 1), (0, 1, 0), (-1, 0, 0))
        box(mb, (-.175, 1.765, .004), (.044, .036, .010), BRASS, w, basis=b, top=.85)
        box(mb, (-.180, 1.765, .004), (.024, .016, .004), LEATHER, w, basis=b)
        box(mb, (-.176, 1.765, -.034), (.036, .022, .008), LEATHER, w, basis=b, top=.9)
