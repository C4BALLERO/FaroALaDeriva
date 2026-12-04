# Faro a la Deriva - Trepador (arana de Tripo, RH-06): esqueleto de Tripo y pesos.
# Se usa el esqueleto que hizo Tripo Studio (rig "octopod", 34 huesos: tripo::Root, tripo::Spine_0,
# tripo::{0,1}_{Left,Right}_Limb_N y bone_N), con sus nombres ('::' -> '_'), su jerarquia y su pose de reposo.
# Lo que Tripo hizo bien y se conserva:
#   tripo_Root ............................ cefalotorax (raiz)
#   tripo_0_Left_Limb_0 ................... abdomen y pediculo (padre de todas las patas)
#   tripo_1_Left_Limb_0/1, bone_3, tripo_1_Right_Limb_0 ... queliceros
#   6 cadenas de pata: L1 bone_10..14, L2 bone_7..9, L4 tripo_0_Left_Limb_1..5, R1 bone_21..25, R2 bone_26..29,
#   R3 tripo_Spine_0 + bone_31..33 (se asignan solas por cercania a la linea central de cada pata)
# Lo que falta: el auto-rig de Tripo dejo dos patas sin cadena (L3 y R4: su malla pesaba en huesos de otras patas y en
# un queliceros). Se completan con dos cadenas de 3 huesos (tr_L3_* y tr_R4_*, hijas del abdomen como las de Tripo)
# en la linea central de la malla. No se toca ningun hueso de Tripo. Total 40 huesos.
# Pesos: los de Tripo, transferidos de su malla al LOD (vertice mas cercano) y limpiados: cada vertice solo conserva
# los huesos de su parte (cuerpo, abdomen, su queliceros o su pata) y a menos de 6 cm; el abdomen y la raiz solo
# cerca de la cadera. Lo que se pierde (pesos cruzados entre patas, las dos patas sin cadena) se completa con mezcla
# por distancia a los huesos de su cadena. Despues, suavizado ligero, 4 huesos por vertice y arco Rubber Hose (mezcla
# ancha solo dentro de cada pata: rodilla y tobillo se doblan en curva de manguera).
import numpy as np
import bpy
from mathutils import Vector
from tr_util import log, set_active, verts_np
from tr_mesh import LEG_KEYS, FANG_BONES, CEPH_BONE, ABD_BONE

TRIPO_CHAIN_ROOTS = ["bone_10", "bone_7", "tripo_0_Left_Limb_1", "bone_21", "bone_26", "tripo_Spine_0", "bone_15"]
LEG_BLEND = 0.02        # m: ancho de la mezcla entre huesos de una pata
LEG_ARC_PASSES = 4
MAX_BONE_DIST = 0.06    # m: un peso de Tripo en un hueso mas lejano que esto es un error del auto-rig


def _chain(arm, root):
    out = [root]
    b = arm.data.bones[root]
    while len(b.children) == 1:
        b = b.children[0]
        out.append(b.name)
    return out


def _dist_line(p, line):
    best = 1e9
    for a, b in zip(line, line[1:]):
        ab = b - a
        t = max(0.0, min(1.0, (p - a).dot(ab) / max(1e-9, ab.dot(ab))))
        best = min(best, (p - (a + ab * t)).length)
    return best


