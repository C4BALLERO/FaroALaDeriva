# Faro a la Deriva - Faro realista (Blender). Piso 1 (Base) y obra de construcción de los pisos.
# Base: casco octogonal de sillería con cordón, cubierta de tablones con brocal de piedra, barandilla de hierro con el
# hueco de la rampa, rampa de tablones con listones, torre del piso 1 (zócalo de sillería, fuste encalado, puerta con
# marco de piedra y hojas abiertas hacia dentro, cuatro ventanas con contraventanas, franja pintada, ménsulas, losa de
# piedra y techo de madera por dentro) y un bolardo junto al amarre del bote. Las superficies que pisan los jugadores
# coinciden con los colliders de LighthouseBuilder (cubierta a 1,2 m, rampa, losa a 5,1 m).

import math

from mathutils import Vector

import ent_faro as F
import ent_faro_geo as G
from ent_faro import HIE, MAD, PIN, SIL, ENC

UP = G.UP
DOOR = (-F.DOOR_W * 0.5, F.DOOR_W * 0.5, F.DECK_TOP, F.DECK_TOP + F.DOOR_H)
WIN_FACES = (0, 2, 3, 5)          # sin ventana: 1 (lámpara de aceite), 4 (puerta), 6 y 7 (escalera del piso 2)
WIN = (-0.31, 0.31, 2.75, 3.7)
PLINTH_TOP, PLINTH_APOTHEM = 1.95, 2.66
INNER = F.TOWER_APOTHEM - F.WALL_THICK    # 2,3
BAND_APOTHEM = 2.64
STONE_TILE = 2.4                  # sillares de unos 60 x 30 cm


def _fp(i, a, u, y):
    """Punto de la cara i: apotema a, u metros a lo largo de la cara, altura y."""
    c, n, t, _ = G.face_frame(i, 0.0)
    return n * a + t * u + UP * y


def _faxes(i):
    _, n, t, _ = G.face_frame(i, 0.0)
    return (t, UP, n)


def _fbox(m, i, a, u, y, size, mat, along=None):
    """Caja en el marco de la cara i (x = a lo largo de la cara, y = arriba, z = hacia fuera)."""
    m_axes = _faxes(i)
    G.box(m, _fp(i, a, u, y), size, mat, axes=m_axes, along=along)


def _hull(m, lod):
    G.side(m, F.DECK_APOTHEM, 0.0, 360.0, lambda b: F.HULL_BOTTOM, lambda b: 0.9, SIL, tile=STONE_TILE)
    G.ring(m, 0.0, F.DECK_APOTHEM, 0.0, 360.0, F.HULL_BOTTOM, SIL, up=False)
    # Cordón de piedra bajo el brocal y brocal (piedra) alrededor de la cubierta de tablones
    G.side(m, 6.56, 0.0, 360.0, lambda b: 0.9, lambda b: F.DECK_TOP, SIL, tile=STONE_TILE)
    G.ring(m, F.DECK_APOTHEM, 6.56, 0.0, 360.0, 0.9, SIL, up=False)
    G.ring(m, 6.05, 6.56, 0.0, 360.0, F.DECK_TOP, SIL, up=True, tile=STONE_TILE)
    G.ring(m, 0.0, 6.05, 0.0, 360.0, F.DECK_TOP, MAD, up=True)


def _deck_railing(m, lod):
    c3, n3, t3, _ = G.face_frame(F.RAMP_SIDE, F.RAIL_CENTER)
    half_gap = F.RAMP_GAP * 0.5
    y = F.DECK_TOP
    path = [c3 + t3 * half_gap + UP * y]
    for k in range(8):
        b = F.RAMP_SIDE * 45.0 + 22.5 + 45.0 * k
        path.append(G.P(b, F.RAIL_CENTER, y))
    path.append(c3 - t3 * half_gap + UP * y)
    G.railing(m, path, F.RAIL_HEIGHT, HIE, spacing=1.1 if lod == 0 else 2.8, lod=lod)


