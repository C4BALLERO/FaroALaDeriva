# Faro a la Deriva - Guardafaro de Tripo: mallas y texturas.
# - Mascara de tinte: el rojo del abrigo y del sombrero se detecta en la textura de Tripo (tono, saturacion, valor),
#   se decide por cara (media de la cara + mayoria de vecinas) y se separa sombrero / abrigo por altura.
# - LOD0 y LOD1: reduccion "collapse" de la malla de Tripo, UV nuevas (smart project) en LOD0; LOD1 sale de LOD0.
# - Horneado (Cycles) de la malla de Tripo a LOD0: color, mascara (R abrigo, G sombrero) y mapa normal (tangente, OpenGL).
import math
import numpy as np
import bpy
from gt_util import log, tris, set_active, LOD0_TRIS, LOD1_TRIS

HUE_FULL, HUE_ZERO = 0.035, 0.075     # distancia de tono al rojo (0 = rojo puro)
SAT_ZERO, SAT_FULL = 0.25, 0.42
VAL_ZERO, VAL_FULL = 0.05, 0.11
HAT_Z = 0.845                          # unidades de Tripo (1,0 = copa): por encima, sombrero
BACKPACK_Y = 0.10                      # islas con el centro medio mas atras (+Y de Blender = espalda): mochila
BOOTS_Z = 0.15                         # islas por debajo: manchas de las botas
MIN_ISLAND = 6                         # islas de menos caras: sueltas
RED_HUE = 0.0


def _smooth(x, e0, e1):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3 - 2 * t)


def image_np(img):
    w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    return a.reshape(h, w, 4)


def redness(rgb):
    """Puntuacion 0..1 de 'tela roja' por pixel (rgb en sRGB 0..1)."""
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx = np.max(rgb[..., :3], axis=-1)
    mn = np.min(rgb[..., :3], axis=-1)
    d = mx - mn
    s = np.where(mx > 1e-5, d / np.maximum(mx, 1e-5), 0.0)
    dd = np.maximum(d, 1e-5)
    h = np.where(mx == r, ((g - b) / dd) % 6.0, np.where(mx == g, (b - r) / dd + 2.0, (r - g) / dd + 4.0)) / 6.0
    hd = np.abs(h - RED_HUE)
    hd = np.minimum(hd, 1.0 - hd)
    return (1.0 - _smooth(hd, HUE_FULL, HUE_ZERO)) * _smooth(s, SAT_ZERO, SAT_FULL) * _smooth(mx, VAL_ZERO, VAL_FULL)


def tex_image(obj):
    mat = obj.data.materials[0]
    return next(n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image)


