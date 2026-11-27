# Faro a la Deriva - Medusa Madre (Blender). Corona de puas de la fase 2 (hueso Spikes: escala 0 en la fase 1).
#
# Tres anillos de puas de varios tamanos. Cada pua tiene un cuello ancho hundido en la campana (la base), se
# estrecha y se curva un poco hacia arriba y hacia atras; la punta brilla (R 0,5).
# El tercer anillo queda por encima de phi 64: mas abajo la campana se contrae con el borde y la pua se despegaria.

import math
from mm_util import horiz, lerp, vadd, vsub, vmul, vnorm, vcross
from mm_shapes import tube
from mm_bell import surf, surf_normal

# (phi, cuantas, desfase en grados, largo, radio de la base, alternancia de tamanos)
SPIKE_RINGS = [(24.0, 9, 20.0, 1.75, 0.36, 0.25),
               (46.0, 12, 0.0, 1.35, 0.31, 0.35),
               (64.0, 10, 13.0, 0.85, 0.24, 0.3)]


def build_spikes(mb, res):
    sides = res["spike_sides"]
    full = res["spike_full"]
    for ri, (phi, count, off, length, rb, alt) in enumerate(SPIKE_RINGS):
        for k in range(count):
            th = off + 360.0 * k / count
            big = 1.0 if k % 2 == 0 else 1.0 - alt
            L = length * big * (1.0 + 0.06 * math.sin(k * 2.7 + ri))
            r0 = rb * (0.85 + 0.15 * big)
            base = surf(phi, th)
            nrm = surf_normal(phi, th)
            axis = vnorm(vadd(nrm, (0.0, 0.3, 0.0)))
            # curva: hacia arriba y un poco hacia el lado (cada anillo gira en un sentido)
            tang = horiz(th + 90.0)
            bend = vnorm(vadd((0.0, 1.0, 0.0), vmul(tang, 0.35 if ri % 2 == 0 else -0.35)))
            # (avance, radio): el primero va hundido; el segundo es el collar ancho de la base, sobre la campana
            if full:
                spec = [(-0.1, 1.0), (0.0, 1.4), (0.18, 0.75), (0.6, 0.4), (1.0, 0.0)]
            else:
                spec = [(-0.1, 1.0), (0.0, 1.3), (0.4, 0.5), (1.0, 0.0)]
            centers, radii = [], []
            for (a, rr) in spec:
                c = vadd(base, vmul(axis, a * L - (0.22 if a < 0.0 else 0.0)))
                c = vadd(c, vmul(bend, 0.22 * L * max(a, 0.0) ** 2))
                centers.append((max(a, 0.0), c))
                radii.append(r0 * rr)
            tube(mb, centers, radii, sides, (horiz(th)[0], 0.0, horiz(th)[2]),
                 lambda s: (0.5 * s, 0.3 * s), lambda s: {"Spikes": 1.0}, cap_start=False, tip=True)
