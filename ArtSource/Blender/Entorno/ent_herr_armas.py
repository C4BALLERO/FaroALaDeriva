# Faro a la Deriva - Armas realistas en mano (Blender): remo-garrote, arpón, espada de faro y linterna.
#   Remo-garrote (~1,1 m, z -0,175 a 0,93): remo de bote gastado; pala ancha en X y plana en Y (golpea de plano),
#                 puño forrado de cuerda y una ligadura de arreglo en la caña. Tip en (0; 0; 0,82).
#   Arpón (~1,93 m, z -0,60 a 1,33): asta de madera, regatón con lazo de cuerda (para el cabo), puño de cuerda y
#                 punta de sílex en hoja con dos aletas, atada en la horquilla del asta (receta: Madera + Piedra).
#                 Tip en (0; 0; 1,18).
#   Espada de faro (~1,06 m, z -0,137 a 0,925): alfanje forjado en el Taller con chatarra (receta: Metal + Madera +
#                 Fibra): hoja de un filo algo curva, filo a -Y como el hacha (el golpe baja hacia -Y), guarda oval y
#                 pomo de latón, puño de cuerda. Sin emisión: el brillo es solo del faro. Tip en (0; 0; 0,92).
#   Linterna (~0,27 m, z -0,066 a 0,207): linterna sorda de latón (cuerpo con chimenea arriba), puño de cuerda y lente
#                 de cristal bombeada al frente (+Z). El hijo Tip (0; 0; 0,21) queda justo delante de la lente: de ahí
#                 salen el foco y el cono (PlayerLightWeaponVisual).

import math
import random

import ent_herr_geo as G
from ent_herr import CRI, CUE, HIE, LAT, MAD, PIE, VIE

v3 = G.v3


# ---------- Remo-garrote ----------

def remo(m):
    rng = random.Random(6101)
    # (z, medio ancho en X, medio grueso en Y): pomo, caña, cuello y pala con canto fino
    prof = [(-0.176, 0.016, 0.016), (-0.172, 0.031, 0.031), (-0.158, 0.036, 0.036), (-0.142, 0.034, 0.034),
            (-0.128, 0.027, 0.027), (-0.11, 0.025, 0.025), (0.12, 0.0245, 0.0245), (0.3, 0.024, 0.024),
            (0.5, 0.0235, 0.0235), (0.555, 0.026, 0.022), (0.6, 0.05, 0.019), (0.645, 0.088, 0.016),
            (0.7, 0.1, 0.0145), (0.78, 0.104, 0.0135), (0.85, 0.102, 0.0125), (0.89, 0.088, 0.0115),
            (0.912, 0.064, 0.01), (0.926, 0.034, 0.008), (0.931, 0.004, 0.004)]
    n = len(prof)
    base = G.rand_jitter(rng, 0.0012, True, n)
    nicks = {(13, 0): -0.006, (15, 8): -0.005, (12, 8): -0.003}      # mellas en el canto de la pala

    def jit(i, j):
        d = base(i, j)
        if (i, j) in nicks:
            d = d + G.X * (nicks[(i, j)] * (1 if j == 0 else -1))
        return d

    G.along_z(prof, 16, VIE, m, u_rep=2, v_len=0.4, shape=G.ellipse(1.7), sharp=(0, 8), jitter=jit)
    G.wrap(m, -0.112, 0.118, 0.0245, 0.0042, CUE, turns=26, nrad=8)
    G.wrap(m, 0.46, 0.505, 0.0235, 0.004, CUE, turns=5, nrad=10)


# ---------- Arpón ----------

def arpon(m):
    rng = random.Random(6202)
    prof = [(-0.602, 0.010), (-0.597, 0.017), (-0.585, 0.021), (-0.5, 0.022), (-0.2, 0.0225), (0.2, 0.0215),
            (0.6, 0.02), (0.9, 0.019), (0.985, 0.0185), (1.02, 0.017), (1.028, 0.012)]
    jit = G.rand_jitter(rng, 0.0009, True, len(prof))
    G.along_z(prof, 10, MAD, m, u_rep=1, v_len=0.45, jitter=jit,
              bend=lambda z: (0.004 * math.sin(math.pi * (z + 0.6) / 1.63), 0.0))
    # Regatón: ligadura y lazo para atar el cabo
    G.wrap(m, -0.565, -0.535, 0.022, 0.0042, CUE, turns=3, nrad=10)
    loop = []
    for k in range(13):
        a = 2.0 * math.pi * k / 12
        loop.append(v3(0.0, -0.026 - 0.022 * (1.0 - math.cos(a)), -0.55 + 0.024 * math.sin(a)))
    G.rope(m, loop, 0.004, CUE, nrad=5, caps=False)
    # Puño
    G.wrap(m, -0.12, 0.14, 0.0222, 0.0045, CUE, turns=24, nrad=8)
    # Punta de sílex: hoja plana (ancha en X, fina en Y) con aristas vivas a los lados; la espiga entra en el asta
    tip = [(0.995, 0.010, 0.006), (1.03, 0.02, 0.0085), (1.06, 0.034, 0.0095), (1.09, 0.037, 0.01),
           (1.13, 0.033, 0.0095), (1.18, 0.026, 0.0085), (1.23, 0.018, 0.007), (1.28, 0.009, 0.0045),
           (1.315, 0.0035, 0.002), (1.332, 0.0004, 0.0004)]
    tj = G.rand_jitter(rng, 0.0009, True, len(tip))
    G.along_z(tip, 10, PIE, m, u_rep=1, v_len=0.15, shape=G.ellipse(1.6), sharp=(0, 5), jitter=tj, caps=(True, False),
              cap_tile=0.05)
    # Aletas (lengüetas hacia atrás) a los dos lados
    for s in (-1.0, 1.0):
        pts = [v3(s * 0.026, 0.0, 1.08), v3(s * 0.045, 0.0, 1.055), v3(s * 0.058, 0.0, 1.032), v3(s * 0.062, 0.0, 1.022)]
        sec = [(0.012, 0.0065), (0.008, 0.0045), (0.004, 0.0025), (0.0004, 0.0004)]
        G.along_path(pts, sec, 6, PIE, m, up=G.Y, u_rep=1, v_len=0.1, shape=G.ellipse(1.6), caps=(True, False),
                     cap_tile=0.05)
    # Ligadura de la horquilla
    G.wrap(m, 0.95, 1.025, 0.0205, 0.0045, CUE, turns=7, nrad=10, rb=0.0195)


