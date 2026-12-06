# Faro a la Deriva - Medusa Madre (medusa de Tripo, RH-06): clips sobre el esqueleto de Tripo.
# La pose se calcula a mano: cada hueso recibe su deformacion rigida en el espacio del armature (D = pose * reposo^-1)
# y al final se pasa a claves locales (rotacion y posicion) respetando la jerarquia, a 30 fps. Sin escala salvo Spikes
# y Core en los clips de la capa Fase2 (Unity: mascaras MedusaMadre_Base / MedusaMadre_Fase).
# Ejes de Blender: la medusa mira a -Y (al faro), Z arriba, su izquierda es +X.
#   Root: flota, cabecea (pitch > 0 = la cima atras y el borde de delante arriba), se ladea y se hunde; gira sobre el
#     nucleo (WeakPoint).
#   Bell: inclinacion propia (lean, mismo sentido) sobre BeamTarget. tripo_Root sube con la contraccion y los
#     Bell_Rim_k entran y se recogen: contraccion = campana mas estrecha y alta (stretch), relajacion = ancha y baja
#     (squash).
#   Latigos (6 cadenas): la pose son las articulaciones en el espacio de la campana. FK con curva (curl por hueso, onda con
#     retardo), o curva dada (golpe). Cada hueso gira con transporte paralelo (sin torsion); si la curva es mas larga que
#     el reposo, los huesos se separan (estiramiento Rubber Hose; los pesos en arco lo reparten por la malla).
#   Cortina (cadenas que cuelgan): FK por hueso (abrir, de lado, arrastre) con onda que baja con retardo por tramo.
#   Move usa la onda del preset:aquatic:march de Tripo: ese clip solo gira tripo::Spine_0 (una cadena de la cortina,
#   36 grados de vaiven en 30 fotogramas a 24 fps). Su curva, normalizada, es la brazada de toda la cortina (cada cadena
#   y cada tramo con su retardo) a un ciclo por latido.
# Clips (mismas duraciones e impactos que el modelo anterior; nombres = clips de Unity):
#   Idle 4,0 bucle | Move 2,0 bucle | Attack 3,0 (golpe a 1,0 s en SlamTarget; sobre la cubierta hasta 2,4 s) |
#   Summon 2,0 (suelta a 1,0 s) | Hit 0,6 | Stunned 2,4 bucle | PhaseChange 2,6 | Die 3,2 | Emerge 4,0 |
#   Fase1 4,0 bucle y Fase2 1,6 bucle (capa Fase2: solo escala de Spikes y Core)
import math
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mt_util import (log, FPS, TRIPO_FPS, SCALE, WEAK_POINT, BEAM_TARGET, SLAM_L, SLAM_LENGTH, DECK_Y, FARO, from_unity,
                     ATTACK_IMPACT, ATTACK_WINDOW_END)
from mt_mesh import WHIP_KEYS, ATTACK_WHIPS

UP = Vector((0, 0, 1))
DOWN = Vector((0, 0, -1))
FWD = Vector((0, -1, 0))
BACK = Vector((0, 1, 0))
TAU = 2 * math.pi
CLIPS = [("Idle", 4.0, True), ("Move", 2.0, True), ("Attack", 3.0, False), ("Summon", 2.0, False), ("Hit", 0.6, False),
         ("Stunned", 2.4, True), ("PhaseChange", 2.6, False), ("Die", 3.2, False), ("Emerge", 4.0, False),
         ("Fase1", 4.0, True), ("Fase2", 1.6, True)]
PREFIX = "MedusaMadre_"
SPIKES_F1, SPIKES_F2 = 0.86, (1.06, 1.18)       # cuernos cortos en la fase 1, largos y latiendo en la fase 2
CORE_F1, CORE_F2 = (1.0, 1.06), (1.10, 1.22)


def Q(axis, deg):
    return Quaternion(Vector(axis).normalized(), math.radians(deg))


def smooth(u):
    u = min(1.0, max(0.0, u))
    return u * u * (3 - 2 * u)


def ease_in(u):
    u = min(1.0, max(0.0, u))
    return u * u * u


def ease_out(u):
    u = min(1.0, max(0.0, u))
    return 1 - (1 - u) ** 3


def pivot(h, q):
    return Matrix.Translation(h) @ q.to_matrix().to_4x4() @ Matrix.Translation(-h)


