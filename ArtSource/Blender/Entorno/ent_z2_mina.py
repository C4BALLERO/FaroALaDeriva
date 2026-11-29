# Faro a la Deriva - Islas fijas de la Zona 2 (F4-05), Blender. Piezas de la mina del Tío: boca de la mina (peñasco de
# tierra roja con la galería hundida, entibado de madera, cartel y derrumbe al fondo), altar del Tío (banco de piedra
# donde se sentará, mesa de ofrendas con aguayo, velas y cuencos), raíles, vagoneta con mineral y pila de vigas.
# Ejes de Unity; pivote en el suelo (y = 0), frente hacia -Z. La boca se arma con un booleano (ver boca_mina()).

import math
import random

import bpy
import bmesh
from mathutils import Vector

import ent_faro_geo as G
import ent_util as U
import ent_veg as V
import ent_z2_geo as Q

UP = Vector((0.0, 1.0, 0.0))

# Galería de la boca (espacio de la pieza): hueco de 3,5 x 3,0 m que entra 6 m en el peñasco
NICHE_HALF_W, NICHE_H, NICHE_BACK = 1.75, 3.0, 6.0
FRONT_Z = 0.35          # cara del peñasco alrededor de la boca


# ---------- Boca de la mina ----------

def _mound(m, lod, rock):
    noise = Q.Noise(2201, waves=16, f0=0.25, f1=1.8)
    face = Q.Noise(2202, waves=8, f0=0.4, f1=1.6)
    tmp = bmesh.new()
    bmesh.ops.create_icosphere(tmp, subdivisions=4 if lod == 0 else 3, radius=1.0)
    center, rad = Vector((0.0, 0.4, 4.6)), Vector((5.6, 6.6, 5.2))
    verts = {}
    for v in tmp.verts:
        d = Vector((v.co.x, v.co.y, v.co.z)).normalized()
        k = 1.0 + 0.09 * noise(d * 3.0)
        p = center + Vector((d.x * rad.x, d.y * rad.y, d.z * rad.z)) * k
        p += Vector((d.x, 0.0, d.z)).normalized() * (0.12 * math.sin(p.y * 2.6 + 0.6 * noise(p * 0.5)))  # estratos
        fz = FRONT_Z + 0.28 * face(p * 0.7)
        if p.z < fz:
            p.z = fz                                          # cara de la boca casi vertical
        p.y = max(p.y, -2.0)                                  # enterrado en el terreno
        verts[v.index] = (m.vert(p), p)
    for f in tmp.faces:
        ids = [v.index for v in f.verts]
        ps = [verts[i][1] for i in ids]
        out = sum(ps, Vector()) / len(ps) - center
        m.face([verts[i][0] for i in ids], [(0.0, 0.0)] * len(ids), rock, out)
    tmp.free()


