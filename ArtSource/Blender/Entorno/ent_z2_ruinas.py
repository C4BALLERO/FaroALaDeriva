# Faro a la Deriva - Islas fijas de la Zona 2 (F4-05), Blender. Piezas de la ciudad hundida (isla de las Ruinas):
# columnas (en pie, rota y muñón), columna caída en tambores, muros de sillería rotos, arco, estela con inscripción
# en relieve y losas de la plaza. Ejes de Unity; pivote en el suelo (y = 0), frente hacia -Z.
# Cada función recibe (m, lod, mats) con m = ent_veg.Mesh y mats = nombres de material en el orden del FBX.

import math
import random

from mathutils import Vector

import ent_faro_geo as G
import ent_z2_geo as Q

UP = Vector((0.0, 1.0, 0.0))


# ---------- Columnas ----------

def _shaft(m, lod, top, rng, jitter, stone):
    n = 24 if lod == 0 else 10
    steps = max(2, int(math.ceil((top - 0.55) / 0.8)))
    prof = []
    for k in range(steps + 1):
        h = 0.55 + (top - 0.55) * k / steps
        t = (h - 0.55) / 3.4
        prof.append((h, 0.38 - 0.05 * t - 0.015 * math.sin(t * math.pi)))   # éntasis ligera
    Q.lathe(m, Vector(), prof, n, stone, rng=rng, jitter=jitter, flute=0.09 if lod == 0 else 0.0, nfl=12,
            u_rep=2.0, tile=1.6)


def _base(m, lod, stone):
    G.box(m, Vector((0.0, 0.1, 0.0)), (1.08, 0.5, 1.08), stone, tile=1.6, skip=("bottom",))   # plinto (0,35 m fuera)
    n = 20 if lod == 0 else 10
    Q.lathe(m, Vector(), [(0.35, 0.5), (0.45, 0.5), (0.5, 0.44), (0.55, 0.4)], n, stone, tile=1.6)


def columna(variant):
    def fn(m, lod, mats):
        stone = mats[0]
        rng = random.Random({"A": 2101, "B": 2102, "C": 2103}[variant])
        _base(m, lod, stone)
        if variant == "A":
            _shaft(m, lod, 3.6, rng, 0.0, stone)
            n = 20 if lod == 0 else 10
            Q.lathe(m, Vector(), [(3.6, 0.33), (3.68, 0.36), (3.78, 0.45), (3.84, 0.5)], n, stone, tile=1.6,
                    cap_top=False)
            G.box(m, Vector((0.0, 3.96, 0.0)), (1.0, 0.24, 1.0), stone, yaw=4.0, tile=1.6)      # ábaco
        elif variant == "B":
            _shaft(m, lod, 2.3, rng, 0.28, stone)
        else:
            _shaft(m, lod, 1.05, rng, 0.22, stone)
    return fn


def columna_caida(m, lod, mats):
    """Tres tambores tumbados en fila (eje X), algo separados y girados, y el capitel volcado."""
    stone = mats[0]
    rng = random.Random(2111)
    n = 20 if lod == 0 else 9
    x = -1.6
    for k in range(3):
        length = rng.uniform(0.8, 1.0)
        yaw = rng.uniform(-14.0, 14.0)
        side = Q.rot_y(Vector((0.0, 0.0, 1.0)), yaw)
        axis = Q.rot_y(Vector((1.0, 0.0, 0.0)), yaw)
        c = Vector((x, 0.33, rng.uniform(-0.25, 0.25)))
        r = 0.37 - 0.02 * k
        Q.lathe(m, c, [(0.0, r), (length, r * 0.98)], n, stone, up=axis, side=side,
                flute=0.08 if lod == 0 else 0.0, nfl=12, u_rep=2.0, tile=1.6, cap_bottom=True, cap_top=True)
        x += length + rng.uniform(0.08, 0.3)
    # Capitel volcado (ábaco + equino) al final de la fila
    ux, uy, uz = Q.axes(yaw=18.0, roll=96.0)
    G.box(m, Vector((x + 0.45, 0.48, 0.15)), (1.0, 0.24, 1.0), stone, axes=(ux, uy, uz), tile=1.6)


# ---------- Muros ----------