def _ramp(m, lod):
    yaw = math.radians(F.RAMP_SIDE * 45.0)

    def rot(v):
        return Vector((v.x * math.cos(yaw) + v.z * math.sin(yaw), v.y, -v.x * math.sin(yaw) + v.z * math.cos(yaw)))

    s = math.radians(F.RAMP_SLOPE)
    drop = F.DECK_TOP - F.RAMP_BOTTOM
    length = drop / math.sin(s)
    run = drop / math.tan(s)
    top_mid = rot(Vector((0.0, F.DECK_TOP - drop * 0.5, F.DECK_APOTHEM + run * 0.5)))
    nrm = rot(Vector((0.0, math.cos(s), math.sin(s))))
    down = rot(Vector((0.0, -math.sin(s), math.cos(s))))
    wid = rot(Vector((1.0, 0.0, 0.0)))
    G.box(m, top_mid - nrm * (F.RAMP_THICK * 0.5), (F.RAMP_WIDTH, F.RAMP_THICK, length), MAD,
          axes=(wid, nrm, down), along=down)
    if lod > 0:
        return
    # Listones para no resbalar (4 cm) y largueros de los lados
    k = -length * 0.5 + 0.35
    while k < length * 0.5 - 0.2:
        G.box(m, top_mid + down * k + nrm * 0.02, (F.RAMP_WIDTH - 0.2, 0.04, 0.06), MAD, axes=(wid, nrm, down),
              along=wid)
        k += 0.42
    for sx in (-1, 1):
        G.box(m, top_mid + wid * (sx * (F.RAMP_WIDTH * 0.5 + 0.05)) - nrm * 0.17, (0.1, 0.36, length), MAD,
              axes=(wid, nrm, down), along=down)


