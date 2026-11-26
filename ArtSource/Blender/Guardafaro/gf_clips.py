# Faro a la Deriva - Guardafaro (Blender). Los clips: cada uno es una funcion (t, poser) -> pose (ver gf_anim.py).
#
# Duraciones iguales a las del placeholder (el controller conserva umbrales y velocidades):
#   Idle 2,0 bucle | Walk 0,9 bucle (2 m/s) | Run 0,55 bucle (5 m/s) | Jump 0,35 | Fall 0,6 bucle | Swim 1,1 bucle
#   (2 m/s) | SwimIdle 2,2 bucle | Attack 0,5 (impacto al 45 %, 0,225 s)
# Nuevos: Row 1,1 bucle (remar) | RowIdle 3,0 bucle | Sit 3,0 bucle (pasajero) | Helm 2,4 bucle (timon).
# Angulos: pierna X + = atras; rodilla X + = dobla; codo X - = dobla; pie X + = punta abajo.

import math
from gf_util import loop, keys, lin, euler, smoothstep
import gf_rig as R

TAU = 2.0 * math.pi
H = R.HIP_Y


def feet(p):
    """Anade los pies para que la suela tenga la inclinacion pedida en el mundo (clave _foot_L/_foot_R)."""
    for tag in ("L", "R"):
        want = p.pop("_foot_" + tag, None)
        if want is not None:
            lean = p.get("Hips", (0, 0, 0))[0]
            p["Foot_" + tag] = (want - lean - p["Leg_" + tag][0] - p["Shin_" + tag][0], 0.0, -p["Leg_" + tag][2])
    return p


# ---------- Suelo ----------

def idle(t, ps):
    n = 2.0
    b = loop(t, n, 0.0, 1.0)
    return feet({
        "ground": True,
        "Torso": (2.0 * b, 0, 0),
        "Head": (-3.0 * b, loop(t, n, 0, 5, 0, -5), 0),
        "Arm_L": (2 + 3 * b, 0, -7 - 2 * b), "Forearm_L": (-12 - 3 * b, 0, 0),
        "Arm_R": (2 + 3 * b, 0, 7 + 2 * b), "Forearm_R": (-12 - 3 * b, 0, 0),
        "off": {"Arm_L": (0, 0.008 * b, 0), "Arm_R": (0, 0.008 * b, 0)},
        "Leg_L": (-4 - 1.5 * b, -8, -3), "Shin_L": (7 + 3 * b, 0, 0), "_foot_L": 0,
        "Leg_R": (-4 - 1.5 * b, 8, 3), "Shin_R": (7 + 3 * b, 0, 0), "_foot_R": 0,
        "Coat_FL": (-1.0 * b, 0, -0.8 * b), "Coat_FR": (-1.0 * b, 0, 0.8 * b),
        "Coat_BL": (1.0 * b, 0, -0.8 * b), "Coat_BR": (1.0 * b, 0, 0.8 * b),
    })


WALK_LEG = (28, 14, -10, -27, -28, -15, 0, 15)
WALK_SHIN = (20, 52, 46, 16, 4, 14, 8, 8)
WALK_FOOT = (34, 38, 18, -6, -14, 0, 0, 6)


def walk(t, ps):
    n = 0.9
    h = n / 2
    return feet({
        "ground": True,
        "Hips": (0, loop(t, n, 5, 0, -5, 0), loop(t, n, 0, -2.5, 0, 2.5)),
        "Torso": (5, loop(t, n, -11, 0, 11, 0), loop(t, n, 0, 3, 0, -3)),
        "Head": (-4, loop(t, n, 6, 0, -6, 0), 0),
        "Leg_L": (loop(t, n, *WALK_LEG), 0, -2), "Shin_L": (loop(t, n, *WALK_SHIN), 0, 0), "_foot_L": loop(t, n, *WALK_FOOT),
        "Leg_R": (loop(t + h, n, *WALK_LEG), 0, 2), "Shin_R": (loop(t + h, n, *WALK_SHIN), 0, 0), "_foot_R": loop(t + h, n, *WALK_FOOT),
        "Arm_L": (loop(t, n, -26, 0, 24, 0), 0, -8), "Forearm_L": (loop(t, n, -34, -22, -12, -20), 0, 0),
        "Arm_R": (loop(t, n, 24, 0, -26, 0), 0, 8), "Forearm_R": (loop(t, n, -12, -20, -34, -22), 0, 0),
        "wind": 3.0 + 2.0 * math.sin(TAU * 2 * t / n),
    })


RUN_LEG = (48, 36, 2, -42, -52, -36, -4, 30)
RUN_SHIN = (18, 78, 106, 78, 28, 26, 32, 26)
RUN_FOOT = (58, 72, 55, 18, -8, 2, 0, 18)


