# Faro a la Deriva - Chispa Gris (perro de Tripo): clips procedurales.
# La pose se calcula a mano (sin restricciones de Blender): huesos FK con giros en los ejes del armature en reposo
# (el perro mira a -Y: +X = cabeceo hacia abajo / pata hacia atras / cola arriba, +Z = gira a su izquierda,
# +Y = se ladea a su izquierda) y patas con IK analitica de dos huesos (hombro/cadera -> muneca/corvejon) y el
# hueso de la mano/pie orientado hacia la punta de los dedos. Cada fotograma se pasa a claves de rotacion (y de
# posicion en Hips) en una accion por clip, a 30 fps.
# Locomocion en el sitio sin patinar: en el apoyo la punta de los dedos va hacia atras a la velocidad del clip
# (Walk 2 m/s, Run 5,5 m/s); en Unity el blend tree escala la velocidad de reproduccion por Speed (timeScale = umbral
# / velocidad propia) y los pies siguen clavados.
# Rubber Hose (RH-06): Attack y Hit con anticipacion y recuperacion con rebote, sin cambiar su duracion ni el impacto.
import math
import bpy
from mathutils import Matrix, Quaternion, Vector, Euler
from cg_util import log, FPS
from cg_rig import leg_bone_names

FWD = Vector((0.0, -1.0, 0.0))
UP = Vector((0.0, 0.0, 1.0))
BODY_PIVOT = Vector((0.0, 0.04, 0.38))     # centro del tronco para cabeceo y balanceo del cuerpo

# Locomocion: velocidad propia del clip (m/s), ciclo (s), fraccion de apoyo, desfase por pata, altura del paso,
# agachado, angulo de la mano en el despegue (negativo: levanta el talon) y en el vuelo (positivo: dedos hacia atras)
WALK = dict(v=2.0, T=8 / 30, duty=0.42, duty_front=0.36, H=0.045, crouch=0.045,
            offs={"Front_L": 0.0, "Hind_R": 0.0, "Front_R": 0.5, "Hind_L": 0.5}, heel=-20.0, curl=(55.0, 35.0))
RUN = dict(v=5.5, T=7 / 30, duty=0.18, duty_front=0.15, H=0.07, crouch=0.05,
           offs={"Hind_L": 0.0, "Hind_R": 0.1, "Front_L": 0.5, "Front_R": 0.6}, heel=-25.0, curl=(70.0, 45.0))
ATTACK_IMPACT = 0.26      # s: la mandibula se cierra (EnemyData.attackImpactTime)
CLIP_LIST = ["Idle", "Walk", "Run", "Swim", "Jump", "Attack", "Hit", "Stunned", "Die"]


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


def wave(t, period, amp, phase=0.0):
    return amp * math.sin(2 * math.pi * (t / period + phase))


