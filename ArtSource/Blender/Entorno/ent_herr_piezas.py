# Faro a la Deriva - Herramientas realistas (Blender): hacha, pico y red de pesca (nivel madera; las de metal usan los
# mismos prefabs). Hechas a mano por náufragos: mango tallado con pomo, cabeza atada con cuerda.
#   Hacha (~0,68 m): cabeza de sílex en cuña que atraviesa el mango en z 0,465; filo hacia -Y hasta y -0,155
#                    (Tip del prefab en (0; -0,13; 0,46)). Ligaduras encima y debajo de la cabeza y cabos cruzados.
#   Pico (~0,73 m): cabeza de hierro forjado curvada hacia el mango en z 0,52: punta larga a -Y (y -0,255), corta en
#                   cincel a +Y (y 0,16). Tip en (0; -0,22; 0,52).
#   Red (~0,92 m): aro de rama doblada (radio 0,17 m, centro z 0,73) cuyos extremos bajan junto al mango atados con
#                  cuerda; bolsa de red (alfa) que cuelga hasta y -0,215. Tip en (0; -0,10; 0,72).
# Azar con random.Random(semilla): mismo resultado en cada ejecución.

import math
import random

from mathutils import Vector

import ent_herr_geo as G
from ent_herr import CUE, HIE, MAD, PIE, RED

v3 = G.v3


def handle(m, top, r, rng, mat=MAD, nrad=10, swell=None, bend=0.006):
    """Mango tallado a lo largo de +Z: pomo en z -0,13, puño (z -0,09 a 0,09) y caña hasta 'top'. swell = (z, extra)
    engrosa la caña bajo la cabeza. Algo ovalado (más alto en Y, el sentido del golpe) y un poco curvo hacia -Y."""
    prof = [(-0.132, r * 0.55), (-0.128, r * 1.15), (-0.118, r * 1.3), (-0.106, r * 1.25), (-0.094, r * 1.0),
            (-0.06, r * 1.0), (0.0, r * 1.02), (0.08, r * 0.98), (0.2, r * 0.94), (0.32, r * 0.92)]
    if swell:
        zs, extra = swell
        prof += [(zs - 0.08, r * 0.95), (zs - 0.03, r * (1.0 + extra)), (zs + 0.03, r * (1.0 + extra))]
    prof += [(top - 0.02, r * 0.92), (top - 0.006, r * 0.75), (top, r * 0.35)]
    prof = sorted(prof)
    length = top + 0.132

    def curve(z):
        t = (z + 0.132) / length
        return 0.0, -bend * math.sin(math.pi * t)

    n = len(prof)
    jit = G.rand_jitter(rng, r * 0.05, True, n)
    return G.along_z(prof, nrad, mat, m, squash=(0.95, 1.05), bend=curve, u_rep=1, v_len=0.35, jitter=jit)


def cross_lash(m, z0, z1, x, y0, y1, bulge, r=0.0045):
    """Dos cabos cruzados en X sobre una cara (x = ±) de la cabeza, de la ligadura de abajo a la de arriba."""
    for ya, yb in ((y0, y1), (y1, y0)):
        pts = []
        for k in range(5):
            t = k / 4.0
            sx = x + math.copysign(bulge * math.sin(math.pi * t), x)
            pts.append(v3(sx, ya + (yb - ya) * t, z0 + (z1 - z0) * t))
        G.rope(m, pts, r, CUE, nrad=5)


# ---------- Hacha ----------

def hacha(m):
    rng = random.Random(5101)
    handle(m, 0.548, 0.0205, rng, swell=(0.465, 0.08))
    # Cabeza de sílex: secciones a lo largo de -Y (de la nuca al filo); eje a = X (grueso), eje b = Z (ancho)
    zc = 0.465
    sec = [(0.066, 0.010, 0.016), (0.060, 0.022, 0.028), (0.045, 0.028, 0.036), (0.02, 0.030, 0.040),
           (-0.01, 0.028, 0.043), (-0.045, 0.023, 0.048), (-0.08, 0.016, 0.055), (-0.115, 0.009, 0.062),
           (-0.143, 0.0035, 0.067), (-0.154, 0.0012, 0.064)]
    st = []
    for y, ra, rb in sec:
        drift = 0.004 * math.sin((0.066 - y) * 18.0)         # cuña algo torcida (tallada a mano)
        st.append((v3(0.0, y, zc + drift), G.X, G.Z, ra, rb))
    jit = G.rand_jitter(rng, 0.0018, True, len(st))
    G.loft(m, st, 12, PIE, u_rep=1, v_len=0.2, sharp=(3, 9), shape=G.ellipse(2.4), jitter=jit, cap_tile=0.08)
    # Ligaduras: vueltas en el mango encima y debajo de la cabeza y cabos cruzados por las dos caras
    G.wrap(m, 0.384, 0.424, 0.0215, 0.0045, CUE, turns=4)
    G.wrap(m, 0.508, 0.536, 0.0205, 0.0045, CUE, turns=3)
    for side in (-1.0, 1.0):
        cross_lash(m, 0.42, 0.512, side * 0.031, -0.012, 0.042, 0.004)