def run(t, ps, raw=False):
    n = 0.55
    h = n / 2
    p = feet({
        "Hips": (6, loop(t, n, 8, 0, -8, 0), 0),
        "Torso": (12, loop(t, n, -18, 0, 18, 0), 0),
        "Head": (-13, loop(t, n, 10, 0, -10, 0), 0),
        "Leg_L": (loop(t, n, *RUN_LEG) - 4, 0, -2), "Shin_L": (loop(t, n, *RUN_SHIN), 0, 0), "_foot_L": loop(t, n, *RUN_FOOT),
        "Leg_R": (loop(t + h, n, *RUN_LEG) - 4, 0, 2), "Shin_R": (loop(t + h, n, *RUN_SHIN), 0, 0), "_foot_R": loop(t + h, n, *RUN_FOOT),
        "Arm_L": (loop(t, n, -52, 0, 46, 0), 0, -12), "Forearm_L": (loop(t, n, -92, -82, -66, -80), 0, 0),
        "Arm_R": (loop(t, n, 46, 0, -52, 0), 0, 12), "Forearm_R": (loop(t, n, -66, -80, -92, -82), 0, 0),
        "wind": 10.0 + 4.0 * math.sin(TAU * 2 * t / n + 1.0),
    })
    if raw:
        return p

    def ground_y(tt):
        q = {b: euler(*run(tt, ps, True).get(b, (0, 0, 0))) for b in ps.order}
        from mathutils import Vector
        return H - ps.lowest(q, Vector((0, H, 0)))
    # Fase de vuelo con las piernas abiertas; apoyo con la pierna debajo del cuerpo
    base = ground_y(n * 0.25)
    y = max(ground_y(t), base + 0.015 * (1.0 + math.cos(TAU * 2 * t / n)))
    p["hips"] = (0, y, 0)
    return p


# ---------- Aire ----------

def jump(t, ps):
    g = 1.0 - smoothstep(0.06, 0.13, t)           # agachado hasta despegar
    leg_l = keys(t, 0, -46, 0.12, 8, 0.35, -28)
    leg_r = keys(t, 0, -46, 0.12, -4, 0.35, 12)
    p = feet({
        "Hips": (keys(t, 0, 14, 0.12, -2, 0.35, 0), 0, 0),
        "Torso": (keys(t, 0, 18, 0.12, -6, 0.35, 0), 0, 0),
        "Head": (keys(t, 0, -14, 0.12, -10, 0.35, -6), 0, 0),
        "Arm_L": (keys(t, 0, 38, 0.12, -150, 0.35, -130), 0, keys(t, 0, -10, 0.35, -24)),
        "Arm_R": (keys(t, 0, 38, 0.12, -150, 0.35, -130), 0, keys(t, 0, 10, 0.35, 24)),
        "Forearm_L": (keys(t, 0, -30, 0.12, -14, 0.35, -28), 0, 0),
        "Forearm_R": (keys(t, 0, -30, 0.12, -14, 0.35, -28), 0, 0),
        "Leg_L": (leg_l, 0, -3), "Leg_R": (leg_r, 0, 3),
        "Shin_L": (keys(t, 0, 78, 0.12, 6, 0.35, 48), 0, 0), "Shin_R": (keys(t, 0, 78, 0.12, 8, 0.35, 30), 0, 0),
        "_foot_L": keys(t, 0, 0, 0.12, 45, 0.35, 35), "_foot_R": keys(t, 0, 0, 0.12, 45, 0.35, 45),
        "wind": keys(t, 0, 0, 0.12, 4, 0.35, 12),
    })
    q = {b: euler(*p.get(b, (0, 0, 0))) for b in ps.order}
    from mathutils import Vector
    gy = H - ps.lowest(q, Vector((0, H, 0)))
    p["hips"] = (0, g * gy + (1 - g) * keys(t, 0, H, 0.12, H + 0.05, 0.35, H + 0.02), 0)
    return p


def fall(t, ps):
    n = 0.6
    f = loop(t, n, 0, 1)
    return feet({
        "Torso": (-4 + 2 * f, 0, 0), "Head": (9, 0, 0),
        "Arm_L": (-20 - 10 * f, 0, -72 - 14 * f), "Arm_R": (-20 - 10 * f, 0, 72 + 14 * f),
        "Forearm_L": (-22 + 10 * f, 0, 0), "Forearm_R": (-22 + 10 * f, 0, 0),
        "Leg_L": (-30 + 8 * f, 0, -6), "Leg_R": (8 + 8 * f, 0, 6),
        "Shin_L": (52 - 8 * f, 0, 0), "Shin_R": (34 + 6 * f, 0, 0),
        "_foot_L": 30, "_foot_R": 45,
        # El aire abre el faldon
        "Coat_FL": (-26 - 6 * f, 0, -12 - 3 * f), "Coat_FR": (-20 - 6 * f, 0, 12 + 3 * f),
        "Coat_BL": (22 + 6 * f, 0, -12 - 3 * f), "Coat_BR": (26 + 6 * f, 0, 12 + 3 * f),
    })


