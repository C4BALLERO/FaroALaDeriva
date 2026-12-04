# Faro a la Deriva - F4-06. Kit comun de Blender para los personajes de la Zona 2 (Bebedor de Luz, Ahogado,
# Capitan de Niebla y el Tio). Lo importan ArtSource/Blender/<Nombre>/build_<nombre>.py.
#
# Mismo convenio que Vela (vl_util.py / vl_rig.py / vl_anim.py):
#   - Todo se describe en coordenadas de Unity: metros, +Y arriba, +Z adelante, +X derecha. Pivote a los pies.
#   - El armature "Model" esta girado +90 grados en X: un punto de Unity (x, y, z) es (-x, y, z) en el armature.
#   - Todos los huesos apuntan a +Y con roll 0: rotacion identidad en reposo (Unity con bakeAxisConversion apagado).
#     Los angulos de los clips son euler de Unity (grados, locales, orden Z-X-Y) y los desplazamientos van en metros.
#   - Ecos: color de vertice R = nucleo (brilla), G = deshilachado (shader FaroALaDeriva/Eco Niebla). Normales suaves
#     por pieza (borde fresnel suave).
#   - El Tio: UV al centro de una celda de una paleta de 4x4 colores (Simple Lit de URP); sombreado plano.
# Cada pieza (MB.*) tiene sus propios vertices: el suavizado no une piezas distintas.
#
# Rubber Hose (RH-06, docs/Dirección Rubber Hose.md; Bebedor, Ahogado y Capitan). Ayudas opcionales (el Tio no las usa):
#   - MB.ellip(..., eye_uv=True): ojo de dibujo. UV0 = proyeccion plana del elipsoide unidad (-1..1) vista de frente;
#     el shader Eco_Niebla (_ECO_EYE) pinta con ellas el anillo de tinta y la pupila en cuna. Las demas caras de eco
#     quedan en UV (0,5, 0,5), donde el ojo no pinta nada.
#   - arc(): extremidad en arco (curva de manguera sin codo) que pasa por el punto medio dado.
#   - hose_w(): pesos con una transicion ancha en cada articulacion, para que el codo o la rodilla se doble en curva.
#   - MB.finger(): dedo de guante (tubo de radio casi constante con punta redonda).
#   - sq(): escala de squash/stretch que conserva el volumen (para el hueso que lleva todo el cuerpo).
#   - build(..., outward=True): caras y normales hacia fuera en Unity. MB.face orienta las caras en coordenadas de Unity,
#     pero U() refleja X y eso invierte el orden: sin esta opcion las mallas salen del reves (normales hacia dentro; con
#     Cull Back se ve la pared de atras). Con el material opaco apenas se notaba; el contorno de casco invertido y la
#     pasada de profundidad del modo traslucido lo necesitan bien. False por defecto para no cambiar al Tio si se
#     reconstruye sin revisarlo.

import json
import math
import os

import bpy
from mathutils import Vector, Quaternion, Matrix

TAU = 2.0 * math.pi
FPS = 30


# ---------- espacios ----------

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


def rot(e, v):
    """Gira el vector v (Unity) con el euler de Unity e."""
    if e is None:
        return tuple(v)
    r = euler(*e) @ Vector(v)
    return (r.x, r.y, r.z)


# ---------- numeros y curvas ----------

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


def vlerp(a, b, t):
    return (lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t))


def vdot(a, b):
    return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def vcross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def vlen(a):
    return math.sqrt(vdot(a, a))


def vnorm(a):
    n = vlen(a)
    return (a[0] / n, a[1] / n, a[2] / n) if n > 1e-12 else (0.0, 0.0, 0.0)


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
    """Seno periodico con 'cycles' vueltas enteras por clip (cierra el bucle). phase en fracciones de ciclo."""
    return math.sin(TAU * (cycles * t / length - phase))


def bump(t, center, width):
    """Campana suave (0-1) centrada en 'center' con semiancho 'width'."""
    d = abs(t - center) / width
    return 0.0 if d >= 1.0 else 0.5 + 0.5 * math.cos(math.pi * d)


def sq(k):
    """Squash/stretch con volumen constante: k > 1 estira en Y, k < 1 aplasta (X y Z compensan)."""
    s = 1.0 / math.sqrt(k)
    return (s, k, s)


