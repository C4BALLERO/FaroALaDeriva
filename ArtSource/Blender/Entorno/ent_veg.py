# Faro a la Deriva - Entorno realista (Blender). Utilidades de vegetación procedural (paso "trees"): tubos con UV
# para troncos y ramas, tarjetas de hojas y normales propias. Todo en ejes de Unity (Y arriba); los vértices pasan a
# Blender con U.W(). Determinista: cada modelo usa su propio random.Random(semilla), nunca el azar global.

import math

import bmesh
import bpy
from mathutils import Vector

import ent_util as U

UP = Vector((0.0, 1.0, 0.0))


def uvec(x, y, z):
    return Vector((x, y, z))


def _perp(t):
    """Un vector perpendicular a t (para el marco de un tubo)."""
    ref = Vector((1.0, 0.0, 0.0)) if abs(t.x) < 0.9 else Vector((0.0, 0.0, 1.0))
    n = t.cross(ref)
    return n.normalized()


class Mesh:
    """Malla en construcción: caras con material, UV y normal propia opcional por vértice (follaje)."""

    def __init__(self, name, mats):
        self.name = name
        self.mats = mats
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new("UVMap")
        self.vnormals = []          # normal de Unity por vértice o None (sombreado suave normal)
        self.scale = 1.0            # escala de salida (tocón de la palmera: su visual va a 0,8 en el prefab)

    def vert(self, p, normal=None):
        q = p * self.scale
        v = self.bm.verts.new(U.W(q.x, q.y, q.z))
        self.vnormals.append(None if normal is None else normal.normalized())
        return v

    def face(self, verts, uvs, mat, outward=None):
        """Cara con UV; 'outward' (Unity) orienta la normal geométrica (el FBX invierte la X)."""
        f = self.bm.faces.new(verts)
        for loop, c in zip(f.loops, uvs):
            loop[self.uv].uv = c
        f.material_index = self.mats.index(mat)
        if outward is not None:
            f.normal_update()
            if f.normal.dot(U.W(outward.x, outward.y, outward.z)) < 0:
                f.normal_flip()
        return f

    # ---------- Tubos ----------

    def tube(self, pts, radii, nrad, mat, u_rep=1.0, v_len=1.0, v0=0.0, radius_fn=None, cap_end=False, cap_uv=None):
        """Tubo por la polilínea 'pts' (Vector de Unity) con 'radii'. UV: U alrededor (u_rep vueltas de textura),
        V a lo largo (v_len metros por textura). radius_fn(i, ang, r) deforma el radio (raíces, anillos).
        Devuelve los anillos de vértices."""
        n = len(pts)
        tangents = []
        for i in range(n):
            a = pts[max(0, i - 1)]
            b = pts[min(n - 1, i + 1)]
            tangents.append((b - a).normalized())
        normal = _perp(tangents[0])
        rings = []
        acc = v0
        for i in range(n):
            t = tangents[i]
            if i > 0:
                # Transporte paralelo del marco (sin giros bruscos)
                normal = (normal - t * normal.dot(t)).normalized()
                acc += (pts[i] - pts[i - 1]).length / v_len
            bino = t.cross(normal).normalized()
            ring = []
            for j in range(nrad):
                ang = 2 * math.pi * j / nrad
                r = radii[i] if radius_fn is None else radius_fn(i, ang, radii[i])
                ring.append(self.vert(pts[i] + (normal * math.cos(ang) + bino * math.sin(ang)) * r))
            rings.append((ring, acc))
        for i in range(n - 1):
            (ra, va), (rb, vb) = rings[i], rings[i + 1]
            c = (pts[i] + pts[i + 1]) * 0.5
            for j in range(nrad):
                k = (j + 1) % nrad
                u0, u1 = u_rep * j / nrad, u_rep * (j + 1) / nrad
                mid = (U_co(ra[j]) + U_co(rb[k])) * (0.5 / self.scale)
                self.face([ra[j], ra[k], rb[k], rb[j]], [(u0, va), (u1, va), (u1, vb), (u0, vb)], mat, mid - c)
        if cap_end:
            ring, _ = rings[-1]
            self.cap(ring, pts[-1], tangents[-1], mat, cap_uv)
        return [r for r, _ in rings]

    def cap(self, ring, center, normal, mat, cap_uv=None, center_offset=None):
        """Tapa en abanico. cap_uv = (cu, cv, ru, rv, eje_u, eje_v): proyección plana a un disco del atlas."""
        c = center if center_offset is None else center + center_offset
        cv = self.vert(c)
        for j in range(len(ring)):
            a, b = ring[j], ring[(j + 1) % len(ring)]
            pa, pb = U_co(a) / self.scale, U_co(b) / self.scale
            if cap_uv:
                cu, cvv, ru, rv, ax, ay = cap_uv
                f = lambda p: (cu + (p - center).dot(ax) * ru, cvv + (p - center).dot(ay) * rv)
                uvs = [f(pa), f(pb), (cu, cvv)]
            else:
                uvs = [(0, 0), (0, 0), (0, 0)]
            self.face([a, b, cv], uvs, mat, normal)

    # ---------- Salida ----------

    def finish(self):
        """Triangula, crea el objeto, sombreado suave y normales propias del follaje."""
        bmesh.ops.triangulate(self.bm, faces=self.bm.faces[:])
        me = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(me)
        self.bm.free()
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        for m in self.mats:
            me.materials.append(U.mat_placeholder(m))
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        me.update()
        return obj

    def apply_normals(self, obj):
        """Después de ordenar caras: normales propias (en Blender) donde se pidieron; (0,0,0) = la automática."""
        me = obj.data
        out = []
        for loop in me.loops:
            n = self.vnormals[loop.vertex_index]
            out.append((0.0, 0.0, 0.0) if n is None else tuple(U.W(n.x, n.y, n.z)))
        me.normals_split_custom_set(out)
        me.update()


