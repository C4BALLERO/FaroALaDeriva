# Faro a la Deriva - Herramientas y armas realistas (Blender). Geometría compartida: sólidos por secciones
# (loft) con sección superelipse o de hoja, hélices de cuerda y ligaduras de vueltas. Todo en ejes de Unity sobre
# ent_veg.Mesh (U.W() al crear vértices). Convención de los prefabs (ToolsVisualBuilder, WeaponsVisualBuilder):
# origen = centro del puño, +Z hacia la punta, -Y el lado que golpea.
# Sombreado: los vértices de una sección se comparten (suave) salvo en las aristas vivas ('sharp'); las tapas llevan
# vértices propios (arista viva con el costado).

import math

from mathutils import Vector

import ent_veg as V

X = Vector((1.0, 0.0, 0.0))
Y = Vector((0.0, 1.0, 0.0))
Z = Vector((0.0, 0.0, 1.0))

# Repetición de las texturas (m por textura); con 512 px son unos 2.000 px/m
TILE = 0.25
# Cuerda: la textura tiene 8 cabos a lo ancho (U) y 24 torones a lo largo (V) (ent_herr_tex.CORDS, PLIES)
CORDS = 8
PLY_LEN = 0.15      # metros de cabo por repetición de la textura a lo largo


def v3(x, y, z):
    return Vector((x, y, z))


def _se(c, e):
    """Componente de superelipse: e = 2 círculo, > 2 más cuadrada, < 2 rombo o lente."""
    return math.copysign(abs(c) ** (2.0 / e), c)


def ellipse(e=2.0):
    def f(ang):
        return _se(math.cos(ang), e), _se(math.sin(ang), e)
    return f


def blade(e=3.0, edge=0.12):
    """Sección de hoja de un solo filo: eje b (sin = -1) el filo, fino; eje b (sin = +1) el lomo, grueso."""
    def f(ang):
        c, s = _se(math.cos(ang), e), _se(math.sin(ang), e)
        return c * (edge + (1.0 - edge) * (0.5 + 0.5 * s)), s
    return f


def frame(t, up):
    """Ejes a, b perpendiculares a la tangente t; a lo más cerca posible de 'up' x t."""
    a = up.cross(t)
    if a.length < 1e-6:
        a = Y.cross(t) if abs(t.dot(Y)) < 0.9 else X.cross(t)
    a.normalize()
    b = t.cross(a).normalized()
    return a, b


def U_pos(v):
    return V.U_co(v)


def loft(m, stations, nrad, mat, u_rep=1, v_len=TILE, caps=(True, True), sharp=(), swap=False, phase=0.0,
         shape=None, jitter=None, cap_tile=TILE):
    """Sólido por secciones. stations = [(centro, eje_a, eje_b, ra, rb)] en ejes de Unity; la sección es
    centro + eje_a * ra * fa(ang) + eje_b * rb * fb(ang) con (fa, fb) = shape(ang) (círculo por defecto).
    UV: U alrededor (u_rep vueltas de textura, entero para que no haya costura), V a lo largo (v_len m por textura);
    swap = U a lo largo y V alrededor (ligaduras de cuerda). sharp = índices de la sección con arista viva.
    jitter(i, j) -> Vector opcional (irregularidad). Devuelve los anillos (listas de vértices)."""
    shape = shape or ellipse(2.0)
    rings = []
    acc = 0.0
    prev = None
    pts_u = []
    for i, (c, a, b, ra, rb) in enumerate(stations):
        if prev is not None:
            acc += (c - prev).length
        prev = c
        ring = []
        row = []
        for j in range(nrad):
            ang = 2.0 * math.pi * j / nrad + phase
            fa, fb = shape(ang)
            p = c + a * (ra * fa) + b * (rb * fb)
            if jitter is not None:
                p = p + jitter(i, j)
            v = m.vert(p)
            ring.append((v, m.vert(p) if j in sharp else v))
            row.append(p)
        rings.append((ring, acc))
        pts_u.append(row)
    for i in range(len(rings) - 1):
        (r0, v0), (r1, v1) = rings[i], rings[i + 1]
        for j in range(nrad):
            k = (j + 1) % nrad
            u0, u1 = u_rep * j / nrad, u_rep * (j + 1) / nrad
            quad = [r0[j][1], r0[k][0], r1[k][0], r1[j][1]]
            pq = [pts_u[i][j], pts_u[i][k], pts_u[i + 1][k], pts_u[i + 1][j]]
            fc = sum(pq, Vector()) / 4.0
            axis = (stations[i][0] + stations[i + 1][0]) * 0.5
            out = fc - axis
            if out.length < 1e-9:
                out = stations[i][1]
            uvs = [(u0, v0 / v_len), (u1, v0 / v_len), (u1, v1 / v_len), (u0, v1 / v_len)]
            if swap:
                uvs = [(vv, uu) for uu, vv in uvs]
            # Caras degeneradas (sección de radio 0 en la punta): triángulo
            if (pq[2] - pq[3]).length < 1e-7:
                m.face([quad[0], quad[1], quad[2]], uvs[:3], mat, out)
            elif (pq[0] - pq[1]).length < 1e-7:
                m.face([quad[0], quad[2], quad[3]], [uvs[0], uvs[2], uvs[3]], mat, out)
            else:
                m.face(quad, uvs, mat, out)
    for end, (idx, sign) in enumerate(((0, -1.0), (len(stations) - 1, 1.0))):
        if not caps[end]:
            continue
        c, a, b, ra, rb = stations[idx]
        if ra < 1e-6 and rb < 1e-6:
            continue
        other = stations[1 if idx == 0 else idx - 1][0]
        normal = (c - other).normalized()
        row = pts_u[idx]
        cv = m.vert(c)
        ring = [m.vert(p) for p in row]
        for j in range(nrad):
            k = (j + 1) % nrad
            uv = [((row[q] - c).dot(a) / cap_tile + 0.5, (row[q] - c).dot(b) / cap_tile + 0.5) for q in (j, k)]
            m.face([ring[j], ring[k], cv], uv + [(0.5, 0.5)], mat, normal)
    return [r for r, _ in rings]


