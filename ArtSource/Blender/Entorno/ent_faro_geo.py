# Faro a la Deriva - Faro realista (Blender). Geometría compartida del faro: octógono del faro (mismas fórmulas que
# LighthouseBuilder/FloorsBuilder: cara 0 hacia +Z, rumbo 0 = +Z, 90 = +X), cajas, cilindros, muros con huecos,
# anillos, escaleras helicoidales y barandillas. Todo en ejes de Unity sobre ent_veg.Mesh (U.W() al crear vértices).
# Sombreado: las caras planas no comparten vértices (aristas vivas); los tubos sí (cilindros suaves).

import math

from mathutils import Vector

import ent_veg as V

SIDES = 8
STEP = 360.0 / SIDES
UP = Vector((0.0, 1.0, 0.0))
TILE = 2.0          # metros por repetición de textura (tablones, sillería, encalado en horizontal)


# ---------- Octógono ----------

def octr(apothem, bearing):
    """Radio del octógono de apotema 'apothem' en el rumbo dado (grados)."""
    d = ((bearing + STEP * 0.5) % STEP) - STEP * 0.5
    return apothem / math.cos(math.radians(d))


def P(bearing, apothem, y):
    r = octr(apothem, bearing)
    rad = math.radians(bearing)
    return Vector((math.sin(rad) * r, y, math.cos(rad) * r))


def D(bearing):
    rad = math.radians(bearing)
    return Vector((math.sin(rad), 0.0, math.cos(rad)))


def T(bearing):
    """Tangente en el sentido de rumbo creciente."""
    rad = math.radians(bearing)
    return Vector((math.cos(rad), 0.0, -math.sin(rad)))


def bearings(b0, b1, max_step=45.0):
    """Rumbos de b0 a b1 con las esquinas del octógono (22,5 + 45k) y trozos de como mucho max_step."""
    breaks = [b0]
    c = math.ceil((b0 - 22.5) / 45.0) * 45.0 + 22.5
    while c < b1 - 1e-4:
        if c > b0 + 1e-4:
            breaks.append(c)
        c += 45.0
    breaks.append(b1)
    out = [b0]
    for a, b in zip(breaks[:-1], breaks[1:]):
        n = max(1, int(math.ceil((b - a) / max_step - 1e-6)))
        for k in range(1, n + 1):
            out.append(a + (b - a) * k / n)
    return out


def face_frame(i, apothem):
    """Centro de la cara i, normal hacia fuera, tangente y media longitud."""
    c = i * STEP
    n = D(c)
    return n * apothem, n, T(c), apothem * math.tan(math.radians(STEP * 0.5))


# ---------- Primitivas ----------

def uv_box(p, n, tile=TILE):
    """Proyección por el eje dominante de la normal (metros / tile)."""
    ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
    if ay >= ax and ay >= az:
        return (p.x / tile, p.z / tile)
    if ax >= az:
        return (p.z / tile, p.y / tile)
    return (p.x / tile, p.y / tile)


def quad(m, pts, mat, outward, uvs=None, uvf=None):
    """Cara plana (3 o 4 puntos de Unity) con vértices propios. uvs explícitas o uvf(p, n)."""
    if uvs is None:
        f = uvf or uv_box
        uvs = [f(p, outward) for p in pts]
    m.face([m.vert(p) for p in pts], uvs, mat, outward)


def hexa(m, pts, mat, tile=TILE, along=None, skip=()):
    """Hexaedro de 8 puntos: 0-3 abajo, 4-7 arriba (mismo orden). along = vector de Unity que va en la V (vetas)."""
    c = sum(pts, Vector()) / 8.0
    faces = {"bottom": (0, 1, 2, 3), "top": (4, 5, 6, 7), "s0": (0, 1, 5, 4), "s1": (1, 2, 6, 5),
             "s2": (2, 3, 7, 6), "s3": (3, 0, 4, 7)}
    for key, idx in faces.items():
        if key in skip:
            continue
        q = [pts[k] for k in idx]
        fc = sum(q, Vector()) / 4.0
        out = (fc - c).normalized()
        if along is not None and abs(out.dot(along)) < 0.7:
            a = along.normalized()
            u_axis = out.cross(a).normalized()
            uvs = [(p.dot(u_axis) / tile, p.dot(a) / tile) for p in q]
        else:
            uvs = [uv_box(p, out, tile) for p in q]
        m.face([m.vert(p) for p in q], uvs, mat, out)


