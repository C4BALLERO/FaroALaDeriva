# Faro a la Deriva - Guardafaro (Blender). Utilidades comunes.
#
# Todo se describe en coordenadas de Unity (metros, +Y arriba, +Z adelante, +X derecha). El armature "Model" esta
# girado +90 grados en X, asi que su espacio local es el del FBX (Y arriba) y un punto de Unity (x, y, z) es
# (-x, y, z) en el armature. Con eso y bakeAxisConversion apagado en Unity, "Model" y TODOS los huesos quedan con
# rotacion identidad en reposo (como las piezas del placeholder): los angulos de los clips son los euler de Unity.

import math
from mathutils import Vector, Quaternion, Matrix


def U(p):
    """Punto o vector de Unity -> espacio del armature."""
    return Vector((-p[0], p[1], p[2]))


def Uq(q):
    """Cuaternion de Unity -> espacio del armature (reflexion en X)."""
    return Quaternion((q.w, q.x, -q.y, -q.z))


def euler(x, y, z):
    """Quaternion.Euler de Unity (orden Z, X, Y): R = Ry * Rx * Rz."""
    X = Quaternion((1, 0, 0), math.radians(x))
    Y = Quaternion((0, 1, 0), math.radians(y))
    Z = Quaternion((0, 0, 1), math.radians(z))
    return Y @ X @ Z


def lerp(a, b, t):
    return a + (b - a) * t


def clamp01(t):
    return max(0.0, min(1.0, t))


def smoothstep(e0, e1, x):
    if e1 == e0:
        return 1.0 if x >= e1 else 0.0
    t = clamp01((x - e0) / (e1 - e0))
    return t * t * (3.0 - 2.0 * t)


def vadd(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def vsub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


# ---------- Curvas (equivalentes a las AnimationCurve con tangentes Clamped Auto del placeholder) ----------

def _hermite(t0, v0, m0, t1, v1, m1, t):
    h = t1 - t0
    u = (t - t0) / h
    u2, u3 = u * u, u * u * u
    return ((2 * u3 - 3 * u2 + 1) * v0 + (u3 - 2 * u2 + u) * h * m0
            + (-2 * u3 + 3 * u2) * v1 + (u3 - u2) * h * m1)


def _slope(tp, vp, t, v, tn, vn):
    a = (v - vp) / (t - tp)
    b = (vn - v) / (tn - t)
    if a * b <= 0.0:
        return 0.0
    h0, h1 = t - tp, tn - t
    w0, w1 = 2 * h1 + h0, h1 + 2 * h0
    return (w0 + w1) / (w0 / a + w1 / b)


def loop(t, length, *vals):
    """Valores repartidos en el ciclo; curva periodica suave (tangente 0 en los extremos)."""
    n = len(vals)
    step = length / n
    t = t % length
    i = int(t // step) % n
    ts = [(i + k) * step for k in (-1, 0, 1, 2)]
    vs = [vals[(i + k) % n] for k in (-1, 0, 1, 2)]
    m0 = _slope(ts[0], vs[0], ts[1], vs[1], ts[2], vs[2])
    m1 = _slope(ts[1], vs[1], ts[2], vs[2], ts[3], vs[3])
    return _hermite(ts[1], vs[1], m0, ts[2], vs[2], m1, t)


def keys(t, *tv):
    """keys(t, t0, v0, t1, v1, ...): curva suave monotona por tramos, plana en los extremos."""
    ts, vs = tv[0::2], tv[1::2]
    n = len(ts)
    if t <= ts[0]:
        return vs[0]
    if t >= ts[-1]:
        return vs[-1]
    for i in range(n - 1):
        if t <= ts[i + 1]:
            m0 = _slope(ts[i - 1], vs[i - 1], ts[i], vs[i], ts[i + 1], vs[i + 1]) if i > 0 else 0.0
            m1 = _slope(ts[i], vs[i], ts[i + 1], vs[i + 1], ts[i + 2], vs[i + 2]) if i + 2 < n else 0.0
            return _hermite(ts[i], vs[i], m0, ts[i + 1], vs[i + 1], m1, t)
    return vs[-1]


def lin(t, *tv):
    ts, vs = tv[0::2], tv[1::2]
    if t <= ts[0]:
        return vs[0]
    for i in range(len(ts) - 1):
        if t <= ts[i + 1]:
            return lerp(vs[i], vs[i + 1], (t - ts[i]) / (ts[i + 1] - ts[i]))
    return vs[-1]


# ---------- Malla ----------

class MeshBuilder:
    """Vertices (Unity), caras con su celda de paleta y pesos por hueso."""

    def __init__(self):
        self.verts = []
        self.weights = []
        self.faces = []
        self.cells = []
        self.tags = []      # pieza de cada cara (para la prueba de cruces de gf_check.py)
        self.tag = None

    def v(self, p, w):
        self.verts.append(tuple(p))
        self.weights.append(dict(w))
        return len(self.verts) - 1

    def face(self, idx, cell, out):
        """Cara con la normal hacia 'out' (vector Unity); invierte el orden si hace falta."""
        idx = [i for k, i in enumerate(idx) if i != idx[k - 1]]
        if len(idx) < 3:
            return
        pts = [U(self.verts[i]) for i in idx]
        n = Vector((0.0, 0.0, 0.0))
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            n += a.cross(b)
        if n.dot(U(out)) < 0.0:
            idx.reverse()
        self.faces.append(tuple(idx))
        self.cells.append(cell)
        self.tags.append(self.tag)

    def center(self, idx):
        k = 1.0 / len(idx)
        return tuple(sum(self.verts[i][a] for i in idx) * k for a in range(3))

    def tris(self):
        return sum(len(f) - 2 for f in self.faces)