class Legs:
    """Por pata: huesos (cadena), indice de la rodilla, puntos de reposo (cadera H, rodilla K, apoyo F)."""

    def __init__(self, arm, parts):
        self.bones = {}
        self.knee = {}
        cand = {}
        for r in TRIPO_CHAIN_ROOTS:
            ch = _chain(arm, r)
            if len(ch) < 3:
                continue
            heads = [arm.data.bones[n].head_local for n in ch[1:]]
            score = {k: float(np.mean([_dist_line(h, parts.line[k]) for h in heads])) for k in LEG_KEYS}
            cand[r] = (ch, score)
        free = set(LEG_KEYS)
        for r, (ch, score) in sorted(cand.items(), key=lambda kv: min(kv[1][1].values())):
            k = min((k for k in free), key=lambda k: score[k])
            if score[k] > 0.10:
                log("cadena de Tripo %s sin pata (la mas cercana, %s, a %.3f m)" % (r, k, score[k]))
                continue
            free.discard(k)
            self.bones[k] = ch
            log("pata %s <- cadena de Tripo %s (%d huesos, a %.3f m de la malla)" % (k, " > ".join(ch), len(ch), score[k]))
        self.missing = sorted(free)
        self.parts = parts

    def add_missing(self, arm):
        """Cadenas para las patas que Tripo dejo sin huesos: cadera (entrada al cuerpo), rodilla (punto mas alto),
        tobillo (70 % de la rodilla al apoyo, sobre la linea central) y apoyo."""
        if not self.missing:
            return
        set_active(arm)
        bpy.ops.object.mode_set(mode='EDIT')
        eb = arm.data.edit_bones
        for k in self.missing:
            ln = self.parts.line[k]           # de la punta al cuerpo
            hip = ln[-1]
            ki = max(range(len(ln)), key=lambda i: ln[i].z)
            knee = ln[ki]
            seg = ln[:ki + 1]                  # de la punta a la rodilla
            acc = [0.0]
            for a, b in zip(seg, seg[1:]):
                acc.append(acc[-1] + (b - a).length)
            target = 0.3 * acc[-1]            # 30 % desde la punta = 70 % desde la rodilla
            j = next(i for i in range(len(acc)) if acc[i] >= target)
            ankle = seg[j]
            foot = self.parts.foot[k]
            names = ["tr_%s_Femur" % k, "tr_%s_Tibia" % k, "tr_%s_Tarsus" % k]
            pts = [hip, knee, ankle, foot]
            for i, n in enumerate(names):
                b = eb.new(n)
                b.head = pts[i]; b.tail = pts[i + 1]; b.roll = 0.0
                b.parent = eb[ABD_BONE] if i == 0 else eb[names[i - 1]]
                b.use_connect = i > 0
            self.bones[k] = names
            log("pata %s: cadena nueva %s (cadera %s, rodilla %s, tobillo %s)" % (
                k, " > ".join(names), tuple(round(x, 3) for x in hip), tuple(round(x, 3) for x in knee), tuple(round(x, 3) for x in ankle)))
        bpy.ops.object.mode_set(mode='OBJECT')

    def finish(self, arm):
        """Rodilla de cada cadena = la cabeza mas alta (sin contar el primer hueso); femur = el hueso que acaba en ella."""
        for k, ch in self.bones.items():
            heads = [arm.data.bones[n].head_local for n in ch]
            ki = max(range(1, len(ch)), key=lambda i: heads[i].z)
            self.knee[k] = ki
        self.hip = {k: arm.data.bones[ch[self.knee[k] - 1]].head_local.copy() for k, ch in self.bones.items()}
        self.knee_pt = {k: arm.data.bones[ch[self.knee[k]]].head_local.copy() for k, ch in self.bones.items()}
        self.foot = {k: self.parts.foot[k].copy() for k in self.bones}
        for k in LEG_KEYS:
            ch = self.bones[k]
            log("pata %s: femur %s, rodilla %s, %d huesos bajo la rodilla; femur %.3f m, rodilla-apoyo %.3f m" % (
                k, ch[self.knee[k] - 1], ch[self.knee[k]], len(ch) - self.knee[k],
                (self.knee_pt[k] - self.hip[k]).length, (self.foot[k] - self.knee_pt[k]).length))

    def segments(self, arm, k):
        """Segmentos (hueso, a, b) de la cadena: cada hueso va de su cabeza a la cabeza del siguiente; el ultimo, al apoyo."""
        ch = self.bones[k]
        heads = [arm.data.bones[n].head_local.copy() for n in ch]
        out = []
        for i, n in enumerate(ch):
            b = heads[i + 1] if i + 1 < len(ch) else self.parts.foot[k]
            out.append((n, heads[i], b))
        return out


def _seg_dist(v, a, b):
    a = np.array(a); b = np.array(b)
    ab = b - a
    t = np.clip(((v - a) @ ab) / max(1e-9, ab @ ab), 0.0, 1.0)
    return np.linalg.norm(v - (a + t[:, None] * ab), axis=1)


def _bone_seg(arm, legs, name):
    for k in LEG_KEYS:
        for n, a, b in legs.segments(arm, k):
            if n == name:
                return a, b
    bb = arm.data.bones[name]
    return bb.head_local.copy(), bb.tail_local.copy()