def pulse(p):
    """Latido: contraccion rapida (0 -> 1 en el 22 %) y relajacion lenta con un pequeno rebote (Rubber Hose)."""
    p = p % 1.0
    if p < 0.22:
        return smooth(p / 0.22)
    u = (p - 0.22) / 0.78
    return (1.0 - smooth(u)) - 0.18 * math.sin(math.pi * min(1.0, u * 1.6)) * (u < 0.625)


# ---------------- onda de Tripo ----------------
def sample_march(arm):
    """Curva del preset:aquatic:march de Tripo (antes de renombrar): giro de tripo::Spine_0 por fotograma (1..30),
    con signo sobre su eje principal, sin la media y normalizada a -1..1."""
    sc = bpy.context.scene
    act = arm.animation_data.action if arm.animation_data else None
    if act is None:
        raise RuntimeError("el FBX de Tripo no trae el preset:aquatic:march")
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    pb = arm.pose.bones["tripo::Spine_0"]
    qs = []
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        qs.append(pb.matrix_basis.to_quaternion())
    sc.frame_set(0)
    big = max(qs, key=lambda q: q.angle)
    axis = big.axis.normalized()
    ang = np.array([2.0 * math.atan2(Vector(q[1:]).dot(axis), q.w) for q in qs])
    amp = float(np.ptp(ang))
    w = ang - ang.mean()
    w /= max(1e-6, np.abs(w).max())
    log("preset:aquatic:march de Tripo (%s): fotogramas %d..%d a %d fps (%.2f s), solo gira tripo::Spine_0: %.0f grados de "
        "vaiven; cierre del ciclo %.2f" % (act.name, f0, f1, TRIPO_FPS, (f1 - f0 + 1) / TRIPO_FPS, math.degrees(amp), abs(w[-1] - w[0])))
    return w


class March:
    def __init__(self, w):
        self.w = list(w) + [w[0]]

    def __call__(self, u):
        n = len(self.w) - 1
        x = (u % 1.0) * n
        i = int(x)
        a = x - i
        return self.w[i] * (1 - a) + self.w[min(n, i + 1)] * a