class Rig:
    def __init__(self, arm):
        self.arm = arm
        bones = arm.data.bones
        self.order = [b.name for b in bones]
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in bones}
        self.rest = {b.name: b.matrix_local.copy() for b in bones}
        self.head = {b.name: b.head_local.copy() for b in bones}
        self.tail = {b.name: b.tail_local.copy() for b in bones}
        self.legs = {}
        for b in bones:
            if b.name.endswith(("_Upper", "_Thigh")):
                leg = b.name.rsplit("_", 1)[0]
                n = leg_bone_names(leg)
                self.legs[leg] = n
        # Apoyo neutro de cada pata: la muneca / el corvejon bajo el hombro / la cadera (media de los dos lados; las
        # patas de Tripo no estan pareadas), asi las dos patas de un par trabajan igual y queda margen de alcance.
        self.neutral = {}
        for kind in ("Front", "Hind"):
            ks = [k for k in self.legs if k.startswith(kind)]
            root_y = sum(self.head[self.legs[k][0]].y for k in ks) / len(ks)
            for k in ks:
                n1, n2, n3 = self.legs[k]
                p = self.tail[n3] - self.head[n3]
                self.neutral[k] = Vector((self.tail[n3].x, root_y + p.y + (0.01 if kind == "Front" else -0.01), self.tail[n3].z))
        self.slip = 0.0

    @staticmethod
    def pivot(h, q):
        return Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h)

    def solve(self, spec):
        """spec: hips=(off, q), rot={bone: q}, legs={leg: ('ik', toe, paw_deg) | ('fk', (a1, a2, a3))}."""
        M, D = {}, {}
        off, qh = spec.get("hips", (Vector(), Quaternion()))
        rot = spec.get("rot", {})
        legs = spec.get("legs", {})
        leg_of = {b: k for k, names in self.legs.items() for b in names}
        for n in self.order:
            R = self.rest[n]
            p = self.parent[n]
            if p is None:
                M[n] = Matrix.Translation(off) @ self.pivot(BODY_PIVOT, qh) @ R
            elif n in leg_of and legs.get(leg_of[n], ("fk",))[0] == "ik":
                if n == self.legs[leg_of[n]][0]:
                    self._ik(leg_of[n], legs[leg_of[n]], D[p], M, D)
                continue
            else:
                q = rot.get(n, Quaternion())
                if n in leg_of:
                    a = legs.get(leg_of[n], ("fk", (0, 0, 0)))[1]
                    q = E(x=a[self.legs[leg_of[n]].index(n)]) @ q
                M[n] = D[p] @ self.pivot(self.head[n], q) @ R
            D[n] = M[n] @ R.inverted()
        return M

    def _ik(self, leg, spec, Dp, M, D):
        n1, n2, n3 = self.legs[leg]
        _, toe, paw = spec
        h1, h2, h3, t3 = self.head[n1], self.head[n2], self.head[n3], self.tail[n3]
        l1, l2 = (h2 - h1).length, (h3 - h2).length
        p = t3 - h3                                   # muneca/corvejon -> punta de los dedos (reposo)
        ankle = toe - (E(x=paw).to_matrix() @ p)
        P0 = Dp @ h1
        d_vec = ankle - P0
        d = d_vec.length
        lo, hi = abs(l1 - l2) + 1e-4, (l1 + l2) * 0.999
        dc = min(hi, max(lo, d))
        u = d_vec / max(1e-6, d)
        A = P0 + u * dc
        if toe.z <= self.neutral[leg].z + 1e-4:      # solo cuenta con el pie apoyado (en el vuelo da igual)
            self.slip = max(self.slip, abs(d - dc))
        pole = Vector((0.0, 1.0, -0.2)) if leg.startswith("Front") else Vector((0.0, -1.0, -0.2))
        pole = Dp.to_3x3() @ pole
        v = (pole - u * pole.dot(u))
        v = v.normalized() if v.length > 1e-6 else Vector((0, 1, 0))
        ca = max(-1.0, min(1.0, (l1 * l1 + dc * dc - l2 * l2) / (2 * l1 * dc)))
        a = math.acos(ca)
        K = P0 + l1 * (math.cos(a) * u + math.sin(a) * v)
        T = A + (E(x=paw).to_matrix() @ p) * ((toe - ankle).length / max(1e-6, p.length))

        def place(name, Dpar, head_pos, target):
            R = self.rest[name]
            follow = Dpar.to_3x3() @ (self.tail[name] - self.head[name])
            q = follow.rotation_difference(target - head_pos)
            m = (q.to_matrix() @ Dpar.to_3x3() @ R.to_3x3()).to_4x4()
            m.translation = head_pos
            M[name] = m
            D[name] = m @ R.inverted()

        place(n1, Dp, P0, K)
        place(n2, D[n1], K, A)
        place(n3, D[n2], A, T)