def build_zones(high):
    """Atributo de esquina 'zone' (R abrigo, G sombrero) e imagen 'GT_Redness' en las UV de Tripo."""
    img = tex_image(high)
    px = image_np(img)
    red = redness(px).astype(np.float32)
    H, W = red.shape
    rim = bpy.data.images.new("GT_Redness", W, H, alpha=False, float_buffer=True)
    rim.colorspace_settings.name = 'Non-Color'
    buf = np.zeros((H, W, 4), dtype=np.float32)
    buf[..., 0] = red; buf[..., 1] = red; buf[..., 2] = red; buf[..., 3] = 1.0
    rim.pixels.foreach_set(buf.ravel())

    me = high.data
    nl = len(me.loops)
    uv = np.empty(nl * 2, dtype=np.float32)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    ls = np.empty(len(me.polygons), dtype=np.int32); lt = np.empty(len(me.polygons), dtype=np.int32)
    me.polygons.foreach_get("loop_start", ls); me.polygons.foreach_get("loop_total", lt)

    def samp(u):
        x = np.clip((u[:, 0] % 1.0) * W, 0, W - 1).astype(np.int32)
        y = np.clip((u[:, 1] % 1.0) * H, 0, H - 1).astype(np.int32)
        return red[y, x]
    loop_red = samp(uv)
    score = np.zeros(len(me.polygons), dtype=np.float32)
    for k in range(len(me.polygons)):
        s, t = ls[k], lt[k]
        c = uv[s:s + t].mean(axis=0)
        # 3 esquinas + centro + puntos intermedios
        pts = [c] + [(uv[s + i] + c) * 0.5 for i in range(t)]
        score[k] = (loop_red[s:s + t].sum() + samp(np.array(pts)).sum()) / (t + len(pts))
    lab = score > 0.5
    # mayoria de vecinas (2 pasadas) para limpiar caras sueltas
    edge_faces = {}
    for p in me.polygons:
        for ek in p.edge_keys:
            edge_faces.setdefault(ek, []).append(p.index)
    nb = [[] for _ in me.polygons]
    for fl in edge_faces.values():
        for a in fl:
            for b in fl:
                if a != b:
                    nb[a].append(b)
    for _ in range(2):
        new = lab.copy()
        for k in range(len(lab)):
            if not nb[k]:
                continue
            v = sum(1 for j in nb[k] if lab[j])
            if v * 2 > len(nb[k]) + 1:
                new[k] = True
            elif v * 2 < len(nb[k]) - 1:
                new[k] = False
        lab = new
    cen = np.empty(len(me.polygons) * 3, dtype=np.float32)
    me.polygons.foreach_get("center", cen)
    cen = cen.reshape(-1, 3)
    cz = cen[:, 2]
    # Islas de caras rojas (vertices compartidos): fuera las de la mochila (detras de la espalda, cuero rojizo) y las
    # manchas de las botas; asi la mochila, el cuero y las botas no se tinen.
    parent = list(range(len(lab)))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    vf = {}
    for p in me.polygons:
        if lab[p.index]:
            for v in p.vertices:
                vf.setdefault(v, []).append(p.index)
    for fl in vf.values():
        r0 = find(fl[0])
        for f in fl[1:]:
            r = find(f)
            if r != r0:
                parent[r] = r0
    comps = {}
    for k in np.nonzero(lab)[0]:
        comps.setdefault(find(int(k)), []).append(int(k))
    dropped = []
    for c in comps.values():
        pts = cen[c]
        if pts[:, 1].mean() > BACKPACK_Y or pts[:, 2].max() < BOOTS_Z or len(c) < MIN_ISLAND:
            lab[c] = False
            dropped.append(len(c))
    log("zonas: %d islas rojas, %d quitadas (mochila, botas o sueltas; %d caras)" % (len(comps), len(dropped), sum(dropped)))
    hat = lab & (cz > HAT_Z)
    coat = lab & ~(cz > HAT_Z)
    col = me.color_attributes.new("zone", 'FLOAT_COLOR', 'CORNER')
    data = np.zeros((nl, 4), dtype=np.float32)
    data[:, 3] = 1.0
    for k in range(len(me.polygons)):
        s, t = ls[k], lt[k]
        data[s:s + t, 0] = 1.0 if coat[k] else 0.0
        data[s:s + t, 1] = 1.0 if hat[k] else 0.0
    col.data.foreach_set("color", data.ravel())
    log("zonas: %d caras de abrigo, %d de sombrero, de %d (rojo medio en la textura %.2f)" %
        (int(coat.sum()), int(hat.sum()), len(lab), float(red.mean())))
    return rim


def make_lods(high):
    """LOD0 (UV nuevas) y LOD1 a partir de la malla de Tripo ya con el rig reducido."""
    src_tris = tris(high)

    def decimated(src, name, target):
        o = src.copy(); o.data = src.data.copy(); o.name = name; o.data.name = name
        bpy.context.scene.collection.objects.link(o)
        for m in list(o.modifiers):
            if m.type != 'ARMATURE':
                o.modifiers.remove(m)
        set_active(o)
        d = o.modifiers.new("Dec", 'DECIMATE')
        d.decimate_type = 'COLLAPSE'
        d.ratio = target / tris(src)
        d.use_collapse_triangulate = True
        while o.modifiers[0].name != "Dec":
            bpy.ops.object.modifier_move_up(modifier="Dec")
        bpy.ops.object.modifier_apply(modifier="Dec")
        return o

    lod0 = decimated(high, "Guardafaro_LOD0", LOD0_TRIS)
    # UV nuevas
    set_active(lod0)
    if lod0.data.color_attributes.get("zone"):
        lod0.data.color_attributes.remove(lod0.data.color_attributes["zone"])
    uvs = lod0.data.uv_layers
    new = uvs.new(name="UV0")
    uvs.active = new
    for u in list(uvs):
        if u.name != "UV0":
            uvs.remove(u)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
    bpy.ops.object.mode_set(mode='OBJECT')
    for p in lod0.data.polygons:
        p.use_smooth = True
    lod1 = decimated(lod0, "Guardafaro_LOD1", LOD1_TRIS)
    for p in lod1.data.polygons:
        p.use_smooth = True
    for o in (lod0, lod1):
        set_active(o)
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
        bpy.ops.object.vertex_group_clean(group_select_mode='ALL', limit=0.001)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    log("LOD: Tripo %d tris -> LOD0 %d, LOD1 %d" % (src_tris, tris(lod0), tris(lod1)))
    return lod0, lod1


def _emit_material(name, build):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    em = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(em.outputs[0], out.inputs["Surface"])
    build(nt, em)
    return m