# ---------- Pico ----------

def pico(m):
    rng = random.Random(5202)
    handle(m, 0.598, 0.0205, rng, swell=(0.52, 0.08))
    # Cabeza de hierro: polilínea de la punta corta (+Y) a la larga (-Y), curvada hacia el mango (z baja en los extremos)
    path = [(0.163, 0.503), (0.15, 0.506), (0.11, 0.512), (0.06, 0.518), (0.025, 0.52), (0.0, 0.52), (-0.025, 0.52),
            (-0.07, 0.517), (-0.12, 0.509), (-0.17, 0.497), (-0.215, 0.483), (-0.245, 0.473), (-0.258, 0.469)]
    # (grueso en X, ancho a lo largo del mango): cincel ancho y plano arriba, ojo grueso, punta en diamante abajo
    sec = [(0.017, 0.0015), (0.019, 0.004), (0.017, 0.009), (0.016, 0.014), (0.022, 0.021), (0.023, 0.022),
           (0.022, 0.021), (0.015, 0.014), (0.012, 0.011), (0.009, 0.008), (0.006, 0.005), (0.003, 0.0025),
           (0.0006, 0.0005)]
    pts = [v3(0.0, y, z) for y, z in path]
    G.along_path(pts, sec, 8, HIE, m, up=G.Z, u_rep=1, v_len=0.2, shape=G.ellipse(3.2), phase=math.pi / 8,
                 caps=(True, False), cap_tile=0.06)
    # Cuña de hierro clavada en lo alto del mango (sujeta la cabeza)
    G.loft(m, [(v3(0.0, 0.0, 0.592), G.X, G.Y, 0.0035, 0.016), (v3(0.0, 0.0, 0.602), G.X, G.Y, 0.003, 0.014)],
           4, HIE, phase=math.pi / 4, shape=G.ellipse(8.0), cap_tile=0.05)
    G.wrap(m, 0.44, 0.48, 0.021, 0.0045, CUE, turns=4)
    G.wrap(m, 0.558, 0.585, 0.0205, 0.0045, CUE, turns=3)
    for side in (-1.0, 1.0):
        cross_lash(m, 0.476, 0.562, side * 0.025, -0.022, 0.022, 0.005)


# ---------- Red de pesca ----------

HOOP_C, HOOP_R, HOOP_T = 0.73, 0.17, 0.0105


def red(m):
    rng = random.Random(5303)
    handle(m, 0.585, 0.0175, rng)
    # Aro: rama doblada. Los extremos bajan pegados al mango (x = ±0,026) y se atan entre z 0,47 y 0,56
    pts = []
    gap = math.asin(0.026 / HOOP_R)
    pts.append(v3(0.026, 0.0, 0.45))
    pts.append(v3(0.026, 0.0, 0.5))
    steps = 26
    for k in range(steps + 1):
        a = gap + (2.0 * math.pi - 2.0 * gap) * k / steps
        wob = 0.004 * math.sin(a * 3.0 + 0.7)
        pts.append(v3(math.sin(a) * (HOOP_R + wob), 0.003 * math.sin(a * 5.0), HOOP_C - math.cos(a) * (HOOP_R + wob)))
    pts.append(v3(-0.026, 0.0, 0.5))
    pts.append(v3(-0.026, 0.0, 0.45))
    radii = [HOOP_T * (0.8 if i in (0, len(pts) - 1) else (1.0 + 0.08 * math.sin(i * 1.7))) for i in range(len(pts))]
    rings = m.tube(pts, radii, 6, MAD, u_rep=1.0, v_len=0.35)
    m.cap(rings[0], pts[0], (pts[0] - pts[1]).normalized(), MAD)
    m.cap(rings[-1], pts[-1], (pts[-1] - pts[-2]).normalized(), MAD)
    # Ligadura oval que abraza el mango y los dos extremos del aro
    G.wrap(m, 0.46, 0.56, 0.039, 0.0045, CUE, rb=0.0215, turns=8, nrad=12)
    # Bolsa de red: anillos que bajan desde el aro (cara doble y recorte alfa en el material)
    levels = [(0.0, 0.163), (-0.05, 0.155), (-0.1, 0.135), (-0.145, 0.105), (-0.182, 0.068), (-0.205, 0.032),
              (-0.214, 0.004)]
    st = []
    for i, (y, r) in enumerate(levels):
        sway = 0.006 * math.sin(i * 1.3)
        st.append((v3(sway, y, HOOP_C + sway * 0.5), G.X, G.Z, r, r * 0.97))
    jit = G.rand_jitter(rng, 0.004, True, len(st))
    circ = 2.0 * math.pi * 0.163
    G.loft(m, st, 20, RED, u_rep=max(1, int(round(circ / 0.21))), v_len=0.21, caps=(False, True), jitter=jit,
           cap_tile=0.21)