def _wall(m, stone, origin, yaw, length, heights, step, window=None, thick=0.6, bottom=-0.6, tile=2.0):
    """Muro de sillería roto: tramos de 'step' m con la altura heights[i] (escalonado), fondo enterrado.
    window = (i0, i1, alféizar, dintel): hueco entre los tramos i0..i1-1."""
    def T(p):
        return origin + Q.rot_y(p, yaw)

    def quad(pts, out):
        q = [T(p) for p in pts]
        o = Q.rot_y(out, yaw)
        G.quad(m, q, stone, o, uvf=lambda p, n: G.uv_box(p, n, tile))

    x0 = -length * 0.5
    hz = thick * 0.5
    n = len(heights)
    for i in range(n):
        a, b = x0 + i * step, x0 + (i + 1) * step
        h = heights[i]
        spans = [(bottom, h)]
        if window and window[0] <= i < window[1]:
            spans = [(bottom, window[2]), (window[3], h)]
        for (y0, y1) in spans:
            quad([Vector((a, y0, -hz)), Vector((b, y0, -hz)), Vector((b, y1, -hz)), Vector((a, y1, -hz))],
                 Vector((0, 0, -1)))
            quad([Vector((b, y0, hz)), Vector((a, y0, hz)), Vector((a, y1, hz)), Vector((b, y1, hz))],
                 Vector((0, 0, 1)))
        quad([Vector((a, h, -hz)), Vector((b, h, -hz)), Vector((b, h, hz)), Vector((a, h, hz))], UP)
        if window and window[0] <= i < window[1]:
            quad([Vector((a, window[2], -hz)), Vector((b, window[2], -hz)), Vector((b, window[2], hz)),
                  Vector((a, window[2], hz))], UP)
            quad([Vector((a, window[3], hz)), Vector((b, window[3], hz)), Vector((b, window[3], -hz)),
                  Vector((a, window[3], -hz))], -UP)
        # Escalón con el tramo siguiente (o testero)
        hn = heights[i + 1] if i + 1 < n else bottom
        lo, hi = min(h, hn), max(h, hn)
        if hi - lo > 1e-4:
            out = Vector((1, 0, 0)) if h > hn else Vector((-1, 0, 0))
            quad([Vector((b, lo, -hz)), Vector((b, lo, hz)), Vector((b, hi, hz)), Vector((b, hi, -hz))], out)
    quad([Vector((x0, bottom, hz)), Vector((x0, bottom, -hz)), Vector((x0, heights[0], -hz)),
          Vector((x0, heights[0], hz))], Vector((-1, 0, 0)))
    if window:
        for i, out in ((window[0], Vector((1, 0, 0))), (window[1], Vector((-1, 0, 0)))):
            x = x0 + i * step
            quad([Vector((x, window[2], -hz)), Vector((x, window[2], hz)), Vector((x, window[3], hz)),
                  Vector((x, window[3], -hz))], out)