# ---------------- estado ----------------
class Poser:
    def __init__(self, arm, rig):
        self.arm = arm
        self.rig = rig
        bones = arm.data.bones
        self.order = [b.name for b in bones]
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in bones}
        self.rest = {b.name: b.matrix_local.copy() for b in bones}
        self.wp = from_unity(WEAK_POINT)
        self.bt = from_unity(BEAM_TARGET)
        self.wpts = rig.whip_pts
        self.cpts = rig.curtain_pts
        self.wlen = {k: [0.0] + list(np.cumsum([(b - a).length for a, b in zip(p, p[1:])])) for k, p in self.wpts.items()}
        self.radial = {}
        for k, p in list(self.wpts.items()) + list(self.cpts.items()):
            m = p[0] if k in self.wpts else sum(p, Vector()) / len(p)
            r = Vector((m.x, m.y, 0.0))
            self.radial[k] = r.normalized() if r.length > 1e-4 else Vector((1, 0, 0))

    def rest_state(self):
        return {"off": [0.0, 0.0, 0.0], "pitch": 0.0, "roll": 0.0, "yaw": 0.0, "lean": 0.0, "lift": 0.0, "c": 0.0,
                "whip": {k: [list(p) for p in self.wpts[k]] for k in WHIP_KEYS},
                "cur": {k: [[0.0, 0.0, 0.0] for _ in range(len(p) - 1)] for k, p in self.cpts.items()},
                "spikes": 1.0, "core": 1.0}

    # --- transformaciones ---
    def root_D(self, st):
        q = Q(UP, st["yaw"]) @ Q((1, 0, 0), -st["pitch"]) @ Q((0, 1, 0), -st["roll"])
        return Matrix.Translation(Vector(st["off"])) @ pivot(self.wp, q)

    def bell_D(self, st):
        return self.root_D(st) @ pivot(self.bt, Q((1, 0, 0), -st["lean"])) @ Matrix.Translation((0, 0, st["lift"]))

    # --- latigos ---
    def whip_fk(self, k, curl=0.0, side=0.0, back=0.0, wave=None, stretch=1.0, base=None):
        """Articulaciones (espacio de la campana) del latigo k doblado: curl por hueso (grados; > 0 se abre hacia fuera,
        < 0 se enrosca sobre la campana), side por hueso (de lado), back (todo el latigo hacia atras, sobre su base),
        wave(i) -> (curl, side) extra por hueso."""
        P = self.wpts[k]
        r = self.radial[k]
        t = UP.cross(r).normalized()
        n = len(P) - 1
        R = Q(UP.cross(BACK), back) if base is None else base
        J = [P[0].copy()]
        for i in range(n):
            c, sd = curl, side
            if wave is not None:
                dc, ds = wave(i)
                c += dc; sd += ds
            R = Q(t, c) @ Q(r, sd) @ R
            J.append(J[-1] + (R @ (P[i + 1] - P[i])) * stretch)
        return [list(p) for p in J]

    def whips_D(self, st, Db, D):
        for k in WHIP_KEYS:
            P = self.wpts[k]
            J = [Vector(p) for p in st["whip"][k]]
            R = Quaternion()
            for i, nm in enumerate(self.rig.whips[k]):
                d0 = R @ (P[i + 1] - P[i])
                dn = J[i + 1] - J[i]
                R = d0.rotation_difference(dn) @ R if dn.length > 1e-6 else R
                D[nm] = Db @ Matrix.Translation(J[i]) @ R.to_matrix().to_4x4() @ Matrix.Translation(-P[i])

    # --- cortina ---
    def curtain_D(self, st, Db, D):
        for k, P in self.cpts.items():
            r = self.radial[k]
            t = UP.cross(r).normalized()
            a_out = DOWN.cross(r).normalized()
            a_tan = DOWN.cross(t).normalized()
            a_tr = DOWN.cross(BACK).normalized()
            R = Quaternion()
            J = P[0].copy()
            for i, nm in enumerate(self.rig.curtain[k]):
                o, tg, tr = st["cur"][k][i]
                R = Q(a_out, o) @ Q(a_tan, tg) @ Q(a_tr, tr) @ R
                D[nm] = Db @ Matrix.Translation(J) @ R.to_matrix().to_4x4() @ Matrix.Translation(-P[i])
                J = J + R @ (P[i + 1] - P[i])

    def solve(self, st):
        Dr = self.root_D(st)
        Db = self.bell_D(st)
        c = st["c"]
        D = {"Root": Dr, "Bell": Db, "Core": Dr, "Spikes": Db,
             "tripo_Root": Db @ Matrix.Translation(UP * (0.32 * c))}
        for nm, a, h in self.rig.rim:
            rr = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0.0))
            t = UP.cross(rr)
            D[nm] = Db @ Matrix.Translation(-rr * (0.35 * c) - UP * (0.12 * c)) @ pivot(h, Q(t, 12.0 * c))
        self.whips_D(st, Db, D)
        self.curtain_D(st, Db, D)
        for n in self.order:
            if n not in D:
                D[n] = Db
        return D

    def basis(self, D, st):
        out = {}
        M = {n: D[n] @ self.rest[n] for n in self.order}
        for n in self.order:
            p = self.parent[n]
            if p is None:
                B = self.rest[n].inverted() @ M[n]
            else:
                B = (self.rest[p].inverted() @ self.rest[n]).inverted() @ M[p].inverted() @ M[n]
            sc = st["spikes"] if n == "Spikes" else (st["core"] if n == "Core" else 1.0)
            out[n] = (B.to_quaternion().normalized(), B.translation.copy(), sc)
        return out

    # --- utilidades del golpe ---
    def to_local(self, st, pts_world):
        inv = self.bell_D(st).inverted()
        return [list(inv @ Vector(p)) for p in pts_world]

    def to_world(self, st, pts_local):
        Db = self.bell_D(st)
        return [Db @ Vector(p) for p in pts_local]


def mix(a, b, t):
    if isinstance(a, dict):
        return {k: mix(a[k], b[k], t) for k in a}
    if isinstance(a, list):
        return [mix(x, y, t) for x, y in zip(a, b)]
    return a + (b - a) * t


def keyed(keys, t):
    """keys = [(tiempo, estado o funcion(t), easing)]: interpola entre claves vecinas."""
    def ev(s):
        return s(t) if callable(s) else s
    if t <= keys[0][0]:
        return ev(keys[0][1])
    for i in range(len(keys) - 1):
        t0, s0, _ = keys[i]
        t1, s1, ease = keys[i + 1]
        if t <= t1:
            u = (t - t0) / (t1 - t0) if t1 > t0 else 1.0
            return mix(ev(s0), ev(s1), ease(u))
    return ev(keys[-1][1])


