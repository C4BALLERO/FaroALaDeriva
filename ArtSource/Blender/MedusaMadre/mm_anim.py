# Faro a la Deriva - Medusa Madre (Blender). Poses y acciones (clips) del Animator.
#
# Cada clip es una funcion t -> estado. El estado son parametros legibles (en grados y metros, en Unity) que se
# convierten en rotaciones de hueso. Las acciones se escriben con una clave por fotograma (30 fps) y Unity las
# reduce al importar (compresion Optimal).
#
# Clips (nombre de la accion = nombre del clip en Unity):
#   MedusaMadre_Idle 4,0 s bucle | Move 2,0 s bucle | Attack 3,0 s (impacto 1,0 s; tentaculos sobre la cubierta
#   hasta 2,4 s) | Summon 2,0 s (suelta 1,0 s) | Hit 0,6 s | Stunned 2,4 s bucle | PhaseChange 2,6 s | Die 3,2 s |
#   Emerge 4,0 s | Fase1 4,0 s bucle (capa Fase2) | Fase2 1,6 s bucle (capa Fase2)

import math
from mathutils import Quaternion, Vector
from mm_util import (U, lerp, smoothstep, ease_in_out, ease_out, ease_in, horiz, vsub, vnorm, vadd, vmul,
                     rotate_toward_q, from_to_q)
import mm_rig as R

FPS = 30
UP = (0.0, 1.0, 0.0)
FWD = (0.0, 0.0, 1.0)
BACK = (0.0, 0.0, -1.0)
RIGHT = (1.0, 0.0, 0.0)
TAU = 2.0 * math.pi


# ---------- Estado ----------

def dir_from_ps(p, s):
    """Direccion (Unity) desde (p, s): p = angulo desde +Y hacia +Z (180 = abajo), s = hacia +X."""
    pr, sr = math.radians(p), math.radians(s)
    return (math.sin(sr), math.cos(sr) * math.cos(pr), math.cos(sr) * math.sin(pr))


def ps_from_dir(d):
    d = vnorm(d)
    s = math.degrees(math.asin(max(-1.0, min(1.0, d[0]))))
    p = math.degrees(math.atan2(d[2], d[1]))
    return p, s


def rest_state():
    return {
        "root_off": [0.0, 0.0, 0.0], "root_pitch": 0.0, "root_roll": 0.0, "root_yaw": 0.0,
        "bell_lean": 0.0, "bell_h": 1.0, "bell_v": 1.0, "contract": 0.0,
        "thin": [[0.0, 0.0, 0.0, 0.0] for _ in range(R.THIN_COUNT)],
        "trail0": 0.0, "trail1": 0.0,
        "oral": [[0.0] * 6 for _ in range(R.ORAL_COUNT)],
        "atk": {-1: [[180.0, 0.0] for _ in range(4)], 1: [[180.0, 0.0] for _ in range(4)]},
        "core": 1.0, "spikes": 1.0,
    }


def mix(a, b, t):
    """Mezcla dos estados (t = 0 -> a, 1 -> b)."""
    if isinstance(a, dict):
        return {k: mix(a[k], b[k], t) for k in a}
    if isinstance(a, list):
        return [mix(x, y, t) for x, y in zip(a, b)]
    return lerp(a, b, t)


def keyed(keys, t):
    """Linea de tiempo: keys = [(tiempo, estado o funcion(t), easing)]. Interpola entre claves vecinas."""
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


def pulse(p):
    """Latido: contraccion rapida (0 -> 1 en el 22 %) y relajacion lenta. p en [0, 1)."""
    p = p % 1.0
    if p < 0.22:
        return smoothstep(0.0, 0.22, p)
    return 1.0 - smoothstep(0.22, 1.0, p)


# ---------- Poses de los tentaculos de ataque ----------

RAISED_DIRS = [(-0.38, 0.82, 0.43), (-0.20, 0.97, 0.0), (-0.05, 0.90, -0.43), (0.10, 0.75, -0.65)]


def raised_ps(side):
    out = []
    for d in RAISED_DIRS:
        p, s = ps_from_dir((d[0] * -side, d[1], d[2]))
        out.append([p, s])
    return out