def box(m, center, size, mat, yaw=0.0, axes=None, tile=TILE, along=None, skip=()):
    """Caja de tamaño (x, y, z) girada 'yaw' grados en Y (o con ejes propios (ux, uy, uz))."""
    if axes is None:
        r = math.radians(yaw)
        ux = Vector((math.cos(r), 0.0, -math.sin(r)))
        uz = Vector((math.sin(r), 0.0, math.cos(r)))
        uy = UP
    else:
        ux, uy, uz = axes
    hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
    pts = []
    for sy in (-1, 1):
        for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            pts.append(center + ux * (sx * hx) + uy * (sy * hy) + uz * (sz * hz))
    hexa(m, pts, mat, tile, along, skip)


def beam(m, a, b, w, h, mat, tile=TILE):
    """Viga de sección w x h de a a b (veta a lo largo)."""
    d = (b - a)
    uz = d.normalized()
    ref = UP if abs(uz.dot(UP)) < 0.95 else Vector((1.0, 0.0, 0.0))
    ux = ref.cross(uz).normalized()
    uy = uz.cross(ux).normalized()
    box(m, (a + b) * 0.5, (w, h, d.length), mat, axes=(ux, uy, uz), tile=tile, along=uz)


def cyl(m, a, b, r, n, mat, caps=(True, True), u_rep=1.0, v_len=1.0, r_end=None):
    """Cilindro (o tronco de cono) suave de a a b."""
    rings = m.tube([a, b], [r, r if r_end is None else r_end], n, mat, u_rep=u_rep, v_len=v_len)
    d = (b - a).normalized()
    if caps[0]:
        m.cap(rings[0], a, -d, mat)
    if caps[1]:
        m.cap(rings[-1], b, d, mat)


def sphere(m, c, r, n, mat, rings=4):
    pts, radii = [], []
    for k in range(rings + 1):
        t = math.pi * k / rings
        pts.append(c + UP * (-math.cos(t) * r))
        radii.append(max(1e-3, math.sin(t) * r))
    m.tube(pts, radii, n, mat)


# ---------- Muros del octógono ----------

def wall_band(m, apothem, y0, y1, mat, faces=range(SIDES), holes=None, inward=False, v0=None, v1=None,
              tile_u=TILE, tile_v=TILE):
    """Banda de muro octogonal entre y0 e y1. holes[i] = [(u0, u1, h0, h1)] en metros (u sobre la cara, centro 0).
    UV: U a lo largo del perímetro (continua de una cara a la siguiente); V = y / tile_v, o (y - v0) / (v1 - v0)
    si se dan v0 y v1 (textura que recorre la altura del muro una vez)."""
    holes = holes or {}
    for i in faces:
        c, n, t, half = face_frame(i, apothem)
        out = -n if inward else n

        def uvf(p, _n, i=i, c=c, t=t, half=half):
            u = ((p - c).dot(t) + half + i * 2.0 * half) / tile_u
            v = p.y / tile_v if v0 is None else (p.y - v0) / (v1 - v0)
            return (u, v)

        rects = [(-half, half, y0, y1)]
        for (u0, u1, h0, h1) in holes.get(i, []):
            nxt = []
            for (a0, a1, b0, b1) in rects:
                if u1 <= a0 or u0 >= a1 or h1 <= b0 or h0 >= b1:
                    nxt.append((a0, a1, b0, b1))
                    continue
                cu0, cu1 = max(a0, u0), min(a1, u1)
                ch0, ch1 = max(b0, h0), min(b1, h1)
                nxt += [(a0, cu0, b0, b1), (cu1, a1, b0, b1), (cu0, cu1, b0, ch0), (cu0, cu1, ch1, b1)]
            rects = [r for r in nxt if r[1] - r[0] > 1e-4 and r[3] - r[2] > 1e-4]
        for (a0, a1, b0, b1) in rects:
            pts = [c + t * a0 + UP * b0, c + t * a1 + UP * b0, c + t * a1 + UP * b1, c + t * a0 + UP * b1]
            quad(m, pts, mat, out, uvf=uvf)


