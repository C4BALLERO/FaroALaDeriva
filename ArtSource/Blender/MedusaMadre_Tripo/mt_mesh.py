# Faro a la Deriva - Medusa Madre (medusa de Tripo, RH-06): mallas.
# - Prepara la malla rigada de Tripo: une vertices repetidos, renombra 'tripo::' -> 'tripo_', escala (SCALE) y sube la
#   medusa para que el centro del manubrio quede en WeakPoint (5,2 m).
# - Partes (Parts), medidas sobre la malla de Tripo:
#     isla principal: campana (cupula, borde y corona), 16 cuernos del borde y 6 latigos que suben en arco. La campana
#       es lo que cae dentro de su perfil (radio por altura); cuernos y latigos se reparten por distancia geodesica
#       desde sus puntas, sin cruzar la campana (como las patas del Trepador).
#     manubrio (la isla central bajo la campana) = nucleo, punto debil; 7 bolas (gonadas) a su alrededor.
#     hebras: las 64 islas finas que cuelgan (y los restos pequenos), cortina de tentaculos.
# - LOD0 / LOD1: cada grupo se reduce por separado ("collapse"): la campana con cuidado, las hebras sin aplastarlas
#   (en el LOD1 solo la mitad de las hebras). Sin mapa normal: la reduccion es suave (de 18.942 a ~12.500 tris) y el
#   relieve de Tripo se conserva en la malla; el dibujo de la textura (nervios) pasa al color de vertice.
# - Ojos: dos esferas ovaladas propias en el frente de la campana, mirando a la cubierta (Rubber Hose: anillo de tinta y
#   pupila en cuna con _ECO_EYE).
# - Color de vertice: R = nucleo (ojos 1; manubrio 0,9; gonadas 0,75; nervios de la textura de Tripo hasta 0,42; el
#   shader dibuja ojo solo con R >= 0,5 y UV0 de ojo, por eso el resto lleva UV0 = (0,6; 0), fuera del dibujo),
#   G = deshilachado (puntas de las hebras, borde bajo de la campana, puntas de los latigos y cuernos), B = 0.
import heapq
import math
import numpy as np
import bpy
import bmesh
from mathutils import Vector, Matrix
from mt_util import (log, tris, set_active, verts_np, tripo_name, SCALE, WEAK_POINT_Y, LOD0_TRIS, LOD1_TRIS,
                     EYE_RADIUS, EYE_OVAL, EYE_X, EYE_Z)

WHIP_KEYS = ["A1", "A2", "A3", "A4", "A5", "A6"]
# Cadenas de Tripo de cada latigo (A6, el lateral derecho, no tiene: el auto-rig lo colgo del ultimo hueso de A3)
WHIP_CHAINS = {"A1": ["bone_%d" % i for i in range(1, 7)], "A2": ["bone_%d" % i for i in range(10, 18)],
               "A3": ["bone_%d" % i for i in range(18, 24)], "A4": ["bone_%d" % i for i in range(32, 37)],
               "A5": ["bone_%d" % i for i in range(64, 72)], "A6": None}
# Puntas de los latigos medidas en el FBX de Tripo (unidades de Tripo): se busca el vertice mas cercano
WHIP_TIPS = {"A1": (0.253, -0.004, 0.999), "A2": (0.119, -0.205, 0.999), "A3": (-0.125, -0.202, 1.0),
             "A4": (0.125, 0.202, 0.994), "A5": (-0.119, 0.205, 0.996), "A6": (-0.253, 0.004, 0.999)}
ATTACK_WHIPS = {"L": "A2", "R": "A3"}      # los dos de delante: su izquierda (+X) y su derecha
UV_OFF = (0.6, 0.0)                        # UV0 fuera del dibujo del ojo (anillo en r 0,74; pupila en el centro)


class Src:
    """Malla de Tripo preparada y sus partes (por vertice)."""
    pass