# ---------- Espada de faro ----------

def espada(m):
    rng = random.Random(6303)
    # Pomo de latón (bola achatada) y guarda oval de latón (más larga en Y: el filo)
    G.along_z([(-0.138, 0.008), (-0.136, 0.018), (-0.13, 0.025), (-0.12, 0.026), (-0.11, 0.021), (-0.102, 0.013),
               (-0.098, 0.011)], 14, LAT, m, u_rep=1, v_len=0.1, cap_tile=0.06)
    G.wrap(m, -0.1, 0.098, 0.016, 0.004, CUE, rb=0.019, turns=20, nrad=8)
    G.along_z([(0.097, 0.024, 0.040), (0.1, 0.031, 0.053), (0.104, 0.034, 0.057), (0.116, 0.034, 0.057),
               (0.12, 0.031, 0.053), (0.123, 0.024, 0.040)], 18, LAT, m, u_rep=1, v_len=0.1, cap_tile=0.15)
    # Virola de latón entre la guarda y la hoja
    G.along_z([(0.122, 0.009, 0.024), (0.136, 0.008, 0.023)], 10, LAT, m, u_rep=1, v_len=0.1, shape=G.ellipse(3.0),
              cap_tile=0.06)
    # Hoja de hierro: lomo a +Y, filo a -Y, se curva un poco hacia el lomo; la punta (z 0,8-0,925) baja el lomo
    st = []
    zs = [0.13, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.78, 0.83, 0.87, 0.9, 0.915, 0.925]
    for z in zs:
        t = (z - 0.13) / 0.795
        o = 0.022 * t * t
        w = 0.0215 - 0.004 * t
        spine, edge = o + w, o - w
        if z > 0.78:
            k = (z - 0.78) / 0.145
            tip_y = 0.022 * 1.0 - 0.012
            spine = spine + (tip_y - spine) * (k ** 1.6)
            edge = edge + (tip_y - edge) * (k ** 0.8)
        half = max(0.0004, (spine - edge) * 0.5)
        thick = 0.0034 - 0.0018 * t
        st.append((v3(0.0, (spine + edge) * 0.5, z), G.X, G.Y, thick, half))
    G.loft(m, st, 12, HIE, u_rep=1, v_len=0.3, shape=G.blade(3.0, 0.1), sharp=(9,), caps=(True, False),
           jitter=G.rand_jitter(rng, 0.0003, True, len(st)), cap_tile=0.06)


# ---------- Linterna ----------

def linterna(m):
    # Puño: contera y virolas de latón y cuerda apretada
    G.along_z([(-0.067, 0.010), (-0.065, 0.019), (-0.058, 0.023), (-0.05, 0.023), (-0.046, 0.021)], 14, LAT, m,
              u_rep=1, v_len=0.1, cap_tile=0.06)
    G.wrap(m, -0.047, 0.05, 0.019, 0.0038, CUE, turns=12, nrad=12)
    # Cuerpo de latón: virola, cuello, depósito con molduras, aro de la lente y reflector (tapa del frente)
    G.along_z([(0.048, 0.021), (0.052, 0.023), (0.062, 0.023), (0.066, 0.02), (0.078, 0.022), (0.084, 0.034),
               (0.09, 0.043), (0.094, 0.046), (0.1, 0.046), (0.104, 0.044), (0.158, 0.044), (0.162, 0.047),
               (0.17, 0.047), (0.174, 0.045), (0.178, 0.05), (0.195, 0.05), (0.198, 0.047)], 18, LAT, m, u_rep=1, v_len=0.2, caps=(True, True), cap_tile=0.1)
    # Chimenea con sombrerete (arriba, +Y)
    zc = 0.13
    ch = [(0.03, 0.013), (0.052, 0.013), (0.074, 0.012), (0.077, 0.018), (0.084, 0.019), (0.09, 0.013),
          (0.094, 0.006), (0.095, 0.002)]
    G.loft(m, [(v3(0.0, y, zc), G.X, G.Z, r, r) for y, r in ch], 12, LAT, u_rep=1, v_len=0.1, caps=(True, False),
           cap_tile=0.05)
    # Lente bombeada (cristal del faro: transparente, sin textura)
    G.along_z([(0.195, 0.0405), (0.199, 0.039), (0.202, 0.034), (0.2045, 0.026), (0.2062, 0.014), (0.2068, 0.0005)],
              18, CRI, m, u_rep=1, v_len=0.1, caps=(False, False))
