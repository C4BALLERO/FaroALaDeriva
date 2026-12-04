# Faro a la Deriva - F4-06. Ahogado: modelo, rig y clips con Blender (reproducible).
# Ficha: docs/design/characters/Ahogado.md. Kit comun: ArtSource/Blender/PersonajesZona2/z2kit.py.
#
# Uso (desde la raiz del repositorio; unos segundos):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/Ahogado/build_ahogado.py -- [--preview=<png>]
# Genera:
#   ArtSource/Blender/Ahogado/Ahogado.blend y ahogado_informe.json (tris, huesos, clips)
#   Assets/_Game/Art/Characters/Ahogado/Ahogado.fbx (+Y arriba, +Z adelante, 1 u = 1 m)
# Despues, en Unity: ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs (entrada "Ahogado").
#
# Forma (style.md 3.3): 2,3 m, cuadrado y encorvado, hombros muy anchos con joroba, cabeza baja por delante de los
# hombros, brazos que llegan casi al suelo con manos de tres dedos, una cadena con lastre en la mano derecha (rompe la
# simetria) y algas colgando (deshilachadas). Nucleo: una grieta en el pecho (cian, el material lo pone a HDR 1,6) y
# dos ojos pequenos. Pivote a los pies, mira a +Z.
# Clip Emerge: sube desde 2,2 m bajo el agua hasta quedar de pie (la IA lo pone al aparecer).
# Angulos (euler de Unity, grados, lado derecho; el izquierdo es espejo): X - = brazo o muslo hacia delante,
# X + = espalda hacia delante, Z + = brazo hacia fuera.
#
# Rubber Hose (RH-06, docs/Dirección Rubber Hose.md): ojos ovalados con UV de ojo de dibujo (_ECO_EYE: anillo de tinta
# y pupila en cuna), brazos y piernas en arco de manguera con pesos de transicion ancha en codo y rodilla
# (z2kit.arc / hose_w), guantes de tres dedos gordos con punta redonda y puno abombado, y squash/stretch con volumen
# constante en Root (pivote en los pies: el cuerpo se aplasta contra el suelo) para anticipar y recuperar. Duraciones y
# tiempos de impacto sin cambios (el golpe del ataque sigue en 0,78 s); huesos y pivotes tampoco cambian.

import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "PersonajesZona2"))
import z2kit as K                                     # noqa: E402
from z2kit import keys, wave, math, sq                 # noqa: E402

TAG = "Ahogado"
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
FBX = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", TAG, TAG + ".fbx")

CORE = (1.0, 0.0, 0.0)
BODY = (0.0, 0.0, 0.0)

HIP, KNEE, ANKLE = (0.26, 0.95, -0.05), (0.29, 0.52, 0.02), (0.29, 0.14, 0.04)
SHOULDER, ELBOW, WRIST = (0.60, 1.94, 0.06), (0.76, 1.26, 0.20), (0.80, 0.64, 0.30)
SPINE = [(0.0, 0.95, -0.05), (0.0, 1.20, -0.02), (0.0, 1.60, 0.06), (0.0, 1.92, 0.28)]
CHAIN = [(0.84, 0.58, 0.30), (0.87, 0.36, 0.30), (0.89, 0.14, 0.30)]


def side(p, sx):
    return (sx * p[0], p[1], p[2])


BONES = [
    ("Root", (0.0, 0.0, 0.0), None),
    ("Hips", SPINE[0], "Root"),
    ("Spine", SPINE[1], "Hips"),
    ("Chest", SPINE[2], "Spine"),
    ("Neck", SPINE[3], "Chest"),
    ("Head", (0.0, 1.98, 0.42), "Neck"),
]
for _sx, _t in ((-1.0, "L"), (1.0, "R")):
    BONES += [
        ("Leg_" + _t, side(HIP, _sx), "Hips"),
        ("Shin_" + _t, side(KNEE, _sx), "Leg_" + _t),
        ("Foot_" + _t, side(ANKLE, _sx), "Shin_" + _t),
        ("Arm_" + _t, side(SHOULDER, _sx), "Chest"),
        ("Forearm_" + _t, side(ELBOW, _sx), "Arm_" + _t),
        ("Hand_" + _t, side(WRIST, _sx), "Forearm_" + _t),
    ]