def skin(arm, body, legs, parts, src_w):
    """Pesos del LOD: los de Tripo limpiados y completados (ver cabecera)."""
    me = body.data
    co = verts_np(body)
    n = len(co)
    near = [parts.nearest(p) for p in co]
    lab = [parts.label[j] for j in near]
    src_near = [parts.src_kd.find(Vector(p.tolist()))[1] for p in co]
    seg = {b.name: _bone_seg(arm, legs, b.name) for b in arm.data.bones}
    chain_of = {}
    for k in LEG_KEYS:
        for nme in legs.bones[k]:
            chain_of[nme] = k
    fang_side = {nm: side for nm, side in FANG_BONES.items()}
    # distancia de cada vertice a cada hueso (segmento)
    names = [b.name for b in arm.data.bones]
    D = {nm: _seg_dist(co, *seg[nm]) for nm in names}
    W = [None] * n
    kept = 0.0
    for i in range(n):
        part = lab[i]
        if part in LEG_KEYS:
            allowed = set(legs.bones[part])
            # cerca de la cadera tambien el cuerpo
            j = near[i]
            if parts.dist[j] > parts.length[part] - 0.05:
                allowed |= {CEPH_BONE, ABD_BONE}
        elif part in ("Fang_L", "Fang_R"):
            allowed = {nm for nm, s in fang_side.items() if s == part} | {CEPH_BONE}
        elif part == "Abdomen":
            allowed = {ABD_BONE, CEPH_BONE}
        else:
            allowed = {CEPH_BONE, ABD_BONE} | {legs.bones[k][legs.knee[k] - 1] for k in LEG_KEYS} | \
                      {legs.bones[k][0] for k in LEG_KEYS} | set(FANG_BONES)
        tw = src_w[src_near[i]]
        keep = {b: w for b, w in tw.items() if b in allowed and D[b][i] < MAX_BONE_DIST}
        s = sum(keep.values())
        kept += min(1.0, s)
        # complemento por distancia
        if part in LEG_KEYS:
            cands = legs.bones[part] + ([CEPH_BONE] if CEPH_BONE in allowed else [])
        elif part in ("Fang_L", "Fang_R"):
            cands = [nm for nm, sd in fang_side.items() if sd == part]
        elif part == "Abdomen":
            cands = [ABD_BONE]
        else:
            cands = [CEPH_BONE]
        d = np.array([D[c][i] + (0.03 if c == CEPH_BONE and part in LEG_KEYS else 0.0) for c in cands])
        w = np.exp(-(d - d.min()) / LEG_BLEND)
        w /= w.sum()
        out = dict(keep)
        rest = max(0.0, 1.0 - s)
        for c, x in zip(cands, w):
            out[c] = out.get(c, 0.0) + rest * float(x)
        W[i] = _norm4(out)
    log("pesos %s: %d vertices, %.0f %% del peso es el de Tripo (limpio); partes %s" % (
        body.name, n, 100.0 * kept / max(1, n), ", ".join("%s %d" % (k, lab.count(k)) for k in sorted(set(lab)))))
    # suavizado ligero entre vecinas (2 pasadas)
    nb = [[] for _ in range(n)]
    for e in me.edges:
        a, b = e.vertices
        nb[a].append(b); nb[b].append(a)
    for _ in range(2):
        out = []
        for i, w in enumerate(W):
            if not nb[i]:
                out.append(w); continue
            acc = {k: 0.6 * x for k, x in w.items()}
            f = 0.4 / len(nb[i])
            for j in nb[i]:
                for k, x in W[j].items():
                    acc[k] = acc.get(k, 0.0) + f * x
            out.append(_norm4(acc))
        W = out
    W = arc_legs(W, nb, chain_of)
    set_active(body)
    body.vertex_groups.clear()
    vg = {nm: body.vertex_groups.new(name=nm) for nm in names}
    for i, w in enumerate(W):
        for nm, x in w.items():
            vg[nm].add([i], x, 'REPLACE')
    mod = body.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    body.parent = arm
    used = sorted({nm for w in W for nm in w})
    log("pesos %s: %d huesos con peso" % (body.name, len(used)))
    return W


def _norm4(w):
    items = sorted(w.items(), key=lambda kv: -kv[1])[:4]
    items = [(k, x) for k, x in items if x > 0.01] or items[:1]
    tot = sum(x for _, x in items)
    return {k: x / tot for k, x in items}


def arc_legs(W, nb, chain_of):
    """Rubber Hose: suaviza los pesos solo entre los huesos de una misma pata (vertices cuyo peso es todo de esa pata),
    asi rodilla y tobillo se doblan en curva larga. No mezcla patas entre si ni con el cuerpo."""
    def leg_of(w):
        legs = {chain_of.get(k) for k in w}
        if len(legs) != 1 or None in legs:
            return None
        return legs.pop()
    for _ in range(LEG_ARC_PASSES):
        out = []
        for i, w in enumerate(W):
            leg = leg_of(w)
            mates = [j for j in nb[i] if leg is not None and leg_of(W[j]) == leg]
            if not mates:
                out.append(w); continue
            acc = {k: 0.5 * x for k, x in w.items()}
            f = 0.5 / len(mates)
            for j in mates:
                for k, x in W[j].items():
                    acc[k] = acc.get(k, 0.0) + f * x
            out.append(_norm4(acc))
        W = out
    return W


def eye_weights(eye):
    g = eye.vertex_groups.new(name=CEPH_BONE)
    g.add(list(range(len(eye.data.vertices))), 1.0, 'REPLACE')