def _frame(m, lod, wood, rock):
    """Entibado: dos marcos de postes y cabezal, un tercero roto, tablas del techo, cartel y derrumbe al fondo."""
    rng = random.Random(2211)
    for z, lean in ((0.55, 0.0), (2.4, 1.5)):
        for sx in (-1.0, 1.0):
            G.box(m, Vector((sx * 1.5, 1.45, z)), (0.24, 2.95, 0.24), wood, tile=1.0, along=UP)
        ux, uy, uz = Q.axes(roll=lean)
        G.box(m, Vector((0.0, 3.05, z)), (3.6, 0.28, 0.3), wood, axes=(ux, uy, uz), tile=1.0, along=ux)
    # Marco roto: un poste en pie y el cabezal caído en diagonal
    G.box(m, Vector((-1.5, 1.2, 4.3)), (0.22, 2.4, 0.22), wood, tile=1.0, along=UP)
    G.beam(m, Vector((-1.45, 2.3, 4.25)), Vector((1.3, 0.12, 4.7)), 0.22, 0.24, wood, tile=1.0)
    if lod == 0:
        for k in range(6):
            x = -1.25 + k * 0.5 + rng.uniform(-0.04, 0.04)
            G.beam(m, Vector((x, 2.95, 0.4)), Vector((x, 2.95 - rng.uniform(0.0, 0.06), 2.6)), 0.22, 0.04, wood,
                   tile=1.0)
        # Cartel colgado del cabezal (la historia de la isla)
        ux, uy, uz = Q.axes(roll=-3.0)
        G.box(m, Vector((0.0, 2.58, 0.36)), (1.2, 0.34, 0.05), wood, axes=(ux, uy, uz), tile=1.0, along=ux)
        for sx in (-0.45, 0.45):
            G.box(m, Vector((sx, 2.82, 0.38)), (0.03, 0.2, 0.03), wood, tile=1.0)
    # Derrumbe: la galería está cegada al fondo
    for k in range(8 if lod == 0 else 4):
        c = Vector((rng.uniform(-1.4, 1.4), rng.uniform(0.2, 1.6), rng.uniform(5.2, 5.9)))
        s = rng.uniform(0.6, 1.2)
        Q.rock(m, c, (s, s * 0.8, s), rock, 2220 + k, subdiv=1 if lod else 2, flat_bottom=0.0)


def boca_mina(name, lod, mats):
    rock, wood = mats
    mm = V.Mesh(name, mats)
    _mound(mm, lod, rock)
    mound = mm.finish()
    # Galería: diferencia booleana con una caja (el suelo del hueco queda a y = 0)
    cutter_me = bpy.data.meshes.new(name + "_cut")
    bm = bmesh.new()
    lo = Vector((-NICHE_HALF_W, 0.0, -3.0))
    hi = Vector((NICHE_HALF_W, NICHE_H, NICHE_BACK))
    corners = {}
    for ix, x in enumerate((lo.x, hi.x)):
        for iy, y in enumerate((lo.y, hi.y)):
            for iz, z in enumerate((lo.z, hi.z)):
                corners[(ix, iy, iz)] = bm.verts.new(U.W(x, y, z))
    for quad in (((0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0)), ((0, 0, 1), (0, 1, 1), (1, 1, 1), (1, 0, 1)),
                 ((0, 0, 0), (0, 1, 0), (0, 1, 1), (0, 0, 1)), ((1, 0, 0), (1, 0, 1), (1, 1, 1), (1, 1, 0)),
                 ((0, 0, 0), (0, 0, 1), (1, 0, 1), (1, 0, 0)), ((0, 1, 0), (1, 1, 0), (1, 1, 1), (0, 1, 1))):
        bm.faces.new([corners[c] for c in quad])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(cutter_me)
    bm.free()
    cutter = bpy.data.objects.new(name + "_cut", cutter_me)
    bpy.context.scene.collection.objects.link(cutter)
    mod = mound.modifiers.new("Galeria", 'BOOLEAN')
    mod.operation = 'DIFFERENCE'
    mod.solver = 'EXACT'
    mod.object = cutter
    U.select_only([mound])
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.data.objects.remove(cutter, do_unlink=True)
    for p in mound.data.polygons:
        p.material_index = 0
    Q.reproject_box_uv(mound, 3.0)
    U.shade(mound, angle=50.0)
    # Entibado y derrumbe (malla aparte, mismos materiales) y unión
    fm = V.Mesh(name + "_frame", mats)
    _frame(fm, lod, wood, rock)
    frame = fm.finish()
    U.shade(frame, angle=40.0)
    obj = U.join([mound, frame], name)
    U.triangulate(obj)
    return obj


# ---------- Altar del Tío ----------