# ---------------- clips ----------------
def loco(rig, P, kind):
    v, T, H = P["v"], P["T"], P["H"]

    def spec(t):
        legs = {}
        for leg, off in P["offs"].items():
            front = leg.startswith("Front")
            # las delanteras de Tripo casi no tienen holgura de alcance: apoyo algo mas corto (mismo v, sin patinar)
            duty = P["duty_front"] if front else P["duty"]
            S = v * T * duty
            ph = (t / T + off) % 1.0
            curl = P["curl"][0 if front else 1]
            if ph < duty:
                u = ph / duty
                s = S / 2 - S * u
                lift = 0.0
                paw = P["heel"] * smooth((u - 0.6) / 0.4)
            else:
                u = (ph - duty) / (1 - duty)
                s = -S / 2 + S * smooth(u)
                lift = H * math.sin(math.pi * u) ** 0.8
                paw = P["heel"] * (1 - smooth(u / 0.3)) + curl * math.sin(math.pi * min(1.0, u * 1.15))
            legs[leg] = ("ik", rig.neutral[leg] + FWD * s + UP * lift, paw)
        w = 2 * math.pi * t / T
        if kind == "walk":
            # trote: dos botes por ciclo, cabeza estable, cola alta que se mece
            z = -P["crouch"] + 0.012 * math.cos(2 * w)
            hips = (Vector((0, 0, z)), E(x=1.5 * math.sin(2 * w), y=3.0 * math.sin(w), z=2.0 * math.sin(w)))
            rot = {"Spine": E(z=-1.5 * math.sin(w)), "Chest": E(z=-1.5 * math.sin(w)),
                   "Neck": E(x=-1.5 * math.sin(2 * w)), "Head": E(x=-1.0 * math.sin(2 * w), z=-2.0 * math.sin(w)),
                   "Jaw": E(x=3.0),
                   "Tail1": E(x=25.0, z=12.0 * math.sin(w)), "Tail2": E(x=8.0, z=10.0 * math.sin(w - 0.6))}
        else:
            # galope: un bote por ciclo (suspension con el cuerpo estirado), columna que se flexiona y se estira
            z = -P["crouch"] + 0.03 * math.sin(w - 0.6)
            pitch = 7.0 * math.sin(w - 2.67)     # morro abajo con el apoyo delantero, grupa abajo con el trasero
            hips = (Vector((0, 0, z)), E(x=pitch, y=2.0 * math.sin(w)))
            flex = 6.0 * math.sin(w + 1.2)
            rot = {"Spine": E(x=-flex), "Chest": E(x=flex),
                   "Neck": E(x=-pitch * 0.8 - 8.0), "Head": E(x=-pitch * 0.4 + 6.0), "Jaw": E(x=10.0 + 4.0 * math.sin(w)),
                   "Tail1": E(x=15.0 - 10.0 * math.sin(w)), "Tail2": E(x=5.0 - 10.0 * math.sin(w - 0.8))}
        return dict(hips=hips, rot=rot, legs=legs)
    return spec, T, True


def idle(rig):
    L = 2.0

    def spec(t):
        hover = 0.035 + 0.012 * math.sin(2 * math.pi * t / L)
        fl = wave(t, L, 4.0, 0.1)
        legs = {"Front_L": ("fk", (8 + fl, 14 + fl, 28)), "Front_R": ("fk", (6 - fl, 12 - fl, 26)),
                "Hind_L": ("fk", (-6 + fl, 12, 22)), "Hind_R": ("fk", (-4 - fl, 10, 20))}
        hips = (Vector((0, 0, hover)), E(x=wave(t, L, 1.5, 0.25), y=wave(t, L, 1.5)))
        rot = {"Spine": E(x=wave(t, L, 1.0)), "Chest": E(x=wave(t, L, 1.0, 0.1)),
               "Neck": E(x=wave(t, L, 3.0, 0.3)), "Head": E(x=wave(t, L, 4.0, 0.35), z=wave(t, L, 12.0)),
               "Jaw": E(x=4.0 + wave(t, L / 2, 2.0)),
               "Tail1": E(x=10.0, z=wave(t, L / 2, 14.0)), "Tail2": E(x=5.0, z=wave(t, L / 2, 14.0, -0.15))}
        return dict(hips=hips, rot=rot, legs=legs)
    return spec, L, True


