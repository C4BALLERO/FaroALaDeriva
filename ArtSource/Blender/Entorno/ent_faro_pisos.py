# Faro a la Deriva - Faro realista (Blender). Pisos construibles: piso 2 (Taller) y piso 3 (Timón), terminados.
# Escaleras helicoidales de peldaños de sillería (la huella queda a ±10 cm de la rampa del collider de FloorsBuilder),
# galería y cubierta de tablones con viguetas, barandillas de hierro donde FloorsBuilder pone las suyas, puntales de
# madera y columnas encaladas con zócalo de sillería. El remate del piso 2 (franja y tejado) va aparte: se apaga cuando
# se construye el piso 3 (LighthouseFloorLevel.replaces).

import math

from mathutils import Vector

import ent_faro as F
import ent_faro_geo as G
from ent_faro import HIE, MAD, PIN, SIL, ENC

UP = G.UP
STONE_TILE = 2.4


def _corbels(m, apothem, depth, y0, y1, per_face, w=0.07):
    for i in range(8):
        for u in per_face:
            def fp(a, uu, y, i=i):
                c, n, t, _ = G.face_frame(i, 0.0)
                return n * a + t * uu + UP * y
            pts = [fp(apothem, u - w, y0), fp(apothem + depth * 0.25, u - w, y0), fp(apothem + depth * 0.25, u + w, y0),
                   fp(apothem, u + w, y0), fp(apothem, u - w, y1), fp(apothem + depth, u - w, y1),
                   fp(apothem + depth, u + w, y1), fp(apothem, u + w, y1)]
            G.hexa(m, pts, SIL, skip=("top",))


def _column(m, apothem, y0, y1, plinth_h, slits=(), lod=0):
    """Columna encalada con zócalo de sillería; 'slits' = caras con una aspillera ciega (contraventana de madera)."""
    G.wall_band(m, apothem + 0.04, y0, y0 + plinth_h, SIL, tile_u=STONE_TILE, tile_v=STONE_TILE)
    G.ring(m, apothem, apothem + 0.04, 0.0, 360.0, y0 + plinth_h, SIL, up=True)
    face = 2.0 * apothem * math.tan(math.radians(22.5))
    hole = (-0.15, 0.15, y0 + 1.2, y0 + 2.0)
    holes = {i: [hole] for i in slits} if lod == 0 else {}
    G.wall_band(m, apothem, y0 + plinth_h, y1, ENC, holes=holes, v0=y0, v1=y1, tile_u=face)
    if lod > 0:
        return
    for i in slits:
        back = apothem - 0.18
        G.reveal(m, i, back, apothem, *hole, SIL)
        c, n, t, _ = G.face_frame(i, back)
        G.quad(m, [c + t * hole[0] + UP * hole[2], c + t * hole[1] + UP * hole[2], c + t * hole[1] + UP * hole[3],
                   c + t * hole[0] + UP * hole[3]], MAD, n,
               uvs=[(0.1, 0.0), (0.25, 0.0), (0.25, 0.4), (0.1, 0.4)])
        G.box(m, n * (apothem + 0.03) + UP * (hole[2] - 0.04), (0.42, 0.08, 0.12), SIL,
              axes=(t, UP, n))


def _remate(m, apothem, band_y0, top, roof_apothem, roof_t, per_face, lod):
    """Franja pintada, ménsulas y losa de piedra de lo alto de una columna."""
    face = 2.0 * apothem * math.tan(math.radians(22.5))
    G.wall_band(m, apothem + 0.04, band_y0, top, PIN, tile_u=face, tile_v=1.0)
    G.ring(m, apothem, apothem + 0.04, 0.0, 360.0, band_y0, PIN, up=False)
    G.slab(m, roof_apothem, top, top + roof_t, SIL, bottom=False, tile=STONE_TILE)
    G.ring(m, apothem + 0.04, roof_apothem, 0.0, 360.0, top, SIL, up=False)
    if lod == 0:
        _corbels(m, apothem + 0.04, roof_apothem - apothem - 0.08, band_y0 + 0.03, top, per_face)


