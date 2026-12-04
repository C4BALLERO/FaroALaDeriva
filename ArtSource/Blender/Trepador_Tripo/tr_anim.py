# Faro a la Deriva - Trepador (arana de Tripo, RH-06): clips sobre el esqueleto de Tripo.
# La pose se calcula a mano (sin restricciones de Blender): cada hueso recibe su deformacion en el espacio del
# armature (D = pose * reposo^-1) y al final se pasa a claves locales (rotacion y posicion) respetando la jerarquia de
# Tripo, a 30 fps. Ejes de Blender: la arana mira a -Y, Z arriba, su izquierda es +X. Giro +X = cabeceo hacia abajo.
#   Cuerpo: tripo_Root (cefalotorax) gira sobre el centro del cefalotorax; tripo_0_Left_Limb_0 (abdomen) sobre su
#   cabeza (pediculo); queliceros sobre sus cabezas.
#   Patas: IK analitica de dos tramos sobre los huesos de Tripo: cadera (cabeza del femur) -> rodilla (cabeza mas alta
#   de la cadena) -> apoyo (vertice mas bajo de la punta). El femur y el tramo bajo giran como solidos dentro del plano
#   de la pata (la rodilla sale hacia el lado de reposo: arriba y afuera); los huesos bajo la rodilla pueden ademas
#   enroscarse (curl, Rubber Hose) alrededor de la normal de ese plano. Los primeros huesos de cada cadena siguen al
#   cefalotorax.
#
# Move = el walk de Tripo (preset:octopod:walk) como base. Ese walk solo mueve 6 de los 34 huesos (los que el rig
# llamo tripo::*: raiz, abdomen, un queliceros y una pata trasera, que ademas se dobla bajo el cuerpo y atraviesa el
# suelo), porque el auto-rig no reconocio el resto de patas. Del walk de Tripo se toman: el ciclo (21 fotogramas a
# 24 fps = 0,875 s; el clip dura 26 fotogramas a 30 fps), el balanceo vertical y adelante-atras de la raiz, el vaiven
# del abdomen (al 35 %) y el masticar del queliceros (al 60 %, reflejado en el otro). Las 8 patas se animan aqui con
# un tetrapodo alterno (L1 R2 L3 R4 frente a R1 L2 R3 L4) con una onda pequena de atras hacia delante.
# Sin patinar: en el apoyo cada punta va hacia atras en linea recta a la velocidad propia del clip,
# MOVE_SPEED = zancada / tiempo de apoyo; en Unity el blend tree escala la reproduccion con Speed
# (timeScale = umbral / MOVE_SPEED) y las puntas siguen clavadas a cualquier velocidad.
# Rubber Hose: anticipacion y recuperacion con rebote en todos los clips; las patas se enroscan al levantarse.
# Ataque: 0,6 s con el golpe de las patas delanteras y el cierre de los queliceros en 0,32 s (EnemyData.attackImpactTime).
import math
import bpy
from mathutils import Matrix, Quaternion, Vector, Euler
from tr_util import log, FPS, SCALE, TRIPO_FPS, tripo_name
from tr_mesh import LEG_KEYS, CEPH_BONE, ABD_BONE

FANG_L = ("tripo_1_Left_Limb_0", "tripo_1_Left_Limb_1")
FANG_R = ("bone_3", "tripo_1_Right_Limb_0")
TRIPO_CYCLE = (1, 22)          # fotogramas 1..22 del walk de Tripo = un ciclo (se repite en 22..43 y 43..62)
MOVE_FRAMES = 26               # 0,867 s a 30 fps (el ciclo de Tripo dura 0,875 s)
DUTY = 0.5                     # fraccion de apoyo
STRIDE = 0.40                  # m: recorrido de la punta en el apoyo
MOVE_SPEED = STRIDE / (DUTY * MOVE_FRAMES / FPS)     # m/s: velocidad propia del clip (0,923)
STEP_H = 0.075                 # m: altura del paso
GROUP = {"L1": 0.0, "R2": 0.0, "L3": 0.0, "R4": 0.0, "R1": 0.5, "L2": 0.5, "R3": 0.5, "L4": 0.5}
WAVE = {"1": 0.06, "2": 0.04, "3": 0.02, "4": 0.0}   # onda de atras hacia delante
ATTACK_LEN, ATTACK_IMPACT = 0.6, 0.32
CLIPS = [("Idle", 1.6, True), ("Move", MOVE_FRAMES / FPS, True), ("Attack", ATTACK_LEN, False), ("Hit", 0.35, False),
         ("Stunned", 1.2, True), ("Die", 1.0, False)]