BONES += [("Chain1", CHAIN[0], "Hand_R"), ("Chain2", CHAIN[1], "Chain1"), ("Chain3", CHAIN[2], "Chain2")]
MIRRORED = ["Leg", "Shin", "Foot", "Arm", "Forearm", "Hand"]


def fill(mb):
    sw = K.chain_w(SPINE, ["Hips", "Spine", "Chest", "Neck"])
    # Tronco: pelvis, pecho (una sola masa, sin costuras de fresnel por dentro) y joroba de hombros (superelipsoides: masa cuadrada)
    mb.ellip((0.0, 0.98, -0.03), (0.40, 0.22, 0.30), 12, 7, BODY, {"Hips": 1.0}, e=0.8)
    mb.ellip((0.0, 1.52, 0.05), (0.56, 0.54, 0.42), 16, 12, BODY, sw, e=0.65, lumpy=0.04, seed=2)
    mb.ellip((0.0, 1.96, -0.04), (0.64, 0.32, 0.40), 16, 8, BODY, {"Chest": 1.0}, e=0.7, lumpy=0.05, seed=4)
    # Percebes en la joroba
    for x, z in ((-0.35, -0.10), (-0.12, -0.25), (0.18, -0.05), (0.40, -0.22), (0.05, 0.10)):
        b = (x, 2.17, z)
        mb.cone(b, (x * 1.15, 2.33, z - 0.04), 0.05, 4, BODY, {"Chest": 1.0}, attr_tip=(0.0, 0.5, 0.0))
    # Grieta del pecho (nucleo), algo descentrada
    mb.ellip((0.10, 1.66, 0.43), (0.10, 0.13, 0.06), 10, 7, CORE, {"Chest": 1.0}, rot_e=(0.0, 0.0, 12.0))
    # Cabeza baja y adelantada, mandibula colgante y ojos
    mb.ellip((0.0, 1.98, 0.46), (0.17, 0.17, 0.17), 12, 8, BODY, {"Head": 1.0}, lumpy=0.06, seed=5)
    mb.ellip((0.0, 1.86, 0.50), (0.14, 0.07, 0.13), 10, 5, BODY, {"Head": 1.0})
    # Ojos ovalados de dibujo (RH-06), con UV de ojo para la pupila en cuna
    for sx in (-1.0, 1.0):
        mb.ellip((sx * 0.075, 2.03, 0.60), (0.042, 0.055, 0.028), 10, 7, CORE, {"Head": 1.0}, eye_uv=True)
    for sx, t in ((-1.0, "L"), (1.0, "R")):
        # Piernas cortas y gruesas
        hp, kn, an = side(HIP, sx), side(KNEE, sx), side(ANKLE, sx)
        lw = K.hose_w([hp, kn, an], ["Leg_" + t, "Shin_" + t, "Foot_" + t], [0.18, 0.08])
        lp = K.arc(hp, (sx * 0.30, 0.54, 0.05), an, 7)
        mb.tube(lp, [K.lerp(0.17, 0.12, k / 6.0) for k in range(7)], 9, BODY, lw)
        mb.ellip((sx * 0.29, 0.08, 0.10), (0.15, 0.08, 0.22), 10, 5, BODY, {"Foot_" + t: 1.0}, e=0.8)
        # Brazos largos en arco de manguera (sin codo: curva hacia fuera) y guantes de tres dedos (RH-06)
        sh, el, wr = side(SHOULDER, sx), side(ELBOW, sx), side(WRIST, sx)
        aw = K.hose_w([sh, el, wr], ["Arm_" + t, "Forearm_" + t, "Hand_" + t], [0.34, 0.10])
        path = K.arc(sh, (sx * 0.84, 1.28, 0.20), wr, 9)
        mb.tube(path, [K.lerp(0.18, 0.125, k / 8.0) for k in range(9)], 10, BODY, aw)
        # puno del guante: rodete abombado en la muneca
        mb.ellip((sx * 0.81, 0.62, 0.31), (0.165, 0.055, 0.15), 12, 5, BODY, {"Hand_" + t: 1.0})
        hc = (sx * 0.82, 0.48, 0.33)
        mb.ellip(hc, (0.15, 0.16, 0.13), 10, 6, BODY, {"Hand_" + t: 1.0}, e=0.85)
        for dx, dz in ((0.035, 0.085), (0.0, 0.0), (-0.04, -0.08)):
            f0 = (hc[0] + sx * dx, 0.40, hc[2] + dz)
            mb.finger([f0, (f0[0] + sx * 0.015, 0.32, f0[2] + 0.045), (f0[0], 0.26, f0[2] + 0.075)], 0.058, 7, BODY,
                      {"Hand_" + t: 1.0})
        # Algas colgando de los hombros, los antebrazos y la barbilla
        for x0, y0, z0, h in ((0.45, 2.17, 0.02, 0.55), (0.62, 2.05, 0.14, 0.42), (0.22, 2.24, -0.18, 0.6)):
            a = (sx * x0, y0, z0)
            mb.tube([a, (a[0] + sx * 0.05, y0 - h * 0.5, z0 + 0.05), (a[0] + sx * 0.02, y0 - h, z0 + 0.02)],
                    [0.04, 0.03, 0.0], 3, lambda j, k: (0.0, 0.4 + 0.3 * j, 0.0), {"Chest": 1.0}, cap0=False)
        a = (sx * 0.78, 1.10, 0.30)
        mb.tube([a, (a[0], 0.95, 0.36), (a[0] - sx * 0.02, 0.78, 0.34)], [0.03, 0.022, 0.0], 3,
                lambda j, k: (0.0, 0.5 + 0.25 * j, 0.0), {"Forearm_" + t: 1.0}, cap0=False)
        a = (sx * 0.08, 1.84, 0.56)
        mb.tube([a, (sx * 0.09, 1.72, 0.60), (sx * 0.06, 1.60, 0.57)], [0.03, 0.02, 0.0], 3,
                lambda j, k: (0.0, 0.5 + 0.25 * j, 0.0), {"Head": 1.0}, cap0=False)
    # Cadena con lastre en la mano derecha
    cw = K.chain_w(CHAIN, ["Chain1", "Chain2", "Chain3"])
    for k, y in enumerate((0.55, 0.46, 0.37, 0.28, 0.19)):
        c = (0.86 + 0.007 * k, y, 0.30)
        pts = []
        for i in range(8):
            a = K.TAU * i / 8
            u, v = 0.032 * math.cos(a), 0.05 * math.sin(a)
            pts.append((c[0] + u, c[1] + v, c[2]) if k % 2 == 0 else (c[0], c[1] + v, c[2] + u))
        mb.tube(pts, [0.016] * 8, 4, BODY, cw, closed=True)
    mb.ellip((0.90, 0.08, 0.30), (0.09, 0.08, 0.09), 8, 6, BODY, {"Chain3": 1.0}, e=0.7)