def _floor_ring(m, a_in, a_out, b0, b1, y0, y1, outer=True):
    """Suelo de tablones (arriba y abajo) con canto exterior."""
    G.ring(m, a_in, a_out, b0, b1, y1, MAD, up=True)
    G.ring(m, a_in, a_out, b0, b1, y0, MAD, up=False)
    if outer:
        G.side(m, a_out, b0, b1, lambda b: y0, lambda b: y1, MAD)


def _joists(m, bearings, a0_fn, a1, y):
    for b in bearings:
        a = G.P(b, a0_fn(b), y - 0.08)
        c = G.P(b, a1, y - 0.08)
        G.beam(m, a, c, 0.09, 0.16, MAD)


def _strut(m, b, a0, y0, a1, y1):
    G.beam(m, G.P(b, a0, y0), G.P(b, a1, y1), 0.14, 0.14, MAD)


# ---------- Piso 2 ----------

def piso2(m, lod):
    # Escalera de peldaños pegada a la torre, de la cubierta (1,2) a la galería (5,1)
    G.stairs(m, F.TOWER_APOTHEM, F.RAMP_OUTER, F.RAMP_START, F.RAMP_END, F.DECK_TOP, F.ramp_top, SIL, lod=lod)
    steps = G.step_fn(F.RAMP_START, F.RAMP_END, F.ramp_top, F.DECK_TOP)
    foot = steps if lod == 0 else F.ramp_top
    G.oct_railing(m, F.RAMP_OUTER - F.RAMP_RAIL_T * 0.5, F.RAMP_RAIL_START, F.RAMP_END, foot,
                  lambda b: F.ramp_top(b) + F.RAIL_HEIGHT, HIE, spacing=1.0 if lod == 0 else 2.5, lod=lod)
    # Galería de tablones: de lo alto de la escalera, dando la vuelta, hasta el hueco
    g0, g1 = F.RAMP_END, F.GAP_START + 360.0
    y0, y1 = F.FLOOR2 - F.GALLERY_THICK, F.FLOOR2
    _floor_ring(m, F.ROOF_APOTHEM, F.GALLERY_APOTHEM, g0, g1, y0, y1)
    G.radial_cap(m, g0, F.ROOF_APOTHEM, F.GALLERY_APOTHEM, y0, y1, MAD, -1)
    G.radial_cap(m, g1, F.ROOF_APOTHEM, F.GALLERY_APOTHEM, y0, y1, MAD, 1)
    # Barandillas: borde de la galería, borde del hueco (260°) y salida de la escalera (345°)
    sp = 1.1 if lod == 0 else 2.6
    G.oct_railing(m, F.GALLERY_APOTHEM - F.RAIL_T * 0.5, g0, g1, lambda b: y1, lambda b: y1 + F.RAIL_HEIGHT, HIE,
                  spacing=sp, lod=lod)
    off = G.T(F.GAP_START) * (-F.RAIL_T * 0.5)
    G.railing(m, [G.P(F.GAP_START, F.ROOF_APOTHEM, y1) + off, G.P(F.GAP_START, F.GALLERY_APOTHEM - 0.06, y1) + off],
              F.RAIL_HEIGHT, HIE, spacing=sp, lod=lod)
    off = G.T(F.RAMP_END) * (F.RAIL_T * 0.5)
    G.railing(m, [G.P(F.RAMP_END, F.RAMP_OUTER, y1) + off, G.P(F.RAMP_END, F.GALLERY_APOTHEM - 0.06, y1) + off],
              F.RAIL_HEIGHT, HIE, spacing=sp, lod=lod)
    # Puntales bajo la galería (las mismas esquinas que FloorsBuilder) y viguetas
    for b in (22.5, 67.5, 112.5, 157.5, 202.5):
        _strut(m, b, F.TOWER_APOTHEM, y0 - 1.0, F.GALLERY_APOTHEM - 0.25, y0)
    if lod == 0:
        _joists(m, [360.0 + 22.5 * k for k in range(12)], lambda b: F.ROOF_APOTHEM, F.GALLERY_APOTHEM - 0.08, y0)
    # Columna que sube la linterna: zócalo de sillería y fuste encalado hasta la cubierta del piso 3 (8,1 m)
    _column(m, F.COLUMN2_APOTHEM, F.FLOOR2, F.COLUMN2_TOP, 0.35, slits=(0, 2), lod=lod)