def slam_ps(side):
    pts = R.slam_points(side)
    out = []
    prev = None
    for i in range(4):
        p, s = ps_from_dir(vsub(pts[i + 1], pts[i]))
        if prev is not None and p - prev < -180.0:
            p += 360.0
        out.append([p, s])
        prev = p
    return out


def hang_ps(side, fwd, out=0.0):
    """Tentaculo de ataque colgando, doblado hacia delante 'fwd' grados por tramo (lista de 4)."""
    return [[180.0 - f, out * side] for f in fwd]


def unwrap_to(ps_list, ref_list):
    """Ajusta p (+-360) para que la interpolacion desde ref tome el camino corto."""
    out = []
    for (p, s), (pr, _) in zip(ps_list, ref_list):
        while p - pr > 180.0:
            p -= 360.0
        while p - pr < -180.0:
            p += 360.0
        out.append([p, s])
    return out


# ---------- Clips de la capa base ----------

def idle(t, L=4.0, amp=1.0):
    s = rest_state()
    w = TAU * t / L
    c = pulse(t / L)
    s["root_off"] = [0.0, 0.18 * math.sin(w - 0.6) * amp, 0.0]
    s["root_pitch"] = 2.0 * math.sin(w + 1.0) * amp
    s["root_roll"] = 1.5 * math.sin(w + 2.2) * amp
    s["bell_h"] = 1.0 - 0.06 * c * amp
    s["bell_v"] = 1.0 + 0.045 * c * amp
    s["contract"] = c * amp
    for i in range(R.THIN_COUNT):
        ph = i * 0.9
        s["thin"][i] = [amp * (3.0 * math.sin(w + ph)) + 10.0 * c * amp,
                        amp * 5.0 * math.sin(2 * w + ph * 1.3),
                        amp * 6.0 * math.sin(w + ph - 1.0),
                        amp * 8.0 * math.sin(2 * w + ph * 1.3 - 1.2)]
    for k in range(R.ORAL_COUNT):
        o = []
        for j in range(3):
            o.append(amp * 6.0 * (1.0 + 0.4 * j) * math.sin(w + k * 1.6 - j * 0.9))
            o.append(amp * 6.0 * math.sin(w + k * 0.7 + 1.5 - j * 0.9))
        s["oral"][k] = o
    for side in (-1, 1):
        fw = [8.0 + 4.0 * amp * math.sin(w + j * 0.8 + (1.3 if side > 0 else 0.0)) for j in range(4)]
        fw = [fw[0], fw[1] + 6.0, fw[2] + 12.0, fw[3] + 20.0]
        s["atk"][side] = hang_ps(side, fw, 3.0 + 2.0 * amp * math.sin(w + side))
    return s


def move(t, L=2.0):
    s = idle(t * 2.0, 4.0, 0.8)          # dos latidos por ciclo
    w = TAU * t / L
    s["root_pitch"] += 3.0      # poco: deriva de lado alrededor del faro y con mas la campana tapa el nucleo
    s["root_off"][1] += 0.08 * math.sin(w)
    s["trail0"] = 14.0 + 3.0 * math.sin(w - 1.0)
    s["trail1"] = 12.0 + 4.0 * math.sin(w - 2.0)
    for k in range(R.ORAL_COUNT):
        for j in range(3):
            s["oral"][k][2 * j] -= 10.0 + 4.0 * j
    for side in (-1, 1):
        fw = [-10.0, -14.0, -18.0, -20.0]
        fw = [f + 4.0 * math.sin(w + j * 0.9 + (1.0 if side > 0 else 0.0)) for j, f in enumerate(fw)]
        s["atk"][side] = hang_ps(side, fw, 4.0)
    return s