def _tower(m, lod):
    holes_out = {F.DOOR_SIDE: [DOOR]}
    for i in WIN_FACES:
        holes_out[i] = [WIN]
    face_out = 2.0 * F.TOWER_APOTHEM * math.tan(math.radians(22.5))
    face_in = 2.0 * INNER * math.tan(math.radians(22.5))
    # Zócalo de sillería y fuste encalado (la V del encalado recorre la altura del piso: humedad abajo, chorretones arriba)
    G.wall_band(m, PLINTH_APOTHEM, F.DECK_TOP, PLINTH_TOP, SIL, holes={F.DOOR_SIDE: [DOOR]}, tile_u=STONE_TILE,
                tile_v=STONE_TILE)
    G.wall_band(m, F.TOWER_APOTHEM, PLINTH_TOP, F.TOWER_TOP, ENC, holes=holes_out, v0=F.DECK_TOP, v1=F.TOWER_TOP,
                tile_u=face_out)
    door_b = math.degrees(math.atan2(F.DOOR_W * 0.5 + 0.2, F.TOWER_APOTHEM))
    for b0, b1 in ((0.0, 180.0 - door_b), (180.0 + door_b, 360.0)):
        G.ring(m, F.TOWER_APOTHEM, PLINTH_APOTHEM, b0, b1, PLINTH_TOP, SIL, up=True)
    # Por dentro: encalado más oscuro por la luz; techo de madera con dos vigas
    G.wall_band(m, INNER, F.DECK_TOP, F.TOWER_TOP, ENC, holes=holes_out, inward=True, v0=F.DECK_TOP,
                v1=F.TOWER_TOP, tile_u=face_in)
    G.ring(m, 0.0, INNER, 0.0, 360.0, F.TOWER_TOP, MAD, up=False)
    # Huecos: jambas de piedra a través del muro
    G.reveal(m, F.DOOR_SIDE, INNER, PLINTH_APOTHEM + 0.02, DOOR[0], DOOR[1], DOOR[2], DOOR[3], SIL, sides=("l", "r", "t"))
    for i in WIN_FACES:
        G.reveal(m, i, INNER, F.TOWER_APOTHEM, *WIN, SIL)
    # Franja pintada (acento) y losa de piedra (suelo de la galería y base de la linterna)
    G.wall_band(m, BAND_APOTHEM, F.TRIM_Y0, F.TOWER_TOP, PIN, tile_u=face_out, tile_v=1.0)
    G.ring(m, F.TOWER_APOTHEM, BAND_APOTHEM, 0.0, 360.0, F.TRIM_Y0, PIN, up=False)
    G.slab(m, F.ROOF_APOTHEM, F.TOWER_TOP, F.ROOF_TOP, SIL, bottom=False, tile=STONE_TILE)
    G.ring(m, BAND_APOTHEM, F.ROOF_APOTHEM, 0.0, 360.0, F.TOWER_TOP, SIL, up=False)
    # Vidrio oscuro de las ventanas (hierro pintado: se lee como cristal en sombra por fuera y por dentro)
    for i in WIN_FACES:
        c, n, t, _ = G.face_frame(i, 2.385)
        pts = [c + t * WIN[0] + UP * WIN[2], c + t * WIN[1] + UP * WIN[2], c + t * WIN[1] + UP * WIN[3],
               c + t * WIN[0] + UP * WIN[3]]
        uvs = [(0.0, 0.0), (0.3, 0.0), (0.3, 0.45), (0.0, 0.45)]
        G.quad(m, pts, HIE, n, uvs=uvs)
        G.quad(m, pts, HIE, -n, uvs=uvs)
    if lod > 0:
        return
    # Marco de piedra de la puerta y hojas de madera abiertas hacia dentro
    d = F.DOOR_SIDE
    for sx in (-1, 1):
        _fbox(m, d, 2.64, sx * (F.DOOR_W * 0.5 + 0.1), F.DECK_TOP + F.DOOR_H * 0.5, (0.2, F.DOOR_H, 0.09), SIL)
    _fbox(m, d, 2.64, 0.0, F.DECK_TOP + F.DOOR_H + 0.15, (F.DOOR_W + 0.42, 0.3, 0.09), SIL)
    leaf_w = F.DOOR_W * 0.5 - 0.02
    for sx in (-1, 1):
        u = sx * (F.DOOR_W * 0.5 - 0.04)
        _fbox(m, d, INNER - leaf_w * 0.5, u, F.DECK_TOP + (F.DOOR_H - 0.06) * 0.5 + 0.02, (0.05, F.DOOR_H - 0.06, leaf_w),
              MAD, along=UP)
        # Herrajes (dos pernios)
        for hy in (0.45, 1.85):
            _fbox(m, d, INNER - 0.25, u + sx * 0.03, F.DECK_TOP + hy, (0.015, 0.05, 0.42), HIE)
    # Ventanas: alféizar y dintel de piedra, marco de madera con cruceta y contraventanas abiertas contra el muro
    u0, u1, h0, h1 = WIN
    wy = (h0 + h1) * 0.5
    wh = h1 - h0
    for i in WIN_FACES:
        _fbox(m, i, 2.66, 0.0, h0 - 0.04, (u1 - u0 + 0.18, 0.08, 0.15), SIL)
        _fbox(m, i, 2.63, 0.0, h1 + 0.07, (u1 - u0 + 0.22, 0.14, 0.08), SIL)
        a = 2.42
        _fbox(m, i, a, u0 + 0.025, wy, (0.05, wh, 0.06), MAD, along=UP)
        _fbox(m, i, a, u1 - 0.025, wy, (0.05, wh, 0.06), MAD, along=UP)
        _fbox(m, i, a, 0.0, h0 + 0.025, (u1 - u0, 0.05, 0.06), MAD)
        _fbox(m, i, a, 0.0, h1 - 0.025, (u1 - u0, 0.05, 0.06), MAD)
        _fbox(m, i, a, 0.0, wy, (0.035, wh, 0.04), MAD, along=UP)
        _fbox(m, i, a, 0.0, wy + 0.1, (u1 - u0, 0.035, 0.04), MAD)
        for sx in (-1, 1):
            _fbox(m, i, F.TOWER_APOTHEM + 0.02, sx * (u1 + 0.175), wy, (0.33, wh, 0.035), MAD, along=UP)
    # Ménsulas de piedra bajo el vuelo de la losa (tres por cara)
    for i in range(8):
        for u in (-0.7, 0.0, 0.7):
            w = 0.08
            pts = [_fp(i, BAND_APOTHEM, u - w, F.TRIM_Y0 + 0.02), _fp(i, 2.7, u - w, F.TRIM_Y0 + 0.02),
                   _fp(i, 2.7, u + w, F.TRIM_Y0 + 0.02), _fp(i, BAND_APOTHEM, u + w, F.TRIM_Y0 + 0.02),
                   _fp(i, BAND_APOTHEM, u - w, F.TOWER_TOP), _fp(i, 2.86, u - w, F.TOWER_TOP),
                   _fp(i, 2.86, u + w, F.TOWER_TOP), _fp(i, BAND_APOTHEM, u + w, F.TOWER_TOP)]
            G.hexa(m, pts, SIL, skip=("top",))
    # Vigas del techo
    for z in (-0.8, 0.8):
        G.beam(m, Vector((-INNER + 0.02, F.TOWER_TOP - 0.08, z)), Vector((INNER - 0.02, F.TOWER_TOP - 0.08, z)),
               0.12, 0.16, MAD)