def swim(rig):
    L = 0.6

    def spec(t):
        w = 2 * math.pi * t / L
        legs = {}
        for leg, ph in (("Front_L", 0.0), ("Front_R", math.pi), ("Hind_L", math.pi * 0.5), ("Hind_R", math.pi * 1.5)):
            if leg.startswith("Front"):
                # remada: la pata va adelante doblada y vuelve estirada hacia atras
                legs[leg] = ("fk", (-35 + 40 * math.sin(w + ph), 55 + 45 * math.cos(w + ph), 35 + 20 * math.cos(w + ph)))
            else:
                legs[leg] = ("fk", (20 + 30 * math.sin(w + ph), 25 + 25 * math.cos(w + ph), 25 + 15 * math.cos(w + ph)))
        hips = (Vector((0, 0, 0.01 * math.sin(2 * w))), E(x=-14.0 + 1.5 * math.sin(2 * w), y=3.0 * math.sin(w)))
        rot = {"Neck": E(x=-10.0), "Head": E(x=4.0 + 2.0 * math.sin(2 * w)), "Jaw": E(x=6.0),
               "Tail1": E(x=8.0, z=12.0 * math.sin(w)), "Tail2": E(x=4.0, z=12.0 * math.sin(w - 0.7))}
        return dict(hips=hips, rot=rot, legs=legs)
    return spec, L, True


def jump(rig):
    L = 0.75      # EnemyData.deckLeapDuration
    ts = [0.0, 0.12, 0.4, 0.58, 0.75]

    def spec(t):
        z = keys(t, list(zip(ts, [0.0, 0.03, 0.03, -0.04, 0.0])))
        pitch = keys(t, list(zip(ts, [0.0, -25.0, 4.0, 10.0, 0.0])))
        fr = keys(t, list(zip(ts, [(0, 0, 0), (-35, 95, 40), (-60, 25, 5), (-15, 15, -10), (0, 0, 0)])))
        hd = keys(t, list(zip(ts, [(0, 0, 0), (45, 10, 30), (35, 45, 30), (-10, 25, 5), (0, 0, 0)])))
        flex = keys(t, list(zip(ts, [0.0, 6.0, -8.0, 4.0, 0.0])))
        head = keys(t, list(zip(ts, [0.0, 18.0, 5.0, -8.0, 0.0])))
        tail = keys(t, list(zip(ts, [10.0, 35.0, 20.0, 30.0, 10.0])))
        legs = {"Front_L": ("fk", fr), "Front_R": ("fk", (fr[0] + 5, fr[1] - 5, fr[2])),
                "Hind_L": ("fk", hd), "Hind_R": ("fk", (hd[0] - 5, hd[1] + 5, hd[2]))}
        rot = {"Spine": E(x=-flex), "Chest": E(x=flex), "Neck": E(x=head * 0.5), "Head": E(x=head * 0.5),
               "Jaw": E(x=keys(t, [(0.0, 0.0), (0.3, 12.0), (0.75, 0.0)])),
               "Tail1": E(x=tail), "Tail2": E(x=tail * 0.4)}
        return dict(hips=(Vector((0, 0, z)), E(x=pitch)), rot=rot, legs=legs)
    return spec, L, False