def _islands(me, n):
    ev = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", ev)
    ev = ev.reshape(-1, 2)
    par = np.arange(n)

    def find(a):
        while par[a] != a:
            par[a] = par[par[a]]
            a = par[a]
        return a
    for a, b in ev:
        ra, rb = find(a), find(b)
        if ra != rb:
            par[ra] = rb
    roots = np.array([find(i) for i in range(n)])
    _, isl = np.unique(roots, return_inverse=True)
    return isl, ev


def prepare(high, arm):
    """Une vertices, renombra huesos y grupos, mide la isla del manubrio para la altura y escala/sube armature y malla.
    Devuelve Src con la malla (con los pesos de Tripo), z0 (altura de Tripo que queda en y = 0) y las partes."""
    if arm.animation_data:
        arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.matrix_basis.identity()
    for mod in list(high.modifiers):
        high.modifiers.remove(mod)
    bm = bmesh.new(); bm.from_mesh(high.data)
    n0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    bm.to_mesh(high.data); bm.free()
    for b in arm.data.bones:
        new = tripo_name(b.name)
        if new != b.name:
            old = b.name
            b.name = new
            g = high.vertex_groups.get(old)
            if g is not None:
                g.name = new
    me = high.data
    v = verts_np(high)                      # unidades de Tripo
    n = len(v)
    isl, ev = _islands(me, n)
    counts = np.bincount(isl)
    main = int(np.argmax(counts))
    r = np.hypot(v[:, 0], v[:, 1])
    cen = np.array([v[isl == k].mean(axis=0) for k in range(len(counts))])
    ext = np.array([np.ptp(v[isl == k], axis=0) for k in range(len(counts))])
    # manubrio: la isla mas grande (despues de la principal) centrada en el eje
    cand = [k for k in range(len(counts)) if k != main and np.hypot(*cen[k, :2]) < 0.03 and ext[k, 2] > 0.1]
    manub = max(cand, key=lambda k: counts[k])
    # gonadas: bolas compactas junto al manubrio
    grapes = [k for k in range(len(counts)) if k not in (main, manub) and np.hypot(*cen[k, :2]) < 0.13 and
              0.43 < cen[k, 2] < 0.6 and ext[k].max() < 0.09 and counts[k] > 100]
    z_core = float(v[isl == manub][:, 2].mean())
    z0 = z_core - WEAK_POINT_Y / SCALE
    log("Tripo: %d -> %d vertices unidos, %d islas; manubrio isla %d (%d vertices, centro z %.3f), %d gonadas; z0 = %.4f" % (
        n0, n, len(counts), manub, counts[manub], z_core, len(grapes), z0))

    s = Src()
    s.obj = high
    s.z0 = z0
    s.tv = v.copy()                          # coordenadas de Tripo (para las medidas de las partes)
    s.isl = isl
    s.main = main
    lab = np.array(["Strand"] * n, dtype=object)
    lab[isl == main] = "Main"
    lab[isl == manub] = "Core"
    for k in grapes:
        lab[isl == k] = "Grape"
    s.label = lab
    s.ev = ev
    s.W = tripo_weights(high)
    s.dom = np.array([max(w.items(), key=lambda kv: kv[1])[0] if w else "" for w in s.W], dtype=object)
    _split_main(s, v, r)
    _strands(s, v)

    # escala y altura (armature y malla juntos)
    arm.location = (0.0, 0.0, -z0 * SCALE)
    arm.scale = (SCALE, SCALE, SCALE)
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (arm, high))
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    set_active(high)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    s.v = verts_np(high)
    s.whip_tip = {k: (p - np.array([0.0, 0.0, z0])) * SCALE for k, p in s.whip_tip_t.items()}
    high.name = "MT_TripoSrc"
    s.kd = _kdtree(s.v)
    vv = s.v
    log("medusa colocada (m): %s a %s; nucleo en z %.2f" % (np.round(vv.min(axis=0), 2), np.round(vv.max(axis=0), 2),
                                                           float(vv[lab == "Core"][:, 2].mean())))
    return s


def tripo_weights(obj):
    names = {g.index: g.name for g in obj.vertex_groups}
    return [{names[g.group]: g.weight for g in v.groups if g.weight > 1e-4} for v in obj.data.vertices]