# ---------- clips ----------

def legs(l_leg, l_shin, r_leg, r_shin):
    return {"Leg_L": (l_leg, 0.0, 0.0), "Shin_L": (l_shin, 0.0, 0.0), "Foot_L": (-0.5 * (l_leg + l_shin), 0.0, 0.0),
            "Leg_R": (r_leg, 0.0, 0.0), "Shin_R": (r_shin, 0.0, 0.0), "Foot_R": (-0.5 * (r_leg + r_shin), 0.0, 0.0)}


def emerge(t):
    p = {
        "Spine": (keys(t, 0, 35, 1.4, 35, 2.0, 10, 2.4, 0), 0.0, 0.0),
        "Head": (keys(t, 0, -30, 1.2, -30, 2.0, -5, 2.4, 0), 0.0, 0.0),
        "Arm_R": (keys(t, 0, -170, 0.6, -170, 1.0, -95, 1.5, -60, 2.0, -15, 2.4, 0), 0.0, keys(t, 0, 10, 1.0, 0, 2.4, 0)),
        "Forearm_R": (keys(t, 0, -10, 1.0, -30, 1.5, -10, 2.4, 0), 0.0, 0.0),
        "Arm_L": (keys(t, 0, -20, 0.8, -160, 1.3, -100, 1.8, -50, 2.4, 0), 0.0, keys(t, 0, -10, 1.3, 0, 2.4, 0)),
        "Forearm_L": (keys(t, 0, 0, 1.3, -30, 1.8, -10, 2.4, 0), 0.0, 0.0),
        "Chain1": (keys(t, 0, 20, 1.0, -40, 1.5, 25, 2.0, -10, 2.4, 0), 0.0, 0.0),
        "Chain2": (keys(t, 0, 10, 1.1, -30, 1.6, 20, 2.1, -6, 2.4, 0), 0.0, 0.0),
        "off": {"Root": (0.0, keys(t, 0, -2.2, 0.5, -1.6, 1.1, -0.7, 1.6, -0.15, 2.0, 0.0), 0.0)},
        # se estira al terminar de salir, se asienta aplastandose y recupera (RH-06)
        "scale": {"Root": sq(keys(t, 0, 1, 1.6, 1, 2.0, 1.06, 2.16, 0.93, 2.3, 1.02, 2.4, 1))},
    }
    lg = keys(t, 0, -60, 1.6, -60, 2.2, 0)
    sh = keys(t, 0, 80, 1.6, 80, 2.2, 0)
    p.update(legs(lg, sh, lg, sh))
    return p