def attack(rig):
    # Rubber Hose (RH-06): anticipacion marcada (se encoge y echa atras con la cabeza gacha), mordisco estirado y
    # recuperacion con un pequeno rebote. Misma duracion (0,5 s) y mismo impacto (ATTACK_IMPACT, mandibula cerrada).
    L = 0.5
    ts = [0.0, 0.10, 0.17, 0.22, ATTACK_IMPACT, 0.33, 0.42, 0.5]

    def spec(t):
        y = keys(t, list(zip(ts, [0.0, 0.045, 0.055, -0.075, -0.09, -0.055, 0.012, 0.0])))
        z = keys(t, list(zip(ts, [0.0, -0.05, -0.06, -0.04, -0.035, -0.03, 0.008, 0.0])))
        pitch = keys(t, list(zip(ts, [0.0, 9.0, 11.0, -6.0, -3.0, 0.0, 2.0, 0.0])))
        head = keys(t, list(zip(ts, [0.0, 22.0, 28.0, -24.0, -14.0, -6.0, 4.0, 0.0])))
        jaw = keys(t, list(zip(ts, [0.0, 6.0, 10.0, 44.0, 0.0, 12.0, 2.0, 0.0])))
        tail1 = keys(t, list(zip(ts, [10.0, 35.0, 45.0, 20.0, 25.0, 18.0, 12.0, 10.0])))
        tail2 = keys(t, list(zip(ts, [10.0, 20.0, 30.0, 0.0, 5.0, 15.0, 8.0, 10.0])))
        legs = {k: ("ik", rig.neutral[k], 0.0) for k in rig.legs}
        rot = {"Chest": E(x=pitch * 0.5), "Neck": E(x=head * 0.4), "Head": E(x=head * 0.6), "Jaw": E(x=-jaw),
               "Tail1": E(x=tail1), "Tail2": E(x=tail2)}
        return dict(hips=(Vector((0, y, z)), E(x=pitch)), rot=rot, legs=legs)
    return spec, L, False


def hit(rig):
    # Rubber Hose (RH-06): retroceso y recuperacion con rebote (misma duracion, 0,3 s)
    L = 0.3
    ts = [0.0, 0.06, 0.16, 0.24, 0.3]

    def spec(t):
        y = keys(t, list(zip(ts, [0.0, 0.03, -0.008, 0.002, 0.0])))
        z = keys(t, list(zip(ts, [0.0, -0.055, -0.004, 0.0, 0.0])))
        pitch = keys(t, list(zip(ts, [0.0, -10.0, 3.0, -0.5, 0.0])))
        head = keys(t, list(zip(ts, [0.0, -28.0, 6.0, -1.0, 0.0])))
        legs = {k: ("ik", rig.neutral[k], 0.0) for k in rig.legs}
        rot = {"Spine": E(x=pitch * 0.3), "Neck": E(x=head * 0.5), "Head": E(x=head * 0.5, z=keys(t, list(zip(ts, [0.0, 10.0, -3.0, 0.0, 0.0])))),
               "Jaw": E(x=-keys(t, list(zip(ts, [0.0, 18.0, 0.0, 0.0, 0.0])))),
               "Tail1": E(x=keys(t, list(zip(ts, [10.0, -22.0, 18.0, 8.0, 10.0])))), "Tail2": E(x=keys(t, list(zip(ts, [-5.0, -15.0, 10.0, 0.0, -5.0]))))}
        return dict(hips=(Vector((0, y, z)), E(x=pitch, y=keys(t, list(zip(ts, [0.0, 5.0, -1.5, 0.0, 0.0]))))), rot=rot, legs=legs)
    return spec, L, False


def stunned(rig):
    L = 1.0

    def spec(t):
        shake = 4.0 * math.sin(2 * math.pi * 6 * t)
        legs = {k: ("ik", rig.neutral[k], 0.0) for k in rig.legs}
        hips = (Vector((0, 0.03, -0.07 + 0.008 * math.sin(2 * math.pi * t))), E(x=4.0, y=wave(t, L, 5.0)))
        rot = {"Spine": E(z=wave(t, L, 3.0)), "Chest": E(x=4.0, z=wave(t, L, 3.0)),
               "Neck": E(x=18.0, z=wave(t, L, 10.0, 0.1)), "Head": E(x=14.0, y=shake, z=wave(t, L, 14.0, 0.15)),
               "Jaw": E(x=-6.0),
               "Tail1": E(x=-50.0, z=shake * 0.5), "Tail2": E(x=-25.0)}
        return dict(hips=hips, rot=rot, legs=legs)
    return spec, L, True