def _kdtree(pts):
    from mathutils.kdtree import KDTree
    kd = KDTree(len(pts))
    for i, p in enumerate(pts):
        kd.insert(Vector(p.tolist()), i)
    kd.balance()
    return kd


def dome_radius(z):
    """Perfil de la campana (unidades de Tripo): radio exterior por altura, medido en el FBX (percentil 75 de los
    vertices de tripo::Root). Por encima de 0,9 solo la corona (radio 0,21)."""
    zs = [0.42, 0.46, 0.50, 0.54, 0.58, 0.62, 0.66, 0.70, 0.74, 0.78, 0.82, 0.86, 0.90, 1.05]
    rs = [0.31, 0.31, 0.29, 0.30, 0.30, 0.305, 0.305, 0.29, 0.28, 0.25, 0.19, 0.17, 0.195, 0.205]
    return np.interp(z, zs, rs)


def _split_main(s, v, r):
    """Campana / cuernos / latigos dentro de la isla principal (unidades de Tripo)."""
    main = s.label == "Main"
    dome = main & (r <= dome_radius(v[:, 2]) + 0.012)
    lab = s.label
    lab[dome] = "Dome"
    # puntas de los latigos: vertice de la isla principal mas cercano a cada punta medida
    seeds = {}
    idx_main = np.where(main)[0]
    # latigos: la punta medida y todo lo que Tripo pesa en su cadena (fuera de la campana). A6 no tiene cadena: Tripo
    # lo peso en el ultimo hueso de A3 (bone_23); se separa por el lado (x < -0,2, y > -0,15).
    for k, p in WHIP_TIPS.items():
        j = idx_main[np.argmin(np.linalg.norm(v[idx_main] - np.array(p), axis=1))]
        ch = WHIP_CHAINS[k] or ["bone_23"]
        m = main & ~dome & np.isin(s.dom, [tripo_name(c) for c in ch])
        if k == "A3":
            m &= ~((v[:, 0] < -0.2) & (v[:, 1] > -0.15))
        if k == "A6":
            m &= (v[:, 0] < -0.2) & (v[:, 1] > -0.15)
            # y el reflejo de A1 (la medusa es casi simetrica): su parte baja, que Tripo no peso en ninguna cadena
            a1 = np.where(main & ~dome & np.isin(s.dom, WHIP_CHAINS["A1"]))[0]
            kd = _kdtree(v[idx_main])
            for i in a1:
                q = v[i] * np.array([-1.0, 1.0, 1.0])
                _, jj, dd = kd.find(Vector(q.tolist()))
                if dd < 0.02 and not dome[idx_main[jj]]:
                    m[idx_main[jj]] = True
        seeds["W" + k] = [int(j)] + [int(i) for i in np.where(m)[0]]
    whip_seed = np.zeros(len(v), dtype=bool)
    for k in WHIP_KEYS:
        whip_seed[seeds["W" + k]] = True
    # puntas de los cuernos: lejos del eje a la altura del borde, en grupos (enlace simple, 3 cm)
    far = idx_main[(r[idx_main] > 0.36) & (v[idx_main, 2] < 0.63) & (~dome[idx_main]) & (~whip_seed[idx_main])]
    clusters = []
    for i in far[np.argsort(-r[far])]:
        hit = [c for c in clusters if np.min(np.linalg.norm(v[c] - v[i], axis=1)) < 0.03]
        if hit:
            hit[0].append(i)
            for o in hit[1:]:
                hit[0] += o
            clusters = [c for c in clusters if not any(c is o for o in hit[1:])]
        else:
            clusters.append([i])
    clusters = [c for c in clusters if len(c) >= 3]
    horns = sorted(clusters, key=lambda c: math.atan2(v[c[0], 1], v[c[0], 0]))
    for h, c in enumerate(horns):
        tip = max(c, key=lambda i: r[i])
        seeds["H%02d" % h] = [int(tip)]
        log("cuerno H%02d: punta %s (angulo %.0f, r %.3f), %d vertices lejanos" % (h, np.round(v[tip], 3), math.degrees(math.atan2(v[tip, 1], v[tip, 0])), r[tip], len(c)))
    # Dijkstra desde las puntas por las aristas que no tocan la campana
    free = main & ~dome
    nb = [[] for _ in range(len(v))]
    for a, b in s.ev:
        if free[a] and free[b]:
            w = float(np.linalg.norm(v[a] - v[b]))
            nb[a].append((b, w)); nb[b].append((a, w))
    dist = np.full(len(v), np.inf)
    owner = np.full(len(v), -1)
    keys = list(seeds)
    hq = []
    for k, name in enumerate(keys):
        for i in seeds[name]:
            dist[i] = 0.0; owner[i] = k; heapq.heappush(hq, (0.0, i))
    while hq:
        d, i = heapq.heappop(hq)
        if d > dist[i]:
            continue
        horn = keys[owner[i]][0] == "H"
        for j, w in nb[i]:
            if horn and v[j, 2] > 0.66:       # un cuerno no sube por un latigo que pasa al lado
                continue
            nd = d + w
            if nd < dist[j]:
                dist[j] = nd; owner[j] = owner[i]; heapq.heappush(hq, (nd, j))
    s.part = np.array([""] * len(v), dtype=object)       # "Wxx" / "Hxx" para latigos y cuernos
    for i in np.where(free)[0]:
        if owner[i] >= 0:
            s.part[i] = keys[owner[i]]
            lab[i] = "Whip" if keys[owner[i]][0] == "W" else "Horn"
        else:
            lab[i] = "Dome"
    s.gdist = dist
    s.horn_len = {}
    for k in keys:
        m = s.part == k
        s.horn_len[k] = float(dist[m].max()) if m.any() else 0.0
    s.horn_keys = [k for k in keys if k[0] == "H"]
    s.horn_angle = {k: math.degrees(math.atan2(v[seeds[k][0], 1], v[seeds[k][0], 0])) for k in s.horn_keys}
    s.whip_tip_t = {k[1:]: v[seeds[k][0]].copy() for k in keys if k[0] == "W"}
    log("isla principal: campana %d, %d cuernos (%s vertices), latigos %s" % (
        int((lab == "Dome").sum()), len(horns), ",".join(str(int((s.part == k).sum())) for k in s.horn_keys),
        ", ".join("%s %d (%.2f)" % (k, int((s.part == "W" + k).sum()), s.horn_len["W" + k]) for k in WHIP_KEYS)))


