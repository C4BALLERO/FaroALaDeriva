# Faro a la Deriva - Chispa Gris (perro de Tripo): mallas.
# - Prepara la malla de Tripo: une vertices repetidos, endereza la columna (el perro de Tripo tiene el cuerpo curvado
#   en planta: la cabeza hacia +X y la grupa hacia -X) y la escala a la Chispa (cg_util.SCALE).
# - Ojo: detecta las caras rojas de la textura (el ojo de Tripo) y pone en su sitio una esfera propia algo mayor,
#   que es el nucleo (R = 1 en el color de vertice).
# - LOD0 / LOD1: la malla de Tripo se cierra por voxeles (7 mm) y se reduce ("collapse") a cada presupuesto; UV nuevas
#   (smart project) en LOD0 y mapa normal (tangente, OpenGL) horneado desde la malla de Tripo. LOD1 sin mapa normal.
# - Color de vertice: R = nucleo (solo el ojo), G = deshilachado (patas, punta de la cola, bordes de las orejas).
import math
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Matrix
from cg_util import log, tris, set_active, SCALE, LOD0_TRIS, LOD1_TRIS, EYE_SCALE, EYE_OVAL


def tex_image(obj):
    mat = obj.data.materials[0]
    return next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)


def image_np(img):
    w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(h, w, 4)


def verts_np(obj):
    co = np.empty(len(obj.data.vertices) * 3, dtype=np.float32)
    obj.data.vertices.foreach_get("co", co)
    return co.reshape(-1, 3)


def find_eye(high):
    """Caras rojas de la textura (rojo saturado): centro, normal media y radio del ojo (espacio de la malla)."""
    img = tex_image(high)
    px = image_np(img)
    H, W = px.shape[:2]
    me = high.data
    me.calc_loop_triangles()
    uv = np.empty(len(me.loops) * 2, dtype=np.float32)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    pts, nrm, area = [], [], []
    for t in me.loop_triangles:
        c = uv[list(t.loops)].mean(axis=0)
        x = int(np.clip((c[0] % 1) * W, 0, W - 1)); y = int(np.clip((c[1] % 1) * H, 0, H - 1))
        r, g, b = px[y, x, :3]
        if r > 0.5 and g < 0.25 and b < 0.3:
            pts.append(tuple(t.center)); nrm.append(tuple(t.normal)); area.append(t.area)
    pts = np.array(pts); nrm = np.array(nrm); area = np.array(area)
    # el grupo mas grande (el ojo); las manchas rojas sueltas (boca) quedan fuera
    seed = pts[np.argmax([np.sum(np.linalg.norm(pts - p, axis=1) < 0.03) for p in pts])]
    sel = np.linalg.norm(pts - seed, axis=1) < 0.06
    c = (pts[sel] * area[sel, None]).sum(axis=0) / area[sel].sum()
    n = (nrm[sel] * area[sel, None]).sum(axis=0)
    n = n / np.linalg.norm(n)
    r = float(np.percentile(np.linalg.norm(pts[sel] - c, axis=1), 90))
    log("ojo de Tripo: %d caras, centro %s, normal %s, radio %.4f" % (int(sel.sum()), np.round(c, 3), np.round(n, 2), r))
    return Vector(c.tolist()), Vector(n.tolist()), r


def straighten_curve(high):
    """x del eje del cuerpo en funcion de y (polinomio de grado 3), medido por encima de las patas."""
    v = verts_np(high)
    ys, xs, ws = [], [], []
    for y in np.arange(-0.48, 0.50, 0.04):
        s = v[(np.abs(v[:, 1] - y) < 0.02) & (v[:, 2] > 0.42)]
        if len(s) < 8:
            continue
        ys.append(y); xs.append(0.5 * (s[:, 0].min() + s[:, 0].max())); ws.append(1.0)
    coef = np.polyfit(np.array(ys), np.array(xs), 3)
    log("columna: x(y) = %s (x en -0,45 / 0 / 0,45: %.3f / %.3f / %.3f)" %
        (np.round(coef, 3), np.polyval(coef, -0.45), np.polyval(coef, 0.0), np.polyval(coef, 0.45)))
    return coef