def along_z(profile, nrad, mat, m, center=(0.0, 0.0), squash=(1.0, 1.0), bend=None, **kw):
    """Loft recto a lo largo de +Z. profile = [(z, r)] o [(z, ra, rb)]; ra en X, rb en Y. bend(z) -> (dx, dy)."""
    st = []
    for p in profile:
        z, ra = p[0], p[1]
        rb = p[2] if len(p) > 2 else ra
        dx, dy = bend(z) if bend else (0.0, 0.0)
        st.append((v3(center[0] + dx, center[1] + dy, z), X, Y, ra * squash[0], rb * squash[1]))
    return loft(m, st, nrad, mat, **kw)


def along_path(pts, sections, nrad, mat, m, up=X, **kw):
    """Loft por una polilínea (Vector de Unity). sections = [(ra, rb)]; eje a = el más cercano a up x tangente."""
    st = []
    n = len(pts)
    for i in range(n):
        t = (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        a, b = frame(t, up)
        st.append((pts[i], a, b, sections[i][0], sections[i][1]))
    return loft(m, st, nrad, mat, **kw)


# ---------- Cuerda ----------

def rope(m, pts, r, mat, nrad=5, caps=True):
    """Cabo suelto por una polilínea (ligaduras cruzadas, lazos). Textura: un cabo alrededor, torones a lo largo."""
    rings = m.tube(pts, [r] * len(pts), nrad, mat, u_rep=1.0 / CORDS, v_len=PLY_LEN)
    if caps:
        d0 = (pts[0] - pts[1]).normalized()
        d1 = (pts[-1] - pts[-2]).normalized()
        m.cap(rings[0], pts[0], d0, mat)
        m.cap(rings[-1], pts[-1], d1, mat)
    return rings


def helix(c0, axis, ref, radius, length, turns, per_turn=8, phase=0.0, rb=None):
    """Puntos de una hélice alrededor de 'axis' desde c0 (radio en ref; rb = radio en el otro eje si es oval)."""
    axis = axis.normalized()
    side = axis.cross(ref).normalized()
    ref = side.cross(axis).normalized()
    rb = radius if rb is None else rb
    n = max(2, int(round(turns * per_turn)))
    pts = []
    for k in range(n + 1):
        t = k / n
        ang = phase + 2.0 * math.pi * turns * t
        pts.append(c0 + axis * (length * t) + ref * (math.cos(ang) * radius) + side * (math.sin(ang) * rb))
    return pts


def wrap(m, z0, z1, r, cord, mat, nrad=12, center=(0.0, 0.0), rb=None, turns=None):
    """Ligadura de vueltas apretadas alrededor de un mango recto (+Z) de radio r (rb en Y si es oval): un cilindro con
    una cresta por vuelta y la textura de cuerda girada (los cabos dan la vuelta al mango). cord = radio del cabo."""
    length = z1 - z0
    if turns is None:
        turns = max(1, int(round(length / (cord * 2.0))))
    pitch = length / turns
    rb = r if rb is None else rb
    st = []
    for k in range(2 * turns + 1):
        z = z0 + pitch * 0.5 * k
        bump = cord * (1.0 if k % 2 else 0.35)
        st.append((v3(center[0], center[1], z), X, Y, r + bump, rb + bump))
    circ = 2.0 * math.pi * (r + rb) * 0.5
    u_rep = max(1, int(round(circ / PLY_LEN)))
    return loft(m, st, nrad, mat, u_rep=u_rep, v_len=pitch * CORDS, swap=True, caps=(True, True), cap_tile=0.05)


def rand_jitter(rng, amount, skip_ends=True, count=None):
    """Irregularidad determinista por (sección, índice): devuelve jitter(i, j) para loft."""
    cache = {}

    def f(i, j):
        if skip_ends and count is not None and (i == 0 or i == count - 1):
            return Vector()
        key = (i, j)
        if key not in cache:
            cache[key] = Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount
        return cache[key]
    return f