def die(rig):
    L = 0.8
    ts = [0.0, 0.12, 0.5, 0.8]

    def spec(t):
        # se le doblan las patas y se hunde ladeado (sin quedar patas arriba); la disolucion la hace el material
        z = keys(t, list(zip(ts, [0.0, 0.02, -0.17, -0.22])))
        roll = keys(t, list(zip(ts, [0.0, 0.0, 18.0, 32.0])))
        pitch = keys(t, list(zip(ts, [0.0, -10.0, 6.0, 6.0])))
        fr = keys(t, list(zip(ts, [(0, 0, 0), (-10, 20, 10), (-30, 70, 30), (-45, 85, 35)])))
        hd = keys(t, list(zip(ts, [(0, 0, 0), (10, 10, 10), (-20, 60, 30), (-35, 75, 40)])))
        head = keys(t, list(zip(ts, [0.0, -22.0, 25.0, 38.0])))
        legs = {"Front_L": ("fk", fr), "Front_R": ("fk", (fr[0] * 0.7, fr[1] * 0.8, fr[2])),
                "Hind_L": ("fk", hd), "Hind_R": ("fk", (hd[0] * 0.8, hd[1] * 0.7, hd[2]))}
        rot = {"Spine": E(z=keys(t, list(zip(ts, [0.0, 0.0, 8.0, 12.0])))), "Neck": E(x=head * 0.5), "Head": E(x=head * 0.5),
               "Jaw": E(x=-keys(t, list(zip(ts, [0.0, 30.0, 12.0, 8.0])))),
               "Tail1": E(x=keys(t, list(zip(ts, [10.0, 25.0, -20.0, -30.0])))), "Tail2": E(x=-10.0)}
        return dict(hips=(Vector((0, 0, z)), E(x=pitch, y=roll)), rot=rot, legs=legs)
    return spec, L, False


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


def basis(rig, M):
    out = {}
    for n in rig.order:
        p = rig.parent[n]
        if p is None:
            B = rig.rest[n].inverted() @ M[n]
        else:
            B = (rig.rest[p].inverted() @ rig.rest[n]).inverted() @ M[p].inverted() @ M[n]
        out[n] = (B.to_quaternion().normalized(), B.translation.copy() if p is None else Vector())
    return out


def bake_clip(rig, name, spec, length, loop, lin):
    act = bpy.data.actions.new("ChispaGris_" + name)
    act.use_fake_user = True
    fcs = _fcurves(act, rig.arm)
    n = max(1, int(round(length * FPS)))
    series, prev = {}, {}
    rig.slip = 0.0
    for f in range(n + 1):
        t = 0.0 if (loop and f == n) else min(length, f / FPS)
        for bn, (q, loc) in basis(rig, rig.solve(spec(t))).items():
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


def bake_all(arm):
    rig = Rig(arm)
    lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    made = []
    gens = {"Idle": lambda: idle(rig), "Walk": lambda: loco(rig, WALK, "walk"), "Run": lambda: loco(rig, RUN, "run"),
            "Swim": lambda: swim(rig), "Jump": lambda: jump(rig), "Attack": lambda: attack(rig), "Hit": lambda: hit(rig),
            "Stunned": lambda: stunned(rig), "Die": lambda: die(rig)}
    for name in CLIP_LIST:
        spec, L, loop = gens[name]()
        act, n, slip = bake_clip(rig, name, spec, L, loop, lin)
        made.append({"name": act.name, "frames": n, "loop": loop, "seconds": n / FPS})
        log("clip %-8s %.3f s (%d fotogramas)%s%s" % (name, n / FPS, n, " bucle" if loop else "",
                                                       ", desliz IK max %.1f mm" % (slip * 1000) if slip > 0 else ""))
    speeds = {"Walk": WALK["v"], "Run": RUN["v"]}
    return made, speeds, rig