GROUND = 0.004                 # m: altura del apoyo


def E(x=0.0, y=0.0, z=0.0):
    return Euler((math.radians(x), math.radians(y), math.radians(z)), 'XYZ').to_quaternion()


def smooth(u):
    u = min(1.0, max(0.0, u))
    return u * u * (3 - 2 * u)


def keys(t, kv):
    """Interpolacion suave (smoothstep) entre pares (tiempo, valor); valor puede ser float o tupla."""
    if t <= kv[0][0]:
        return kv[0][1]
    for (t0, a), (t1, b) in zip(kv, kv[1:]):
        if t <= t1:
            u = smooth((t - t0) / max(1e-6, t1 - t0))
            if isinstance(a, tuple):
                return tuple(x + (y - x) * u for x, y in zip(a, b))
            return a + (b - a) * u
    return kv[-1][1]


def K(t, ts, vals):
    return keys(t, list(zip(ts, vals)))


def wave(t, period, amp, phase=0.0):
    return amp * math.sin(2 * math.pi * (t / period + phase))


def pivot(h, q):
    return Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h)


def mirror_q(q):
    """Giro reflejado en el plano YZ (x -> -x)."""
    return Quaternion((q.w, q.x, -q.y, -q.z))


# ---------------- walk de Tripo ----------------
def sample_tripo_walk(arm):
    """Lee el ciclo del walk de Tripo (antes de escalar y renombrar): por fotograma, desplazamiento de la raiz
    (escalado), giro del abdomen respecto a la raiz y giros del queliceros izquierdo (en el espacio del armature)."""
    sc = bpy.context.scene
    act = arm.animation_data.action if arm.animation_data else None
    if act is None:
        raise RuntimeError("el FBX de Tripo no trae el walk")
    log("walk de Tripo: %s, fotogramas %d..%d a %d fps; ciclo %d..%d" % (act.name, act.frame_range[0], act.frame_range[1],
                                                                       TRIPO_FPS, TRIPO_CYCLE[0], TRIPO_CYCLE[1]))
    pb = arm.pose.bones
    rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
    frames = []
    for f in range(TRIPO_CYCLE[0], TRIPO_CYCLE[1] + 1):
        sc.frame_set(f)
        D = {n: pb[n].matrix @ rest[n].inverted() for n in ("tripo::Root", "tripo::0_Left_Limb_0", "tripo::1_Left_Limb_0", "tripo::1_Left_Limb_1")}
        Dr = D["tripo::Root"]
        frames.append({
            "root": Dr.translation * SCALE,
            "abd": (Dr.inverted() @ D["tripo::0_Left_Limb_0"]).to_quaternion(),
            "f0": (Dr.inverted() @ D["tripo::1_Left_Limb_0"]).to_quaternion(),
            "f1": (D["tripo::1_Left_Limb_0"].inverted() @ D["tripo::1_Left_Limb_1"]).to_quaternion(),
        })
    sc.frame_set(0)
    amp = max(f["abd"].angle for f in frames)
    log("walk de Tripo: raiz %.1f cm arriba-abajo, %.1f cm adelante-atras; abdomen %.0f grados; queliceros %.0f grados" % (
        100 * (max(f["root"].z for f in frames) - min(f["root"].z for f in frames)),
        100 * (max(f["root"].y for f in frames) - min(f["root"].y for f in frames)),
        math.degrees(amp), math.degrees(max(f["f0"].angle for f in frames))))
    return frames


def tripo_at(frames, u):
    """Walk de Tripo en la fase u (0..1) del ciclo, interpolado."""
    n = len(frames) - 1
    x = (u % 1.0) * n
    i = int(x); a = x - i
    A, B = frames[i], frames[min(n, i + 1)]
    return {"root": A["root"].lerp(B["root"], a), "abd": A["abd"].slerp(B["abd"], a),
            "f0": A["f0"].slerp(B["f0"], a), "f1": A["f1"].slerp(B["f1"], a)}