def _strands(s, v):
    """Hebras: raiz (vertice mas alto de cada isla), angulo y alto. Las islas sueltas pequenas cuentan como hebras."""
    s.strands = {}
    for k in np.unique(s.isl[s.label == "Strand"]):
        m = np.where(s.isl == k)[0]
        top = m[np.argmax(v[m, 2])]
        s.strands[int(k)] = {"top": v[top].copy(), "zmin": float(v[m, 2].min()), "n": len(m),
                             "angle": math.degrees(math.atan2(v[top, 1], v[top, 0]))}
    ang = sorted(st["angle"] for st in s.strands.values())
    rr = [float(np.hypot(*st["top"][:2])) for st in s.strands.values()]
    log("hebras: %d islas, raices a radio %.3f..%.3f (mediana %.3f), alto %.2f..%.2f; angulos %s" % (
        len(s.strands), min(rr), max(rr), float(np.median(rr)), min(st["top"][2] for st in s.strands.values()),
        max(st["top"][2] for st in s.strands.values()), " ".join("%.0f" % a for a in ang[::4])))


# ---------------- LOD ----------------
def _subset(src, name, keep):
    """Copia de la malla de Tripo con los vertices de 'keep' (mascara)."""
    o = src.copy(); o.data = src.data.copy(); o.name = o.data.name = name
    bpy.context.scene.collection.objects.link(o)
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    o.parent = None
    o.vertex_groups.clear()
    bm = bmesh.new(); bm.from_mesh(o.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(~keep)[0]], context='VERTS')
    bm.to_mesh(o.data); bm.free()
    return o


def _decimate(o, target):
    t0 = tris(o)
    if target < t0:
        set_active(o)
        d = o.modifiers.new("Dec", 'DECIMATE')
        d.decimate_type = 'COLLAPSE'
        d.ratio = target / t0
        d.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier="Dec")
    return t0, tris(o)