def attack(t):
    i0 = idle(0.0)
    raised = rest_state()
    raised.update({"root_pitch": -8.0, "root_off": [0.0, 0.3, -0.2], "bell_lean": -4.0, "contract": 0.7,
                   "bell_h": 0.95, "bell_v": 1.04})
    raised["thin"] = [[4.0, 0.0, -4.0, 0.0] for _ in range(R.THIN_COUNT)]
    raised["oral"] = [[-10.0, 0.0, -8.0, 0.0, -6.0, 0.0] for _ in range(R.ORAL_COUNT)]
    # Angulos sin "desenrollar": de colgar (p ~ 160) a levantado (p ~ -30) el camino pasa por delante (p = 90),
    # y del levantado al golpe pasa por encima de la campana.
    for side in (-1, 1):
        raised["atk"][side] = raised_ps(side)

    def slam(tt):
        st = rest_state()
        hold = clamp((tt - 1.0) / 1.4)
        st.update({"bell_lean": lerp(10.0, 5.0, hold), "contract": lerp(1.0, 0.1, smoothstep(0.0, 0.6, hold)),
                   "bell_h": lerp(0.93, 1.0, hold), "bell_v": lerp(1.05, 1.0, hold)})
        st["thin"] = [[lerp(14.0, 4.0, hold) + 2.0 * math.sin(tt * 5.0 + i), 3.0 * math.sin(tt * 4.0 + i * 0.7),
                       lerp(8.0, 2.0, hold), 4.0 * math.sin(tt * 4.0 + i * 0.7 - 1.0)] for i in range(R.THIN_COUNT)]
        st["oral"] = [[12.0 * (1.0 - hold), 0.0, 10.0 * (1.0 - hold), 0.0, 8.0, 3.0 * math.sin(tt * 3 + k)]
                      for k in range(R.ORAL_COUNT)]
        for side in (-1, 1):
            ps = [list(x) for x in slam_ps(side)]
            # se retuercen sobre la cubierta: solo la punta y poco (el impacto queda donde marca SlamTarget)
            ww = smoothstep(1.0, 1.2, tt)
            ps[3][1] += ww * 4.0 * math.sin((tt - 1.0) * 9.0 + side)
            ps[2][1] += ww * 1.5 * math.sin((tt - 1.0) * 7.0 + side)
            st["atk"][side] = ps
        return st

    # Dos pasos: se enroscan junto a la campana (curl) y suben por encima de la cubierta (elbow). Sin ellos los
    # tentaculos la atravesaban por debajo al levantarse (0,1-0,25 s, justo sobre SlamTarget) y al recogerse.
    curl = {sd: [[92.0, 6.0 * sd], [166.0, 3.0 * sd], [204.0, 0.0], [230.0, 0.0]] for sd in (-1, 1)}
    elbow = {sd: [[38.0, 10.0 * sd], [112.0, 4.0 * sd], [168.0, 0.0], [206.0, 0.0]] for sd in (-1, 1)}
    coil, fold = mix(i0, raised, 0.2), mix(i0, raised, 0.55)
    # Al recoger, primero se despegan de la cubierta hacia arriba y luego hacen el camino inverso
    lift, over, back = (mix(slam(2.4), idle(0.0), k) for k in (0.2, 0.5, 0.8))
    for side in (-1, 1):
        coil["atk"][side] = [list(x) for x in curl[side]]
        fold["atk"][side] = [list(x) for x in elbow[side]]
        lift["atk"][side] = [[p - dp, sa] for (p, sa), dp in zip(slam_ps(side), (45.0, 45.0, 25.0, 10.0))]
        over["atk"][side] = [list(x) for x in elbow[side]]
        back["atk"][side] = [list(x) for x in curl[side]]
    end = idle(0.0)
    keys = [(0.0, i0, ease_in_out), (0.24, coil, ease_in_out), (0.48, fold, ease_in_out), (0.8, raised, ease_in_out),
            (1.0, slam, ease_in), (2.4, slam, ease_in_out), (2.5, lift, ease_in_out), (2.6, over, ease_in_out),
            (2.7, back, ease_in_out), (3.0, end, ease_in_out)]   # la salida del Animator (90 % = 2,7 s) llega ya plegada
    return keyed(keys, t)


def clamp(x):
    return max(0.0, min(1.0, x))