def scaled(q, f):
    return Quaternion().slerp(q, f)


# ---------------- rig ----------------
class Rig:
    def __init__(self, arm, legs, parts):
        self.arm = arm
        bones = arm.data.bones
        self.order = [b.name for b in bones]
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in bones}
        self.rest = {b.name: b.matrix_local.copy() for b in bones}
        self.head = {b.name: b.head_local.copy() for b in bones}
        self.legs = legs
        c = parts.ceph[0]
        self.body_pivot = Vector((0.0, float(c[1]), float(c[2])))
        self.neutral = {k: Vector((legs.foot[k].x, legs.foot[k].y, GROUND)) for k in LEG_KEYS}
        self.slip = 0.0
        self.leg_of = {}
        for k in LEG_KEYS:
            for n in legs.bones[k]:
                self.leg_of[n] = k

    def solve(self, spec):
        """spec: body=(off, q), abd=q, fangs=(qL0, qL1, qR0, qR1) (giros en el espacio del armature sobre la cabeza),
        feet={pata: (destino, curl_grados, apoyado)}. Devuelve la deformacion D de cada hueso."""
        off, qb = spec.get("body", (Vector(), Quaternion()))
        Db = Matrix.Translation(off) @ pivot(self.body_pivot, qb)
        D = {CEPH_BONE: Db}
        D[ABD_BONE] = Db @ pivot(self.head[ABD_BONE], spec.get("abd", Quaternion()))
        f = spec.get("fangs", (Quaternion(),) * 4)
        D[FANG_L[0]] = Db @ pivot(self.head[FANG_L[0]], f[0])
        D[FANG_L[1]] = D[FANG_L[0]] @ pivot(self.head[FANG_L[1]], f[1])
        D[FANG_R[0]] = Db @ pivot(self.head[FANG_R[0]], f[2])
        D[FANG_R[1]] = D[FANG_R[0]] @ pivot(self.head[FANG_R[1]], f[3])
        feet = spec.get("feet", {})
        for k in LEG_KEYS:
            tgt, curl, planted = feet.get(k, (self.neutral[k], 0.0, True))
            self._leg(k, Db, tgt, curl, planted, D)
        for n in self.order:
            if n not in D:
                D[n] = D[self.parent[n]] if self.parent[n] else Matrix()
        return D

    @staticmethod
    def _frame(a, n):
        a = a.normalized(); n = (n - a * n.dot(a)).normalized()
        return Matrix((a, n, a.cross(n))).transposed()

    def _leg(self, k, Db, tgt, curl, planted, D):
        L = self.legs
        ch = L.bones[k]
        ki = L.knee[k]
        H, Kp0, F = L.hip[k], L.knee_pt[k], L.foot[k]
        for n in ch[:ki - 1]:
            D[n] = Db
        Hp = Db @ H
        l1 = (Kp0 - H).length
        l2 = (F - Kp0).length
        n0 = (Kp0 - H).cross(F - Kp0)
        hf = (F - H).normalized()
        kofs = (Kp0 - H) - hf * (Kp0 - H).dot(hf)
        pole = Db.to_3x3() @ kofs
        dv = tgt - Hp
        d = dv.length
        lo, hi = abs(l1 - l2) + 1e-4, (l1 + l2) * 0.999
        dc = min(hi, max(lo, d))
        if planted:
            self.slip = max(self.slip, abs(d - dc))
        u = dv / max(1e-6, d)
        v = pole - u * pole.dot(u)
        v = v.normalized() if v.length > 1e-6 else Vector((0, 0, 1))
        ca = max(-1.0, min(1.0, (l1 * l1 + dc * dc - l2 * l2) / (2 * l1 * dc)))
        a = math.acos(ca)
        Kp = Hp + l1 * (math.cos(a) * u + math.sin(a) * v)
        Fp = Hp + u * dc
        n1 = (Kp - Hp).cross(Fp - Kp)
        R1 = self._frame(Kp - Hp, n1) @ self._frame(Kp0 - H, n0).transposed()
        R2 = self._frame(Fp - Kp, n1) @ self._frame(F - Kp0, n0).transposed()
        D[ch[ki - 1]] = Matrix.Translation(Hp) @ R1.to_4x4() @ Matrix.Translation(-H)
        Dl = Matrix.Translation(Kp) @ R2.to_4x4() @ Matrix.Translation(-Kp0)
        axis = n1.normalized()
        lower = ch[ki:]
        for j, n in enumerate(lower):
            if j > 0 and abs(curl) > 1e-3:
                hp = Dl @ self.head[n]
                Dl = pivot(hp, Quaternion(axis, math.radians(curl) / max(1, len(lower) - 1))) @ Dl
            D[n] = Dl

    def basis(self, D):
        out = {}
        M = {n: D[n] @ self.rest[n] for n in self.order}
        for n in self.order:
            p = self.parent[n]
            if p is None:
                B = self.rest[n].inverted() @ M[n]
            else:
                B = (self.rest[p].inverted() @ self.rest[n]).inverted() @ M[p].inverted() @ M[n]
            out[n] = (B.to_quaternion().normalized(), B.translation.copy())
        return out