def bake_textures(high, lod0, rim, res_albedo, res_normal, res_mask, paths):
    sc = bpy.context.scene
    try:
        sc.render.engine = 'CYCLES'
    except TypeError as e:
        raise RuntimeError("Cycles no disponible: %s" % e)
    sc.cycles.device = 'CPU'
    sc.cycles.samples = 8
    sc.cycles.use_denoising = False
    bk = sc.render.bake
    bk.use_selected_to_active = True
    bk.cage_extrusion = 0.012
    bk.max_ray_distance = 0.03
    bk.use_clear = True

    src_img = tex_image(high)
    # material de la malla de Tripo: emision = textura (color) o zona * rojo (mascara)
    def m_color(nt, em):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = src_img
        nt.links.new(t.outputs["Color"], em.inputs["Color"])

    def m_mask(nt, em):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = rim
        a = nt.nodes.new("ShaderNodeVertexColor"); a.layer_name = "zone"
        mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = 'RGBA'; mul.blend_type = 'MULTIPLY'
        mul.inputs["Factor"].default_value = 1.0
        nt.links.new(a.outputs["Color"], mul.inputs[6])
        nt.links.new(t.outputs["Color"], mul.inputs[7])
        nt.links.new(mul.outputs[2], em.inputs["Color"])

    mat_color = _emit_material("GT_BakeColor", m_color)
    mat_mask = _emit_material("GT_BakeMask", m_mask)

    def target(name, res, non_color):
        img = bpy.data.images.new(name, res, res, alpha=False, float_buffer=False)
        if non_color:
            img.colorspace_settings.name = 'Non-Color'
        m = bpy.data.materials.new("GT_Target_" + name)
        m.use_nodes = True
        nt = m.node_tree
        n = nt.nodes.new("ShaderNodeTexImage"); n.image = img
        nt.nodes.active = n
        for nn in nt.nodes:
            nn.select = nn == n
        return img, m

    # en reposo: sin deformar
    for o in (high, lod0):
        for md in o.modifiers:
            if md.type == 'ARMATURE':
                md.show_viewport = False; md.show_render = False

    def run(kind, src_mat, name, res, non_color, out_path, margin):
        img, tmat = target(name, res, non_color)
        high.data.materials.clear(); high.data.materials.append(src_mat)
        lod0.data.materials.clear(); lod0.data.materials.append(tmat)
        for o in bpy.context.view_layer.objects:
            o.select_set(False)
        high.select_set(True); lod0.select_set(True)
        bpy.context.view_layer.objects.active = lod0
        bk.margin = margin
        if kind == 'NORMAL':
            bk.normal_space = 'TANGENT'
            bpy.ops.object.bake(type='NORMAL', use_selected_to_active=True, cage_extrusion=bk.cage_extrusion, max_ray_distance=bk.max_ray_distance, margin=margin)
        else:
            bpy.ops.object.bake(type='EMIT', use_selected_to_active=True, cage_extrusion=bk.cage_extrusion, max_ray_distance=bk.max_ray_distance, margin=margin)
        img.filepath_raw = out_path
        img.file_format = 'PNG'
        img.save()
        log("horneado %s: %s (%dx%d)" % (kind, out_path, res, res))
        return img

    orig = high.data.materials[0]
    orig.name = "GT_HighOrig"
    albedo = run('EMIT', mat_color, "GT_Albedo", res_albedo, False, paths[0], 16)
    mask = run('EMIT', mat_mask, "GT_Mask", res_mask, True, paths[2], 8)
    normal = run('NORMAL', orig, "GT_Normal", res_normal, True, paths[1], 8)
    for o in (high, lod0):
        for md in o.modifiers:
            if md.type == 'ARMATURE':
                md.show_viewport = True; md.show_render = True
    return albedo, normal, mask


def tint_reference(albedo, mask):
    """Luminancia lineal media del abrigo y del sombrero en el color horneado (para el shader de tinte)."""
    a = image_np(albedo)[..., :3]
    m = image_np(mask)
    if m.shape[:2] != a.shape[:2]:
        # muestreo al vecino mas cercano a la resolucion del color
        ys = (np.arange(a.shape[0]) * m.shape[0] // a.shape[0])
        xs = (np.arange(a.shape[1]) * m.shape[1] // a.shape[1])
        m = m[ys][:, xs]
    lin = np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)
    lum = lin[..., 0] * 0.2126 + lin[..., 1] * 0.7152 + lin[..., 2] * 0.0722
    out = {}
    for ch, name in ((0, "coat"), (1, "hat")):
        w = m[..., ch] > 0.5
        out[name] = float(lum[w].mean()) if w.any() else 0.1
        out[name + "_px"] = int(w.sum())
        out[name + "_rgb"] = [float(v) for v in lin[w].mean(axis=0)] if w.any() else [0, 0, 0]
    return out