def prepare(high):
    """Une vertices, endereza, escala. Devuelve los datos del ojo ya en el espacio final (metros, mira a -Y)."""
    set_active(high)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    eye_c, eye_n, eye_r = find_eye(high)
    bm = bmesh.new(); bm.from_mesh(high.data)
    n0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(high.data); bm.free()
    log("vertices unidos: %d -> %d" % (n0, len(high.data.vertices)))
    coef = straighten_curve(high)
    v = verts_np(high)
    v[:, 0] -= np.polyval(coef, v[:, 1])
    v *= SCALE
    high.data.vertices.foreach_set("co", v.ravel())
    high.data.update()
    eye_c = Vector(((eye_c.x - np.polyval(coef, eye_c.y)) * SCALE, eye_c.y * SCALE, eye_c.z * SCALE))
    # x' = x - f(y) es un cizallamiento: la normal pasa por la inversa traspuesta, (nx, ny + f'(y) nx, nz)
    k = float(np.polyval(np.polyder(coef), eye_c.y / SCALE))
    eye_n = Vector((eye_n.x, eye_n.y + k * eye_n.x, eye_n.z)).normalized()
    eye_r *= SCALE
    v = verts_np(high)
    log("malla de Tripo enderezada y escalada: %s a %s (m), ojo en %s" % (np.round(v.min(axis=0), 3), np.round(v.max(axis=0), 3), tuple(round(x, 3) for x in eye_c)))
    return {"center": eye_c, "normal": eye_n, "radius": eye_r, "coef": coef}


def decimated(src, name, target, remesh=False):
    o = src.copy(); o.data = src.data.copy(); o.name = name; o.data.name = name
    bpy.context.scene.collection.objects.link(o)
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    set_active(o)
    if remesh:
        # Malla cerrada por voxeles de 7 mm: la de Tripo tiene ~2.000 aristas abiertas y mechones sueltos que la
        # reduccion convierte en pinchos (y frenan la reduccion en ~1.300 tris). El detalle vuelve con la normal horneada.
        for u in list(o.data.uv_layers):
            o.data.uv_layers.remove(u)
        r = o.modifiers.new("Remesh", 'REMESH')
        r.mode = 'VOXEL'
        r.voxel_size = 0.007
        r.adaptivity = 0.0
        bpy.ops.object.modifier_apply(modifier="Remesh")
    d = o.modifiers.new("Dec", 'DECIMATE')
    d.decimate_type = 'COLLAPSE'
    d.ratio = target / tris(o)
    d.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier="Dec")
    # restos sueltos (mechones de pelo de Tripo) de menos de 12 caras: fuera
    bm = bmesh.new(); bm.from_mesh(o.data)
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
    bm.to_mesh(o.data); bm.free()
    return o, len(drop)


def make_body_lods(high, eye_tris0, eye_tris1):
    body0, d0 = decimated(high, "ChispaGris_LOD0", LOD0_TRIS - eye_tris0, remesh=True)
    set_active(body0)
    uvs = body0.data.uv_layers
    new = uvs.new(name="UV0")
    uvs.active = new
    for u in list(uvs):
        if u.name != "UV0":
            uvs.remove(u)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.006, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(rotate=True, margin=0.008)
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in body0.data.polygons:
        p.use_smooth = True
    # LOD1 tambien desde la malla cerrada (desde LOD0 las costuras de sus UV la frenan). Sin mapa normal:
    # UV planas y B = 0 en el color de vertice (el shader solo usa la normal donde B = 1).
    body1, d1 = decimated(high, "ChispaGris_LOD1", LOD1_TRIS - eye_tris1, remesh=True)
    uv1 = body1.data.uv_layers.new(name="UV0")
    # UV planas (proyeccion lateral continua): con UV a cero Unity parte cada vertice al calcular las tangentes
    me1 = body1.data
    co = verts_np(body1)
    vi = np.empty(len(me1.loops), dtype=np.int32)
    me1.loops.foreach_get("vertex_index", vi)
    uv = np.stack([co[vi, 1] + 0.5, co[vi, 2] + 0.2], axis=1).astype(np.float32)
    uv1.data.foreach_set("uv", uv.ravel())
    for p in body1.data.polygons:
        p.use_smooth = True
    log("cuerpo: Tripo %d tris -> LOD0 %d (+%d del ojo), LOD1 %d (+%d); restos quitados %d / %d caras" %
        (tris(high), tris(body0), eye_tris0, tris(body1), eye_tris1, d0, d1))
    return body0, body1