def reveal(m, i, a_in, a_out, u0, u1, h0, h1, mat, sides=("l", "r", "b", "t")):
    """Caras interiores de un hueco que atraviesa el muro de la cara i (de la apotema a_in a a_out)."""
    ci, n, t, _ = face_frame(i, a_in)
    co = n * a_out
    def p(c, u, h):
        return c + t * u + UP * h
    if "l" in sides:
        quad(m, [p(ci, u0, h0), p(co, u0, h0), p(co, u0, h1), p(ci, u0, h1)], mat, t)
    if "r" in sides:
        quad(m, [p(ci, u1, h0), p(co, u1, h0), p(co, u1, h1), p(ci, u1, h1)], mat, -t)
    if "b" in sides:
        quad(m, [p(ci, u0, h0), p(co, u0, h0), p(co, u1, h0), p(ci, u1, h0)], mat, UP)
    if "t" in sides:
        quad(m, [p(ci, u0, h1), p(co, u0, h1), p(co, u1, h1), p(ci, u1, h1)], mat, -UP)


def ring(m, a_in, a_out, b0, b1, y, mat, up=True, max_step=45.0, tile=TILE):
    """Anillo horizontal entre dos apotemas (a_in = 0: disco) de b0 a b1, cara hacia arriba o hacia abajo."""
    bs = bearings(b0, b1, max_step)
    out = UP if up else -UP
    for a, b in zip(bs[:-1], bs[1:]):
        if a_in <= 0.0:
            quad(m, [Vector((0.0, y, 0.0)), P(a, a_out, y), P(b, a_out, y)], mat, out,
                 uvf=lambda p, n: uv_box(p, n, tile))
        else:
            quad(m, [P(a, a_in, y), P(b, a_in, y), P(b, a_out, y), P(a, a_out, y)], mat, out,
                 uvf=lambda p, n: uv_box(p, n, tile))


def side(m, apothem, b0, b1, bottom, top, mat, inward=False, max_step=45.0, tile=TILE):
    """Pared vertical sobre el octógono de b0 a b1, con suelo y techo función del rumbo."""
    bs = bearings(b0, b1, max_step)
    acc = 0.0
    for a, b in zip(bs[:-1], bs[1:]):
        pa0, pb0 = P(a, apothem, bottom(a)), P(b, apothem, bottom(b))
        pa1, pb1 = P(a, apothem, top(a)), P(b, apothem, top(b))
        seg = (pb0 - pa0).length
        mid = (a + b) * 0.5
        out = -D(mid) if inward else D(mid)
        ua, ub = acc / tile, (acc + seg) / tile
        acc += seg
        if (top(a) - bottom(a)) < 1e-4 and (top(b) - bottom(b)) < 1e-4:
            continue
        quad(m, [pa0, pb0, pb1, pa1], mat, out,
             uvs=[(ua, pa0.y / tile), (ub, pb0.y / tile), (ub, pb1.y / tile), (ua, pa1.y / tile)])


def radial_cap(m, bearing, a_in, a_out, y0, y1, mat, sign):
    """Tapa radial en un rumbo (sign = +1 mira hacia rumbo creciente)."""
    quad(m, [P(bearing, a_in, y0), P(bearing, a_out, y0), P(bearing, a_out, y1), P(bearing, a_in, y1)], mat,
         T(bearing) * sign)


def slab(m, apothem, y0, y1, mat, b0=0.0, b1=360.0, a_in=0.0, bottom=True, tile=TILE):
    """Losa octogonal (o sector de anillo) con canto exterior."""
    ring(m, a_in, apothem, b0, b1, y1, mat, True, tile=tile)
    if bottom:
        ring(m, a_in, apothem, b0, b1, y0, mat, False, tile=tile)
    side(m, apothem, b0, b1, lambda b: y0, lambda b: y1, mat, tile=tile)


# ---------- Escaleras y barandillas ----------

