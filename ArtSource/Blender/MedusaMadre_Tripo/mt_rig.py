# Faro a la Deriva - Medusa Madre (medusa de Tripo, RH-06): esqueleto de Tripo, huesos anadidos y pesos.
# Se usa el esqueleto que hizo Tripo Studio (topologia "aquatic", 94 huesos: tripo::Root, tripo::Spine_0,
# tripo::Head_0 y bone_N), con sus nombres ('::' -> '_'), su jerarquia y su pose de reposo. No se mueve ningun hueso
# de Tripo. Lo que hizo bien y se conserva (con sus pesos):
#   tripo_Root ........................ la campana (cupula y corona)
#   5 cadenas de latigo ............... A1 bone_1..6, A2 bone_10..17 (ataque, su izquierda), A3 bone_18..23 (ataque,
#                                       su derecha), A4 bone_32..36, A5 bone_64..71
#   4 cadenas que cuelgan ............. bone_25..28 y bone_29..31 (hijas de bone_24), tripo_Spine_0 + bone_46..49 (la
#                                       que mueve el preset:aquatic:march), bone_50..56: tentaculos de la cortina
# Lo que se anade (Unity usa estas rutas: Model/Root/Bell/Spikes, Model/Root/Core, mascaras de las capas):
#   Root (raiz: flota, se inclina, se hunde) > Bell (campana: se inclina y late; padre de tripo_Root) > Spikes (los
#   cuernos: la capa Fase2 los alarga con su escala)
#   Root > Core (manubrio = nucleo y punto debil: la capa Fase2 lo hace latir con su escala)
#   Bell_Rim_0..7 (hijos de tripo_Root): el borde de la campana, se contrae en cada latido (squash/stretch)
#   mt_A6_0..4: el latigo lateral derecho, al que el auto-rig no le dio cadena (como las patas del Trepador)
#   mt_A3_Tip: la punta del latigo de ataque derecho (la cadena de Tripo acaba 0,8 m antes que la malla; el golpe la usa)
#   Tentacle_0k, _1, _2 (hijos de tripo_Root): cadenas de la cortina donde las de Tripo dejan huecos de mas de 80 grados
# Pesos:
#   campana: tripo_Root arriba y los dos huesos del borde mas cercanos abajo (mezcla suave en altura y en angulo).
#   cuernos: la base en el borde, el resto en Spikes (asi la fase 2 los alarga desde la campana).
#   latigos: los de Tripo, transferidos del vertice original mas cercano y limpiados (solo huesos de su cadena y a menos
#     de 1 m); lo que falta, por distancia a los huesos de su cadena; arco Rubber Hose: mezcla ancha entre los huesos de
#     un mismo latigo (se dobla en curva de manguera, sin codos).
#   manubrio y gonadas: Core.
#   hebras: Tripo las repartio entre cadenas que no les tocan (ver mt_views.py --groups): cada hebra cuelga de las dos
#     cadenas de la cortina mas cercanas en angulo y, en cada una, del hueso de su altura (mezcla lineal entre huesos).
import math
import numpy as np
import bpy
from mathutils import Vector
from mt_util import log, set_active, verts_np, SCALE, WEAK_POINT, BEAM_TARGET, from_unity
from mt_mesh import WHIP_KEYS, WHIP_CHAINS

TRIPO_CURTAIN = {"C1": ["bone_25", "bone_26", "bone_27", "bone_28"], "C2": ["bone_29", "bone_30", "bone_31"],
                 "C3": ["tripo_Spine_0", "bone_46", "bone_47", "bone_48", "bone_49"],
                 "C4": ["bone_51", "bone_52", "bone_53", "bone_54", "bone_55", "bone_56"]}
RIM_N = 8
CURTAIN_GAP = 80.0
WHIP_BLEND = 0.45          # m: ancho de la mezcla entre huesos de un latigo
WHIP_ARC_PASSES = 6
MAX_BONE_DIST = 1.0        # m: un peso de Tripo en un hueso mas lejano es un error del auto-rig