def remate2(m, lod):
    """Franja y tejado del piso 2 (se apagan con el piso 3)."""
    _remate(m, F.COLUMN2_APOTHEM, F.COLUMN2_TOP - 0.3, F.COLUMN2_TOP, F.ROOF2_APOTHEM, F.ROOF2_TOP - F.COLUMN2_TOP,
            (-0.3, 0.3), lod)


# ---------- Piso 3 ----------

def piso3(m, lod):
    G.stairs(m, F.COLUMN2_APOTHEM, F.STAIR3_OUTER, F.STAIR3_START, F.STAIR3_END, F.FLOOR2, F.stair3_top, SIL, lod=lod)
    steps = G.step_fn(F.STAIR3_START, F.STAIR3_END, F.stair3_top, F.FLOOR2)
    foot = steps if lod == 0 else F.stair3_top
    G.oct_railing(m, F.STAIR3_OUTER - F.RAMP_RAIL_T * 0.5, F.STAIR3_RAIL_START, F.STAIR3_END, foot,
                  lambda b: F.stair3_top(b) + F.RAIL_HEIGHT, HIE, spacing=1.0 if lod == 0 else 2.5, lod=lod)
    # Cubierta de tablones con el hueco de la escalera (222° a 345°, de la apotema 1,6 a 2,6)
    y0, y1 = F.FLOOR3 - 0.3, F.FLOOR3
    G.ring(m, F.PILLAR3_APOTHEM - 0.05, F.COLUMN2_APOTHEM, 0.0, 360.0, y1, MAD, up=True)
    _floor_ring(m, F.COLUMN2_APOTHEM, F.STAIR3_OUTER, F.STAIR3_END, F.HOLE3_START + 360.0, y0, y1, outer=False)
    _floor_ring(m, F.STAIR3_OUTER, F.DECK3_APOTHEM, 0.0, 360.0, y0, y1)
    G.side(m, F.STAIR3_OUTER, F.HOLE3_START, F.STAIR3_END, lambda b: y0, lambda b: y1, MAD, inward=True)
    G.side(m, F.COLUMN2_APOTHEM, F.HOLE3_START, F.STAIR3_END, lambda b: y0, lambda b: y1, MAD)
    G.radial_cap(m, F.HOLE3_START, F.COLUMN2_APOTHEM, F.STAIR3_OUTER, y0, y1, MAD, 1)
    G.radial_cap(m, F.STAIR3_END, F.COLUMN2_APOTHEM, F.STAIR3_OUTER, y0, y1, MAD, -1)
    sp = 1.1 if lod == 0 else 2.6
    G.oct_railing(m, F.DECK3_APOTHEM - F.RAIL_T * 0.5, 0.0, 360.0, lambda b: y1, lambda b: y1 + F.RAIL_HEIGHT, HIE,
                  spacing=sp, lod=lod)
    off = G.T(F.HOLE3_START) * (-F.RAIL_T * 0.5)
    G.railing(m, [G.P(F.HOLE3_START, F.COLUMN2_APOTHEM, y1) + off, G.P(F.HOLE3_START, F.STAIR3_OUTER, y1) + off],
              F.RAIL_HEIGHT, HIE, spacing=sp, lod=lod)
    for b in (22.5, 67.5, 112.5, 157.5):
        _strut(m, b, F.COLUMN2_APOTHEM, y0 - 1.0, F.DECK3_APOTHEM - 0.25, y0)
    if lod == 0:
        hole = lambda b: F.HOLE3_START - 6.0 <= b <= F.STAIR3_END + 6.0
        _joists(m, [22.5 * k for k in range(16)],
                lambda b: (F.STAIR3_OUTER if hole(b) else F.COLUMN2_APOTHEM) + 0.04, F.DECK3_APOTHEM - 0.08, y0)
    # Columna de la linterna, franja y tejado (AnclaLinterna a 10,7 m)
    _column(m, F.PILLAR3_APOTHEM, F.FLOOR3, F.PILLAR3_TOP, 0.25, lod=lod)
    _remate(m, F.PILLAR3_APOTHEM, F.PILLAR3_TOP - 0.3, F.PILLAR3_TOP, F.ROOF3_APOTHEM, F.ROOF3_TOP - F.PILLAR3_TOP,
            (0.0,), lod)