def idle(t):
    L = 3.0
    b = wave(t, L, 1)
    p = {
        "Chest": (4.0 + 3.0 * b, 0.0, 0.0),
        "Head": (-4.0 * b, 8.0 * wave(t, L, 1, 0.3), 4.0 * wave(t, L, 1, 0.6)),
        "Arm": (4.0 * wave(t, L, 1, 0.2), 0.0, 4.0 + 2.0 * wave(t, L, 1, 0.4)),
        "Forearm": (-6.0 + 3.0 * wave(t, L, 1, 0.3), 0.0, 0.0),
        "Hand": (5.0 * wave(t, L, 1, 0.45), 0.0, 0.0),
        "Chain1": (6.0 * wave(t, L, 1, 0.4), 0.0, 4.0 * wave(t, L, 1, 0.6)),
        "Chain2": (6.0 * wave(t, L, 1, 0.55), 0.0, 4.0 * wave(t, L, 1, 0.75)),
        "off": {"Root": (0.0, -0.02 * b, 0.0)},
        "scale": {"Chest": (1.0 + 0.03 * b, 1.0 + 0.02 * b, 1.0 + 0.03 * b), "Root": sq(1.0 + 0.015 * b)},
    }
    p.update(legs(-4.0, 6.0, -4.0, 6.0))
    return p


