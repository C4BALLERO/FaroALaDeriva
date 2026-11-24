# Faro a la Deriva - Medusa Madre (Blender). Utilidades comunes.
#
# Todo el modelo se describe en coordenadas de Unity (metros, +Y arriba, +Z adelante, +X derecha) y se convierte
# a Blender al crear vertices y huesos. Con la exportacion FBX (forward -Z, up Y) y "Bake Axis Conversion" en Unity
# (comprobado al importar), un punto de Unity (x, y, z) queda en Blender en (x, z, y): el modelo mira hacia +Y en
# Blender y la izquierda de Unity (-X) es la -X de Blender.

import math
from mathutils import Vector, Quaternion


def U(x, y=None, z=None):
    """Punto o vector de Unity -> Blender."""
    if y is None:
        x, y, z = x
    return Vector((x, z, y))


def to_unity(v):
    """Blender -> Unity (para comprobar)."""
    return (v.x, v.z, v.y)


def lerp(a, b, t):
    return a + (b - a) * t


def clamp01(t):
    return max(0.0, min(1.0, t))


def smoothstep(e0, e1, x):
    t = clamp01((x - e0) / (e1 - e0)) if e1 != e0 else (1.0 if x >= e1 else 0.0)
    return t * t * (3.0 - 2.0 * t)


def ease_in_out(t):
    t = clamp01(t)
    return t * t * (3.0 - 2.0 * t)


def ease_out(t):
    t = clamp01(t)
    return 1.0 - (1.0 - t) * (1.0 - t)


def ease_in(t):
    t = clamp01(t)
    return t * t


def horiz(theta_deg):
    """Direccion horizontal en Unity a partir de un angulo desde +Z hacia +X."""
    a = math.radians(theta_deg)
    return (math.sin(a), 0.0, math.cos(a))


def vadd(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def vsub(a, b):
    return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def vmul(a, s):
    return (a[0] * s, a[1] * s, a[2] * s)


def vlen(a):
    return math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2])


def vnorm(a):
    l = vlen(a)
    return (a[0] / l, a[1] / l, a[2] / l) if l > 1e-9 else (0.0, 1.0, 0.0)


def vcross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def vdot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def rotate_toward_q(a_u, b_u, deg):
    """Cuaternion (espacio Blender) que gira la direccion a hacia b (ambas en Unity) 'deg' grados."""
    a = U(a_u).normalized()
    b = U(b_u).normalized()
    axis = a.cross(b)
    if axis.length < 1e-6 or abs(deg) < 1e-6:
        return Quaternion()
    return Quaternion(axis.normalized(), math.radians(deg))


def from_to_q(a_u, b_u):
    """Cuaternion (espacio Blender) minimo que lleva la direccion a a la b (en Unity)."""
    a = U(a_u).normalized()
    b = U(b_u).normalized()
    return a.rotation_difference(b)


class MeshBuilder:
    """Acumula vertices (en Unity), caras, color de vertice (R nucleo, G deshilachado) y pesos por hueso."""

    def __init__(self):
        self.verts = []      # Vector Blender
        self.colors = []     # (r, g)
        self.weights = []    # dict hueso -> peso
        self.faces = []

    def v(self, p_u, r=0.0, g=0.0, w=None):
        self.verts.append(U(p_u))
        self.colors.append((r, g))
        self.weights.append(dict(w) if w else {})
        return len(self.verts) - 1

    def face(self, idx, out_u):
        """Cara con la normal hacia out_u (vector en Unity); invierte el orden si hace falta."""
        idx = list(idx)
        pts = [self.verts[i] for i in idx]
        n = Vector((0.0, 0.0, 0.0))
        for i in range(len(pts)):
            a, b = pts[i], pts[(i + 1) % len(pts)]
            n.x += (a.y - b.y) * (a.z + b.z)
            n.y += (a.z - b.z) * (a.x + b.x)
            n.z += (a.x - b.x) * (a.y + b.y)
        if n.dot(U(out_u)) < 0.0:
            idx.reverse()
        self.faces.append(tuple(idx))

    def face_center_u(self, idx):
        c = Vector((0.0, 0.0, 0.0))
        for i in idx:
            c += self.verts[i]
        c /= len(idx)
        return to_unity(c)

    def double(self, idx, out_u):
        """Cara de doble cara (laminas finas: lobulos). La cara de atras usa copias de los vertices."""
        self.face(idx, out_u)
        back = []
        for i in idx:
            self.verts.append(self.verts[i].copy())
            self.colors.append(self.colors[i])
            self.weights.append(dict(self.weights[i]))
            back.append(len(self.verts) - 1)
        self.face(back, vmul(out_u, -1.0))

    def tris(self):
        return sum(len(f) - 2 for f in self.faces)
