# Faro a la Deriva - Entorno realista (Blender). Tablones de madera vieja con UV sobre la textura weathered_planks de
# Poly Haven (8 tablas verticales en 1 x 1 de UV, unos 2 m de largo): cada tablón toma una tabla de la textura.

import math
import random

import bmesh
import bpy
from mathutils import Vector

import ent_util as U

STRIPS = 8          # tablas de la textura a lo ancho
TEX_LENGTH = 2.0    # metros de tabla que cubre la textura en V


def plank(bm, uv, rng, center, size, yaw, roll, strip):
    """Caja de tablón en ejes de Unity: size = (ancho, grosor, largo). Extremos cortados en diagonal (rotos)."""
    w, t, l = size
    hw, ht, hl = w * 0.5, t * 0.5, l * 0.5
    # Corte de cada extremo: un lado más largo que el otro
    cut0 = rng.uniform(-0.035, 0.035)
    cut1 = rng.uniform(-0.035, 0.035)
    pts = {}
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                z = sz * hl + (cut1 if sz > 0 else cut0) * sx
                pts[(sx, sy, sz)] = Vector((sx * hw, sy * ht, z))
    cy, sy_ = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    cr, sr = math.cos(math.radians(roll)), math.sin(math.radians(roll))

    def to_world(p):
        # roll en Z (inclinación lateral), después yaw en Y, en ejes de Unity
        x, y, z = p.x * cr - p.y * sr, p.x * sr + p.y * cr, p.z
        x, z = x * cy + z * sy_, -x * sy_ + z * cy
        return U.W(center[0] + x, center[1] + y, center[2] + z)

    verts = {k: bm.verts.new(to_world(p)) for k, p in pts.items()}
    u0 = (strip % STRIPS) / STRIPS + 0.006
    u1 = (strip % STRIPS + 1) / STRIPS - 0.006
    v0 = rng.uniform(0.0, max(0.0, 1.0 - l / TEX_LENGTH))
    side = (u1 - u0) * 0.12

    def v_of(p):
        return v0 + (p.z + hl) / TEX_LENGTH

    def face(keys, uvs):
        f = bm.faces.new([verts[k] for k in keys])
        for loop, c in zip(f.loops, uvs):
            loop[uv].uv = c
        return f

    # Caras largas: U por el ancho de la tabla, V por el largo; los cantos toman una franja estrecha de la tabla
    top = [(-1, 1, -1), (1, 1, -1), (1, 1, 1), (-1, 1, 1)]
    bot = [(-1, -1, 1), (1, -1, 1), (1, -1, -1), (-1, -1, -1)]
    face(top, [(u0 if k[0] < 0 else u1, v_of(pts[k])) for k in top])
    face(bot, [(u0 if k[0] < 0 else u1, v_of(pts[k])) for k in bot])
    left = [(-1, -1, -1), (-1, -1, 1), (-1, 1, 1), (-1, 1, -1)]
    right = [(1, 1, -1), (1, 1, 1), (1, -1, 1), (1, -1, -1)]
    face(left, [(u0 if k[1] < 0 else u0 + side, v_of(pts[k])) for k in left])
    face(right, [(u1 - side if k[1] > 0 else u1, v_of(pts[k])) for k in right])
    end0 = [(-1, -1, -1), (-1, 1, -1), (1, 1, -1), (1, -1, -1)]
    end1 = [(1, -1, 1), (1, 1, 1), (-1, 1, 1), (-1, -1, 1)]
    face(end0, [(u0 if k[0] < 0 else u1, v0 + (0.02 if k[1] > 0 else 0.0)) for k in end0])
    face(end1, [(u0 if k[0] < 0 else u1, v_of(pts[k]) - (0.02 if k[1] < 0 else 0.0)) for k in end1])


def build(name, planks, material, seed):
    """planks: lista de (centro, tamaño, yaw, roll) en ejes de Unity. Devuelve un objeto con un material."""
    rng = random.Random(seed)
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for i, (c, s, yaw, roll) in enumerate(planks):
        plank(bm, uv, rng, c, s, yaw, roll, rng.randrange(STRIPS))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    obj.data.materials.append(U.mat_placeholder(material))
    U.shade(obj, smooth=False)
    return obj