def stairs(m, a_in, a_out, b0, b1, base, top_fn, mat, rise=0.2, lod=0):
    """Escalera helicoidal maciza pegada a la torre (sin cara interior). Peldaños con la huella a la altura de la
    rampa del collider en su rumbo medio (el pie queda a ±media tabica de la rampa). lod 1: rampa lisa."""
    if lod > 0:
        side(m, a_out, b0, b1, lambda b: base, top_fn, mat)
        bs = bearings(b0, b1, 15.0)
        for a, b in zip(bs[:-1], bs[1:]):
            quad(m, [P(a, a_in, top_fn(a)), P(b, a_in, top_fn(b)), P(b, a_out, top_fn(b)), P(a, a_out, top_fn(a))],
                 mat, UP)
        radial_cap(m, b0, a_in, a_out, base, top_fn(b0) + 1e-3, mat, -1)
        radial_cap(m, b1, a_in, a_out, base, top_fn(b1), mat, 1)
        return
    total = top_fn(b1) - top_fn(b0)
    count = max(2, int(round(total / rise)))
    prev = base
    for k in range(count):
        s0 = b0 + (b1 - b0) * k / count
        s1 = b0 + (b1 - b0) * (k + 1) / count
        h = top_fn((s0 + s1) * 0.5)
        bs = bearings(s0, s1, 45.0)
        for a, b in zip(bs[:-1], bs[1:]):
            quad(m, [P(a, a_in, h), P(b, a_in, h), P(b, a_out, h), P(a, a_out, h)], mat, UP)
        side(m, a_out, s0, s1, lambda b: base, lambda b, h=h: h, mat)
        radial_cap(m, s0, a_in, a_out, prev, h, mat, -1)
        prev = h
    radial_cap(m, b1, a_in, a_out, base, prev, mat, 1)


def posts_and_rails(m, feet, tops, mat, lod=0, post=0.05, rail_r=0.028):
    """Postes verticales de cada pie a su tope, pasamanos que une los topes y barra intermedia (solo LOD0)."""
    nside = 6 if lod == 0 else 4
    for f, t in zip(feet, tops):
        h = t.y - f.y
        box(m, Vector((f.x, f.y + h * 0.5, f.z)), (post, h, post), mat, tile=0.5)
    for a, b in zip(tops[:-1], tops[1:]):
        m.tube([a, b], [rail_r, rail_r], nside, mat, u_rep=0.25, v_len=0.5)
    if lod == 0:
        mids = [f + (t - f) * 0.48 for f, t in zip(feet, tops)]
        for a, b in zip(mids[:-1], mids[1:]):
            m.tube([a, b], [rail_r * 0.6, rail_r * 0.6], 4, mat, u_rep=0.25, v_len=0.5)


def railing(m, path, height, mat, spacing=1.1, lod=0, post=0.05, rail_r=0.028):
    """Barandilla de hierro sobre una polilínea de puntos de pie (Vector de Unity): postes cada 'spacing' m como
    mucho (siempre en los vértices)."""
    feet = [path[0]]
    for a, b in zip(path[:-1], path[1:]):
        n = max(1, int(math.ceil((b - a).length / spacing - 1e-6)))
        for k in range(1, n + 1):
            feet.append(a + (b - a) * (k / n))
    posts_and_rails(m, feet, [f + UP * height for f in feet], mat, lod, post, rail_r)


def oct_railing(m, apothem, b0, b1, foot_fn, top_fn, mat, spacing=1.1, lod=0, post=0.05, rail_r=0.028):
    """Barandilla sobre el octógono de b0 a b1; pie y tope función del rumbo (escaleras)."""
    max_step = math.degrees(spacing / max(0.1, apothem))
    bs = bearings(b0, b1, max_step)
    feet = [P(b, apothem, foot_fn(b)) for b in bs]
    tops = [P(b, apothem, top_fn(b)) for b in bs]
    posts_and_rails(m, feet, tops, mat, lod, post, rail_r)


def step_fn(b0, b1, top_fn, base, rise=0.2):
    """Altura de la huella del peldaño en cada rumbo (la misma partición que stairs())."""
    total = top_fn(b1) - top_fn(b0)
    count = max(2, int(round(total / rise)))

    def f(b):
        k = int((b - b0) / (b1 - b0) * count)
        k = min(count - 1, max(0, k))
        s0 = b0 + (b1 - b0) * k / count
        s1 = b0 + (b1 - b0) * (k + 1) / count
        return top_fn((s0 + s1) * 0.5)
    return f
def oct_path(apothem, b0, b1, y_fn, max_step=45.0):
    return [P(b, apothem, y_fn(b)) for b in bearings(b0, b1, max_step)]