def zt(z, s):
    """Altura en unidades de Tripo de una altura en metros."""
    return z / SCALE + s.z0


class Rig:
    """Huesos anadidos y cadenas (latigos, cortina) con sus puntos de reposo (metros, Blender)."""

    def __init__(self, arm, s):
        self.arm = arm
        self.s = s
        self.whips = {k: list(WHIP_CHAINS[k]) if WHIP_CHAINS[k] else None for k in WHIP_KEYS}
        self.curtain = dict(TRIPO_CURTAIN)
        self.added = []

    # ---------- huesos ----------
    def build(self):
        arm, s = self.arm, self.s
        set_active(arm)
        bpy.ops.object.mode_set(mode='EDIT')
        eb = arm.data.edit_bones

        def new(name, head, tail, parent):
            b = eb.new(name)
            b.head = Vector(head); b.tail = Vector(tail); b.roll = 0.0
            b.parent = eb[parent] if parent else None
            b.use_connect = False
            self.added.append(name)
            return b
        wp = from_unity(WEAK_POINT)
        bt = from_unity(BEAM_TARGET)
        new("Root", (0, 0, 0), (0, 0, 1.0), None)
        new("Bell", bt, bt + Vector((0, 0, 1.0)), "Root")
        eb["tripo_Root"].parent = eb["Bell"]
        eb["tripo_Root"].use_connect = False
        z_sp = (0.6 - s.z0) * SCALE
        new("Spikes", (0, 0, z_sp), (0, 0, z_sp + 1.0), "Bell")
        new("Core", wp, wp + Vector((0, 0, 1.0)), "Root")
        # borde: anillo a la altura de Tripo 0,5 (4,3 m), radio de la campana
        self.rim_z = (0.5 - s.z0) * SCALE
        self.rim_r = 0.29 * SCALE
        self.rim = []
        for k in range(RIM_N):
            a = math.radians(360.0 * k / RIM_N)
            d = Vector((math.cos(a), math.sin(a), 0.0))
            h = d * self.rim_r + Vector((0, 0, self.rim_z))
            new("Bell_Rim_%d" % k, h, h + d * 0.6 - Vector((0, 0, 0.8)), "tripo_Root")
            self.rim.append(("Bell_Rim_%d" % k, math.degrees(a), h.copy()))
        # latigo A6 (sin cadena en Tripo): linea central de su malla
        line = self._whip_line("A6")
        names = ["mt_A6_%d" % i for i in range(len(line) - 1)]
        for i, n in enumerate(names):
            b = new(n, line[i], line[i + 1], "tripo_Root" if i == 0 else names[i - 1])
            b.use_connect = i > 0
        self.whips["A6"] = names
        # A3: la cadena de Tripo acaba antes que la malla; un hueso mas hasta la punta (el golpe cae en su cabeza)
        t3 = eb["bone_23"].tail.copy()
        b = new("mt_A3_Tip", t3, Vector(s.whip_tip["A3"].tolist()), "bone_23")
        b.use_connect = True
        self.whips["A3"] = self.whips["A3"] + ["mt_A3_Tip"]
        # cortina: angulos de las cadenas de Tripo y huecos
        ang = {}
        for k, ch in self.curtain.items():
            hs = [eb[n].head for n in ch]
            m = sum(hs, Vector()) / len(hs)
            ang[k] = math.degrees(math.atan2(m.y, m.x)) % 360.0
        fills = []
        allang = sorted(ang.values())
        while True:
            ring = allang + [allang[0] + 360.0]
            gaps = [(ring[i + 1] - ring[i], ring[i]) for i in range(len(allang))]
            g, a0 = max(gaps)
            if g <= CURTAIN_GAP:
                break
            a = (a0 + g / 2.0) % 360.0
            fills.append(a)
            allang = sorted(allang + [a])
        self.curtain_angle = dict(ang)
        for j, a in enumerate(sorted(fills)):
            line = self._strand_line(a)
            key = "Tentacle_%02d" % j
            names = [key, key + "_1", key + "_2"]
            for i, n in enumerate(names):
                b = new(n, line[i], line[i + 1], "tripo_Root" if i == 0 else names[i - 1])
                b.use_connect = i > 0
            self.curtain[key] = names
            self.curtain_angle[key] = a
        # latigos sueltos (sin use_connect): el golpe los estira como mangueras moviendo cada cabeza (location de pose),
        # y Blender ignora la location de un hueso conectado. El reposo no cambia.
        for names in self.whips.values():
            for n in names:
                eb[n].use_connect = False
        bpy.ops.object.mode_set(mode='OBJECT')
        log("huesos: %d de Tripo + %d anadidos = %d; cortina %s" % (
            len(arm.data.bones) - len(self.added), len(self.added), len(arm.data.bones),
            ", ".join("%s %.0f" % (k, a) for k, a in sorted(self.curtain_angle.items(), key=lambda kv: kv[1]))))
        self._finish()

    def _whip_line(self, key):
        """Linea central de un latigo: centroides por tramos de distancia a la punta (5 tramos), de la base a la punta."""
        s = self.s
        m = np.where(s.part == "W" + key)[0]
        p = s.v[m]
        tip = s.whip_tip[key]
        d = np.linalg.norm(p - tip, axis=1)
        # la base: lo mas lejano de la punta (por la malla del latigo)
        order = np.argsort(d)
        L = d.max()
        pts = []
        for f in np.linspace(1.0, 0.0, 6):
            sel = p[np.abs(d - f * L) < 0.12 * L]
            pts.append(Vector(sel.mean(axis=0).tolist()) if len(sel) else Vector(tip.tolist()))
        pts[-1] = Vector(tip.tolist())
        log("latigo %s sin cadena: linea %s" % (key, " ".join(str(tuple(round(x, 2) for x in q)) for q in pts)))
        return pts

    def _strand_line(self, a):
        """Linea de la cortina en el angulo a (grados, Blender): centroide de las hebras a +-25 grados por alturas."""
        s = self.s
        st = s.label == "Strand"
        p = s.v[st]
        ang = np.degrees(np.arctan2(p[:, 1], p[:, 0]))
        da = (ang - a + 180.0) % 360.0 - 180.0
        sel = p[np.abs(da) < 25.0]
        top, bot = (0.49 - s.z0) * SCALE, float(p[:, 2].min()) + 0.2
        out = []
        for z in np.linspace(top, bot, 4):
            q = sel[np.abs(sel[:, 2] - z) < 0.6]
            if len(q) < 3:
                q = sel
            c = q.mean(axis=0)
            r = max(0.8, float(np.hypot(c[0], c[1])))
            out.append(Vector((math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r, z)))
        return out

    def _finish(self):
        arm = self.arm
        B = arm.data.bones
        self.whip_pts = {}
        for k, ch in self.whips.items():
            self.whip_pts[k] = [B[n].head_local.copy() for n in ch] + [B[ch[-1]].tail_local.copy()]
        self.curtain_pts = {}
        for k, ch in self.curtain.items():
            self.curtain_pts[k] = [B[n].head_local.copy() for n in ch] + [B[ch[-1]].tail_local.copy()]
        for k, pts in self.whip_pts.items():
            L = sum((b - a).length for a, b in zip(pts, pts[1:]))
            log("latigo %s: %d huesos, %.2f m, base %s, punta de la cadena %s, punta de la malla %s" % (
                k, len(self.whips[k]), L, tuple(round(x, 2) for x in pts[0]), tuple(round(x, 2) for x in pts[-1]),
                tuple(round(float(x), 2) for x in self.s.whip_tip[k])))

    # ---------- pesos ----------
    def skin(self, body, near):
        s = self.s
        arm = self.arm
        co = verts_np(body)
        n = len(co)
        lab = s.label[near]
        part = s.part[near]
        B = arm.data.bones
        W = [None] * n
        rim_ang = np.array([a for _, a, _ in self.rim])
        rim_names = [nm for nm, _, _ in self.rim]

        def rim_w(p):
            a = math.degrees(math.atan2(p[1], p[0])) % 360.0
            step = 360.0 / RIM_N
            k = int(a // step) % RIM_N
            f = (a - k * step) / step
            return {rim_names[k]: 1.0 - f, rim_names[(k + 1) % RIM_N]: f}

        def smooth(x):
            x = min(1.0, max(0.0, x))
            return x * x * (3 - 2 * x)
        # segmentos de cada hueso de latigo (cabeza -> siguiente cabeza / punta de la malla)
        wseg = {}
        whip_of = {}
        for k, ch in self.whips.items():
            pts = self.whip_pts[k][:-1] + [Vector(s.whip_tip[k].tolist())]
            for i, nm in enumerate(ch):
                wseg[nm] = (np.array(pts[i][:]), np.array(pts[i + 1][:]))
                whip_of[nm] = k
        kept = []
        for i in range(n):
            L = lab[i]
            p = co[i]
            if L in ("Core", "Grape"):
                W[i] = {"Core": 1.0}
            elif L == "Dome":
                ft = smooth((zt(p[2], s) - 0.50) / 0.22)
                w = {"tripo_Root": ft}
                for b, x in rim_w(p).items():
                    w[b] = w.get(b, 0.0) + (1.0 - ft) * x
                W[i] = w
            elif L == "Horn":
                frac = s.gdist[near[i]] / max(1e-4, s.horn_len[part[i]])
                ws = 1.0 - smooth((frac - 0.6) / 0.35)
                w = {"Spikes": ws}
                for b, x in rim_w(p).items():
                    w[b] = w.get(b, 0.0) + (1.0 - ws) * x
                W[i] = w
            elif L == "Whip":
                k = part[i][1:]
                ch = self.whips[k]
                tw = s.W[near[i]]
                D = {nm: _seg_dist(p, *wseg[nm]) for nm in ch}
                keep = {b: x for b, x in tw.items() if b in D and D[b] < MAX_BONE_DIST}
                tot = sum(keep.values())
                kept.append(min(1.0, tot))
                d = np.array([D[c] for c in ch])
                x = np.exp(-(d - d.min()) / WHIP_BLEND); x /= x.sum()
                out = dict(keep)
                for c, xx in zip(ch, x):
                    out[c] = out.get(c, 0.0) + max(0.0, 1.0 - tot) * float(xx)
                # la base, cosida a la campana
                base = np.linalg.norm(p - np.array(self.whip_pts[k][0][:]))
                fb = smooth((0.7 - base) / 0.7)
                if fb > 0:
                    out = {b: x * (1 - fb) for b, x in out.items()}
                    for b, x in rim_w(p).items():
                        out[b] = out.get(b, 0.0) + fb * 0.5 * x
                    out["tripo_Root"] = out.get("tripo_Root", 0.0) + fb * 0.5
                W[i] = out
            else:   # hebra
                W[i] = self._strand_w(p)
            W[i] = _norm4(W[i])
        log("pesos %s: %d vertices; latigos: %.0f %% del peso es el de Tripo (limpio); partes %s" % (
            body.name, n, 100.0 * (np.mean(kept) if kept else 0.0),
            ", ".join("%s %d" % (k, int((lab == k).sum())) for k in sorted(set(lab)))))
        # vecinas
        nb = [[] for _ in range(n)]
        for e in body.data.edges:
            a, b = e.vertices
            nb[a].append(b); nb[b].append(a)
        # suavizado general ligero (2 pasadas) y arco de los latigos (solo entre huesos del mismo latigo)
        for _ in range(2):
            W = [_norm4(_avg(W, i, nb[i], 0.6)) if nb[i] else W[i] for i in range(n)]

        def whip_of_w(w):
            ks = {whip_of.get(b) for b in w}
            return ks.pop() if len(ks) == 1 and None not in ks else None
        for _ in range(WHIP_ARC_PASSES):
            out = []
            for i in range(n):
                k = whip_of_w(W[i])
                mates = [j for j in nb[i] if k is not None and whip_of_w(W[j]) == k]
                out.append(_norm4(_avg(W, i, mates, 0.5)) if mates else W[i])
            W = out
        set_active(body)
        body.vertex_groups.clear()
        names = [b.name for b in B]
        vg = {nm: body.vertex_groups.new(name=nm) for nm in names}
        for i, w in enumerate(W):
            for nm, x in w.items():
                vg[nm].add([i], x, 'REPLACE')
        mod = body.modifiers.new("Armature", 'ARMATURE')
        mod.object = arm
        body.parent = arm
        used = sorted({nm for w in W for nm in w})
        log("pesos %s: %d huesos con peso" % (body.name, len(used)))
        return used

    def _strand_w(self, p):
        """Hebra: dos cadenas de la cortina mas cercanas en angulo; en cada una, el hueso de su altura."""
        a = math.degrees(math.atan2(p[1], p[0])) % 360.0
        ks = sorted(self.curtain_angle, key=lambda k: abs((self.curtain_angle[k] - a + 180.0) % 360.0 - 180.0))[:2]
        d0 = abs((self.curtain_angle[ks[0]] - a + 180.0) % 360.0 - 180.0)
        d1 = abs((self.curtain_angle[ks[1]] - a + 180.0) % 360.0 - 180.0)
        f0 = d1 / max(1e-6, d0 + d1)
        out = {}
        for k, f in ((ks[0], f0), (ks[1], 1.0 - f0)):
            pts = self.curtain_pts[k]
            ch = self.curtain[k]
            zs = [q.z for q in pts]
            if p[2] >= zs[0]:
                out["tripo_Root"] = out.get("tripo_Root", 0.0) + f
                continue
            # posicion a lo largo de la cadena por altura: hueso j con mezcla lineal hacia el siguiente
            x = None
            for j in range(len(ch)):
                if p[2] >= zs[j + 1] or j == len(ch) - 1:
                    x = j + min(1.0, max(0.0, (zs[j] - p[2]) / max(1e-6, zs[j] - zs[j + 1])))
                    break
            j = min(len(ch) - 1, int(math.floor(x)))
            u = x - j
            if j + 1 < len(ch) and u > 0.5:
                g = (u - 0.5)
                out[ch[j]] = out.get(ch[j], 0.0) + f * (1.0 - g)
                out[ch[j + 1]] = out.get(ch[j + 1], 0.0) + f * g
            elif j > 0 and u < 0.5:
                g = (0.5 - u)
                out[ch[j]] = out.get(ch[j], 0.0) + f * (1.0 - g)
                out[ch[j - 1]] = out.get(ch[j - 1], 0.0) + f * g
            else:
                out[ch[j]] = out.get(ch[j], 0.0) + f
        return out


def _avg(W, i, mates, keep):
    acc = {k: keep * x for k, x in W[i].items()}
    f = (1.0 - keep) / len(mates)
    for j in mates:
        for k, x in W[j].items():
            acc[k] = acc.get(k, 0.0) + f * x
    return acc


def _seg_dist(p, a, b):
    ab = b - a
    t = min(1.0, max(0.0, float((p - a) @ ab) / max(1e-9, float(ab @ ab))))
    return float(np.linalg.norm(p - (a + t * ab)))


def _norm4(w):
    items = sorted(w.items(), key=lambda kv: -kv[1])[:4]
    items = [(k, x) for k, x in items if x > 0.01] or items[:1]
    tot = sum(x for _, x in items)
    return {k: x / tot for k, x in items}


def eye_weights(eye):
    g = eye.vertex_groups.new(name="tripo_Root")
    g.add(list(range(len(eye.data.vertices))), 1.0, 'REPLACE')