def _bollard(m):
    base = Vector((5.95, F.DECK_TOP, 0.55))
    G.cyl(m, base, base + UP * 0.4, 0.1, 10, HIE, caps=(False, False))
    G.cyl(m, base + UP * 0.4, base + UP * 0.47, 0.14, 10, HIE, caps=(True, True))
    G.cyl(m, base, base + UP * 0.05, 0.16, 10, HIE, caps=(False, True))


def base(m, lod):
    _hull(m, lod)
    _deck_railing(m, lod)
    _ramp(m, lod)
    _tower(m, lod)
    if lod == 0:
        _bollard(m)


# ---------- Obra (punto de construcción de un piso) ----------

def _plank(m, c, length, width, thick, yaw):
    r = math.radians(yaw)
    ux = Vector((math.cos(r), 0.0, -math.sin(r)))
    G.box(m, c, (length, thick, width), MAD, yaw=yaw, along=ux)


def obra(m, lod):
    """Pila de sillares y tablones con cubeta de mortero y un andamio detrás (-Z). +Z = lado del jugador."""
    G.box(m, Vector((-0.22, 0.15, 0.02)), (0.45, 0.3, 0.4), SIL, yaw=4, tile=1.2)
    G.box(m, Vector((0.25, 0.13, 0.05)), (0.4, 0.26, 0.36), SIL, yaw=-7, tile=1.2)
    G.box(m, Vector((0.0, 0.41, 0.0)), (0.42, 0.24, 0.36), SIL, yaw=12, tile=1.2)
    _plank(m, Vector((0.05, 0.555, -0.05)), 1.1, 0.18, 0.05, 12)
    _plank(m, Vector((-0.05, 0.605, 0.08)), 1.0, 0.16, 0.05, -8)
    # Poste y travesaño del andamio
    for sx in (-1, 1):
        G.cyl(m, Vector((sx * 0.6, 0.0, -0.45)), Vector((sx * 0.6, 2.1, -0.45)), 0.045, 6 if lod == 0 else 4, MAD,
              caps=(False, True), u_rep=0.25, v_len=1.0)
    G.beam(m, Vector((-0.7, 1.0, -0.45)), Vector((0.7, 1.0, -0.45)), 0.07, 0.07, MAD)
    if lod > 0:
        return
    G.box(m, Vector((0.6, 0.11, -0.14)), (0.3, 0.22, 0.3), SIL, yaw=30, tile=1.2)
    _plank(m, Vector((0.0, 0.655, 0.0)), 1.05, 0.17, 0.05, 4)
    G.beam(m, Vector((-0.7, 1.95, -0.45)), Vector((0.7, 1.95, -0.45)), 0.07, 0.07, MAD)
    G.beam(m, Vector((-0.6, 0.15, -0.5)), Vector((0.6, 1.0, -0.5)), 0.05, 0.05, MAD)
    for z in (-0.32, -0.5):
        _plank(m, Vector((0.0, 1.055, z)), 1.4, 0.17, 0.04, 0)
    # Cubeta de mortero (madera, mortero de piedra arriba)
    c0, c1 = Vector((0.75, 0.0, 0.25)), Vector((0.75, 0.24, 0.25))
    rings = m.tube([c0, c1], [0.18, 0.21], 10, MAD, u_rep=1.0, v_len=1.0)
    m.cap(rings[0], c0, -UP, MAD)
    m.cap(rings[-1], c1 - UP * 0.03, UP, SIL)
