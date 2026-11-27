# Faro a la Deriva - Guardafaro (Blender). Piezas basicas de malla: anillos, bandas, tapas, cajas y discos.
# Coordenadas de Unity. Ninguna pieza comparte vertices con otra.

import math
from gf_util import lerp, vsub, vadd

# Celdas de la paleta 4x4. 0 y 1 cambian por variante; 2-9 son comunes a las cuatro (paleta_guardafaro.py).
COAT, HAT, PANTS, LEATHER, BRASS, SKIN, HAIR, LEATHER2, WOOL, SKIN2 = range(10)
CELLS_USED = 10


def cell_uv(c):
    """Centro de la celda de la paleta 4x4 (igual que el placeholder)."""
    return ((c % 4 + 0.5) / 4.0, 1.0 - (c // 4 + 0.5) / 4.0)


def se(a, exp):
    """Punto de una superelipse unidad (exp 2 = circulo); a en radianes desde +Z hacia +X."""
    def f(v):
        return math.copysign(abs(v) ** (2.0 / exp), v)
    return f(math.sin(a)), f(math.cos(a))


def ring(mb, n, cy, rx, rz, w, cx=0.0, cz=0.0, exp=2.0, a0=None, a1=None, dy=None):
    """Anillo horizontal. Con a0/a1 (grados) es un arco abierto de n+1 puntos. w: dict o funcion(punto) -> dict."""
    idx = []
    closed = a0 is None
    for i in range(n if closed else n + 1):
        a = math.radians(360.0 * (i + 0.5) / n if closed else lerp(a0, a1, i / n))
        sx, sz = se(a, exp)
        p = (cx + rx * sx, cy + (dy(a) if dy else 0.0), cz + rz * sz)
        idx.append(mb.v(p, w(p) if callable(w) else w))
    return idx


def bridge(mb, a, b, cell, closed=True, flip=False):
    """Banda entre dos anillos; la normal apunta hacia fuera del eje (o hacia dentro con flip)."""
    n = len(a)
    if closed:
        ca, cb = mb.center(a), mb.center(b)
    else:
        # arco: el centro es el del circulo aproximado (punto medio entre el fondo y la abertura, x del arco)
        def mid(r):
            xs = [mb.verts[i][0] for i in r]
            zs = [mb.verts[i][2] for i in r]
            return ((min(xs) + max(xs)) / 2, mb.verts[r[0]][1], (min(zs) + max(zs)) / 2)
        ca, cb = mid(a), mid(b)
    c = tuple((ca[k] + cb[k]) * 0.5 for k in range(3))
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        q = [a[i], a[j], b[j], b[i]]
        d = vsub(mb.center(q), c)
        out = (d[0], 0.0, d[2])
        if flip:
            out = (-out[0], 0.0, -out[2])
        mb.face(q, cell, out)


def ledge(mb, a, b, cell, out, closed=True):
    """Banda casi horizontal entre dos anillos, con normal fija."""
    n = len(a)
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        mb.face([a[i], a[j], b[j], b[i]], cell, out)


def cap(mb, a, cell, out, bump=0.0):
    c = mb.center(a)
    k = mb.v((c[0], c[1] + bump, c[2]), mb.weights[a[0]])
    n = len(a)
    for i in range(n):
        mb.face([a[i], a[(i + 1) % n], k], cell, out)


def loft(mb, rings, cell):
    for i in range(len(rings) - 1):
        bridge(mb, rings[i], rings[i + 1], cell)


def box(mb, c, s, cell, w, basis=None, top=1.0):
    """Caja de centro c y tamano s; basis = (ex, ey, ez) para orientarla; top = escala de la cara +ez (bisel)."""
    e = basis or ((1, 0, 0), (0, 1, 0), (0, 0, 1))
    h = (s[0] / 2, s[1] / 2, s[2] / 2)
    ids = {}
    for i in (-1, 1):
        for j in (-1, 1):
            for k in (-1, 1):
                f = top if k > 0 else 1.0
                o = (i * h[0] * f, j * h[1] * f, k * h[2])
                p = tuple(c[a] + e[0][a] * o[0] + e[1][a] * o[1] + e[2][a] * o[2] for a in range(3))
                ids[(i, j, k)] = mb.v(p, w(p) if callable(w) else w)
    for ax in range(3):
        u, v = [a for a in range(3) if a != ax]
        for sgn in (-1, 1):
            q = []
            for (a, b) in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                key = [0, 0, 0]
                key[ax], key[u], key[v] = sgn, a, b
                q.append(ids[tuple(key)])
            mb.face(q, cell, tuple(k * sgn for k in e[ax]))


def disc(mb, c, nrm, rx, ry, n, cell, w, depth, up=(0, 1, 0)):
    """Boton u ojo: poligono de n lados que sobresale 'depth' con bisel, orientado a nrm."""
    l = math.sqrt(sum(k * k for k in nrm))
    nz = tuple(k / l for k in nrm)
    ux = (up[1] * nz[2] - up[2] * nz[1], up[2] * nz[0] - up[0] * nz[2], up[0] * nz[1] - up[1] * nz[0])
    l = math.sqrt(sum(k * k for k in ux))
    ux = tuple(k / l for k in ux)
    uy = (nz[1] * ux[2] - nz[2] * ux[1], nz[2] * ux[0] - nz[0] * ux[2], nz[0] * ux[1] - nz[1] * ux[0])
    base, top = [], []
    for i in range(n):
        a = 2 * math.pi * (i + (0.5 if n != 4 else 0.0)) / n
        for lst, f, d in ((base, 1.0, 0.0), (top, 0.72, depth)):
            p = tuple(c[k] + ux[k] * rx * f * math.cos(a) + uy[k] * ry * f * math.sin(a) + nz[k] * d for k in range(3))
            lst.append(mb.v(p, w))
    inner = tuple(c[k] - nz[k] for k in range(3))
    for i in range(n):
        j = (i + 1) % n
        q = [base[i], base[j], top[j], top[i]]
        d = vsub(mb.center(q), c)
        t = sum(d[k] * nz[k] for k in range(3))
        mb.face(q, cell, tuple(d[k] - nz[k] * t + nz[k] * 1e-4 for k in range(3)))
    mb.face(top, cell, nz)


def unit(v):
    l = math.sqrt(sum(k * k for k in v)) or 1.0
    return tuple(k / l for k in v)


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def at(c, basis, o):
    """Punto c + ex*o[0] + ey*o[1] + ez*o[2]."""
    return tuple(c[k] + sum(basis[i][k] * o[i] for i in range(3)) for k in range(3))


def tube(mb, secs, cell, w, caps=True):
    """Barrido de secciones con el mismo numero de puntos; cada tramo con normales hacia fuera de su centro."""
    ids = [[mb.v(p, w(p) if callable(w) else w) for p in s] for s in secs]
    n = len(ids[0])
    for i in range(len(ids) - 1):
        a, b = ids[i], ids[i + 1]
        c = mb.center(a + b)
        for k in range(n):
            j = (k + 1) % n
            q = [a[k], a[j], b[j], b[k]]
            mb.face(q, cell, vsub(mb.center(q), c))
    if caps:
        for s, o in ((ids[0], ids[1]), (ids[-1], ids[-2])):
            mb.face(list(s), cell, vsub(mb.center(s), mb.center(o)))
    return ids


def rect(p, ex, ey, hx, hy):
    """Seccion rectangular centrada en p (4 puntos)."""
    return [tuple(p[k] + ex[k] * sx * hx + ey[k] * sy * hy for k in range(3))
            for (sx, sy) in ((-1, -1), (1, -1), (1, 1), (-1, 1))]


def slab(mb, pts, back, cell, w, bulge=0.0, closed=False):
    """Placa: contorno convexo 'pts' (cara delantera) extruido hacia 'back'. El centro del frente se abomba 'bulge'."""
    l = math.sqrt(sum(k * k for k in back))
    out = tuple(-k / l for k in back)
    front = [mb.v(p, w(p) if callable(w) else w) for p in pts]
    rear = [mb.v(vadd(p, back), w(p) if callable(w) else w) for p in pts]
    n = len(pts)
    c = mb.center(front)
    k = mb.v(tuple(c[i] + out[i] * bulge for i in range(3)), w(c) if callable(w) else w)
    for i in range(n):
        mb.face([front[i], front[(i + 1) % n], k], cell, out)
    for i in range(n):
        j = (i + 1) % n
        q = [front[i], front[j], rear[j], rear[i]]
        d = vsub(mb.center(q), c)
        t = sum(d[a] * out[a] for a in range(3))
        mb.face(q, cell, tuple(d[a] - out[a] * t for a in range(3)))
    if closed:
        mb.face(rear, cell, back)