def make_lods(s, eye_tris0, eye_tris1):
    """LOD0 y LOD1 (sin los ojos): campana+cuernos+latigos, manubrio+gonadas y hebras por separado."""
    lab = s.label
    main = np.isin(lab, ["Dome", "Horn", "Whip"])
    core = np.isin(lab, ["Core", "Grape"])
    strand = lab == "Strand"
    # LOD1: la mitad de las hebras (alternas por angulo)
    order = sorted(s.strands, key=lambda k: s.strands[k]["angle"])
    half = set(order[::2])
    strand1 = strand & np.isin(s.isl, list(half))
    out = []
    for lod, (tm, tc, ts), sm in ((0, (6700, 900, LOD0_TRIS - 6700 - 900 - eye_tris0), strand),
                                  (1, (2500, 330, LOD1_TRIS - 2500 - 330 - eye_tris1), strand1)):
        parts = []
        for nm, mask, tgt in (("Main", main, tm), ("Core", core, tc), ("Strands", sm, ts)):
            o = _subset(s.obj, "MT_%s%d" % (nm, lod), mask)
            a, b = _decimate(o, tgt)
            parts.append(o)
            log("LOD%d %s: %d -> %d tris" % (lod, nm, a, b))
        set_active(parts[0])
        for o in parts[1:]:
            o.select_set(True)
        bpy.ops.object.join()
        body = parts[0]
        body.name = body.data.name = "MedusaMadre_LOD%d" % lod
        bm = bmesh.new(); bm.from_mesh(body.data)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        bm.to_mesh(body.data); bm.free()
        for p in body.data.polygons:
            p.use_smooth = True
        out.append(body)
    return out


def classify(s, body):
    """Parte de cada vertice del LOD = la del vertice de Tripo mas cercano (y su distancia en el latigo/cuerno)."""
    co = verts_np(body)
    near = np.array([s.kd.find(Vector(p.tolist()))[1] for p in co])
    return co, near