# ---------------- clips ----------------
def foot_off(rig, k, dx=0.0, dy=0.0, dz=0.0):
    n = rig.neutral[k]
    return Vector((n.x + dx, n.y + dy, n.z + dz))


def tripo_fangs(tw, fa=0.6, open_deg=0.0):
    q0 = scaled(tw["f0"], fa); q1 = scaled(tw["f1"], fa)
    return fang_pose(open_deg, q0, q1)


def fang_pose(open_deg, q0=None, q1=None, lift=0.0):
    """Queliceros: open_deg los abre hacia fuera (giro sobre el eje adelante), lift adelanta las puntas."""
    q0 = q0 or Quaternion(); q1 = q1 or Quaternion()
    oL = E(x=-lift, y=-open_deg) @ q0
    return (oL, q1, mirror_q(oL), mirror_q(q1))


def move(rig, frames):
    T = MOVE_FRAMES / FPS

    def spec(t):
        u = t / T
        tw = tripo_at(frames, u)
        feet = {}
        lift_sum = 0.0
        for k in LEG_KEYS:
            ph = (u + GROUP[k] + WAVE[k[1]]) % 1.0
            n = rig.neutral[k]
            if ph < DUTY:
                s = ph / DUTY                       # apoyo: hacia atras (+Y) en linea recta, a MOVE_SPEED
                y = n.y - STRIDE / 2 + STRIDE * s
                feet[k] = (Vector((n.x, y, n.z)), 0.0, True)
            else:
                s = (ph - DUTY) / (1 - DUTY)        # vuelo: adelante con arco y la una enroscada (Rubber Hose)
                e = smooth(s)
                y = n.y + STRIDE / 2 - STRIDE * (e + 0.08 * math.sin(math.pi * e))   # pasa un poco y vuelve
                y = min(y, n.y + STRIDE / 2)
                h = STEP_H * math.sin(math.pi * s) ** 0.8
                side = 0.025 * math.sin(math.pi * s) * (1 if n.x > 0 else -1)
                feet[k] = (Vector((n.x + side, y, n.z + h)), 28.0 * math.sin(math.pi * s), False)
                lift_sum += h
        # cuerpo: balanceo de la raiz del walk de Tripo + rebote doble (Rubber Hose) y un poco agachado
        bob = 0.012 * math.cos(4 * math.pi * u)
        off = Vector((0.0, tw["root"].y, tw["root"].z - 0.018 + bob))
        q = E(x=wave(t, T / 2, 2.0, 0.1), y=wave(t, T, 3.0), z=wave(t, T, 2.5, 0.25))
        return dict(body=(off, q), abd=scaled(tw["abd"], 0.35) @ E(x=wave(t, T / 2, 2.5, 0.3)),
                    fangs=tripo_fangs(tw), feet=feet)
    return spec