def summon(t):
    i0 = idle(0.0)
    gather = rest_state()
    gather.update({"contract": 1.0, "bell_h": 0.9, "bell_v": 1.06, "root_pitch": -10.0, "root_off": [0.0, 0.4, -0.3]})
    gather["thin"] = [[-6.0, 0.0, -4.0, 0.0] for _ in range(R.THIN_COUNT)]
    gather["oral"] = [[-15.0, 0.0, -12.0, 0.0, -10.0, 0.0] for _ in range(R.ORAL_COUNT)]
    for side in (-1, 1):
        gather["atk"][side] = hang_ps(side, [0.0, -4.0, -6.0, -8.0], 8.0)
    spit = rest_state()
    spit.update({"contract": -0.4, "bell_h": 1.08, "bell_v": 0.94, "root_pitch": 8.0, "root_off": [0.0, 0.1, 0.3]})
    spit["thin"] = [[10.0, 0.0, 6.0, 0.0] for _ in range(R.THIN_COUNT)]
    spit["oral"] = [[30.0, 0.0, 22.0, 0.0, 16.0, 0.0] for _ in range(R.ORAL_COUNT)]
    for side in (-1, 1):
        spit["atk"][side] = hang_ps(side, [18.0, 26.0, 32.0, 38.0], 10.0)
    keys = [(0.0, i0, ease_in_out), (0.7, gather, ease_in_out), (1.0, spit, ease_out), (2.0, idle(0.0), ease_in_out)]
    return keyed(keys, t)


def hit(t):
    i0 = idle(0.0)
    jolt = mix(i0, rest_state(), 0.5)
    jolt.update({"root_pitch": -9.0, "root_off": [0.0, 0.05, -0.35], "bell_h": 1.07, "bell_v": 0.9, "contract": -0.3})
    jolt["thin"] = [[8.0, 0.0, 10.0, 0.0] for _ in range(R.THIN_COUNT)]
    jolt["oral"] = [[-12.0, 0.0, -14.0, 0.0, -16.0, 0.0] for _ in range(R.ORAL_COUNT)]
    for side in (-1, 1):
        jolt["atk"][side] = hang_ps(side, [-6.0, -10.0, -12.0, -14.0], 6.0)
    keys = [(0.0, i0, ease_out), (0.1, jolt, ease_out), (0.6, idle(0.0), ease_in_out)]
    return keyed(keys, t)


def stunned(t, L=2.4):
    s = idle(t * 4.0 / L, 4.0, 0.25)     # un latido debil por ciclo (encaja en bucle)
    w = TAU * t / L
    s["root_off"] = [0.0, -0.8 + 0.06 * math.sin(w), 0.0]
    s["root_roll"] = 5.0 * math.sin(w)
    s["root_pitch"] = 4.0 * math.sin(2.0 * w)
    s["contract"] = 0.25 + 0.1 * math.sin(w)
    s["bell_h"] = 1.03
    s["bell_v"] = 0.95
    for i in range(R.THIN_COUNT):
        s["thin"][i] = [-3.0 + 2.0 * math.sin(w + i), 2.0 * math.sin(w + i * 0.5), 1.5 * math.sin(w + i - 1), 0.0]
    for k in range(R.ORAL_COUNT):
        s["oral"][k] = [2.0 * math.sin(w + k), 0.0, 2.0 * math.sin(w + k - 1), 0.0, 3.0 * math.sin(w + k - 2), 0.0]
    for side in (-1, 1):
        s["atk"][side] = hang_ps(side, [3.0, 4.0, 4.0 + 2.0 * math.sin(w + side), 6.0], 2.0)
    return s


