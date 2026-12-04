# Faro a la Deriva - Trepador (arana de Tripo, RH-06): mallas.
# - Prepara la malla rigada de Tripo: escala (tr_util.SCALE) y centra armature y malla juntos, une vertices
#   repetidos y refleja la mitad derecha (la pata media-delantera izquierda de Tripo esta rota).
# - Partes (Parts): cefalotorax (elipsoide medido), abdomen (esfera ajustada), queliceros (los vertices de sus huesos
#   de Tripo) y las 8 patas por distancia geodesica desde cada punta (Voronoi sobre la malla,
#   sin cruzar el cuerpo): dos patas que pasan cerca no se mezclan. De cada pata sale su linea central (centroides
#   por tramos de distancia geodesica): cadera, rodilla (punto mas alto) y punta.
# - LOD0 / LOD1: cierre por voxeles y reduccion ("collapse") a cada presupuesto; UV nuevas en LOD0 y mapa normal
#   (tangente, OpenGL) horneado desde la malla de Tripo. LOD1 sin mapa normal (UV planas, B = 0).
# - Ojos: dos esferas ovaladas propias en la frente del cefalotorax (Rubber Hose: anillo de tinta y pupila en cuna con
#   _ECO_EYE), son el nucleo (R = 1 en el color de vertice).
# - Color de vertice: R = nucleo (solo los ojos), G = deshilachado (puntas de las patas, lomo del abdomen),
#   B = usar el mapa normal (solo LOD0).
import heapq
import math
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Matrix
from tr_util import (log, tris, set_active, verts_np, tripo_name, SCALE, LOD0_TRIS, LOD1_TRIS, EYE_RADIUS, EYE_OVAL,
                     EYE_X, VOXEL)

LEG_KEYS = ["L1", "L2", "L3", "L4", "R1", "R2", "R3", "R4"]
FANG_BONES = {"tripo_1_Left_Limb_0": "Fang_L", "tripo_1_Left_Limb_1": "Fang_L",
              "bone_3": "Fang_R", "tripo_1_Right_Limb_0": "Fang_R"}
CEPH_BONE = "tripo_Root"          # cefalotorax (Tripo le da la mayoria de sus vertices)
ABD_BONE = "tripo_0_Left_Limb_0"  # abdomen y pediculo (padre de todas las patas en el esqueleto de Tripo)


# Plano de simetria de la arana de Tripo (x en el FBX): mitad de los pares de patas (puntas delanteras y traseras
# -0,025, medias 0,0) y del cuerpo (-0,177..0,137 en el cefalotorax).
SRC_CX = -0.022
# Cefalotorax y abdomen medidos en el FBX de Tripo (cortes en y; unidades de Tripo, centrados en SRC_CX):
# cefalotorax de y -0,21 a 0,03, medio ancho ~0,13, z 0,16..0,29; abdomen de y 0,03 a 0,44 y hasta z 0,50.
CEPH_C, CEPH_R = (0.0, -0.085, 0.225), (0.13, 0.14, 0.075)


def prepare(high, arm):
    """Escala armature y malla (SCALE) y los centra en x (plano de simetria), quita la accion de Tripo, renombra
    'tripo::' -> 'tripo_' y une vertices. Devuelve (malla simetrica para LOD y normal, malla de Tripo con sus pesos).
    La pata media-delantera izquierda de Tripo (+X) esta rota (su parte baja es un hilo de pocos mm que el cierre por
    voxeles borra): la malla visible es la mitad derecha (-X, entera) reflejada. Los pesos de Tripo se leen de la
    malla original (src)."""
    if arm.animation_data:
        arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.matrix_basis.identity()
    arm.location = (-SRC_CX * SCALE, 0.0, 0.0)
    arm.scale = (SCALE, SCALE, SCALE)
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (arm, high))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    set_active(high)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for b in arm.data.bones:
        new = tripo_name(b.name)
        if new != b.name:
            old = b.name
            b.name = new
            g = high.vertex_groups.get(old)
            if g is not None:
                g.name = new
    for mod in list(high.modifiers):
        high.modifiers.remove(mod)
    bm = bmesh.new(); bm.from_mesh(high.data)
    n0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(high.data); bm.free()
    src = high
    src.name = "TR_TripoSrc"
    # mitad derecha reflejada
    sym = src.copy(); sym.data = src.data.copy(); sym.name = sym.data.name = "TR_High"
    bpy.context.scene.collection.objects.link(sym)
    sym.parent = None
    sym.vertex_groups.clear()
    bm = bmesh.new(); bm.from_mesh(sym.data)
    nf = len(bm.faces)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-6,
                           plane_co=(0, 0, 0), plane_no=(1, 0, 0), clear_outer=True)
    bmesh.ops.mirror(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], axis='X', merge_dist=1e-5)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(sym.data); bm.free()
    v = verts_np(sym)
    log("malla de Tripo x%.2f centrada (x %+.3f): %s a %s (m); vertices unidos %d -> %d; reflejada %d -> %d caras" %
        (SCALE, -SRC_CX * SCALE, np.round(v.min(axis=0), 3), np.round(v.max(axis=0), 3), n0, len(src.data.vertices),
         nf, len(sym.data.polygons)))
    return sym, src