def idle(rig, frames):
    L = 1.6

    def spec(t):
        tw = tripo_at(frames, t / L * 2)
        off = Vector((0.0, 0.0, -0.01 + wave(t, L, 0.012)))
        q = E(x=wave(t, L, 1.5, 0.2), y=wave(t, L, 1.5, 0.45))
        feet = {}
        # golpecitos de impaciencia de las patas delanteras: anticipacion (baja), sube, golpe y rebote
        for k, t0 in (("L1", 0.25), ("R1", 0.95)):
            ts = [t0, t0 + 0.08, t0 + 0.22, t0 + 0.32, t0 + 0.4, t0 + 0.5]
            dz = K(t, ts, [0.0, -0.004, 0.10, 0.0, 0.025, 0.0])
            dy = K(t, ts, [0.0, 0.01, -0.04, -0.02, -0.02, 0.0])
            curl = K(t, ts, [0.0, -5.0, 35.0, 0.0, 10.0, 0.0])
            feet[k] = (foot_off(rig, k, dy=dy, dz=dz), curl, dz <= 0.001)
        return dict(body=(off, q), abd=E(x=wave(t, L, 4.0, 0.1), z=wave(t, L / 2, 2.0)),
                    fangs=tripo_fangs(tw, 0.35), feet=feet)
    return spec


def attack(rig, frames):
    # 0-0,18 anticipacion: se echa atras, sube y levanta las patas delanteras, abre los queliceros
    # 0,18-0,32 golpe: se lanza adelante y abajo, patas delanteras y queliceros cierran en 0,32 (impacto)
    # 0,32-0,6 recuperacion con rebote
    ts = [0.0, 0.18, 0.26, ATTACK_IMPACT, 0.42, 0.52, 0.6]

    def spec(t):
        y = K(t, ts, [0.0, 0.07, 0.0, -0.13, -0.10, 0.015, 0.0])
        z = K(t, ts, [0.0, 0.06, 0.03, -0.035, -0.02, 0.012, 0.0])
        pitch = K(t, ts, [0.0, -16.0, -4.0, 14.0, 8.0, -3.0, 0.0])
        feet = {}
        for k in ("L1", "R1"):
            dz = K(t, ts, [0.0, 0.36, 0.22, 0.0, 0.0, 0.03, 0.0])
            dy = K(t, ts, [0.0, -0.02, -0.16, -0.22, -0.20, -0.04, 0.0])
            dx = K(t, ts, [0.0, 0.03, -0.02, -0.06, -0.05, 0.0, 0.0]) * (1 if rig.neutral[k].x > 0 else -1)
            curl = K(t, ts, [0.0, 40.0, -10.0, 15.0, 10.0, 5.0, 0.0])
            feet[k] = (foot_off(rig, k, dx, dy, dz), curl, False)
        for k in ("L2", "R2"):
            dz = K(t, ts, [0.0, 0.10, 0.05, 0.0, 0.0, 0.0, 0.0])
            dy = K(t, ts, [0.0, 0.0, -0.05, -0.08, -0.08, 0.0, 0.0])
            feet[k] = (foot_off(rig, k, 0.0, dy, dz), K(t, ts, [0, 20, 5, 0, 0, 0, 0]), dz <= 0.001)
        opn = K(t, ts, [0.0, 28.0, 32.0, -6.0, -4.0, 4.0, 0.0])
        lift = K(t, ts, [0.0, 20.0, 25.0, -10.0, -6.0, 2.0, 0.0])
        return dict(body=(Vector((0.0, y, z)), E(x=pitch)), abd=E(x=K(t, ts, [0, 12, 4, -14, -8, 4, 0])),
                    fangs=fang_pose(opn, lift=lift), feet=feet)
    return spec


def hit(rig, frames):
    ts = [0.0, 0.04, 0.12, 0.22, 0.3, 0.35]

    def spec(t):
        y = K(t, ts, [0.0, 0.085, 0.06, -0.02, 0.006, 0.0])
        z = K(t, ts, [0.0, 0.04, -0.03, 0.012, -0.004, 0.0])
        pitch = K(t, ts, [0.0, -15.0, 6.0, -3.0, 1.0, 0.0])
        roll = K(t, ts, [0.0, 7.0, -3.0, 1.0, 0.0, 0.0])
        feet = {}
        for k in ("L1", "R1"):
            dz = K(t, ts, [0.0, 0.12, 0.03, 0.0, 0.0, 0.0])
            feet[k] = (foot_off(rig, k, dy=K(t, ts, [0, 0.03, 0.01, 0, 0, 0]), dz=dz), K(t, ts, [0, 30, 8, 0, 0, 0]), False)
        opn = K(t, ts, [0.0, 25.0, -5.0, 6.0, 0.0, 0.0])
        return dict(body=(Vector((0.0, y, z)), E(x=pitch, y=roll)), abd=E(x=K(t, ts, [0, -14, 10, -4, 1, 0])),
                    fangs=fang_pose(opn), feet=feet)
    return spec