# ---------------- color de vertice ----------------
def texture_lum(src_obj):
    """Luminancia de la textura base de Tripo en cada vertice de la malla original (media de sus esquinas, con un
    desenfoque de 5x5 px en 512 para que los nervios no salgan a trozos)."""
    img = next((i for i in bpy.data.images if i.size[0] > 0), None)
    if img is None:
        return None
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(h, w, 4)[:, :, :3]
    f = max(1, w // 512)
    small = px[:h - h % f, :w - w % f].reshape(h // f, f, w // f, f, 3).mean(axis=(1, 3))
    lum = small @ np.array([0.2126, 0.7152, 0.0722])
    k = 2
    pad = np.pad(lum, k, mode='edge')
    blur = sum(pad[k + dy:k + dy + lum.shape[0], k + dx:k + dx + lum.shape[1]] for dy in range(-k, k + 1) for dx in range(-k, k + 1)) / (2 * k + 1) ** 2
    me = src_obj.data
    uvl = me.uv_layers.active
    if uvl is None:
        return None
    uv = np.empty(len(me.loops) * 2, dtype=np.float32); uvl.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
    vi = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get("vertex_index", vi)
    H, W = blur.shape
    x = np.clip((uv[:, 0] % 1.0) * W, 0, W - 1).astype(int)
    y = np.clip((uv[:, 1] % 1.0) * H, 0, H - 1).astype(int)
    val = blur[y, x]
    acc = np.zeros(len(me.vertices)); cnt = np.zeros(len(me.vertices))
    np.add.at(acc, vi, val); np.add.at(cnt, vi, 1)
    out = acc / np.maximum(1, cnt)
    log("textura de Tripo %dx%d: luminancia por vertice %.2f..%.2f (mediana %.2f)" % (w, h, out.min(), out.max(), float(np.median(out))))
    return out


def set_colors(s, body, near, lum):
    """'Col' (por vertice, float) y UV0 fuera del dibujo del ojo."""
    me = body.data
    for a in list(me.color_attributes):
        me.color_attributes.remove(a)
    for u in list(me.uv_layers):
        me.uv_layers.remove(u)
    co = verts_np(body)
    lab = s.label[near]
    part = s.part[near]
    n = len(co)
    data = np.zeros((n, 4), dtype=np.float32)
    data[:, 3] = 1.0
    R = np.zeros(n); G = np.full(n, 0.15)
    # nervios: lo claro de la textura de Tripo (rayas rosas de la campana) en la cupula
    if lum is not None:
        L = lum[near]
        lo, hi = np.percentile(lum[s.label == "Dome"], [55, 92])
        stripe = np.clip((L - lo) / max(1e-4, hi - lo), 0, 1)
        dome = lab == "Dome"
        R[dome] = 0.42 * stripe[dome] ** 1.5
    R[lab == "Core"] = 0.9
    R[lab == "Grape"] = 0.75
    # deshilachado: borde bajo de la campana, hebras hacia la punta, puntas de latigos y cuernos
    z = co[:, 2]
    zrim = (0.46 - s.z0) * SCALE
    low = np.clip((zrim + 1.4 - z) / 1.4, 0, 1)
    G = np.maximum(G, np.where(lab == "Dome", 0.15 + 0.35 * low, G))
    st = lab == "Strand"
    G[st] = 0.25 + 0.6 * np.clip((zrim - z[st]) / 6.0, 0, 1)
    gd = s.gdist[near]
    for k in set(part[part != ""]):
        m = part == k
        if k[0] == "W":       # latigo: el ultimo metro y medio
            d = np.linalg.norm(co[m] - s.whip_tip[k[1:]], axis=1)
            G[m] = np.maximum(G[m], 0.15 + 0.45 * np.clip(1.0 - d / 1.6, 0, 1))
        else:                 # cuerno: el tercio de la punta
            L = max(1e-4, s.horn_len[k])
            G[m] = np.maximum(G[m], 0.15 + 0.45 * np.clip(1.0 - gd[m] / (0.35 * L), 0, 1))
    data[:, 0] = R
    data[:, 1] = np.clip(G, 0, 1)
    col = me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    col.data.foreach_set("color", data.ravel())
    me.color_attributes.active_color = col
    me.color_attributes.render_color_index = 0
    uvl = me.uv_layers.new(name="UV0")
    uvl.data.foreach_set("uv", np.tile(np.array(UV_OFF, dtype=np.float32), len(me.loops)))
    return R


# ---------------- ojos ----------------
def find_eyes(body):
    """Dos puntos en el frente de la campana (rayo hacia +Y a la altura EYE_Z) y la normal del ojo: mira adelante y un
    poco abajo (a la cubierta)."""
    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())
    eyes = []
    for sx in (1, -1):
        hit = bvh.ray_cast(Vector((sx * EYE_X, -12.0, EYE_Z)), Vector((0, 1, 0)))
        if hit[0] is None:
            raise RuntimeError("no encuentro el frente de la campana para el ojo")
        n = Vector((sx * 0.22, -0.92, -0.3)).normalized()
        eyes.append({"center": hit[0], "normal": n, "radius": EYE_RADIUS})
    log("ojos: %s | %s" % (tuple(round(x, 2) for x in eyes[0]["center"]), tuple(round(x, 2) for x in eyes[1]["center"])))
    return eyes


def make_eye(name, eye, seg, ring):
    """Esfera ovalada que asoma de la campana. Color R = 1. UV0 = proyeccion plana en la esfera unidad (x, y en -1..1)."""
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
    m = Matrix.Translation(eye["center"] + n * (0.25 * r)) @ rot @ Matrix.Diagonal((r * EYE_OVAL[0], r * EYE_OVAL[1], r * 0.7, 1.0))
    bmesh.ops.transform(bm, matrix=m, verts=bm.verts)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    for p in me.polygons:
        p.use_smooth = True
    col = me.color_attributes.new("Col", 'FLOAT_COLOR', 'POINT')
    data = np.zeros((len(me.vertices), 4), dtype=np.float32); data[:, 0] = 1.0; data[:, 3] = 1.0
    col.data.foreach_set("color", data.ravel())
    return o