# ---------- Agua (linea de agua a 1,3 m: PlayerConfig.swimFloatDepth) ----------

def swim(t, ps):
    n = 1.1
    k1, k2 = loop(t, n, 0, 1, 0, 1, 0, 1), loop(t, n, 1, 0, 1, 0, 1, 0)
    return {
        "hips": (0, loop(t, n, 1.14, 1.11, 1.14, 1.11), -0.2),
        "Hips": (loop(t, n, 55, 52, 55, 52), 0, 0),
        "Torso": (-5, loop(t, n, 0, 12, 0, -12), 0),
        "Head": (-45, loop(t, n, 0, -10, 0, 10), 0),
        "Arm_R": (lin(t, 0, -145, 0.3 * n, -55, 0.55 * n, 35, 0.78 * n, 125, n, 215), 0,
                  keys(t, 0, 10, 0.3 * n, 6, 0.55 * n, 12, 0.78 * n, 35, n, 10)),
        "Arm_L": (lin(t, 0, 17, 0.05 * n, 35, 0.28 * n, 125, 0.5 * n, 215, 0.8 * n, 305, n, 377), 0,
                  keys(t, 0, -8, 0.05 * n, -12, 0.28 * n, -35, 0.5 * n, -10, 0.8 * n, -6, n, -8)),
        "Forearm_R": (loop(t, n, -8, -34, -20, -12, -30, -44, -26, -12), 0, 0),
        "Forearm_L": (loop(t + n / 2, n, -8, -34, -20, -12, -30, -44, -26, -12), 0, 0),
        "Leg_L": (30 - 36 * k1, 0, -4), "Leg_R": (30 - 36 * k2, 0, 4),
        "Shin_L": (6 + 22 * k2, 0, 0), "Shin_R": (6 + 22 * k1, 0, 0),
        "Foot_L": (45, 0, 0), "Foot_R": (45, 0, 0),
        "wind": 5.0 + 3.0 * math.sin(TAU * t / n),
    }


def swim_idle(t, ps):
    n = 2.2
    a, b = loop(t, n, 0, 1, 0, 1), loop(t, n, 1, 0, 1, 0)
    return {
        "hips": (0, loop(t, n, 0.96, 0.92), -0.05),
        "Hips": (loop(t, n, 15, 12), 0, 0),
        "Torso": (0, loop(t, n, 0, 5, 0, -5), 0),
        "Head": (-12, loop(t, n, 0, 15, 0, -15), 0),
        "Arm_R": (-35 - 10 * a, loop(t, n, 20, -20, 20, -20), 55 - 25 * a),
        "Arm_L": (-35 - 10 * a, loop(t, n, -20, 20, -20, 20), -55 + 25 * a),
        "Forearm_R": (-20 - 16 * a, 0, 0), "Forearm_L": (-20 - 16 * a, 0, 0),
        "Leg_L": (20 - 50 * a, 0, -6), "Leg_R": (20 - 50 * b, 0, 6),
        "Shin_L": (22 + 38 * a, 0, 0), "Shin_R": (22 + 38 * b, 0, 0),
        "Foot_L": (30, 0, 0), "Foot_R": (30, 0, 0),
        # El faldon flota un poco abierto
        "Coat_FL": (-14 - 10 * a, 0, -10), "Coat_FR": (-14 - 10 * b, 0, 10),
        "Coat_BL": (14 + 6 * b, 0, -10), "Coat_BR": (14 + 6 * a, 0, 10),
    }


# ---------- Golpe (capa UpperBody: solo se usan torso, cabeza y brazos) ----------

def attack(t, ps):
    n, a, hit, f = 0.5, 0.16, 0.225, 0.30
    idle0 = idle(0.0, ps)
    p = dict(idle0)
    p.pop("off", None)
    p["Torso"] = (keys(t, 0, 0, a, -12, hit, 20, f, 26, n, 0), keys(t, 0, 0, a, 24, hit, -15, f, -22, n, 0), 0)
    p["Head"] = (keys(t, 0, 0, a, 6, hit, -10, f, -13, n, 0), keys(t, 0, 0, a, -16, hit, 10, f, 15, n, 0), 0)
    p["Arm_R"] = (keys(t, 0, 2, a, -128, hit, -40, f, -18, n, 2), 0, keys(t, 0, 7, a, 30, hit, -10, f, -12, n, 7))
    p["Forearm_R"] = (keys(t, 0, -12, a, -66, hit, -10, f, -8, n, -12), 0, 0)
    p["Arm_L"] = (keys(t, 0, 2, a, -46, hit, 18, f, 26, n, 2), 0, keys(t, 0, -7, a, -32, hit, -16, f, -14, n, -7))
    p["Forearm_L"] = (keys(t, 0, -12, a, -52, hit, -34, f, -26, n, -12), 0, 0)
    return p