def stunned(rig, frames):
    L = 1.2

    def spec(t):
        # mareado: el cuerpo da vueltas ladeado, bajo; patas que tiemblan y se levantan por turnos
        off = Vector((wave(t, L, 0.03), wave(t, L, 0.03, 0.25), -0.06 + wave(t, L / 2, 0.012)))
        q = E(x=wave(t, L, 7.0, 0.25), y=wave(t, L, 9.0))
        feet = {}
        for i, k in enumerate(LEG_KEYS):
            s = max(0.0, math.sin(2 * math.pi * (t / L + i / 8.0)))
            dz = 0.07 * s ** 3
            feet[k] = (foot_off(rig, k, dz=dz), 35.0 * s ** 3 + 6.0 * math.sin(2 * math.pi * 5 * t / L + i), dz <= 0.001)
        opn = 18.0 + wave(t, L / 3, 6.0)
        return dict(body=(off, q), abd=E(x=-10.0 + wave(t, L, 5.0), z=wave(t, L, 8.0, 0.3)),
                    fangs=fang_pose(opn, lift=-10.0), feet=feet)
    return spec


def die(rig, frames):
    L = 1.0
    ts = [0.0, 0.1, 0.26, 0.5, 0.62, 0.74, 1.0]

    def spec(t):
        # anticipacion (se aplasta), salto pequeno con las patas abiertas, cae y se enrosca como arana muerta, rebote
        # el abdomen (su parte baja a 0,16 m del suelo) se posa en el suelo sin atravesarlo
        z = K(t, ts, [0.0, -0.035, 0.08, -0.15, -0.115, -0.135, -0.13])
        roll = K(t, ts, [0.0, 0.0, -6.0, 12.0, 8.0, 11.0, 10.0])
        pitch = K(t, ts, [0.0, 4.0, -8.0, 0.0, -2.0, -1.0, -1.0])
        curl = K(t, ts, [0.0, -5.0, -20.0, 80.0, 70.0, 85.0, 85.0])
        tuck = K(t, ts, [0.0, 0.0, -0.05, 0.55, 0.5, 0.58, 0.58])      # fraccion hacia debajo del cuerpo
        up = K(t, ts, [0.0, 0.0, 0.05, 0.16, 0.18, 0.16, 0.16])
        feet = {}
        for k in LEG_KEYS:
            n = rig.neutral[k]
            h = rig.legs.hip[k]
            tgt = n.lerp(Vector((h.x, h.y, n.z)), tuck) + Vector((0, 0, up + max(0.0, z)))
            feet[k] = (tgt, curl, False)
        return dict(body=(Vector((0.0, 0.0, z)), E(x=pitch, y=roll)), abd=E(x=K(t, ts, [0, 8, -10, 12, 8, 10, 10])),
                    fangs=fang_pose(K(t, ts, [0, 10, 30, -10, -5, -8, -8]), lift=K(t, ts, [0, 0, 15, -20, -15, -20, -20])),
                    feet=feet)
    return spec


# ---------------- horneado ----------------
def _fcurves(action, arm):
    slot = action.slots.new(id_type='OBJECT', name=arm.name)
    layer = action.layers.new("Layer")
    strip = layer.strips.new(type='KEYFRAME')
    return strip.channelbag(slot, ensure=True).fcurves


def set_action(obj, act):
    if obj.animation_data is None:
        obj.animation_data_create()
    obj.animation_data.action = act
    if act is not None and len(act.slots) > 0:
        obj.animation_data.action_slot = act.slots[0]