def _cloth(m, cloth, x0, x1, y, z0, z1, drop=0.0, v_rep=1.0):
    """Aguayo: cara superior (franjas a lo largo de X) y caída delantera opcional."""
    w = z1 - z0
    G.quad(m, [Vector((x0, y, z0)), Vector((x1, y, z0)), Vector((x1, y, z1)), Vector((x0, y, z1))], cloth, UP,
           uvs=[(0.0, 0.0), (1.0, 0.0), (1.0, w * v_rep), (0.0, w * v_rep)])
    if drop > 0.0:
        G.quad(m, [Vector((x0, y - drop, z0)), Vector((x1, y - drop, z0)), Vector((x1, y, z0)), Vector((x0, y, z0))],
               cloth, Vector((0.0, 0.0, -1.0)), uvs=[(0.0, -drop * v_rep), (1.0, -drop * v_rep), (1.0, 0.0), (0.0, 0.0)])


def _candle(m, lod, c, h, wax, flame):
    n = 8 if lod == 0 else 5
    Q.lathe(m, c, [(0.0, 0.036), (h, 0.033)], n, wax, tile=0.3)
    Q.lathe(m, c + Vector((0.0, h, 0.0)), [(0.0, 0.004), (0.022, 0.02), (0.045, 0.016), (0.08, 0.002)],
            6 if lod == 0 else 4, flame, tile=0.3)


def altar_tio(m, lod, mats):
    stone, cloth, wax, flame, clay = mats
    # Tarima, banco (asiento del Tío: arriba a y = 0,6, centro z = 0,55) y respaldo
    G.box(m, Vector((0.0, 0.07, 0.1)), (2.6, 0.15, 1.9), stone, tile=1.2, skip=("bottom",))
    G.box(m, Vector((0.0, 0.375, 0.55)), (1.5, 0.45, 0.75), stone, tile=1.2, skip=("bottom",))
    G.box(m, Vector((0.0, 0.75, 1.07)), (1.62, 1.2, 0.3), stone, tile=1.2, skip=("bottom",))
    _cloth(m, cloth, -0.55, 0.55, 0.605, 0.2, 0.9, drop=0.18, v_rep=1.4)
    # Mesa de ofrendas delante del banco
    for sx in (-0.45, 0.45):
        G.box(m, Vector((sx, 0.35, -0.45)), (0.26, 0.4, 0.5), stone, tile=1.2, skip=("bottom",))
    G.box(m, Vector((0.0, 0.59, -0.45)), (1.3, 0.08, 0.62), stone, tile=1.2)
    _cloth(m, cloth, -0.68, 0.68, 0.64, -0.78, -0.12, drop=0.3, v_rep=1.4)
    # Velas: en la mesa, en el respaldo y en el suelo de la tarima
    rng = random.Random(2231)
    spots = [(-0.55, 0.64, -0.62), (-0.3, 0.64, -0.68), (0.35, 0.64, -0.66), (0.58, 0.64, -0.55),
             (-0.7, 1.35, 1.07), (0.7, 1.35, 1.07), (-1.1, 0.15, -0.6), (1.15, 0.15, -0.5), (1.05, 0.15, 0.6)]
    for x, y, z in spots:
        _candle(m, lod, Vector((x, y, z)), rng.uniform(0.09, 0.22), wax, flame)
    # Cuencos de ofrenda
    for x in (-0.05, 0.22):
        Q.lathe(m, Vector((x, 0.64, -0.4)), [(0.0, 0.06), (0.035, 0.1), (0.07, 0.12)], 10 if lod == 0 else 6, clay,
                tile=0.4)


# ---------- Raíles, vagoneta y vigas ----------

def railes(m, lod, mats):
    wood, iron = mats
    rng = random.Random(2241)
    for k in range(10):
        z = 0.3 + k * 0.6
        if k == 6:
            continue                                         # falta una traviesa
        ux, uy, uz = Q.axes(yaw=rng.uniform(-5, 5))
        G.box(m, Vector((rng.uniform(-0.04, 0.04), 0.045, z)), (1.25, 0.09, 0.2), wood, axes=(ux, uy, uz),
              tile=1.0, along=ux, skip=("bottom",))
    for sx in (-0.43, 0.43):
        G.box(m, Vector((sx, 0.135, 3.0)), (0.07, 0.09, 6.0), iron, tile=1.0, along=Vector((0, 0, 1)),
              skip=("bottom",))