def phase_change(t):
    i0 = idle(0.0)
    shrink = rest_state()
    shrink.update({"contract": 1.0, "bell_h": 0.88, "bell_v": 1.05, "root_off": [0.0, 0.6, 0.0]})
    shrink["thin"] = [[-10.0, 0.0, -6.0, 0.0] for _ in range(R.THIN_COUNT)]
    for side in (-1, 1):
        shrink["atk"][side] = hang_ps(side, [-4.0, -4.0, -4.0, -4.0], 0.0)
    burst = rest_state()
    burst.update({"contract": -0.8, "bell_h": 1.12, "bell_v": 0.92, "root_off": [0.0, 1.6, 0.0], "root_pitch": -4.0})
    burst["thin"] = [[35.0, 0.0, 12.0, 0.0] for _ in range(R.THIN_COUNT)]
    burst["oral"] = [[0.0, 25.0 * (1 if k in (0, 1) else -1), 0.0, 10.0, 0.0, 0.0] for k in range(R.ORAL_COUNT)]
    for side in (-1, 1):
        burst["atk"][side] = [[96.0, 62.0 * side], [84.0, 58.0 * side], [60.0, 50.0 * side], [40.0, 40.0 * side]]
    settle = mix(burst, i0, 0.35)
    settle["root_off"] = [0.0, 1.3, 0.0]
    # Vuelven plegados junto a la campana (no por encima de la cubierta): ver attack()
    for side in (-1, 1):
        settle["atk"][side] = [[70.0, 20.0 * side], [130.0, 12.0 * side], [180.0, 6.0 * side], [215.0, 0.0]]
    tuck = mix(settle, idle(0.0), 0.5)
    for side in (-1, 1):
        tuck["atk"][side] = [[95.0, 8.0 * side], [166.0, 4.0 * side], [204.0, 0.0], [230.0, 0.0]]
    keys = [(0.0, i0, ease_in_out), (0.8, shrink, ease_in_out), (1.2, burst, ease_out), (1.6, settle, ease_in_out),
            (2.1, tuck, ease_in_out), (2.6, idle(0.0), ease_in_out)]
    return keyed(keys, t)


def die(t):
    i0 = idle(0.0)
    inflate = rest_state()
    inflate.update({"bell_h": 1.15, "bell_v": 1.08, "contract": -0.6, "root_off": [0.0, 0.3, 0.0]})
    inflate["thin"] = [[20.0, 0.0, 8.0, 0.0] for _ in range(R.THIN_COUNT)]
    for side in (-1, 1):
        inflate["atk"][side] = [[150.0, 48.0 * side], [160.0, 42.0 * side], [175.0, 34.0 * side], [190.0, 26.0 * side]]
    collapse = rest_state()
    collapse.update({"bell_h": 1.12, "bell_v": 0.7, "contract": -1.0, "root_off": [0.0, -0.5, 0.0], "root_roll": 10.0})
    collapse["thin"] = [[8.0, 0.0, 2.0, 0.0] for _ in range(R.THIN_COUNT)]
    for side in (-1, 1):
        collapse["atk"][side] = hang_ps(side, [-5.0, -8.0, -10.0, -10.0], 12.0)
    sunk = rest_state()
    sunk.update({"bell_h": 1.1, "bell_v": 0.72, "contract": -0.9, "root_off": [0.0, -4.5, 0.0], "root_roll": 25.0,
                 "root_pitch": 8.0, "trail0": -20.0, "trail1": -15.0})
    sunk["thin"] = [[25.0, 0.0, 10.0, 0.0] for _ in range(R.THIN_COUNT)]
    sunk["oral"] = [[10.0, 0.0, 10.0, 0.0, 10.0, 0.0] for _ in range(R.ORAL_COUNT)]
    for side in (-1, 1):
        sunk["atk"][side] = hang_ps(side, [-25.0, -30.0, -35.0, -40.0], 20.0)
    keys = [(0.0, i0, ease_in_out), (0.5, inflate, ease_out), (1.2, collapse, ease_in), (3.2, sunk, ease_out)]
    return keyed(keys, t)


def emerge(t):
    def tight(tt):
        st = rest_state()
        c = 0.85 + 0.15 * math.sin(TAU * tt / 1.4)
        st.update({"contract": c, "bell_h": 0.9, "bell_v": 1.08, "trail0": -0.0})
        st["thin"] = [[-12.0, 0.0, -6.0, 0.0] for _ in range(R.THIN_COUNT)]
        for side in (-1, 1):
            st["atk"][side] = hang_ps(side, [-2.0, -2.0, -2.0, -2.0], -2.0)
        return st
    opened = idle(0.0)
    flare = mix(opened, rest_state(), 0.3)
    flare.update({"contract": -0.35, "bell_h": 1.06, "bell_v": 0.95})
    flare["thin"] = [[16.0, 0.0, 6.0, 0.0] for _ in range(R.THIN_COUNT)]
    keys = [(0.0, tight, ease_in_out), (2.8, tight, ease_in_out), (3.3, flare, ease_out), (4.0, opened, ease_in_out)]
    return keyed(keys, t)