def tripo_weights(obj):
    """Pesos de Tripo por vertice: lista de dict {grupo: peso}."""
    names = {g.index: g.name for g in obj.vertex_groups}
    return [{names[g.group]: g.weight for g in v.groups if g.weight > 1e-4} for v in obj.data.vertices]


def _dominant(W):
    return [max(w.items(), key=lambda kv: kv[1])[0] if w else "" for w in W]


def _kdtree(pts):
    from mathutils.kdtree import KDTree
    kd = KDTree(len(pts))
    for i, p in enumerate(pts):
        kd.insert(Vector(p.tolist()), i)
    kd.balance()
    return kd


class Parts:
    """Parte de cada vertice de la malla simetrica: 'Ceph', 'Abdomen', 'Fang_L', 'Fang_R' o una pata (L1..L4,
    R1..R4; L = +X, su izquierda; 1 = delantera). Tambien la linea central y la punta de cada pata."""

    def __init__(self, high, src, W):
        v = verts_np(high)
        self.v = v
        self.cx = 0.0
        sv = verts_np(src)
        self.src_v = sv
        self.src_kd = _kdtree(sv)
        sdom = _dominant(W)
        # queliceros: hueso dominante de Tripo del vertice original mas cercano (el lado por el signo de x)
        lab = np.array(["" for _ in range(len(v))], dtype=object)
        for i, p in enumerate(v):
            j = self.src_kd.find(Vector((p[0], p[1], p[2])))[1]
            if sdom[j] in FANG_BONES:
                lab[i] = "Fang_L" if p[0] > 0 else "Fang_R"
        c = np.array(CEPH_C) * SCALE
        r = np.array(CEPH_R) * SCALE
        self.ceph = (c, r)
        # abdomen: esfera ajustada a su mitad alta
        ap = v[(v[:, 2] > 0.36 * SCALE) & (v[:, 1] > 0.05 * SCALE) & (np.abs(v[:, 0]) < 0.2 * SCALE)]
        for _ in range(4):
            A = np.c_[2 * ap, np.ones(len(ap))]
            x = np.linalg.lstsq(A, (ap ** 2).sum(axis=1), rcond=None)[0]
            ac = x[:3]; ar = math.sqrt(max(1e-9, x[3] + ac @ ac))
            res = np.abs(np.linalg.norm(ap - ac, axis=1) - ar)
            ap = ap[res < max(0.006, np.percentile(res, 85))]
        self.abd = (ac, ar)
        log("cefalotorax c %s r %s; abdomen c %s r %.3f" % (np.round(c, 3), np.round(r, 3), np.round(ac, 3), ar))
        se = np.linalg.norm((v - c) / r, axis=1)
        sa = np.linalg.norm(v - ac, axis=1) / ar
        body = (lab == "")
        lab[body & (sa <= 1.08)] = "Abdomen"
        lab[(lab == "") & (se <= 1.08)] = "Ceph"
        # puntas: grupos (enlace simple, 4 cm) de vertices lejanos en planta; la punta es el mas alejado de cada grupo
        rr = np.hypot(v[:, 0], v[:, 1] - c[1])
        far = np.where((rr > 0.40 * SCALE) & (lab == ""))[0]
        clusters = []
        for i in far[np.argsort(-rr[far])]:
            p = v[i]
            hit = [cl for cl in clusters if np.min(np.linalg.norm(v[cl["m"]] - p, axis=1)) < 0.04]
            if hit:
                hit[0]["m"].append(i); hit[0]["n"] += 1
                for other in hit[1:]:
                    hit[0]["m"] += other["m"]; hit[0]["n"] += other["n"]
                clusters = [cl for cl in clusters if not any(cl is o for o in hit[1:])]
            else:
                clusters.append({"c": p[:2].copy(), "i": i, "n": 1, "m": [i]})
        # fuera los grupos altos (lomo del abdomen): las puntas estan a menos de 15 cm del suelo
        clusters = [cl for cl in clusters if v[cl["i"], 2] < 0.15]
        clusters = [cl for cl in clusters if cl["n"] >= 3]
        if len(clusters) != 8:
            raise RuntimeError("esperaba 8 puntas de pata y hay %d: %s" % (len(clusters), [np.round(cl["c"], 2).tolist() for cl in clusters]))
        names = {}
        for side, sel in (("L", [cl for cl in clusters if cl["c"][0] > 0]), ("R", [cl for cl in clusters if cl["c"][0] <= 0])):
            if len(sel) != 4:
                raise RuntimeError("esperaba 4 patas por lado (%s: %d)" % (side, len(sel)))
            for k, cl in enumerate(sorted(sel, key=lambda cl: cl["c"][1])):     # mira a -Y: la delantera tiene y menor
                names[side + str(k + 1)] = cl
        # Dijkstra desde las 8 puntas por las aristas que no tocan el cuerpo
        me = high.data
        ev = np.empty(len(me.edges) * 2, dtype=np.int64); me.edges.foreach_get("vertices", ev); ev = ev.reshape(-1, 2)
        free = (lab == "")
        nb = [[] for _ in range(len(v))]
        for a, b in ev:
            if free[a] and free[b]:
                w = float(np.linalg.norm(v[a] - v[b]))
                nb[a].append((b, w)); nb[b].append((a, w))
        dist = np.full(len(v), np.inf)
        owner = np.full(len(v), -1)
        keys = list(names)
        hq = []
        for k, name in enumerate(keys):
            tip = v[names[name]["i"]]
            for i in np.where(np.linalg.norm(v - tip, axis=1) < 0.015)[0]:
                if free[i]:
                    dist[i] = 0.0; owner[i] = k; heapq.heappush(hq, (0.0, int(i)))
        while hq:
            d, i = heapq.heappop(hq)
            if d > dist[i]:
                continue
            for j, w in nb[i]:
                nd = d + w
                if nd < dist[j]:
                    dist[j] = nd; owner[j] = owner[i]; heapq.heappush(hq, (nd, j))
        for i in range(len(v)):
            if lab[i] == "":
                lab[i] = keys[owner[i]] if owner[i] >= 0 else "Ceph"
        self.label = lab
        self.dist = dist
        # linea central de cada pata: centroides por tramos de 2,5 cm de distancia geodesica (de la punta al cuerpo)
        self.line = {}
        self.tip = {}
        self.foot = {}
        self.length = {}
        for k, name in enumerate(keys):
            sel = np.where(owner == k)[0]
            tip = v[names[name]["i"]].copy()
            self.tip[name] = Vector(tip.tolist())
            # apoyo: el vertice mas bajo de los ultimos 12 cm de la pata (la una se curva hacia dentro)
            end = sel[dist[sel] < 0.12]
            self.foot[name] = Vector(v[end[np.argmin(v[end, 2])]].tolist())
            self.length[name] = float(dist[sel].max())
            dmax = dist[sel].max()
            pts = [tip]
            for d0 in np.arange(0.02, dmax, 0.025):
                s = sel[(dist[sel] >= d0) & (dist[sel] < d0 + 0.025)]
                if len(s) > 4:
                    pts.append(v[s].mean(axis=0))
            self.line[name] = [Vector(p.tolist()) for p in pts]
        for name in LEG_KEYS:
            ln = self.line[name]
            knee = max(ln, key=lambda p: p.z)
            log("pata %s: apoyo %s, punta %s, rodilla %s, entra al cuerpo %s, %d vertices" %
                (name, tuple(round(x, 3) for x in self.foot[name]), tuple(round(x, 3) for x in self.tip[name]), tuple(round(x, 3) for x in knee),
                 tuple(round(x, 3) for x in ln[-1]), int((lab == name).sum())))
        log("partes: " + ", ".join("%s %d" % (k, int((lab == k).sum())) for k in ["Ceph", "Abdomen", "Fang_L", "Fang_R"]))
        self.kd = _kdtree(v)

    def nearest(self, p):
        return self.kd.find(Vector(p))[1]

    def of(self, p):
        return self.label[self.nearest(p)]


