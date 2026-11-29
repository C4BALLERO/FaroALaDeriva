# Faro a la Deriva - Islas fijas de la Zona 2 (F4-05), Blender. Primitivas compartidas por las ruinas y la mina:
# tornos con eje libre (columnas, tambores, velas), rocas por ruido (cascotes, mineral), ruido determinista y UV por
# proyección de caja sobre objetos ya creados (la boca de la mina, tras el booleano). Todo en ejes de Unity sobre
# ent_veg.Mesh (U.W() al crear vértices). Azar: random.Random(semilla) de cada modelo, nunca el global.

import math
import random

import bmesh
from mathutils import Vector

import ent_util as U

UP = Vector((0.0, 1.0, 0.0))
X = Vector((1.0, 0.0, 0.0))
Z = Vector((0.0, 0.0, 1.0))


class Noise:
    """Ruido 3D suave y determinista: suma de ondas con dirección, frecuencia y fase aleatorias."""

    def __init__(self, seed, waves=14, f0=0.35, f1=2.4):
        rng = random.Random(seed)
        self.w = []
        for k in range(waves):
            d = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
            f = f0 * (f1 / f0) ** (k / max(1, waves - 1))
            self.w.append((d, f, rng.uniform(0, 2 * math.pi), 1.0 / (1.0 + f * 1.6)))
        self.norm = 1.0 / math.sqrt(sum(a * a for *_, a in self.w) * 0.5)

    def __call__(self, p):
        return sum(a * math.sin(d.dot(p) * f + ph) for d, f, ph, a in self.w) * self.norm


def lathe(m, c, prof, n, mat, up=UP, side=X, rng=None, jitter=0.0, flute=0.0, nfl=0, u_rep=2.0, tile=2.0,
          cap_top=True, cap_bottom=False):
    """Torno: anillos (h, r) a lo largo de 'up' desde 'c'. jitter: el último anillo sube o baja al azar (rotura).
    flute: estrías (fracción del radio, nfl estrías). UV: U alrededor (u_rep vueltas), V = h / tile."""
    up = up.normalized()
    a = side.normalized()
    b = up.cross(a).normalized()
    rings = []
    last = len(prof) - 1
    for i, (h, r) in enumerate(prof):
        ring = []
        for j in range(n):
            ang = 2 * math.pi * j / n
            rr = r * (1.0 - flute * 0.5 * (1.0 + math.cos(nfl * ang))) if flute else r
            hh = h + (rng.uniform(-jitter, jitter) if (jitter and i == last) else 0.0)
            p = c + up * hh + (a * math.sin(ang) + b * math.cos(ang)) * rr
            ring.append((m.vert(p), p, hh))
        rings.append(ring)
    for i in range(len(rings) - 1):
        ra, rb = rings[i], rings[i + 1]
        for j in range(n):
            k = (j + 1) % n
            u0, u1 = u_rep * j / n, u_rep * (j + 1) / n
            mid = (ra[j][1] + rb[k][1]) * 0.5
            axis_pt = c + up * up.dot(mid - c)
            m.face([ra[j][0], ra[k][0], rb[k][0], rb[j][0]],
                   [(u0, ra[j][2] / tile), (u1, ra[k][2] / tile), (u1, rb[k][2] / tile), (u0, rb[j][2] / tile)],
                   mat, mid - axis_pt)
    if cap_top:
        _cap(m, rings[-1], c, up, mat, tile, rng, jitter)
    if cap_bottom:
        _cap(m, rings[0], c, -up, mat, tile, None, 0.0)
    return rings


def _cap(m, ring, c, up, mat, tile, rng, jitter):
    """Tapa con vértices propios (arista viva). Con jitter, el centro queda algo hundido (fractura)."""
    pts = [p for _, p, _ in ring]
    center = sum(pts, Vector()) / len(pts)
    if jitter and rng is not None:
        center = center - up * rng.uniform(0.0, jitter * 0.5)
    cv = m.vert(center)
    vs = [m.vert(p) for p in pts]
    for j in range(len(vs)):
        k = (j + 1) % len(vs)
        m.face([vs[j], vs[k], cv], [(pts[j].x / tile, pts[j].z / tile), (pts[k].x / tile, pts[k].z / tile),
                                    (center.x / tile, center.z / tile)], mat, up)


def rock(m, c, size, mat, seed, subdiv=2, amp=0.22, flat_bottom=None, tile=1.5):
    """Roca: icosfera deformada por ruido (vértices compartidos: sombreado suave). size = (x, y, z) en metros.
    flat_bottom: altura (Unity) por debajo de la cual se aplana (apoya en el suelo)."""
    noise = Noise(seed, waves=8, f0=0.8, f1=3.5)
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=subdiv, radius=1.0)
    verts = {}
    for v in tmp.verts:
        d = Vector((v.co.x, v.co.y, v.co.z)).normalized()
        r = 1.0 + amp * noise(d * 1.7)
        p = c + Vector((d.x * size[0], d.y * size[1], d.z * size[2])) * 0.5 * r
        if flat_bottom is not None and p.y < flat_bottom:
            p.y = flat_bottom
        verts[v.index] = (m.vert(p), p)
    for f in tmp.faces:
        ids = [v.index for v in f.verts]
        ps = [verts[i][1] for i in ids]
        fc = sum(ps, Vector()) / len(ps)
        out = fc - c
        n = (ps[1] - ps[0]).cross(ps[2] - ps[0])
        nn = n if n.dot(out) >= 0 else -n
        m.face([verts[i][0] for i in ids], [box_uv(p, nn, tile) for p in ps], mat, out)
    tmp.free()


def box_uv(p, n, tile):
    """Proyección de caja (Unity): eje dominante de la normal."""
    ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
    if ay >= ax and ay >= az:
        return (p.x / tile, p.z / tile)
    if ax >= az:
        return (p.z / tile, p.y / tile)
    return (p.x / tile, p.y / tile)


def reproject_box_uv(obj, tile):
    """UV de caja sobre un objeto de Blender ya creado (coordenadas de Blender -> Unity, normal por cara)."""
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        nb = f.normal
        n = Vector((-nb.x, nb.z, -nb.y))
        for loop in f.loops:
            co = loop.vert.co
            p = Vector((-co.x, co.z, -co.y))
            loop[uv].uv = box_uv(p, n, tile)
    bm.to_mesh(obj.data)
    bm.free()


def rot_y(v, deg):
    r = math.radians(deg)
    c, s = math.cos(r), math.sin(r)
    return Vector((v.x * c + v.z * s, v.y, -v.x * s + v.z * c))


def axes(yaw=0.0, pitch=0.0, roll=0.0):
    """Ejes (x, y, z) de una caja girada: yaw en Y, después pitch en X y roll en Z (grados, ejes locales)."""
    ux, uy, uz = X.copy(), UP.copy(), Z.copy()

    def rot(v, axis, deg):
        r = math.radians(deg)
        axis = axis.normalized()
        return v * math.cos(r) + axis.cross(v) * math.sin(r) + axis * axis.dot(v) * (1 - math.cos(r))
    ux, uy = rot(ux, uz, roll), rot(uy, uz, roll)
    uy, uz = rot(uy, ux, pitch), rot(uz, ux, pitch)
    ux, uy, uz = rot_y(ux, yaw), rot_y(uy, yaw), rot_y(uz, yaw)
    return ux, uy, uz


def tris_of(obj):
    return U.tris(obj)