def U_co(v):
    """Coordenadas de Unity de un vértice de bmesh (inversa de U.W; sin deshacer Mesh.scale: solo para orientar)."""
    return Vector((-v.co.x, v.co.z, -v.co.y))


def card(mesh, center, n, up, w, h, region, mat, rng, normal_fn, bend=0.0, droop=0.0, subdiv=1):
    """Tarjeta de hojas: plano de w x h centrado en 'center', normal 'n', 'up' = base -> punta (V de la textura).
    region = (u0, v0, u1, v1) del atlas. subdiv 1 = un quad; 2 = 2 x 2 con el centro levantado y la punta caída."""
    side = up.cross(n).normalized()
    up = n.cross(side).normalized()
    u0, v0, u1, v1 = region
    cols = subdiv + 1
    grid = []
    for iy in range(cols):
        fy = iy / subdiv
        row = []
        for ix in range(cols):
            fx = ix / subdiv
            x = (fx - 0.5) * w
            y = (fy - 0.5) * h
            lift = bend * w * (1.0 - abs(fx - 0.5) * 2.0) - droop * h * fy * fy
            p = center + side * x + up * y + n * lift
            row.append((mesh.vert(p, normal_fn(p)), (u0 + (u1 - u0) * fx, v0 + (v1 - v0) * fy)))
        grid.append(row)
    for iy in range(subdiv):
        for ix in range(subdiv):
            a, b, c, d = grid[iy][ix], grid[iy][ix + 1], grid[iy + 1][ix + 1], grid[iy + 1][ix]
            mesh.face([a[0], b[0], c[0], d[0]], [a[1], b[1], c[1], d[1]], mat, n)


def export(pairs, name):
    """FBX con los dos LOD (mismo exportador que ent_models). pairs = [(objeto, Mesh)] en orden LOD0, LOD1."""
    import ent_models
    for obj, mesh in pairs:
        ent_models._sort_by_material(obj)     # submalla 0, 1... en el orden de mats
        mesh.apply_normals(obj)               # después de ordenar (las normales propias van por esquina)
    return ent_models._export([o for o, _ in pairs], name)


def unity_bounds(objs):
    lo, hi = U.bounds(objs)
    return Vector((-hi.x, lo.z, -hi.y)), Vector((-lo.x, hi.z, -lo.y))