def feet_from_lod(parts, body):
    """Apoyo de cada pata = vertice mas bajo del LOD en los ultimos 15 cm de su punta (misma parte)."""
    co = verts_np(body)
    for k in LEG_KEYS:
        tip = np.array(parts.tip[k][:])
        sel = [i for i, p in enumerate(co) if np.linalg.norm(p - tip) < 0.15 and parts.of(p) == k]
        if not sel:
            raise RuntimeError("el LOD no tiene punta en la pata " + k)
        i = min(sel, key=lambda i: co[i][2])
        old = parts.foot[k]
        parts.foot[k] = Vector(co[i].tolist())
        log("apoyo %s en el LOD: %s (Tripo %s)" % (k, tuple(round(x, 3) for x in parts.foot[k]), tuple(round(x, 3) for x in old)))


def decimated(src, name, target):
    o = src.copy(); o.data = src.data.copy(); o.name = name; o.data.name = name
    bpy.context.scene.collection.objects.link(o)
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    o.parent = None
    o.vertex_groups.clear()
    set_active(o)
    for u in list(o.data.uv_layers):
        o.data.uv_layers.remove(u)
    # Malla cerrada por voxeles: la de Tripo tiene aristas abiertas y piezas que se cruzan; la reduccion trabaja mejor
    # sobre una malla cerrada. El detalle vuelve con la normal horneada.
    r = o.modifiers.new("Remesh", 'REMESH')
    r.mode = 'VOXEL'
    r.voxel_size = VOXEL
    r.adaptivity = 0.0
    bpy.ops.object.modifier_apply(modifier="Remesh")
    d = o.modifiers.new("Dec", 'DECIMATE')
    d.decimate_type = 'COLLAPSE'
    d.ratio = target / tris(o)
    d.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="Dec")
    # restos sueltos de menos de 12 caras: fuera
    bm = bmesh.new(); bm.from_mesh(o.data)
    bm.faces.ensure_lookup_table()
    seen = set(); drop = []
    for f in bm.faces:
        if f.index in seen:
            continue
        stack = [f]; seen.add(f.index); isl = [f]
        while stack:
            a = stack.pop()
            for e in a.edges:
                for g in e.link_faces:
                    if g.index not in seen:
                        seen.add(g.index); stack.append(g); isl.append(g)
        if len(isl) < 12:
            drop += isl
    if drop:
        bmesh.ops.delete(bm, geom=drop, context='FACES')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()
    return o, len(drop)