def vagoneta(m, lod, mats):
    iron, wood, ore = mats
    for sx in (-0.3, 0.3):
        G.box(m, Vector((sx, 0.3, 0.0)), (0.12, 0.12, 1.3), wood, tile=1.0, along=Vector((0, 0, 1)))
    n = 12 if lod == 0 else 7
    for z in (-0.4, 0.4):
        G.box(m, Vector((0.0, 0.17, z)), (0.86, 0.05, 0.05), iron, tile=0.5)
        for sx in (-1.0, 1.0):
            x0 = sx * 0.4
            Q.lathe(m, Vector((x0, 0.17, z)), [(0.0, 0.17), (0.07, 0.17)], n, iron,
                    up=Vector((sx, 0.0, 0.0)), side=Vector((0.0, 0.0, 1.0)), tile=0.5, cap_bottom=True)
    # Cuba troncocónica abierta, borde y carga de mineral
    yb, yt = 0.38, 0.95
    bx, bz, tx, tz = 0.4, 0.5, 0.48, 0.62
    pts = [Vector((-bx, yb, -bz)), Vector((bx, yb, -bz)), Vector((bx, yb, bz)), Vector((-bx, yb, bz)),
           Vector((-tx, yt, -tz)), Vector((tx, yt, -tz)), Vector((tx, yt, tz)), Vector((-tx, yt, tz))]
    G.hexa(m, pts, iron, tile=1.0, skip=("top",))
    ix, iz, fy = tx - 0.05, tz - 0.05, 0.84
    outer = pts[4:]
    inner = [Vector((-ix, yt, -iz)), Vector((ix, yt, -iz)), Vector((ix, yt, iz)), Vector((-ix, yt, iz))]
    for k in range(4):
        a, b = outer[k], outer[(k + 1) % 4]
        c, d = inner[(k + 1) % 4], inner[k]
        G.quad(m, [a, b, c, d], iron, UP)
        lo_c, lo_d = c - Vector((0, yt - fy, 0)), d - Vector((0, yt - fy, 0))
        mid = (c + d) * 0.5
        G.quad(m, [d, c, lo_c, lo_d], iron, Vector((-mid.x, 0.0, -mid.z)))
    G.quad(m, [Vector((-ix, fy, -iz)), Vector((ix, fy, -iz)), Vector((ix, fy, iz)), Vector((-ix, fy, iz))], ore, UP)
    for k in range(7 if lod == 0 else 3):
        rng = random.Random(2251 + k)
        c = Vector((rng.uniform(-0.28, 0.28), fy + 0.05, rng.uniform(-0.4, 0.4)))
        s = rng.uniform(0.22, 0.34)
        Q.rock(m, c, (s, s * 0.7, s), ore, 2260 + k, subdiv=1, flat_bottom=fy)


def vigas(m, lod, mats):
    wood = mats[0]
    for sx in (-0.6, 0.6):
        G.box(m, Vector((sx, 0.11, 0.0)), (0.22, 0.22, 3.0), wood, tile=1.0, along=Vector((0, 0, 1)))
    for z, yaw in ((-1.0, 3.0), (0.05, -4.0), (1.05, 6.0)):
        ux, uy, uz = Q.axes(yaw=yaw)
        G.box(m, Vector((0.0, 0.33, z)), (3.0, 0.22, 0.22), wood, axes=(ux, uy, uz), tile=1.0, along=ux)
    # Viga partida apoyada en la pila
    G.beam(m, Vector((1.4, 0.0, -1.6)), Vector((0.2, 0.75, -0.3)), 0.2, 0.2, wood, tile=1.0)