def bake_normal(high, body0, res, path):
    sc = bpy.context.scene
    try:
        sc.render.engine = 'CYCLES'
    except TypeError as e:
        raise RuntimeError("Cycles no disponible: %s" % e)
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 4
    sc.cycles.use_denoising = False
    bk = sc.render.bake
    bk.use_selected_to_active = True
    bk.cage_extrusion = 0.008
    bk.max_ray_distance = 0.02
    bk.margin = 6
    bk.normal_space = 'TANGENT'
    img = bpy.data.images.new("CG_Normal", res, res, alpha=False, float_buffer=False)
    img.colorspace_settings.name = 'Non-Color'
    m = bpy.data.materials.new("CG_BakeTarget")
    m.use_nodes = True
    n = m.node_tree.nodes.new("ShaderNodeTexImage"); n.image = img
    m.node_tree.nodes.active = n
    body0.data.materials.clear(); body0.data.materials.append(m)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    high.select_set(True); body0.select_set(True)
    bpy.context.view_layer.objects.active = body0
    bpy.ops.object.bake(type='NORMAL', use_selected_to_active=True, cage_extrusion=bk.cage_extrusion,
                        max_ray_distance=bk.max_ray_distance, margin=bk.margin)
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    a = image_np(img)
    log("normal horneada: %s (%dx%d), media %s" % (path, res, res, np.round(a[..., :3].reshape(-1, 3).mean(axis=0), 3)))
    body0.data.materials.clear()
    bpy.data.materials.remove(m)
    return img


def make_eye(name, eye, seg, ring):
    """Esfera aplanada en el sitio del ojo (EYE_SCALE veces su radio), asomando un poco. Color R = 1.
    Rubber Hose (RH-06): ovalada (EYE_OVAL: mas alta que ancha) y con UV0 = proyeccion plana en el espacio de la
    esfera unidad (x, y en -1..1, lineal en la posicion: sin deformarse entre vertices). El shader Eco_Niebla
    (_ECO_EYE) dibuja con ellas el anillo de tinta y la pupila en cuna; el resto del ojo sigue siendo nucleo."""
    r = eye["radius"] * EYE_SCALE
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=ring, radius=1.0)
    uvl = bm.loops.layers.uv.new("UV0")
    for f in bm.faces:
        for lp in f.loops:
            lp[uvl].uv = (lp.vert.co.x, lp.vert.co.y)
    n = eye["normal"]
    rot = n.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    # aplanada en la normal (0,7) y adelantada 0,35 r: tapa el ojo de Tripo y asoma como una cuenta brillante
    m = Matrix.Translation(eye["center"] + n * (0.35 * r)) @ rot @ Matrix.Diagonal((r * EYE_OVAL[0], r * EYE_OVAL[1], r * 0.7, 1.0))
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


def fray_mask(lm):
    """G: patas que se deshacen en niebla hacia el suelo, punta de la cola y lo alto de las orejas."""
    tail0, tail1 = lm["tail0"], lm["tail1"]
    tail_len = (tail1 - tail0).length

    def fn(v):
        z = v[:, 2]
        g = np.full(len(v), 0.25, dtype=np.float32)
        legs = np.clip((0.16 - z) / 0.14, 0.0, 1.0)            # de 0,16 m al suelo
        g = np.maximum(g, 0.25 + 0.65 * legs)
        t = ((v[:, 1] - tail0.y) * (tail1.y - tail0.y) + (v[:, 2] - tail0.z) * (tail1.z - tail0.z)) / max(1e-6, tail_len ** 2)
        tailm = np.clip((t - 0.2) / 0.8, 0.0, 1.0) * (v[:, 1] > tail0.y - 0.01)
        g = np.maximum(g, 0.25 + 0.7 * tailm)
        ears = np.clip((z - lm["ear_z"]) / 0.03, 0.0, 1.0) * (v[:, 1] < lm["neck_y"])
        g = np.maximum(g, 0.25 + 0.5 * ears)
        return np.clip(g, 0.0, 1.0)
    return fn