def make_body_lods(high, eye_tris0, eye_tris1):
    body0, d0 = decimated(high, "Trepador_LOD0", LOD0_TRIS - eye_tris0)
    set_active(body0)
    uvs = body0.data.uv_layers
    new = uvs.new(name="UV0")
    uvs.active = new
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.006, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(rotate=True, margin=0.008)
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in body0.data.polygons:
        p.use_smooth = True
    body1, d1 = decimated(high, "Trepador_LOD1", LOD1_TRIS - eye_tris1)
    uv1 = body1.data.uv_layers.new(name="UV0")
    # UV planas (proyeccion desde arriba, continua): con UV a cero Unity parte cada vertice al calcular las tangentes
    me1 = body1.data
    co = verts_np(body1)
    vi = np.empty(len(me1.loops), dtype=np.int32)
    me1.loops.foreach_get("vertex_index", vi)
    uv = np.stack([co[vi, 0] * 0.5 + 0.5, co[vi, 1] * 0.5 + 0.5], axis=1).astype(np.float32)
    uv1.data.foreach_set("uv", uv.ravel())
    for p in body1.data.polygons:
        p.use_smooth = True
    log("cuerpo: Tripo %d tris -> LOD0 %d (+%d de los ojos), LOD1 %d (+%d); restos quitados %d / %d caras" %
        (tris(high), tris(body0), eye_tris0, tris(body1), eye_tris1, d0, d1))
    return body0, body1