def move(t):
    L = 1.8
    s = wave(t, L, 1)
    c = wave(t, L, 1, -0.25)
    p = {
        "Hips": (0.0, 8.0 * s, 6.0 * s),
        "Spine": (10.0, 0.0, 0.0),
        "Chest": (4.0, -6.0 * s, -4.0 * s),
        "Head": (-8.0, 4.0 * s, -3.0 * s),
        "Arm_R": (18.0 * s, 0.0, 6.0), "Arm_L": (-18.0 * s, 0.0, -6.0),
        "Forearm": (-10.0, 0.0, 0.0),
        "Hand_R": (10.0 * wave(t, L, 1, 0.15), 0.0, 0.0), "Hand_L": (-10.0 * wave(t, L, 1, 0.15), 0.0, 0.0),
        "Chain1": (-15.0 * wave(t, L, 1, 0.2), 0.0, 5.0 * wave(t, L, 2)),
        "Chain2": (-12.0 * wave(t, L, 1, 0.35), 0.0, 0.0),
        "off": {"Root": (0.0, 0.035 * wave(t, L, 2, -0.25), 0.0)},
        # pisada pesada: se aplasta al apoyar y se estira en el aire (RH-06)
        "scale": {"Root": sq(1.0 + 0.03 * wave(t, L, 2, -0.25))},
    }
    p.update(legs(22.0 * s, 35.0 * max(0.0, -c), -22.0 * s, 35.0 * max(0.0, c)))
    return p


def attack(t):
    # RH-06: se agacha (0,25) antes de alzar los brazos (0,5-0,62, estirado), golpea en 0,78 (sin cambios) aplastandose
    # contra el suelo, y al recuperarse se pasa un poco hacia atras (1,18) antes de volver al reposo en 1,4.
    ax = keys(t, 0, 0, 0.25, 12, 0.5, -165, 0.62, -165, 0.78, -55, 1.0, -50, 1.2, 8, 1.4, 0)
    az = keys(t, 0, 0, 0.5, -10, 0.78, 8, 1.4, 0)
    p = {
        "Spine": (keys(t, 0, 0, 0.25, 10, 0.5, -12, 0.62, -14, 0.78, 30, 1.0, 28, 1.2, -5, 1.4, 0), 0.0, 0.0),
        "Chest": (keys(t, 0, 0, 0.25, 4, 0.5, -6, 0.78, 12, 1.2, -3, 1.4, 0), 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.5, -20, 0.78, 15, 1.2, -4, 1.4, 0), 0.0, 0.0),
        "Arm": (ax, 0.0, az),
        "Forearm": (keys(t, 0, 0, 0.5, -40, 0.78, -5, 1.4, 0), 0.0, 0.0),
        "Chain1": (keys(t, 0, 0, 0.6, -60, 0.85, 40, 1.1, -20, 1.4, 0), 0.0, 0.0),
        "Chain2": (keys(t, 0, 0, 0.65, -40, 0.9, 30, 1.15, -12, 1.4, 0), 0.0, 0.0),
        "off": {"Root": (0.0, keys(t, 0, 0, 0.25, -0.06, 0.5, 0.05, 0.78, -0.12, 1.0, -0.1, 1.4, 0), 0.0)},
        "scale": {"Root": sq(keys(t, 0, 1, 0.25, 0.94, 0.5, 1.07, 0.62, 1.08, 0.78, 0.88, 0.92, 0.91, 1.15, 1.03, 1.4, 1))},
    }
    lg = keys(t, 0, 0, 0.25, -12, 0.5, 4, 0.78, -25, 1.0, -22, 1.4, 0)
    sh = keys(t, 0, 0, 0.25, 18, 0.5, -2, 0.78, 35, 1.0, 32, 1.4, 0)
    p.update(legs(lg, sh, lg, sh))
    return p


def hit(t):
    return {
        "Spine": (keys(t, 0, 0, 0.1, -8, 0.5, 0), 0.0, 0.0),
        "Chest": (keys(t, 0, 0, 0.08, -14, 0.5, 0), 0.0, keys(t, 0, 0, 0.1, 5, 0.5, 0)),
        "Head": (keys(t, 0, 0, 0.1, -20, 0.5, 0), 0.0, 0.0),
        "Arm": (keys(t, 0, 0, 0.08, 20, 0.5, 0), 0.0, keys(t, 0, 0, 0.08, 15, 0.5, 0)),
        "Chain1": (keys(t, 0, 0, 0.12, 30, 0.3, -15, 0.5, 0), 0.0, 0.0),
        "off": {"Root": (0.0, 0.0, keys(t, 0, 0, 0.08, -0.08, 0.5, 0))},
        "scale": {"Root": sq(keys(t, 0, 1, 0.08, 0.9, 0.22, 1.05, 0.36, 0.98, 0.5, 1))},
    }


