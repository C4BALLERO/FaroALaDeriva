# Faro a la Deriva - Faro realista (Blender). Linterna del haz y timón.
# Linterna (pivote = Linterna_Haz, en lo alto del tejado del piso que toque): tambor y plataforma de hierro con
# barandilla baja, sala de cristales de 8 caras con montantes y crucero de hierro, cornisa, cúpula pintada (acento) con
# nervios, ventilador y pararrayos. El pivote del haz (Haz_Pivote, 0,72 m) y la lente quedan dentro de los cristales; el
# crucero va a 0,98 m para no cortar el haz. Medidas parecidas a la linterna de BeamBuilder (radio 0,95 m, 1,7 m).
# Timón: rueda de madera de 8 radios con cabillas y cubo de hierro (pivote = Timon/Rueda, gira en su Z) y pedestal
# (bitácora) de madera sobre basa de piedra con el eje de hierro (pivote = Timon; la rueda está en (0; 1,15; 0,2)).

import math

from mathutils import Vector

import ent_faro_geo as G
from ent_faro import CRI, HIE, MAD, PIN, SIL

UP = G.UP

PLATE_Y0, PLATE_Y1, PLATE_A = 0.18, 0.23, 0.95
DRUM_A = 0.75
ROOM_A, ROOM_Y0, ROOM_Y1 = 0.6, 0.38, 1.12
CORNICE_A, CORNICE_Y1 = 0.68, 1.2
DOME = [(1.2, 0.66), (1.3, 0.63), (1.4, 0.53), (1.48, 0.38), (1.54, 0.2), (1.57, 0.07)]


def _oct_band(m, apothem, y0, y1, mat):
    G.side(m, apothem, 0.0, 360.0, lambda b: y0, lambda b: y1, mat, tile=1.0)


def linterna(m, lod):
    n = 8 if lod == 0 else 6
    # Tambor y plataforma
    _oct_band(m, DRUM_A, 0.0, PLATE_Y0, HIE)
    G.slab(m, PLATE_A, PLATE_Y0, PLATE_Y1, HIE, tile=1.0)
    G.ring(m, ROOM_A, DRUM_A, 0.0, 360.0, 0.0, HIE, up=True)
    # Pared baja de la sala y suelo
    _oct_band(m, ROOM_A + 0.02, PLATE_Y1, ROOM_Y0, HIE)
    G.ring(m, 0.0, ROOM_A + 0.02, 0.0, 360.0, ROOM_Y0, HIE, up=True)
    # Cristales (doble cara en el material) y montantes en las esquinas
    for i in range(8):
        c, nn, t, half = G.face_frame(i, ROOM_A - 0.005)
        u = half - 0.025
        G.quad(m, [c - t * u + UP * ROOM_Y0, c + t * u + UP * ROOM_Y0, c + t * u + UP * ROOM_Y1,
                   c - t * u + UP * ROOM_Y1], CRI, nn, uvs=[(0, 0), (1, 0), (1, 1), (0, 1)])
        corner = G.P(i * 45.0 + 22.5, ROOM_A, 0.0)
        G.box(m, corner + UP * ((ROOM_Y0 + ROOM_Y1) * 0.5), (0.045, ROOM_Y1 - ROOM_Y0, 0.045), HIE,
              yaw=i * 45.0 + 22.5, tile=0.5)
    # Marcos alto y bajo y crucero (a 0,98 m: el haz sale a 0,72 m)
    for y, r in ((ROOM_Y0 + 0.015, 0.016), (ROOM_Y1 - 0.015, 0.016)) + (((0.98, 0.01),) if lod == 0 else ()):
        pts = [G.P(i * 45.0 + 22.5, ROOM_A + 0.005, y) for i in range(9)]
        for a, b in zip(pts[:-1], pts[1:]):
            m.tube([a, b], [r, r], 4, HIE, u_rep=0.25, v_len=0.5)
    # Cornisa, cúpula pintada con nervios, ventilador y pararrayos
    _oct_band(m, CORNICE_A, ROOM_Y1, CORNICE_Y1, HIE)
    G.ring(m, ROOM_A, CORNICE_A, 0.0, 360.0, ROOM_Y1, HIE, up=False)
    G.ring(m, DOME[0][1], CORNICE_A, 0.0, 360.0, CORNICE_Y1, HIE, up=True)
    dome = DOME if lod == 0 else [DOME[0], DOME[2], DOME[4], DOME[5]]
    for (ya, aa), (yb, ab) in zip(dome[:-1], dome[1:]):
        for i in range(8):
            b0, b1 = i * 45.0 - 22.5, i * 45.0 + 22.5
            pts = [G.P(b0, aa, ya), G.P(b1, aa, ya), G.P(b1, ab, yb), G.P(b0, ab, yb)]
            mid = (pts[0] + pts[1] + pts[2] + pts[3]) * 0.25
            out = (mid - Vector((0.0, ya - 0.4, 0.0))).normalized()
            G.quad(m, pts, PIN, out, uvf=lambda p, nn: (math.atan2(p.x, p.z) / math.pi, p.y * 1.5))
    G.ring(m, 0.0, dome[-1][1], 0.0, 360.0, dome[-1][0], PIN, up=True)
    top = dome[-1][0]
    if lod == 0:
        for i in range(8):
            b = i * 45.0 + 22.5
            pts = [G.P(b, a + 0.01, y) for y, a in DOME]
            for a, c in zip(pts[:-1], pts[1:]):
                m.tube([a, c], [0.014, 0.014], 4, HIE, u_rep=0.25, v_len=0.5)
    G.sphere(m, Vector((0.0, top + 0.07, 0.0)), 0.08, n, HIE, rings=4 if lod == 0 else 3)
    G.cyl(m, Vector((0.0, top + 0.14, 0.0)), Vector((0.0, top + 0.42, 0.0)), 0.012, 4, HIE, caps=(False, True))
    # Pedestal de la lente
    G.cyl(m, Vector((0.0, ROOM_Y0, 0.0)), Vector((0.0, 0.5, 0.0)), 0.1, n, HIE, caps=(False, True), r_end=0.08)
    # Barandilla baja de la plataforma (por debajo del haz)
    G.oct_railing(m, PLATE_A - 0.04, 0.0, 360.0, lambda b: PLATE_Y1, lambda b: PLATE_Y1 + 0.3, HIE,
                  spacing=0.36 if lod == 0 else 0.8, lod=lod, post=0.022, rail_r=0.012)