def bake_normal(high, body0, res, path):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 4
    sc.cycles.use_denoising = False
    bk = sc.render.bake
    bk.use_selected_to_active = True
    bk.cage_extrusion = 0.01
    bk.max_ray_distance = 0.025
    bk.margin = 6
    bk.normal_space = 'TANGENT'
    img = bpy.data.images.new("TR_Normal", res, res, alpha=False, float_buffer=False)
    img.colorspace_settings.name = 'Non-Color'
    m = bpy.data.materials.new("TR_BakeTarget")
    m.use_nodes = True
    n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img
    m.node_tree.nodes.active = n
    body0.data.materials.clear(); body0.data.materials.append(m)
    # la malla alta sin deformar (su modificador de armature en reposo no cambia nada, pero se quita por si acaso)
    for mod in list(high.modifiers):
        high.modifiers.remove(mod)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    high.select_set(True); body0.select_set(True)
    bpy.context.view_layer.objects.active = body0
    bpy.ops.object.bake(type='NORMAL', use_selected_to_active=True, cage_extrusion=bk.cage_extrusion,
                        max_ray_distance=bk.max_ray_distance, margin=bk.margin)
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    a = np.empty(res * res * 4, dtype=np.float32); img.pixels.foreach_get(a)
    log("normal horneada: %s (%dx%d), media %s" % (path, res, res, np.round(a.reshape(-1, 4)[:, :3].mean(axis=0), 3)))
    body0.data.materials.clear()
    bpy.data.materials.remove(m)
    return img


def find_eyes(high, parts):
    """Dos puntos en la frente del cefalotorax (rayo hacia +Y a la altura de los ojos) y la normal del ojo: mira
    adelante y arriba (en la pared, hacia la cubierta)."""
    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromObject(high, bpy.context.evaluated_depsgraph_get())
    v = parts.v
    ceph = v[parts.label == "Ceph"]
    head = ceph[ceph[:, 1] < np.percentile(ceph[:, 1], 30)]
    ztop = float(head[:, 2].max())
    eyes = []
    for sx in (1, -1):
        z = ztop - 0.03
        hit = bvh.ray_cast(Vector((parts.cx + sx * EYE_X, -1.5, z)), Vector((0, 1, 0)))
        if hit[0] is None:
            raise RuntimeError("no encuentro la frente para el ojo")
        n = Vector((sx * 0.3, -0.75, 0.6)).normalized()
        eyes.append({"center": hit[0], "normal": n, "radius": EYE_RADIUS})
    log("ojos: %s | %s (techo de la cabeza z = %.3f)" % (tuple(round(x, 3) for x in eyes[0]["center"]), tuple(round(x, 3) for x in eyes[1]["center"]), ztop))
    return eyes


def make_eye(name, eye, seg, ring):
    """Esfera ovalada en la frente, asomando. Color R = 1. UV0 = proyeccion plana en el espacio de la esfera unidad
    (x, y en -1..1): el shader Eco_Niebla (_ECO_EYE) dibuja con ellas el anillo de tinta y la pupila en cuna."""
    r = eye["radius"]
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=ring, radius=1.0)
    uvl = bm.loops.layers.uv.new("UV0")
    for f in bm.faces:
        for lp in f.loops:
            lp[uvl].uv = (lp.vert.co.x, lp.vert.co.y)
    n = eye["normal"]
    rot = n.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    m = Matrix.Translation(eye["center"] + n * (0.2 * r)) @ rot @ Matrix.Diagonal((r * EYE_OVAL[0], r * EYE_OVAL[1], r * 0.7, 1.0))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    for p in me.polygons:
        p.use_smooth = True
    return o


def set_colors(obj, fray_fn, core, normal_map=False):
    """Atributo de color 'Col' (por vertice, float): R nucleo, G deshilachado, B mapa normal (1 = usarlo), A 1."""
    me = obj.data
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    col = me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    v = verts_np(obj)
    data = np.zeros((len(v), 4), dtype=np.float32)
    data[:, 3] = 1.0
    data[:, 0] = 1.0 if core else 0.0
    data[:, 1] = 0.0 if core else fray_fn(v)
    data[:, 2] = 1.0 if (normal_map and not core) else 0.0
    col.data.foreach_set("color", data.ravel())
    me.color_attributes.active_color = col
    me.color_attributes.render_color_index = 0


def fray_fn(parts):
    """G: las patas se deshacen en niebla hacia las puntas; el lomo del abdomen un poco."""
    ac, ar = parts.abd

    def fn(v):
        z = v[:, 2]
        r = np.hypot(v[:, 0] - parts.cx, v[:, 1])
        g = np.full(len(v), 0.2, dtype=np.float64)
        tips = np.clip((0.16 - z) / 0.14, 0.0, 1.0) * np.clip((r - 0.3) / 0.15, 0.0, 1.0)
        g = np.maximum(g, 0.2 + 0.7 * tips)
        back = np.clip((z - (ac[2] + 0.5 * ar)) / (0.5 * ar), 0.0, 1.0) * (v[:, 1] > ac[1] - 0.05)
        g = np.maximum(g, 0.2 + 0.3 * back)
        return np.clip(g, 0.0, 1.0)
    return fn
