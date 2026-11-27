# Faro a la Deriva - Vela (Blender). Utilidades comunes.
#
# Mismo convenio que el Guardafaro (gf_util.py): todo se describe en coordenadas de Unity (metros, +Y arriba, +Z
# adelante, +X derecha). El armature "Model" esta girado +90 grados en X, asi que su espacio local es el del FBX
# (Y arriba) y un punto de Unity (x, y, z) es (-x, y, z) en el armature. Con bakeAxisConversion apagado en Unity,
# "Model" y TODOS los huesos quedan con rotacion identidad en reposo: los angulos de los clips son euler de Unity.

import math
from mathutils import Vector, Quaternion

TAU = 2.0 * math.pi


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


def vmul(a, s):
    return (a[0] * s, a[1] * s, a[2] * s)


def vdot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def vcross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def vlen(a):
    return math.sqrt(vdot(a, a))


def vnorm(a):
    n = vlen(a)
    return (a[0] / n, a[1] / n, a[2] / n) if n > 1e-12 else (0.0, 0.0, 0.0)


# ---------- Curvas ----------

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


def wave(t, length, cycles, phase=0.0):
    """Seno periodico: 'cycles' vueltas enteras por clip (cierra el bucle). phase en fracciones de ciclo."""
    return math.sin(TAU * (cycles * t / length - phase))


def flap(p):
    """Aleteo de insecto en fase p (0-1): +1 arriba, -1 abajo; bajada rapida (40 %), subida mas lenta."""
    p = p % 1.0
    w = p + 0.09 * math.sin(TAU * p)
    return math.cos(TAU * w)


def bump(t, center, width):
    """Campana suave (0-1) centrada en 'center' con semiancho 'width'."""
    d = abs(t - center) / width
    return 0.0 if d >= 1.0 else 0.5 + 0.5 * math.cos(math.pi * d)


# ---------- Malla ----------

class MeshBuilder:
    """Vertices (Unity), caras con color por cara (RGB = cuanto brilla), pesos por hueso y pieza de cada cara."""

    def __init__(self):
        self.verts = []
        self.weights = []
        self.faces = []
        self.colors = []
        self.tags = []
        self.tag = None

    def v(self, p, w):
        self.verts.append(tuple(p))
        self.weights.append(dict(w))
        return len(self.verts) - 1

    def face(self, idx, color, out):
        """Cara con la normal hacia 'out' (vector Unity); invierte el orden si hace falta."""
        idx = [i for k, i in enumerate(idx) if i != idx[k - 1]]
        if len(idx) < 3:
            return
        pts = [U(self.verts[i]) for i in idx]
        n = Vector((0.0, 0.0, 0.0))
        for i in range(len(pts)):
            n += pts[i].cross(pts[(i + 1) % len(pts)])
        if n.length < 1e-14:
            return
        if n.dot(U(out)) < 0.0:
            idx.reverse()
        self.faces.append(tuple(idx))
        self.colors.append(tuple(color))
        self.tags.append(self.tag)

    def center(self, idx):
        k = 1.0 / len(idx)
        return tuple(sum(self.verts[i][a] for i in idx) * k for a in range(3))

    def tris(self):
        return sum(len(f) - 2 for f in self.faces)

    def tube(self, path, radii, sides, color, weights, cap_end=True, twist=0.0):
        """Tubo por una polilinea (Unity) con un radio por punto; 'weights' es una funcion i -> pesos."""
        rings = []
        n = len(path)
        for i in range(n):
            a = path[max(0, i - 1)]
            b = path[min(n - 1, i + 1)]
            d = vnorm(vsub(b, a))
            ref = (0.0, 0.0, 1.0) if abs(d[2]) < 0.9 else (1.0, 0.0, 0.0)
            s1 = vnorm(vcross(d, ref))
            s2 = vcross(s1, d)
            ring = []
            for k in range(sides):
                ang = TAU * k / sides + twist
                off = vadd(vmul(s1, math.cos(ang) * radii[i]), vmul(s2, math.sin(ang) * radii[i]))
                ring.append(self.v(vadd(path[i], off), weights(i)))
            rings.append(ring)
        for i in range(n - 1):
            for k in range(sides):
                k2 = (k + 1) % sides
                q = [rings[i][k], rings[i][k2], rings[i + 1][k2], rings[i + 1][k]]
                c = self.center(q)
                axis_pt = vmul(vadd(path[i], path[i + 1]), 0.5)
                self.face(q, color, vsub(c, axis_pt))
        if cap_end:
            tip = self.v(path[-1], weights(n - 1))
            d = vsub(path[-1], path[-2])
            for k in range(sides):
                self.face([rings[-1][k], rings[-1][(k + 1) % sides], tip], color, d)
        return rings

    def blob(self, center, radii, nu, nv, color, w, squash_top=0.0):
        """Elipsoide low-poly (nu meridianos, nv paralelos) con polos; todo con los mismos pesos."""
        top = self.v(vadd(center, (0.0, radii[1] * (1.0 - squash_top), 0.0)), w)
        bot = self.v(vadd(center, (0.0, -radii[1], 0.0)), w)
        rings = []
        for j in range(1, nv):
            phi = math.pi * j / nv
            ring = []
            for i in range(nu):
                th = TAU * i / nu
                p = (radii[0] * math.sin(phi) * math.cos(th), radii[1] * math.cos(phi), radii[2] * math.sin(phi) * math.sin(th))
                ring.append(self.v(vadd(center, p), w))
            rings.append(ring)
        for i in range(nu):
            i2 = (i + 1) % nu
            self.face([top, rings[0][i], rings[0][i2]], color, vsub(self.center([top, rings[0][i], rings[0][i2]]), center))
            self.face([bot, rings[-1][i2], rings[-1][i]], color, vsub(self.center([bot, rings[-1][i], rings[-1][i2]]), center))
            for j in range(len(rings) - 1):
                q = [rings[j][i], rings[j][i2], rings[j + 1][i2], rings[j + 1][i]]
                self.face(q, color, vsub(self.center(q), center))