# ---------- Asientos (bote: pies en Asiento_*; banco a 0,24 m sobre ese punto) ----------

SEAT_Y = 0.355


def _seated(leg, shin, spread, foot):
    return {
        "hips": (0, SEAT_Y, -0.02),
        "Leg_L": (leg, 0, -spread), "Leg_R": (leg, 0, spread),
        "Shin_L": (shin, 0, 0), "Shin_R": (shin, 0, 0), "_foot_L": foot, "_foot_R": foot,
        # Faldon: delante sobre los muslos, detras recogido sobre el banco
        "Coat_FL": (leg + 4, -4, -spread), "Coat_FR": (leg + 4, 4, spread),
        "Coat_BL": (62, 0, -6), "Coat_BR": (62, 0, 6),
        "scale": {"Coat_FL": (0.9, 0.82, 0.55), "Coat_FR": (0.9, 0.82, 0.55), "Coat_BL": (1, 0.50, 1), "Coat_BR": (1, 0.50, 1)},
    }


def row(t, ps):
    # Fase como RowBoatVisual: en 1/4 la pala va adelante y las manos atras; la palada (pala en el agua) es de 1/4 a 3/4
    n = 1.1
    ph = TAU * t / n
    s, c = math.sin(ph), math.cos(ph)
    p = _seated(-97, 56, 5, 0)
    p["Torso"] = (9 - 13 * s, 0, 0)
    p["Head"] = (-8 + 9 * s, 0, 0)
    for tag, sx in (("L", -1), ("R", 1)):
        p.setdefault("hands", {})[tag] = ((sx * 0.56, 0.545 - 0.035 * c, 0.07 - 0.13 * s), (sx * 0.8, -0.2, -0.6))
    p["Shin_L"] = p["Shin_R"] = (56 + 4 * s, 0, 0)
    return feet(p)


def row_idle(t, ps):
    n = 3.0
    b = loop(t, n, 0, 1)
    p = _seated(-97, 56, 5, 0)
    p["Torso"] = (7 + 2.5 * b, 0, 0)
    p["Head"] = (-6 - 2 * b, loop(t, n, 0, 12, 0, -12), 0)
    p["hands"] = {tag: ((sx * 0.56, 0.545 + 0.006 * b, 0.06), (sx * 0.8, -0.2, -0.6)) for tag, sx in (("L", -1), ("R", 1))}
    return feet(p)


def sit(t, ps):
    n = 3.0
    b = loop(t, n, 0, 1)
    p = _seated(-106, 100, 7, 0)
    p["Torso"] = (6 + 2.5 * b, loop(t, n, 0, 4, 0, -4), 0)
    p["Head"] = (-5 - 2 * b, loop(t, n, 0, 22, 0, -22), 0)
    p["hands"] = {tag: ((sx * 0.175, 0.625, 0.345), (sx * 0.9, -0.1, -0.5)) for tag, sx in (("L", -1), ("R", 1))}
    return feet(p)


# ---------- Timon (PuntoTimonel: rueda de 0,45 m de radio a 0,65 m delante y 1,15 m de alto) ----------

def helm(t, ps):
    n = 2.4
    b, w = loop(t, n, 0, 1), loop(t, n, 0, 1, 0, -1)
    a = math.radians(24.0)
    d = math.radians(6.0) * w          # pequeno vaiven de la rueda
    p = {
        "ground": True,
        "Hips": (2, 0, 0),
        "Torso": (9 + 1.5 * b, 3 * w, -2 * w), "Head": (-8, -3 * w, 0),
        "Leg_L": (-16, -6, -5), "Shin_L": (14, 0, 0), "_foot_L": 0,
        "Leg_R": (8, 8, 5), "Shin_R": (8, 0, 0), "_foot_R": 0,
        "hands": {},
    }
    for tag, ang, sx in (("L", math.pi - a + d, -1), ("R", a + d, 1)):
        p["hands"][tag] = ((0.44 * math.cos(ang), 1.15 + 0.44 * math.sin(ang), 0.60), (sx * 0.8, -0.8, -0.1))
    return feet(p)


CLIPS = [
    ("Idle", 2.0, idle, True), ("Walk", 0.9, walk, True), ("Run", 0.55, run, True), ("Jump", 0.35, jump, False),
    ("Fall", 0.6, fall, True), ("Swim", 1.1, swim, True), ("SwimIdle", 2.2, swim_idle, True), ("Attack", 0.5, attack, False),
    ("Row", 1.1, row, True), ("RowIdle", 3.0, row_idle, True), ("Sit", 3.0, sit, True), ("Helm", 2.4, helm, True),
]