# ---------- Capa Fase2 (solo escala de Spikes y Core; Unity filtra el resto con una mascara) ----------

def fase1(t):
    s = rest_state()
    s["spikes"] = 0.0
    s["core"] = 1.0 + 0.03 * (1.0 - math.cos(TAU * t / 4.0))
    return s


def fase2(t):
    s = rest_state()
    s["spikes"] = 1.06 - 0.06 * math.cos(TAU * t / 0.8)
    s["core"] = 1.16 - 0.06 * math.cos(TAU * t / 0.8)
    return s


CLIPS = [
    ("MedusaMadre_Idle", 4.0, idle, True),
    ("MedusaMadre_Move", 2.0, move, True),
    ("MedusaMadre_Attack", 3.0, attack, False),
    ("MedusaMadre_Summon", 2.0, summon, False),
    ("MedusaMadre_Hit", 0.6, hit, False),
    ("MedusaMadre_Stunned", 2.4, stunned, True),
    ("MedusaMadre_PhaseChange", 2.6, phase_change, False),
    ("MedusaMadre_Die", 3.2, die, False),
    ("MedusaMadre_Emerge", 4.0, emerge, False),
    ("MedusaMadre_Fase1", 4.0, fase1, True),
    ("MedusaMadre_Fase2", 1.6, fase2, True),
]


# ---------- Estado -> huesos ----------

class Poser:
    def __init__(self, arm):
        self.arm = arm
        self.rest = {}
        for b in arm.data.bones:
            self.rest[b.name] = b.matrix_local.to_quaternion()
        self.defs = {d[0]: d for d in R.bone_defs()}

    def rest_dir(self, name):
        d = self.defs[name]
        return vnorm(vsub(d[2], d[1]))

    def bone_transforms(self, s):
        """dict hueso -> (cuaternion local, location local, escala)."""
        out = {}
        rel = {}
        loc = {}
        scl = {}
        Q = rotate_toward_q
        rel["Root"] = (Quaternion(U(UP).normalized(), math.radians(s["root_yaw"]))
                       @ Q(UP, FWD, s["root_pitch"]) @ Q(UP, RIGHT, s["root_roll"]))
        loc["Root"] = U(s["root_off"])
        rel["Bell"] = Q(UP, FWD, s["bell_lean"])
        scl["Bell"] = (s["bell_h"], s["bell_v"], s["bell_h"])
        scl["Spikes"] = (s["spikes"],) * 3
        scl["Core"] = (s["core"],) * 3
        c = s["contract"]
        for k in range(8):
            name = "Bell_Rim_%d" % k
            o = horiz(45.0 * k)
            rel[name] = Q(self.rest_dir(name), vmul(o, -1.0), 12.0 * c)
            loc[name] = U(vadd(vmul(o, -0.3 * c), (0.0, 0.2 * c, 0.0)))
        for i in range(R.THIN_COUNT):
            o = horiz(R.thin_theta(i))
            tg = horiz(R.thin_theta(i) + 90.0)
            out0, tan0, out1, tan1 = s["thin"][i]
            for name, oo, tt, tr in (("Tentacle_%02d" % i, out0, tan0, s["trail0"]),
                                     ("Tentacle_%02d_1" % i, out1, tan1, s["trail1"])):
                a = self.rest_dir(name)
                rel[name] = Q(a, BACK, tr) @ Q(a, tg, tt) @ Q(a, o, oo)
        for k in range(R.ORAL_COUNT):
            o = s["oral"][k]
            for j in range(3):
                name = "OralArm_%d" % k + ("" if j == 0 else "_%d" % j)
                a = self.rest_dir(name)
                rel[name] = Q(a, FWD, o[2 * j]) @ Q(a, RIGHT, o[2 * j + 1])
        for side, tag in ((-1, "L"), (1, "R")):
            names = ["Tentacle" + tag, "Tentacle%s_1" % tag, "Tentacle%s_2" % tag, "Tentacle%s_Tip" % tag]
            # Transporte paralelo a lo largo de la cadena: cada tramo solo se dobla respecto al anterior, sin torsion.
            # (Girar cada tramo por separado desde "abajo" retorcia los vecinos y estrangulaba la malla en los codos.)
            prev, prev_dir = Quaternion(), None
            for j, name in enumerate(names):
                p, sa = s["atk"][side][j]
                d = dir_from_ps(p, sa)
                if prev_dir is None:
                    W = from_to_q(dir_from_ps(p, 0.0), d) @ Q((0.0, -1.0, 0.0), FWD, 180.0 - p)
                else:
                    W = from_to_q(prev_dir, d) @ prev
                rel[name] = prev.inverted() @ W
                prev, prev_dir = W, d
        for name, rq in self.rest.items():
            q = rel.get(name, Quaternion())
            local_q = rq.inverted() @ q @ rq
            d = loc.get(name)
            local_l = (rq.inverted() @ d) if d is not None else Vector((0.0, 0.0, 0.0))
            out[name] = (local_q, local_l, scl.get(name, (1.0, 1.0, 1.0)))
        return out

    def apply(self, s):
        for name, (q, l, sc) in self.bone_transforms(s).items():
            pb = self.arm.pose.bones[name]
            pb.rotation_quaternion = q
            pb.location = l
            pb.scale = sc