def arc(p0, p1, p2, n):
    """n puntos de la curva cuadratica de p0 a p2 que pasa por p1 en su mitad (extremidad de manguera, sin codo)."""
    c = vsub(vmul(p1, 2.0), vmul(vadd(p0, p2), 0.5))
    out = []
    for k in range(n):
        t = k / (n - 1.0)
        a, b, d = (1 - t) * (1 - t), 2 * (1 - t) * t, t * t
        out.append(tuple(a * p0[x] + b * c[x] + d * p2[x] for x in range(3)))
    return out


def env(t, a, b, c, d):
    """0 antes de a, sube a 1 entre a y b, se mantiene hasta c y baja a 0 en d."""
    return smoothstep(a, b, t) * (1.0 - smoothstep(c, d, t))


# ---------- pesos ----------

def chain_w(points, bones):
    """Pesos a lo largo de una cadena: points[i] es el pivote de bones[i]; el ultimo hueso llega hasta el final.
    Devuelve una funcion (p, j) -> pesos que proyecta p sobre la polilinea y mezcla los dos huesos del tramo."""
    def f(p, j=0):
        best, bi, bt = 1e9, 0, 0.0
        for i in range(len(points) - 1):
            a, b = points[i], points[i + 1]
            ab = vsub(b, a)
            t = clamp01(vdot(vsub(p, a), ab) / max(vdot(ab, ab), 1e-9))
            d = vlen(vsub(p, vadd(a, vmul(ab, t))))
            if d < best:
                best, bi, bt = d, i, t
        if bi + 1 >= len(bones):
            return {bones[-1]: 1.0}
        k = smoothstep(0.55, 1.0, bt)
        if k <= 0.0:
            return {bones[bi]: 1.0}
        return {bones[bi]: 1.0 - k, bones[bi + 1]: k}
    return f


def hose_w(points, bones, spreads):
    """Pesos de manguera: points[i] es el pivote de bones[i]; la transicion entre bones[i-1] y bones[i] ocupa
    spreads[i-1] metros a cada lado de points[i] (mas ancha que chain_w: el codo se dobla en curva, no en angulo).
    Mas alla del ultimo punto manda el ultimo hueso."""
    segs = [vsub(points[i + 1], points[i]) for i in range(len(points) - 1)]
    lens = [vlen(d) for d in segs]
    acc = [0.0]
    for l in lens:
        acc.append(acc[-1] + l)

    def f(p, j=0):
        best, bs = 1e9, 0.0
        for i, ab in enumerate(segs):
            a = points[i]
            t = vdot(vsub(p, a), ab) / max(vdot(ab, ab), 1e-9)
            t = max(0.0, t) if i == len(segs) - 1 else clamp01(t)
            d = vlen(vsub(p, vadd(a, vmul(ab, t))))
            if d < best:
                best, bs = d, acc[i] + t * lens[i]
        w = {bones[0]: 1.0}
        for i in range(1, len(points)):
            h = spreads[i - 1]
            k = smoothstep(acc[i] - h, acc[i] + h, bs)
            if k > 0.0:
                w = blend_w(w, {bones[i]: 1.0}, k)
        return w
    return f


def blend_w(a, b, k):
    """Mezcla dos dicts de pesos (k = cuanto de b)."""
    out = {}
    for n, v in a.items():
        out[n] = out.get(n, 0.0) + v * (1.0 - k)
    for n, v in b.items():
        out[n] = out.get(n, 0.0) + v * k
    return {n: v for n, v in out.items() if v > 1e-4}


# ---------- malla ----------