def inout(u):
    return smooth(u)


# ---------------- clips ----------------
class Clips:
    def __init__(self, poser, march):
        self.P = poser
        self.march = march
        self.ang = {k: math.degrees(math.atan2(r.y, r.x)) for k, r in poser.radial.items()}
        # golpe: articulacion que cae en SlamTarget en cada latigo de ataque
        self.slam_joint = {}
        for side, k in ATTACK_WHIPS.items():
            s = self.P.wlen[k]
            base = self.P.wpts[k][0]
            S = from_unity(SLAM_L if side == "L" else (-SLAM_L[0], SLAM_L[1], SLAM_L[2]))
            need = (S - base).length * 1.12
            # la articulacion que deja el estiramiento mas cerca de 1,1 con latigo detras para cubrir la capsula del golpe
            # (SLAM_LENGTH; el A3, corto, se estira mas: manguera elastica)
            best = None
            for j in range(2, len(s) - 1):          # una articulacion con hueso (no la punta)
                beyond = (s[-1] - s[j]) * need / s[j]
                st = need / s[j]
                score = abs(st - 1.1) + (2.0 if beyond < SLAM_LENGTH else 0.0) + (1.0 if j == len(s) - 1 else 0.0)
                if best is None or score < best[0]:
                    best = (score, j)
            self.slam_joint[side] = best[1]
            log("golpe %s (latigo %s): articulacion %d de %d (%s) en SlamTarget, estiramiento %.2f, %.2f m detras" % (
                side, k, best[1], len(s) - 1, self.P.rig.whips[k][best[1]] if best[1] < len(s) - 1 else "punta",
                need / s[best[1]], (s[-1] - s[best[1]]) * need / s[best[1]]))

    # --- piezas comunes ---
    def curtain(self, t, amp=1.0, flare=0.0, trail=0.0, rate=1.0 / 4.0, march=False, cdelay=None):
        """Angulos de la cortina: onda que baja por cada cadena con retardo por tramo (y por angulo)."""
        out = {}
        for k, P in self.P.cpts.items():
            n = len(P) - 1
            ph0 = self.ang[k] / 360.0
            o = []
            for i in range(n):
                f = (i + 1) / n
                u = t * rate - 0.12 * i - ph0
                if march:
                    tg = amp * 9.0 * self.march(u) * (0.6 + 0.6 * f)
                    oo = amp * 3.0 * self.march(u + 0.25)
                else:
                    tg = amp * 5.0 * math.sin(TAU * u) * (0.6 + 0.6 * f)
                    oo = amp * 3.0 * math.sin(TAU * (u + 0.3))
                fl = flare if cdelay is None else flare * cdelay(i)
                o.append([oo + fl * (0.7 + 0.3 * f), tg, trail * (0.5 + f)])
            out[k] = o
        return out

    def whips_wave(self, t, amp=1.0, curl=0.0, back=0.0, rate=0.25, only=None, react=0.0):
        P = self.P
        out = {}
        for j, k in enumerate(WHIP_KEYS):
            if only is not None and k not in only:
                out[k] = None
                continue
            ph = j * 0.37

            def wave(i, ph=ph):
                u = t * rate - 0.09 * i + ph
                return (amp * 2.8 * math.sin(TAU * u), amp * 2.0 * math.sin(TAU * (u * 0.5 + 0.2)))
            out[k] = P.whip_fk(k, curl=curl + react, back=back, wave=wave)
        return out

    def base(self):
        return self.P.rest_state()

    def idle(self, t, L=4.0, amp=1.0):
        s = self.base()
        w = TAU * t / L
        c = pulse(t / L)
        s["c"] = amp * (0.8 * c - 0.1)
        # sube un poco tras cada contraccion (impulso) y flota
        s["off"] = [0.0, 0.0, amp * (0.25 * math.sin(w - 0.6) + 0.12 * smooth((t % L) / L * 3.0))]
        s["pitch"] = amp * 2.0 * math.sin(w + 1.0)
        s["roll"] = amp * 1.5 * math.sin(w + 2.2)
        s["cur"] = self.curtain(t, amp, flare=-7.0 * c * amp, rate=1.0 / L,
                                cdelay=lambda i, t=t: pulse((t - 0.25 * (i + 1)) / L) / max(1e-3, c) if c > 0.05 else 1.0)
        # latigos: se mecen y responden al latido con retraso (seguimiento)
        s["whip"] = self.whips_wave(t, amp, curl=0.0, rate=1.0 / L, react=amp * 3.0 * pulse((t - 0.35) / L))
        return s

    def move(self, t, L=2.0):
        s = self.idle(t * 2.0, 4.0, 0.8)           # dos latidos por ciclo
        s["pitch"] += 3.0                           # deriva apenas inclinada (el borde de delante arriba)
        s["off"][2] += 0.1 * math.sin(TAU * t / L)
        s["cur"] = self.curtain(t, 1.0, flare=-6.0 * pulse(t / 1.0), trail=6.0, rate=1.0, march=True)
        s["whip"] = self.whips_wave(t, 0.8, curl=2.0, back=6.0, rate=1.0, react=3.0 * pulse((t - 0.3) / 1.0))
        return s

    # --- golpe ---
    def slam_world(self, st, side, tt):
        """Articulaciones (mundo) del latigo de ataque en el golpe: curva de la base a SlamTarget (llega bajando y hacia
        delante) y despues tumbado en la cubierta hacia el centro del faro, con la punta enroscada hacia arriba."""
        k = ATTACK_WHIPS[side]
        P = self.P
        js = self.slam_joint[side]
        s = P.wlen[k]
        B = P.to_world(st, [P.wpts[k][0]])[0]
        S = from_unity(SLAM_L if side == "L" else (-SLAM_L[0], SLAM_L[1], SLAM_L[2]))
        faro = from_unity((FARO[0], DECK_Y, FARO[1]))
        u = Vector((faro.x - S.x, faro.y - S.y, 0.0)).normalized()
        out = Vector((B.x, B.y, 0.0)).normalized()
        L1 = (S - B).length
        t0 = (UP * 0.75 + FWD * 0.55 + out * 0.25).normalized()
        t1 = (FWD * 0.5 + DOWN * 0.8 + u * 0.3).normalized()
        c1 = B + t0 * (L1 * 0.45)
        c2 = S - t1 * (L1 * 0.45)
        pts = [B * (1 - x) ** 3 + c1 * 3 * (1 - x) ** 2 * x + c2 * 3 * (1 - x) * x * x + S * x ** 3 for x in np.linspace(0, 1, 200)]
        acc = [0.0]
        for a, b in zip(pts, pts[1:]):
            acc.append(acc[-1] + (b - a).length)
        st_f = acc[-1] / s[js]
        J = []
        for i in range(len(s)):
            if i <= js:
                d = s[i] * st_f
                m = min(len(acc) - 1, int(np.searchsorted(acc, d)))
                J.append(pts[m].copy())
            else:
                d = (s[i] - s[js]) * st_f
                Lb = (s[-1] - s[js]) * st_f
                f = d / max(1e-6, Lb)
                side_v = UP.cross(u)
                wig = smooth((tt - ATTACK_IMPACT) / 0.25) * 0.18 * f * math.sin((tt - ATTACK_IMPACT) * 8.0 + (1 if side == "L" else 2) + 2.0 * f)
                J.append(S + u * d + side_v * wig + UP * (0.22 * smooth(d / 0.8) + 0.5 * f ** 3))
        J[js] = S.copy()
        return J

    def attack(self, t):
        P = self.P
        i0 = self.idle(0.0)
        akeys = set(ATTACK_WHIPS.values())

        def pose(off, pitch, c, lean=0.0, curl_atk=0.0, back_atk=0.0, curl_o=0.0, flare=0.0, stretch=1.0):
            s = self.base()
            s.update({"off": list(off), "pitch": pitch, "c": c, "lean": lean})
            s["cur"] = self.curtain(0.0, 0.3, flare=flare)
            for k in WHIP_KEYS:
                if k in akeys:
                    s["whip"][k] = P.whip_fk(k, curl=curl_atk, back=back_atk, stretch=stretch)
                else:
                    s["whip"][k] = P.whip_fk(k, curl=curl_o)
            return s
        # anticipacion: recoge los latigos de ataque sobre la campana y hacia atras, la campana se encoge y se echa atras
        coil = pose((0, 0.15, 0.15), 4.0, 0.6, curl_atk=-6.0, back_atk=8.0, curl_o=-3.0, flare=-6.0)
        wind = pose((0, 0.35, 0.35), 8.0, 1.0, lean=3.0, curl_atk=-11.0, back_atk=22.0, curl_o=-5.0, flare=-10.0)
        # 0,8 s: el latigo, ya estirado, apunta arriba (aviso: dos lineas sobre la cupula)
        raised = pose((0, 0.3, 0.45), 6.0, 0.7, lean=2.0, curl_atk=-2.0, back_atk=10.0, curl_o=-4.0, flare=-8.0, stretch=1.08)
        over = pose((0, -0.1, 0.3), -2.0, -0.2, curl_atk=3.0, back_atk=-25.0, curl_o=2.0, stretch=1.12)

        def slam(tt):
            hold = smooth((tt - ATTACK_IMPACT) / (ATTACK_WINDOW_END - ATTACK_IMPACT))
            s = self.base()
            # latigazo: se lanza adelante y se aplasta (squash), luego vuelve despacio
            s.update({"off": [0.0, -0.45 + 0.25 * hold, -0.15 + 0.1 * hold], "pitch": -7.0 + 5.0 * hold,
                      "c": -0.7 + 0.6 * smooth((tt - ATTACK_IMPACT) / 0.5), "lean": -3.0 * (1 - hold)})
            s["cur"] = self.curtain(tt, 0.5, flare=12.0 * (1 - hold), trail=-6.0 * (1 - hold))
            for k in WHIP_KEYS:
                if k not in akeys:
                    s["whip"][k] = P.whip_fk(k, curl=6.0 * (1 - hold) + 1.5 * math.sin(tt * 4 + WHIP_KEYS.index(k)))
            for side, k in ATTACK_WHIPS.items():
                s["whip"][k] = P.to_local(s, self.slam_world(s, side, tt))
            return s

        def peel(lift, pull):
            """Se despega de la cubierta: articulaciones del golpe (a 2,4 s) subidas y recogidas hacia la campana."""
            base = slam(ATTACK_WINDOW_END)
            s = mix(base, i0, 0.25)
            for side, k in ATTACK_WHIPS.items():
                W = self.slam_world(base, side, ATTACK_WINDOW_END)
                js = self.slam_joint[side]
                B = W[0]
                J = []
                for i, p in enumerate(W):
                    f = i / (len(W) - 1)
                    q = p + UP * (lift * (0.4 + 0.9 * f)) + (B - p) * (pull * f)
                    J.append(q)
                s["whip"][k] = P.to_local(s, J)
            return s
        lift = peel(2.6, 0.12)
        # arriba: arco de manguera hacia atras (FK suave; subir las articulaciones del golpe dejaba quiebros)
        up = pose((0, 0.2, 0.35), 5.0, 0.6, lean=2.0, curl_atk=-8.0, back_atk=14.0, curl_o=-3.0, flare=-6.0, stretch=1.04)
        fold = pose((0, 0.1, 0.25), 2.0, 0.3, curl_atk=-7.0, back_atk=6.0, curl_o=-2.0)
        bounce = pose((0, 0.0, 0.05), -1.5, -0.25, curl_atk=2.0, back_atk=-2.0, curl_o=1.0)
        keys = [(0.0, i0, inout), (0.25, coil, inout), (0.55, wind, inout), (0.8, raised, inout), (0.9, over, ease_in),
                (ATTACK_IMPACT, slam, ease_in), (ATTACK_WINDOW_END, slam, inout), (2.5, lift, inout), (2.6, up, inout),
                (2.72, fold, inout), (2.86, bounce, inout), (3.0, self.idle(0.0), inout)]
        return keyed(keys, t)

    def summon(self, t):
        P = self.P
        i0 = self.idle(0.0)
        gather = self.base()
        gather.update({"c": 1.0, "pitch": 9.0, "off": [0.0, 0.4, 0.45], "lean": 3.0})
        gather["cur"] = self.curtain(0.7, 0.4, flare=-14.0)
        gather["whip"] = {k: P.whip_fk(k, curl=-6.0, back=8.0) for k in WHIP_KEYS}
        spit = self.base()
        spit.update({"c": -0.7, "pitch": -8.0, "off": [0.0, -0.25, 0.1], "lean": -3.0})
        spit["cur"] = self.curtain(1.0, 0.4, flare=24.0, trail=-10.0)
        spit["whip"] = {k: P.whip_fk(k, curl=7.0, back=-8.0) for k in WHIP_KEYS}
        reb = mix(spit, i0, 0.75)
        reb.update({"c": 0.25, "pitch": 2.5})
        keys = [(0.0, i0, inout), (0.7, gather, inout), (1.0, spit, ease_out), (1.4, reb, inout), (2.0, self.idle(0.0), inout)]
        return keyed(keys, t)

    def hit(self, t):
        P = self.P
        i0 = self.idle(0.0)
        jolt = self.base()
        jolt.update({"pitch": 10.0, "off": [0.0, 0.45, 0.05], "c": -0.6, "lean": 4.0})
        jolt["cur"] = self.curtain(0.0, 0.3, flare=8.0, trail=-10.0)
        jolt["whip"] = {k: P.whip_fk(k, curl=9.0, back=14.0) for k in WHIP_KEYS}
        over = mix(i0, jolt, -0.3)
        over["c"] = 0.3
        keys = [(0.0, i0, ease_out), (0.1, jolt, ease_out), (0.3, over, inout), (0.6, self.idle(0.0), inout)]
        return keyed(keys, t)

    def stunned(self, t, L=2.4):
        P = self.P
        s = self.idle(t * 4.0 / L, 4.0, 0.25)
        w = TAU * t / L
        s["off"] = [0.0, 0.0, -0.8 + 0.08 * math.sin(w)]
        s["roll"] = 6.0 * math.sin(w)
        s["pitch"] = 4.0 * math.sin(2.0 * w)
        s["c"] = -0.3 + 0.1 * math.sin(w)
        s["cur"] = self.curtain(t, 0.4, flare=-4.0, rate=1.0 / L)

        def wave(i):
            return (2.5 * math.sin(w - 0.6 * i), 1.5 * math.sin(w + 0.4 * i))
        # latigos flojos: caen hacia fuera y se balancean
        s["whip"] = {k: P.whip_fk(k, curl=9.0, back=0.0, wave=wave) for k in WHIP_KEYS}
        return s

    def phase_change(self, t):
        P = self.P
        i0 = self.idle(0.0)
        shrink = self.base()
        shrink.update({"c": 1.0, "off": [0.0, 0.0, 0.6], "pitch": 2.0})
        shrink["cur"] = self.curtain(0.8, 0.3, flare=-14.0)
        shrink["whip"] = {k: P.whip_fk(k, curl=-9.0) for k in WHIP_KEYS}
        burst = self.base()
        burst.update({"c": -1.0, "off": [0.0, 0.0, 1.6], "pitch": -4.0})
        burst["cur"] = self.curtain(1.2, 0.3, flare=34.0)
        burst["whip"] = {k: P.whip_fk(k, curl=11.0, side=0.0) for k in WHIP_KEYS}
        settle = mix(burst, i0, 0.4)
        settle["off"] = [0.0, 0.0, 1.3]
        tuck = mix(settle, i0, 0.55)
        tuck["whip"] = {k: P.whip_fk(k, curl=-3.0) for k in WHIP_KEYS}
        keys = [(0.0, i0, inout), (0.8, shrink, inout), (1.2, burst, ease_out), (1.6, settle, inout), (2.1, tuck, inout),
                (2.6, self.idle(0.0), inout)]
        return keyed(keys, t)

    def die(self, t):
        P = self.P
        i0 = self.idle(0.0)
        inflate = self.base()
        inflate.update({"c": -0.9, "off": [0.0, 0.0, 0.35]})
        inflate["cur"] = self.curtain(0.5, 0.3, flare=20.0)
        inflate["whip"] = {k: P.whip_fk(k, curl=8.0) for k in WHIP_KEYS}
        collapse = self.base()
        collapse.update({"c": -0.4, "off": [0.0, 0.0, -0.5], "roll": 10.0, "lean": -4.0})
        collapse["cur"] = self.curtain(1.2, 0.3, flare=4.0)
        collapse["whip"] = {k: P.whip_fk(k, curl=13.0) for k in WHIP_KEYS}
        sunk = self.base()
        sunk.update({"c": -0.6, "off": [0.0, 0.0, -4.5], "roll": 25.0, "pitch": 8.0})
        sunk["cur"] = self.curtain(3.2, 0.2, flare=10.0, trail=-14.0)
        sunk["whip"] = {k: P.whip_fk(k, curl=-6.0, back=10.0) for k in WHIP_KEYS}     # al hundirse, los latigos quedan arriba
        keys = [(0.0, i0, inout), (0.5, inflate, ease_out), (1.2, collapse, ease_in), (3.2, sunk, ease_out)]
        return keyed(keys, t)

    def emerge(self, t):
        P = self.P

        def tight(tt):
            s = self.base()
            c = 0.85 + 0.15 * math.sin(TAU * tt / 1.4)
            s.update({"c": c})
            s["cur"] = self.curtain(tt, 0.3, flare=-12.0)
            s["whip"] = {k: P.whip_fk(k, curl=-9.0, back=4.0) for k in WHIP_KEYS}
            return s
        opened = self.idle(0.0)
        flare = mix(opened, self.base(), 0.3)
        flare.update({"c": -0.45})
        flare["cur"] = self.curtain(3.3, 0.3, flare=16.0)
        flare["whip"] = {k: P.whip_fk(k, curl=6.0) for k in WHIP_KEYS}
        keys = [(0.0, tight, inout), (2.8, tight, inout), (3.3, flare, ease_out), (4.0, opened, inout)]
        return keyed(keys, t)

    def fase1(self, t):
        s = self.base()
        s["spikes"] = SPIKES_F1 + 0.01 * math.sin(TAU * t / 4.0)
        s["core"] = CORE_F1[0] + (CORE_F1[1] - CORE_F1[0]) * 0.5 * (1.0 - math.cos(TAU * t / 4.0))
        return s

    def fase2(self, t):
        s = self.base()
        s["spikes"] = SPIKES_F2[0] + (SPIKES_F2[1] - SPIKES_F2[0]) * 0.5 * (1.0 - math.cos(TAU * t / 0.8))
        s["core"] = CORE_F2[0] + (CORE_F2[1] - CORE_F2[0]) * 0.5 * (1.0 - math.cos(TAU * t / 0.8))
        return s

    def get(self, name):
        return {"Idle": self.idle, "Move": self.move, "Attack": self.attack, "Summon": self.summon, "Hit": self.hit,
                "Stunned": self.stunned, "PhaseChange": self.phase_change, "Die": self.die, "Emerge": self.emerge,
                "Fase1": self.fase1, "Fase2": self.fase2}[name]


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