def _blocks(m, stone, rng, count, spread, lod):
    for k in range(count if lod == 0 else count // 2):
        c = Vector((rng.uniform(-spread[0], spread[0]), 0.12, rng.uniform(-spread[1], spread[1])))
        ux, uy, uz = Q.axes(yaw=rng.uniform(0, 360), pitch=rng.uniform(-12, 12), roll=rng.uniform(-10, 10))
        G.box(m, c, (rng.uniform(0.45, 0.7), 0.3, rng.uniform(0.3, 0.45)), stone, axes=(ux, uy, uz), tile=2.0)


def muro(variant):
    def fn(m, lod, mats):
        stone = mats[0]
        rng = random.Random({"A": 2121, "B": 2122}[variant])
        step = 0.5
        if variant == "A":
            # 6 m con ventana en el centro; más alto junto al hueco
            raw = [1.1, 1.5, 1.8, 2.4, 2.7, 3.0, 2.85, 3.2, 2.9, 2.4, 1.9, 1.3]
            heights = [round((h + rng.uniform(-0.12, 0.12)) / 0.3) * 0.3 for h in raw]
            _wall(m, stone, Vector(), 0.0, 6.0, heights, step, window=(5, 7, 0.9, 2.1))
            _blocks(m, stone, random.Random(2131), 5, (2.6, 1.2), lod)
        else:
            # Esquina en L: 4,5 m a lo largo de X y 2,5 m a lo largo de Z en el extremo +X
            raw = [0.9, 1.4, 1.9, 2.3, 2.1, 1.8, 1.5, 1.2, 0.7]
            heights = [round((h + rng.uniform(-0.1, 0.1)) / 0.3) * 0.3 for h in raw]
            _wall(m, stone, Vector(), 0.0, 4.5, heights, step)
            side = [1.2, 1.5, 1.2, 0.9, 0.6]
            _wall(m, stone, Vector((2.55, 0.0, 1.55)), 90.0, 2.5, side, step)
            _blocks(m, stone, random.Random(2132), 4, (2.0, 1.4), lod)
    return fn


# ---------- Arco ----------

def arco(m, lod, mats):
    """Arco de medio punto sobre dos pilares (luz 2,4 m) con enjutas rotas. Se pasa por debajo a lo largo de Z."""
    stone = mats[0]
    rng = random.Random(2141)
    depth = 0.9
    for sx in (-1.0, 1.0):
        x = sx * 1.6
        G.box(m, Vector((x, 0.0, 0.0)), (1.05, 0.6, depth + 0.2), stone, tile=1.6, skip=("bottom",))   # zócalo
        G.box(m, Vector((x, 1.6, 0.0)), (0.8, 2.8, depth), stone, tile=1.6, skip=("bottom",))           # pilar
        G.box(m, Vector((x, 3.12, 0.0)), (1.0, 0.24, depth + 0.1), stone, tile=1.6)                     # imposta
    # Dovelas: anillo de 1,2 a 1,95 m sobre la imposta
    cy, r_in, r_out = 3.24, 1.2, 1.95
    count = 11 if lod == 0 else 7
    hz = depth * 0.5
    for k in range(count):
        a0 = math.pi * k / count
        a1 = math.pi * (k + 1) / count
        gap = 0.012 if lod == 0 else 0.0
        a0 += gap
        a1 -= gap
        ro = r_out + (0.12 if k == count // 2 else 0.0)        # clave
        pts = []
        for z in (-hz, hz):
            pts += [Vector((math.cos(a0) * r_in, cy + math.sin(a0) * r_in, z)),
                    Vector((math.cos(a1) * r_in, cy + math.sin(a1) * r_in, z)),
                    Vector((math.cos(a1) * ro, cy + math.sin(a1) * ro, z)),
                    Vector((math.cos(a0) * ro, cy + math.sin(a0) * ro, z))]
        # hexa espera 0-3 una cara y 4-7 la opuesta en el mismo orden
        G.hexa(m, pts, stone, tile=1.6)
    # Enjutas rotas: sillares sobre cada pilar hasta distintas alturas
    for sx, top in ((-1.0, 4.6), (1.0, 4.1)):
        x = sx * 1.75
        y = 3.24
        while y < top - 0.05:
            h = min(0.34, top - y)
            G.box(m, Vector((x + rng.uniform(-0.04, 0.04), y + h * 0.5, 0.0)), (0.75, h - 0.01, depth - 0.04),
                  stone, tile=1.6)
            y += h


# ---------- Estela ----------

def estela(m, lod, mats):
    """Estela con la inscripción en relieve (marco y renglones), algo inclinada sobre su basa."""
    stone = mats[0]
    G.box(m, Vector((0.0, 0.05, 0.0)), (1.15, 0.4, 0.65), stone, tile=1.2, skip=("bottom",))
    ux, uy, uz = Q.axes(pitch=-4.0, roll=2.0)
    base = Vector((0.0, 0.25, 0.0))

    def at(x, y, z):
        return base + ux * x + uy * y + uz * z
    G.box(m, at(0.0, 0.85, 0.0), (0.86, 1.7, 0.26), stone, axes=(ux, uy, uz), tile=1.2)
    G.box(m, at(0.0, 1.78, 0.0), (0.7, 0.16, 0.26), stone, axes=(ux, uy, uz), tile=1.2)       # remate
    if lod == 0:
        f = -0.145
        for x, y, w, h in ((0.0, 1.52, 0.7, 0.05), (0.0, 0.18, 0.7, 0.05), (-0.33, 0.85, 0.05, 1.34),
                           (0.33, 0.85, 0.05, 1.34)):
            G.box(m, at(x, y, f), (w, h, 0.03), stone, axes=(ux, uy, uz), tile=1.2)
        rng = random.Random(2151)
        y = 1.36
        while y > 0.35:
            w = rng.uniform(0.32, 0.52)
            G.box(m, at(rng.uniform(-0.05, 0.05), y, f), (w, 0.035, 0.025), stone, axes=(ux, uy, uz), tile=1.2)
            y -= rng.uniform(0.1, 0.14)


# ---------- Losas ----------

def losas(m, lod, mats):
    """Restos del enlosado de la plaza: losas de ~1 m en un círculo irregular de ~4 m; faltan algunas."""
    stone = mats[0]
    rng = random.Random(2161)
    for i in range(-4, 5):
        for j in range(-4, 5):
            c = Vector((i * 0.98, 0.0, j * 0.98))
            edge = 3.6 + 0.6 * math.sin(math.atan2(c.z, c.x) * 3.0 + 0.7)
            gone = rng.random()
            tilt = (rng.uniform(-3.5, 3.5), rng.uniform(-3.5, 3.5))
            lift = rng.uniform(-0.03, 0.04)
            if c.length > edge or gone < 0.16:
                continue
            ux, uy, uz = Q.axes(yaw=rng.uniform(-3, 3), pitch=tilt[0], roll=tilt[1])
            G.box(m, c + Vector((0.0, lift - 0.06, 0.0)), (0.92, 0.15, 0.92), stone, axes=(ux, uy, uz), tile=1.2,
                  skip=("bottom",) if lod == 0 else ("bottom", "s0", "s1", "s2", "s3"))