class MB:
    """Vertices en Unity, caras con un atributo por cara (tupla RGB = mascara del eco, o int = celda de la paleta),
    pesos por vertice. Cada primitiva da sus propios vertices."""

    def __init__(self, q=1.0):
        self.q = q              # calidad: 1 = LOD0, ~0,5 = LOD1 (multiplica los lados y anillos)
        self.verts, self.weights, self.faces, self.attrs = [], [], [], []
        self.vuv = {}           # UV0 propia por vertice (ojos de dibujo); el resto usa la del atributo de la cara

    def n(self, k, lo=3):
        """Numero de lados escalado por la calidad."""
        return max(lo, int(round(k * self.q)))

    @staticmethod
    def _w(w, p, j):
        return dict(w(p, j)) if callable(w) else dict(w)

    @staticmethod
    def _a(a, j, i):
        return a(j, i) if callable(a) else a

    def v(self, p, w):
        self.verts.append(tuple(p))
        self.weights.append(w)
        return len(self.verts) - 1

    def center(self, idx):
        k = 1.0 / len(idx)
        return tuple(sum(self.verts[i][a] for i in idx) * k for a in range(3))

    def face(self, idx, attr, out):
        """Cara con la normal hacia 'out' (vector Unity); invierte el orden si hace falta."""
        clean = []
        for i in idx:
            if not clean or (i != clean[-1] and self.verts[i] != self.verts[clean[-1]]):
                clean.append(i)
        while len(clean) > 1 and self.verts[clean[0]] == self.verts[clean[-1]]:
            clean.pop()
        if len(clean) < 3:
            return
        pts = [Vector(self.verts[i]) for i in clean]
        n = Vector((0.0, 0.0, 0.0))
        for i in range(len(pts)):
            n += pts[i].cross(pts[(i + 1) % len(pts)])
        if n.length < 1e-12:
            return
        if n.dot(Vector(out)) < 0.0:
            clean.reverse()
        self.faces.append(tuple(clean))
        self.attrs.append(attr)

    def tris(self):
        return sum(len(f) - 2 for f in self.faces)

    # -- primitivas --

    def ellip(self, c, r, nu, nv, attr, w, e=1.0, rot_e=None, lumpy=0.0, seed=0, squash=None, eye_uv=False):
        """Elipsoide (e < 1: mas cuadrado, superelipsoide). attr y w pueden ser funciones (j, i) / (p, j).
        eye_uv: UV0 del ojo de dibujo = (-x, y) del elipsoide unidad (mirando a +Z: el lado +u queda a la derecha de
        quien lo mira de frente)."""
        nu, nv = self.n(nu, 5), self.n(nv, 3)

        def sp(a):
            return math.copysign(abs(a) ** e, a)

        def P(j, i):
            th = math.pi * j / nv
            ph = TAU * i / nu
            k = 1.0
            if lumpy > 0.0 and 0 < j < nv:
                h = math.sin(j * 12.9898 + i * 78.233 + seed * 37.719) * 43758.5453
                k += lumpy * ((h - math.floor(h)) * 2.0 - 1.0)
            loc = (r[0] * sp(math.sin(th)) * sp(math.sin(ph)) * k, r[1] * sp(math.cos(th)) * k,
                   r[2] * sp(math.sin(th)) * sp(math.cos(ph)) * k)
            if squash is not None:
                loc = squash(loc)
            return vadd(c, rot(rot_e, loc))

        top = self.v(P(0, 0), self._w(w, P(0, 0), 0))
        bot = self.v(P(nv, 0), self._w(w, P(nv, 0), nv))
        rings = [[self.v(P(j, i), self._w(w, P(j, i), j)) for i in range(nu)] for j in range(1, nv)]
        if eye_uv:
            def euv(j, i):
                th, ph = math.pi * j / nv, TAU * i / nu
                return (-sp(math.sin(th)) * sp(math.sin(ph)), sp(math.cos(th)))
            self.vuv[top], self.vuv[bot] = euv(0, 0), euv(nv, 0)
            for j in range(1, nv):
                for i in range(nu):
                    self.vuv[rings[j - 1][i]] = euv(j, i)
        for i in range(nu):
            i2 = (i + 1) % nu
            f = [top, rings[0][i], rings[0][i2]]
            self.face(f, self._a(attr, 0, i), vsub(self.center(f), c))
            f = [bot, rings[-1][i2], rings[-1][i]]
            self.face(f, self._a(attr, nv - 1, i), vsub(self.center(f), c))
            for j in range(len(rings) - 1):
                q = [rings[j][i], rings[j][i2], rings[j + 1][i2], rings[j + 1][i]]
                self.face(q, self._a(attr, j + 1, i), vsub(self.center(q), c))

    def lathe(self, c, prof, nu, attr, w, sx=1.0, sz=1.0, phi=(0.0, 360.0), rot_e=None, deform=None,
              two_sided=False, cap=True, thick=0.0):
        """Superficie de revolucion alrededor del eje Y local: prof = [(y, r), ...] de abajo arriba (r = 0: polo).
        phi en grados desde +Z hacia +X; si no es la vuelta completa es una hoja (two_sided la duplica hacia dentro).
        deform(p_local, j, ang) -> p_local para deformar antes de girar.
        thick: con two_sided, la capa de dentro se acerca 'thick' metros al eje (hoja con grosor, ver grid)."""
        full = abs(phi[1] - phi[0]) >= 359.9
        nu = self.n(nu, 5)
        cols = nu if full else nu + 1

        def P(j, i):
            y, r = prof[j]
            a = math.radians(lerp(phi[0], phi[1], i / nu))
            loc = (r * sx * math.sin(a), y, r * sz * math.cos(a))
            if deform is not None:
                loc = deform(loc, j, a)
            return vadd(c, rot(rot_e, loc))

        def axis(j):
            return vadd(c, rot(rot_e, (0.0, prof[j][0], 0.0)))

        for side in ((1, -1) if (two_sided and not full) else (1,)):
            idx = []
            for j in range(len(prof)):
                if prof[j][1] <= 1e-6 and full:
                    p = P(j, 0)
                    vi = self.v(p, self._w(w, p, j))
                    idx.append([vi] * cols)
                else:
                    def Q(j, i):
                        if side > 0 or thick <= 0.0:
                            return P(j, i)
                        p = P(j, i)
                        return vsub(p, vmul(vnorm(vsub(p, axis(j))), thick))
                    idx.append([self.v(Q(j, i), self._w(w, P(j, i), j)) for i in range(cols)])
            for j in range(len(prof) - 1):
                for i in range(nu):
                    i2 = (i + 1) % cols if full else i + 1
                    q = [idx[j][i], idx[j][i2], idx[j + 1][i2], idx[j + 1][i]]
                    cc = self.center(q)
                    ax = vlerp(axis(j), axis(j + 1), 0.5)
                    self.face(q, self._a(attr, j, i), vmul(vsub(cc, ax), side))
            if cap and full:
                for j, sgn in ((0, -1.0), (len(prof) - 1, 1.0)):
                    if prof[j][1] > 1e-6:
                        cv = self.v(axis(j), self._w(w, axis(j), j))
                        up = rot(rot_e, (0.0, sgn, 0.0))
                        for i in range(nu):
                            self.face([idx[j][i], idx[j][(i + 1) % cols], cv], self._a(attr, j, i), up)

    def tube(self, path, radii, sides, attr, w, cap0=True, cap1=True, flat=None, closed=False, twist=0.0):
        """Tubo por una polilinea con un radio por punto (marco de transporte paralelo, sin giros bruscos).
        flat = (k, up): aplana la seccion en la direccion 'up' (k < 1). closed: lazo cerrado (eslabones)."""
        sides = self.n(sides, 3)
        n = len(path)
        frames = []
        d0 = vnorm(vsub(path[1], path[0]))
        ref = (0.0, 0.0, 1.0) if abs(d0[2]) < 0.9 else (1.0, 0.0, 0.0)
        s1 = vnorm(vcross(d0, ref))
        for i in range(n):
            if closed:
                a, b = path[(i - 1) % n], path[(i + 1) % n]
            else:
                a, b = path[max(0, i - 1)], path[min(n - 1, i + 1)]
            d = vnorm(vsub(b, a))
            s1 = vnorm(vsub(s1, vmul(d, vdot(s1, d))))
            if vlen(s1) < 1e-6:
                s1 = vnorm(vcross(d, (0.0, 1.0, 0.0) if abs(d[1]) < 0.9 else (1.0, 0.0, 0.0)))
            s2 = vcross(s1, d)
            frames.append((s1, s2))
        rings = []
        for i in range(n):
            s1, s2 = frames[i]
            ring = []
            for k in range(sides):
                ang = TAU * k / sides + twist
                ca, sa = math.cos(ang) * radii[i], math.sin(ang) * radii[i]
                off = vadd(vmul(s1, ca), vmul(s2, sa))
                if flat is not None:
                    up = flat[1]
                    off = vsub(off, vmul(up, vdot(off, up) * (1.0 - flat[0])))
                p = vadd(path[i], off)
                ring.append(self.v(p, self._w(w, p, i)))
            rings.append(ring)
        segs = n if closed else n - 1
        for i in range(segs):
            i1 = (i + 1) % n
            for k in range(sides):
                k2 = (k + 1) % sides
                q = [rings[i][k], rings[i][k2], rings[i1][k2], rings[i1][k]]
                cc = self.center(q)
                self.face(q, self._a(attr, i, k), vsub(cc, vlerp(path[i], path[i1], 0.5)))
        if not closed:
            for end, ok, nb in ((0, cap0, 1), (n - 1, cap1, n - 2)):
                if not ok:
                    continue
                if radii[end] <= 1e-6:
                    continue
                tip = self.v(path[end], self._w(w, path[end], end))
                d = vsub(path[end], path[nb])
                for k in range(sides):
                    self.face([rings[end][k], rings[end][(k + 1) % sides], tip], self._a(attr, end, k), d)

    def grid(self, P, attr, w, out, two_sided=False, closed_u=False, thick=0.0):
        """Hoja de cuadrilateros: P[j][i] (filas j, columnas i). out(c, j, i) -> vector hacia el lado visible.
        two_sided: segunda capa con sus propios vertices y la normal contraria (telas abiertas).
        thick: la segunda capa se mete 'thick' metros hacia el lado de atras (tela con grosor). Con las dos capas en el
        mismo sitio el contorno de casco invertido (RH-06) de la capa de atras pelea en profundidad con la de delante."""
        nv, nu = len(P), len(P[0])
        for sgn in ((1.0, -1.0) if two_sided else (1.0,)):
            def pos(j, i):
                if sgn > 0.0 or thick <= 0.0:
                    return P[j][i]
                return vsub(P[j][i], vmul(vnorm(out(P[j][i], j, i)), thick))
            idx = [[self.v(pos(j, i), self._w(w, P[j][i], j)) for i in range(nu)] for j in range(nv)]
            for j in range(nv - 1):
                for i in range(nu if closed_u else nu - 1):
                    i2 = (i + 1) % nu
                    q = [idx[j][i], idx[j][i2], idx[j + 1][i2], idx[j + 1][i]]
                    cc = self.center(q)
                    self.face(q, self._a(attr, j, i), vmul(out(cc, j, i), sgn))

    def finger(self, pts, r, sides, attr, w):
        """Dedo de guante: tubo de radio casi constante (adelgaza un 15 %) por pts, con la punta redonda."""
        n = len(pts)
        self.tube(pts, [r * (1.0 - 0.15 * k / (n - 1.0)) for k in range(n)], sides, attr, w, cap0=False, cap1=False)
        self.ellip(pts[-1], (r * 0.85, r * 0.85, r * 0.85), sides, max(3, sides // 2 + 1), attr, w)

    def cone(self, base, tip, r, sides, attr, w, attr_tip=None):
        """Cono de la base al pico (con tapa). attr_tip: atributo de las caras laterales (p. ej. punta deshilachada)."""
        self.tube([base, tip], [r, 0.0], sides, attr_tip if attr_tip is not None else attr, w)

    def slab(self, outline, thick, attr, w, attr_side=None):
        """Placa: contorno plano en orden (abanico desde el centroide, forma estrellada) extruido 'thick' (vector)."""
        m = len(outline)
        c = vmul(tuple(sum(p[a] for p in outline) for a in range(3)), 1.0 / m)
        half = vmul(thick, 0.5)
        top = [vadd(p, half) for p in outline]
        bot = [vsub(p, half) for p in outline]
        it = [self.v(p, self._w(w, p, 0)) for p in top]
        ib = [self.v(p, self._w(w, p, 0)) for p in bot]
        ct = self.v(vadd(c, half), self._w(w, c, 0))
        cb = self.v(vsub(c, half), self._w(w, c, 0))
        for i in range(m):
            i2 = (i + 1) % m
            self.face([it[i], it[i2], ct], attr, thick)
            self.face([ib[i], ib[i2], cb], attr, vmul(thick, -1.0))
            q = [it[i], it[i2], ib[i2], ib[i]]
            self.face(q, attr_side if attr_side is not None else attr, vsub(self.center(q), c))


# ---------- armature ----------

def build_armature(bones, name="Model"):
    """bones: [(nombre, pivote en Unity, padre)]. Huesos con rotacion identidad en reposo (cola hacia +Y)."""
    data = bpy.data.armatures.new(name + "_Rig")
    arm = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(arm)
    arm.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for bname, p, parent in bones:
        e = data.edit_bones.new(bname)
        e.head = U(p)
        e.tail = U((p[0], p[1] + 0.05, p[2]))
        e.roll = 0.0
        e.use_connect = False
        if parent:
            e.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    return arm


# ---------- objetos de malla ----------

PALETTE_N = 4   # paleta 4x4 (el Tio)
PREVIEW_PALETTE = []   # colores de las celdas (hex) para el color de vertice de la vista previa


def cell_uv(c):
    """Centro de la celda c (0-15, fila 0 arriba) de la paleta 4x4."""
    return ((c % PALETTE_N + 0.5) / PALETTE_N, 1.0 - (c // PALETTE_N + 0.5) / PALETTE_N)


def make_mesh_object(mb, name, arm, smooth=True, outward=False):
    me = bpy.data.meshes.new(name)
    faces = [tuple(reversed(f)) for f in mb.faces] if outward else mb.faces   # U() refleja X: invierte el orden
    me.from_pydata([tuple(U(v)) for v in mb.verts], [], faces)
    me.update()
    if smooth:
        me.shade_smooth()
    else:
        me.shade_flat()
    col = me.color_attributes.new("Color", 'FLOAT_COLOR', 'CORNER')
    uvl = me.uv_layers.new(name="UVMap")
    for poly, a in zip(me.polygons, mb.attrs):
        if isinstance(a, int):
            # color de vertice = color de la celda (solo para ver el modelo en Blender; Simple Lit no lo usa)
            h = (PREVIEW_PALETTE[a] or "#000000").lstrip("#") if a < len(PREVIEW_PALETTE) else "000000"
            c, uv = tuple(int(h[k:k + 2], 16) / 255.0 for k in (0, 2, 4)), cell_uv(a)
        else:
            c, uv = a, (0.5, 0.5)
        for li in poly.loop_indices:
            col.data[li].color = (c[0], c[1], c[2], 1.0)
            uvl.data[li].uv = mb.vuv.get(me.loops[li].vertex_index, uv)
    me.color_attributes.active_color = col
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    groups = {}
    for i, w in enumerate(mb.weights):
        total = sum(w.values())
        for bname, val in w.items():
            if bname not in groups:
                groups[bname] = obj.vertex_groups.new(name=bname)
            groups[bname].add([i], val / total, 'REPLACE')
    obj.parent = arm
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    return obj


def check_weights(mb, bone_names):
    bad = set()
    for w in mb.weights:
        for n in w:
            if n not in bone_names:
                bad.add(n)
    if bad:
        raise RuntimeError("pesos con huesos que no existen: " + ", ".join(sorted(bad)))


# ---------- poses y acciones ----------

def expand(pose, mirrored):
    """Pose con claves "Base" -> lado derecho = v, izquierdo = espejo (x, -y, -z). mirrored: lista de bases.
    Las bases se escriben sin lado ("Arm", "Coat_B2") y el hueso se llama Base_L / Base_R, o Base_L2 si la base
    termina en 2 (Coat_B2 -> Coat_B_L2)."""
    p = dict(pose)
    off = dict(p.pop("off", {}))
    sc = dict(p.pop("scale", {}))

    def side(base, t):
        if base[-1].isdigit():
            return base[:-1] + "_" + t + base[-1]
        return base + "_" + t

    for base in mirrored:
        v = p.pop(base, None)
        if v is not None:
            p.setdefault(side(base, "R"), v)
            p.setdefault(side(base, "L"), (v[0], -v[1], -v[2]))
        v = off.pop(base, None)
        if v is not None:
            off.setdefault(side(base, "R"), v)
            off.setdefault(side(base, "L"), (-v[0], v[1], v[2]))
        v = sc.pop(base, None)
        if v is not None:
            sc.setdefault(side(base, "R"), v)
            sc.setdefault(side(base, "L"), v)
    return p, off, sc


def _fcurves(action, arm):
    slot = action.slots.new(id_type='OBJECT', name=arm.name)
    layer = action.layers.new("Layer")
    strip = layer.strips.new(type='KEYFRAME')
    return strip.channelbag(slot, ensure=True).fcurves


def bake_actions(arm, bones, clips, prefix, mirrored):
    """clips: [(nombre, duracion s, fn(t) -> pose, bucle)]. Crea una accion "<prefix>_<nombre>" por clip."""
    lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    if arm.animation_data is None:
        arm.animation_data_create()
    order = [b[0] for b in bones]
    made = []
    for (name, length, fn, loop) in clips:
        action = bpy.data.actions.new(prefix + "_" + name)
        action.use_fake_user = True
        fcs = _fcurves(action, arm)
        n = int(round(length * FPS))
        series, prev = {}, {}
        for f in range(n + 1):
            t = f / FPS
            if loop and f == n:
                t = 0.0       # el ultimo fotograma repite el primero: el bucle cierra sin salto
            rots, offs, scs = expand(fn(t), mirrored)
            for b in rots:
                if b not in order:
                    raise RuntimeError("%s: hueso desconocido %s" % (name, b))
            for bname in order:
                v = rots.get(bname, (0.0, 0.0, 0.0))
                q = v if isinstance(v, Quaternion) else euler(*v)
                bq = Uq(q)
                pq = prev.get(bname)
                if pq is not None and pq.dot(bq) < 0.0:
                    bq = -bq
                prev[bname] = bq
                ser = series.setdefault(bname, ([], [], []))
                ser[0].append((f, tuple(bq)))
                ser[1].append((f, tuple(U(offs.get(bname, (0.0, 0.0, 0.0))))))
                ser[2].append((f, tuple(scs.get(bname, (1.0, 1.0, 1.0)))))
        for bname, (qs, ls, ss) in series.items():
            for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3), ("scale", ss, 3)):
                for idx in range(count):
                    fc = fcs.new('pose.bones["%s"].%s' % (bname, path), index=idx, group_name=bname)
                    fc.keyframe_points.add(len(data))
                    co = []
                    for (f, v) in data:
                        co += [float(f), float(v[idx])]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [lin] * len(data))
                    fc.update()
        action.use_frame_range = True
        action.frame_start = 0
        action.frame_end = n
        action.use_cyclic = loop
        made.append((action.name, n))
    return made


# ---------- construir, guardar y exportar ----------

def log(tag, msg):
    print("[%s] %s" % (tag, msg), flush=True)


def build(tag, bones, lods, clips, mirrored, smooth=True, outward=False):
    """lods: [(nombre_objeto, funcion(mb) que llena la malla, calidad)]. Devuelve (arm, objetos, informe).
    outward: caras hacia fuera en Unity (ver cabecera; RH-06 lo activa en los tres ecos)."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.unit_settings.system = 'METRIC'
    scene.unit_settings.scale_length = 1.0
    arm = build_armature(bones)
    names = set(b[0] for b in bones)
    objs, report = [], {"bones": len(bones), "lods": {}, "clips": {}}
    for oname, fill, q in lods:
        mb = MB(q)
        fill(mb)
        check_weights(mb, names)
        objs.append(make_mesh_object(mb, oname, arm, smooth, outward))
        lo = [min(v[a] for v in mb.verts) for a in range(3)]
        hi = [max(v[a] for v in mb.verts) for a in range(3)]
        report["lods"][oname] = {"tris": mb.tris(), "verts": len(mb.verts),
                                 "min": [round(x, 3) for x in lo], "max": [round(x, 3) for x in hi]}
        log(tag, "%s: %d tris, %d vertices, limites %s a %s" % (oname, mb.tris(), len(mb.verts),
                                                              report["lods"][oname]["min"], report["lods"][oname]["max"]))
    made = bake_actions(arm, bones, clips, tag, mirrored)
    for (nm, n), c in zip(made, clips):
        report["clips"][nm] = {"frames": n, "length": c[1], "loop": c[3]}
    log(tag, "huesos: %d | acciones: %s" % (len(bones), ", ".join("%s(%d)" % m for m in made)))
    first = bpy.data.actions[made[0][0]]
    arm.animation_data.action = first
    if len(first.slots) > 0:
        arm.animation_data.action_slot = first.slots[0]
    scene.frame_start, scene.frame_end = 0, made[0][1]
    return arm, objs, report


def save_and_export(tag, arm, objs, blend_path, fbx_path, report_path, report):
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=blend_path, compress=True)
    log(tag, "blend: %s (%.0f KB)" % (blend_path, os.path.getsize(blend_path) / 1024.0))
    # El FBX lleva el reposo como pose de los nodos (las acciones van aparte, una toma por accion)
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()
    os.makedirs(os.path.dirname(fbx_path), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    for m in objs:
        m.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(
        filepath=fbx_path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=False, mesh_smooth_type='OFF', colors_type='LINEAR', use_tspace=False,
        use_custom_props=False, add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X',
        use_armature_deform_only=False, armature_nodetype='NULL',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0, path_mode='AUTO', embed_textures=False, use_metadata=True)
    log(tag, "FBX: %s (%.0f KB)" % (fbx_path, os.path.getsize(fbx_path) / 1024.0))
    with open(report_path, "w", encoding="utf-8") as fh:
        json.dump(report, fh, indent=1, ensure_ascii=False)
        fh.write("\n")


def write_palette(path, cells, size=64):
    """PNG de 4x4 celdas planas (hex sRGB). cells: lista de hasta 16 colores ("#RRGGBB" o None = negro)."""
    img = bpy.data.images.new(os.path.basename(path), size, size, alpha=False)
    cs = size // PALETTE_N
    px = [0.0] * (size * size * 4)
    for c in range(PALETTE_N * PALETTE_N):
        h = cells[c] if c < len(cells) and cells[c] else "#000000"
        h = h.lstrip("#")
        rgb = [int(h[k:k + 2], 16) / 255.0 for k in (0, 2, 4)]
        cx, cy = c % PALETTE_N, PALETTE_N - 1 - c // PALETTE_N    # fila 0 arriba (Blender cuenta desde abajo)
        for y in range(cy * cs, (cy + 1) * cs):
            for x in range(cx * cs, (cx + 1) * cs):
                o = (y * size + x) * 4
                px[o:o + 4] = [rgb[0], rgb[1], rgb[2], 1.0]
    img.pixels = px
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    bpy.data.images.remove(img)


# ---------- vista previa (prueba de silueta en Blender, para revisar antes de Unity) ----------

def W(p):
    """Unity -> mundo de Blender."""
    return Vector((-p[0], -p[2], p[1]))


def preview(arm, out_path, shots, height, res=(1600, 560)):
    """Hoja de poses en fila: shots = [(accion, segundo, yaw_grados)]. Silueta negra sobre #33445C (style.md 3.1)
    arriba y color de vertice (R nucleo, G deshilachado) abajo."""
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_WORKBENCH'
    scene.display.shading.light = 'FLAT'
    scene.render.resolution_x, scene.render.resolution_y = res[0], res[1] // 2
    scene.render.film_transparent = False
    world = bpy.data.worlds.new("W") if scene.world is None else scene.world
    scene.world = world
    world.color = (0.033, 0.058, 0.105)
    scene.display.shading.background_type = 'VIEWPORT'
    scene.display.shading.background_color = (0.033, 0.058, 0.105)
    meshes = [o for o in scene.objects if o.type == 'MESH']
    lod0 = [o for o in meshes if o.name.endswith("LOD0")]
    for o in meshes:
        o.hide_render = o not in lod0
    # copias: una por toma, separadas en X
    gap = height * 0.85
    copies = []
    for k, (act, sec, yaw) in enumerate(shots):
        a2 = arm.copy()
        a2.data = arm.data
        a2.animation_data_clear()
        a2.animation_data_create()
        ac = bpy.data.actions[act]
        a2.animation_data.action = ac
        if len(ac.slots) > 0:
            a2.animation_data.action_slot = ac.slots[0]
        scene.collection.objects.link(a2)
        x = (k - (len(shots) - 1) / 2.0) * gap
        a2.location = W((x, 0.0, 0.0))
        a2.rotation_euler = (math.radians(90.0), 0.0, math.radians(-yaw))
        for o in lod0:
            m2 = o.copy()
            m2.parent = a2
            m2.modifiers["Armature"].object = a2
            scene.collection.objects.link(m2)
            copies.append(m2)
        copies.append(a2)
        # cada copia en su fotograma: se usa la NLA para desplazar el tiempo
        a2.animation_data.action = None
        tr = a2.animation_data.nla_tracks.new()
        st = tr.strips.new(act, 0, ac)
        st.frame_start = 1000 - int(round(sec * FPS))
        st.frame_end = st.frame_start + (ac.frame_range[1] - ac.frame_range[0])
    for o in lod0:
        o.hide_render = True
    scene.frame_set(1000)
    cam_d = bpy.data.cameras.new("Cam")
    cam_d.type = 'ORTHO'
    cam_d.ortho_scale = max(gap * len(shots), height * 1.15 * (res[0] / (res[1] / 2)))
    cam = bpy.data.objects.new("Cam", cam_d)
    scene.collection.objects.link(cam)
    cam.location = W((0.0, height * 0.5, -30.0))
    cam.rotation_euler = (math.radians(90.0), 0.0, math.radians(180.0))
    scene.camera = cam
    paths = []
    for mode in ("silueta", "color"):
        sh = scene.display.shading
        if mode == "silueta":
            sh.color_type = 'SINGLE'
            sh.single_color = (0.0, 0.0, 0.0)
            sh.background_color = (0.033, 0.058, 0.105)
        else:
            sh.color_type = 'VERTEX'
            sh.background_color = (0.45, 0.47, 0.5)
            sh.light = 'STUDIO'
        p = out_path.replace(".png", "_" + mode + ".png")
        scene.render.filepath = p
        bpy.ops.render.render(write_still=True)
        paths.append(p)
        sh.light = 'FLAT'
    return paths