def bake_clip(rig, name, spec, length, loop, lin):
    act = bpy.data.actions.new("Trepador_" + name)
    act.use_fake_user = True
    fcs = _fcurves(act, rig.arm)
    # Hit dura 0,35 s = 10,5 fotogramas: se hornean 11 (el ultimo es la pose final) y Unity corta la toma en 10,5
    n = max(1, int(math.ceil(length * FPS - 1e-6)))
    series, prev = {}, {}
    rig.slip = 0.0
    for f in range(n + 1):
        t = 0.0 if (loop and f == n) else min(length, f / FPS)
        for bn, (q, loc) in rig.basis(rig.solve(spec(t))).items():
            pq = prev.get(bn)
            if pq is not None and pq.dot(q) < 0.0:
                q = -q
            prev[bn] = q
            s = series.setdefault(bn, ([], []))
            s[0].append((f, tuple(q)))
            s[1].append((f, tuple(loc)))
    for bn, (qs, ls) in series.items():
        for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3)):
            for i in range(count):
                fc = fcs.new('pose.bones["%s"].%s' % (bn, path), index=i, group_name=bn)
                fc.keyframe_points.add(len(data))
                co = []
                for (fr, v) in data:
                    co += [float(fr), float(v[i])]
                fc.keyframe_points.foreach_set("co", co)
                fc.keyframe_points.foreach_set("interpolation", [lin] * len(data))
                fc.update()
        for i in range(3):
            fc = fcs.new('pose.bones["%s"].scale' % bn, index=i, group_name=bn)
            fc.keyframe_points.add(2)
            fc.keyframe_points.foreach_set("co", [0.0, 1.0, float(n), 1.0])
            fc.update()
    act.use_frame_range = True
    act.frame_start = 0
    act.frame_end = n
    act.use_cyclic = loop
    return act, n, rig.slip


def bake_all(arm, legs, parts, frames):
    rig = Rig(arm, legs, parts)
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    made = []
    gens = {"Idle": idle, "Move": move, "Attack": attack, "Hit": hit, "Stunned": stunned, "Die": die}
    for name, L, loop in CLIPS:
        spec = gens[name](rig, frames)
        act, n, slip = bake_clip(rig, name, spec, L, loop, lin)
        made.append({"name": act.name, "frames": n, "lastFrame": round(L * FPS, 3), "loop": loop, "seconds": round(L, 4)})
        log("clip %-8s %.3f s (%d fotogramas horneados, toma hasta %.1f)%s, alcance IK: %.1f mm de falta en apoyo" % (
            name, L, n, L * FPS, " bucle" if loop else "", slip * 1000))
    return made, rig


def measure_slip(rig, arm, body, n_frames=MOVE_FRAMES):
    """Deslizamiento de las puntas en el Move, con las claves ya horneadas: el punto de apoyo de cada pata llevado por
    su ultimo hueso (pose evaluada del armature), en los fotogramas de apoyo, frente a la velocidad propia del clip.
    Devuelve (error maximo en mm/fotograma, distancia media del vertice del LOD mas cercano al punto de apoyo en mm)."""
    import numpy as np
    sc = bpy.context.scene
    act = bpy.data.actions["Trepador_Move"]
    set_action(arm, act)
    co = np.array([v.co[:] for v in body.data.vertices])
    near = [float(np.min(np.linalg.norm(co - np.array(rig.legs.foot[k][:]), axis=1))) for k in LEG_KEYS]
    last = {k: rig.legs.bones[k][-1] for k in LEG_KEYS}
    pos = {k: [] for k in LEG_KEYS}
    for f in range(n_frames + 1):
        sc.frame_set(f)
        for k in LEG_KEYS:
            pb = arm.pose.bones[last[k]]
            Dm = pb.matrix @ arm.data.bones[last[k]].matrix_local.inverted()
            pos[k].append(Dm @ rig.legs.foot[k])
    worst = 0.0
    dy = MOVE_SPEED / FPS
    for k in LEG_KEYS:
        for f in range(n_frames):
            ph = (f / n_frames + GROUP[k] + WAVE[k[1]]) % 1.0
            ph2 = ((f + 1) / n_frames + GROUP[k] + WAVE[k[1]]) % 1.0
            if ph < DUTY and ph2 <= DUTY and ph2 > ph:
                d = pos[k][f + 1] - pos[k][f]
                worst = max(worst, math.hypot(d.x, d.y - dy) + abs(d.z))
    set_action(arm, None)
    sc.frame_set(0)
    return worst * 1000, 1000 * sum(near) / len(near)