# ---------- Timón ----------

WHEEL_R, RIM_T, HANDLE_R = 0.42, 0.03, 0.62


def rueda(m, lod):
    segs = 24 if lod == 0 else 12
    nt = 6 if lod == 0 else 4
    # Aro (toro abierto en la costura)
    pts = [Vector((math.sin(2 * math.pi * k / segs) * WHEEL_R, math.cos(2 * math.pi * k / segs) * WHEEL_R, 0.0))
           for k in range(segs + 1)]
    m.tube(pts, [RIM_T] * len(pts), nt, MAD, u_rep=0.25, v_len=0.6)
    for k in range(8):
        a = math.radians(k * 45.0)
        d = Vector((math.sin(a), math.cos(a), 0.0))
        # Radio del cubo al aro y cabilla torneada por fuera
        m.tube([d * 0.06, d * WHEEL_R], [0.02, 0.016], nt, MAD, u_rep=0.25, v_len=0.6)
        if lod == 0:
            m.tube([d * (WHEEL_R + RIM_T), d * 0.5, d * 0.56, d * HANDLE_R],
                   [0.018, 0.026, 0.022, 0.012], nt, MAD, u_rep=0.25, v_len=0.6)
        else:
            m.tube([d * (WHEEL_R + RIM_T), d * HANDLE_R], [0.02, 0.014], nt, MAD, u_rep=0.25, v_len=0.6)
    # Cubo de hierro (eje en Z)
    G.cyl(m, Vector((0.0, 0.0, -0.07)), Vector((0.0, 0.0, 0.07)), 0.075, 10 if lod == 0 else 6, HIE)
    if lod == 0:
        G.cyl(m, Vector((0.0, 0.0, 0.07)), Vector((0.0, 0.0, 0.1)), 0.035, 8, HIE)


def pedestal(m, lod):
    n = 8 if lod == 0 else 6
    G.box(m, Vector((0.0, 0.06, 0.0)), (0.5, 0.12, 0.5), SIL, tile=1.2)
    G.cyl(m, Vector((0.0, 0.12, 0.0)), Vector((0.0, 1.02, 0.0)), 0.17, n, MAD, caps=(False, True), r_end=0.12,
          u_rep=0.5, v_len=1.0)
    G.box(m, Vector((0.0, 1.05, 0.0)), (0.22, 0.06, 0.22), HIE, tile=0.5)
    G.box(m, Vector((0.0, 1.1, 0.02)), (0.07, 0.1, 0.07), HIE, tile=0.5)
    # Eje hasta la rueda (Rueda en z = 0,2)
    G.cyl(m, Vector((0.0, 1.15, -0.03)), Vector((0.0, 1.15, 0.13)), 0.03, n, HIE)
    if lod == 0:
        # Aros de hierro de la bitácora
        for y in (0.3, 0.95):
            r = 0.17 + (0.12 - 0.17) * (y - 0.12) / 0.9 + 0.008
            G.cyl(m, Vector((0.0, y - 0.02, 0.0)), Vector((0.0, y + 0.02, 0.0)), r, n, HIE, caps=(False, False))