def _channelbag(action, arm):
    """fcurves de la accion para el armature (acciones con ranuras de Blender 4.4+ o API antigua)."""
    if hasattr(action, "slots") and hasattr(action, "layers"):
        slot = action.slots.new(id_type='OBJECT', name=arm.name)
        layer = action.layers.new("Layer")
        strip = layer.strips.new(type='KEYFRAME')
        return strip.channelbag(slot, ensure=True).fcurves, slot
    return action.fcurves, None


def bake_actions(bpy, arm, poser, clips=CLIPS, step=1):
    import bpy as _bpy
    lin = _bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    if arm.animation_data is None:
        arm.animation_data_create()
    made = []
    for (name, length, fn, loop) in clips:
        old = bpy.data.actions.get(name)
        if old is not None:
            bpy.data.actions.remove(old)
        action = bpy.data.actions.new(name)
        action.use_fake_user = True
        fcurves, slot = _channelbag(action, arm)
        n = int(round(length * FPS))
        frames = list(range(0, n + 1, step))
        if frames[-1] != n:
            frames.append(n)
        series = {}
        prev_q = {}
        for f in frames:
            t = f / FPS
            st = fn(t)
            if loop and f == n:
                st = fn(0.0)          # bucle exacto
            for bname, (q, l, sc) in poser.bone_transforms(st).items():
                pq = prev_q.get(bname)
                if pq is not None and pq.dot(q) < 0.0:
                    q = -q
                prev_q[bname] = q
                ser = series.setdefault(bname, ([], [], []))
                ser[0].append((f, (q.w, q.x, q.y, q.z)))
                ser[1].append((f, tuple(l)))
                ser[2].append((f, tuple(sc)))
        for bname, (qs, ls, ss) in series.items():
            for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3), ("scale", ss, 3)):
                for idx in range(count):
                    fc = fcurves.new('pose.bones["%s"].%s' % (bname, path), index=idx, group_name=bname) \
                        if slot is not None else fcurves.new('pose.bones["%s"].%s' % (bname, path), index=idx, action_group=bname)
                    fc.keyframe_points.add(len(data))
                    co = []
                    for (f, v) in data:
                        co += [float(f), float(v[idx])]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [lin] * len(data))
                    fc.update()
        action.use_frame_range = True
        action.frame_start = 0
        action.frame_end = n
        try:
            action.use_cyclic = loop
        except AttributeError:
            pass
        made.append((name, n, slot))
    return made