def stunned(t):
    L = 2.0
    p = {
        "Root": (0.0, 0.0, 5.0 * wave(t, L, 1)),
        "Spine": (0.0, 0.0, 6.0 * wave(t, L, 1, 0.2)),
        "Chest": (12.0, 0.0, 0.0),
        "Head": (20.0, 12.0 * wave(t, L, 1, 0.15), 15.0 * wave(t, L, 1, 0.4)),
        "Arm": (5.0 * wave(t, L, 1, 0.3), 0.0, 3.0),
        "Forearm": (-4.0, 0.0, 0.0),
        "Chain1": (8.0 * wave(t, L, 1, 0.5), 0.0, 6.0 * wave(t, L, 1, 0.3)),
        "scale": {"Root": sq(1.0 + 0.03 * wave(t, L, 2, 0.1))},
    }
    p.update(legs(-8.0, 12.0, -8.0, 12.0))
    return p


def die(t):
    p = {
        "Root": (keys(t, 0, 0, 1.0, 0, 2.0, 30), 0.0, 0.0),
        "Spine": (keys(t, 0, 0, 0.6, 15, 1.2, 10, 2.0, 60), 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.6, -15, 2.0, 30), 0.0, 0.0),
        "Arm": (keys(t, 0, 0, 0.6, -30, 1.2, -20, 2.0, -100), 0.0, keys(t, 0, 0, 2.0, 20)),
        "Chain1": (keys(t, 0, 0, 0.7, 30, 1.3, -20, 2.0, -60), 0.0, 0.0),
        "off": {"Root": (0.0, keys(t, 0, 0, 0.6, -0.45, 1.2, -0.55, 2.0, -0.9), 0.0)},
        "scale": {"Root": sq(keys(t, 0, 1, 0.25, 1.06, 0.6, 0.9, 0.8, 1.02, 1.2, 1.0, 2.0, 0.95))},
    }
    lg = keys(t, 0, 0, 0.6, -70, 2.0, -80)
    sh = keys(t, 0, 0, 0.6, 100, 2.0, 105)
    p.update(legs(lg, sh, lg, sh))
    return p


CLIPS = [
    ("Idle", 3.0, idle, True),
    ("Move", 1.8, move, True),
    ("Attack", 1.4, attack, False),
    ("Emerge", 2.4, emerge, False),
    ("Hit", 0.5, hit, False),
    ("Stunned", 2.0, stunned, True),
    ("Die", 2.0, die, False),
]


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    arm, objs, rep = K.build(TAG, BONES, [(TAG + "_LOD0", fill, 1.0), (TAG + "_LOD1", fill, 0.5)], CLIPS, MIRRORED,
                            outward=True)
    K.save_and_export(TAG, arm, objs, os.path.join(HERE, TAG + ".blend"), FBX, os.path.join(HERE, "ahogado_informe.json"), rep)
    for o in a:
        if o.startswith("--preview="):
            K.preview(arm, o[10:], [(TAG + "_Idle", 0.0, 180.0), (TAG + "_Idle", 0.3, 90.0), (TAG + "_Move", 0.45, 90.0),
                                    (TAG + "_Attack", 0.55, 90.0), (TAG + "_Attack", 0.8, 90.0), (TAG + "_Emerge", 1.2, 150.0),
                                    (TAG + "_Die", 2.0, 90.0)], 2.4)
    K.log(TAG, "OK")


main()