def bake_all(arm, poser, clips):
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    made = []
    for name, L, loop in CLIPS:
        fn = clips.get(name)
        act = bpy.data.actions.new(PREFIX + name)
        act.use_fake_user = True
        fcs = _fcurves(act, arm)
        n = int(round(L * FPS))
        series, prev = {}, {}
        for f in range(n + 1):
            t = 0.0 if (loop and f == n) else f / FPS
            st = fn(t)
            for bn, (q, loc, sc) in poser.basis(poser.solve(st), st).items():
                pq = prev.get(bn)
                if pq is not None and pq.dot(q) < 0.0:
                    q = -q
                prev[bn] = q
                s = series.setdefault(bn, ([], [], []))
                s[0].append(tuple(q)); s[1].append(tuple(loc)); s[2].append(sc)
        for bn, (qs, ls, ss) in series.items():
            for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3)):
                for i in range(count):
                    fc = fcs.new('pose.bones["%s"].%s' % (bn, path), index=i, group_name=bn)
                    fc.keyframe_points.add(len(data))
                    co = []
                    for f, v in enumerate(data):
                        co += [float(f), float(v[i])]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [lin] * len(data))
                    fc.update()
            for i in range(3):
                fc = fcs.new('pose.bones["%s"].scale' % bn, index=i, group_name=bn)
                if max(ss) - min(ss) > 1e-6 or abs(ss[0] - 1.0) > 1e-6:
                    fc.keyframe_points.add(len(ss))
                    co = []
                    for f, v in enumerate(ss):
                        co += [float(f), float(v)]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [lin] * len(ss))
                else:
                    fc.keyframe_points.add(2)
                    fc.keyframe_points.foreach_set("co", [0.0, 1.0, float(n), 1.0])
                fc.update()
        act.use_frame_range = True
        act.frame_start = 0
        act.frame_end = n
        act.use_cyclic = loop
        made.append({"name": act.name, "frames": n, "loop": loop, "seconds": L})
        log("clip %-12s %.2f s (%d fotogramas)%s" % (name, L, n, " bucle" if loop else ""))
    return made
