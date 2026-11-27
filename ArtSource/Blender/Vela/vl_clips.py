# Faro a la Deriva - Vela (Blender). Los clips: cada uno es una funcion t -> pose (ver vl_anim.py).
#
# Nombres y estados iguales que el placeholder (Vela.controller no cambia):
#   Idle 3,6 s bucle (antes 1,2) | Fly 0,6 bucle | Talk 2,4 bucle (antes 0,8) | Point 1,2 | Happy 1,4 | Scared 1,0 bucle
#   (antes 0,5). Point y Happy salen al 90 % (exit time del controller): duraciones iguales al placeholder.
# Idle, Talk y Scared son mas largos para que quepan un parpadeo, una mirada y frases enteras sin repetirse cada segundo.
# Angulos (euler de Unity, grados, del lado derecho; el izquierdo es espejo):
#   Root X + = se inclina hacia delante | Wing Z + = ala arriba, Y - = ala hacia delante
#   Antenna/Flame X + = hacia delante, Antenna Z - = hacia fuera | ojos y boca: escala Y (por la piel) cierra
# Todo lo que se repite cabe un numero entero de veces en el clip (los bucles cierran sin salto).

import math
from mathutils import Quaternion
from vl_util import TAU, keys, wave, flap, bump, euler
import vl_rig as R


def wings(t, L, n, mid, amp, sweep, tip=0.5, lag=0.11):
    """Aleteo: n aleteos por clip; la punta se dobla con retraso. Devuelve (pose, f) con f = +1 arriba, -1 abajo."""
    p = n * t / L
    f = flap(p)
    return {
        "Wing": (0.0, -sweep * math.sin(TAU * p), mid + amp * f),
        "Wing_Tip": (0.0, 0.0, tip * amp * 0.5 * (flap(p - lag) - f) + 4.0),
    }, f


def motes(angle, tilt=R.MOTE_TILT):
    return euler(tilt, 0.0, 0.0) @ euler(0.0, angle, 0.0)


def eyes(s=1.0, sx=1.0, look=(0.0, 0.0)):
    """Escala de los ojos (s cierra: 1 abierto, 0,08 cerrado; sx los ensancha) y mirada (desplazamiento en metros)."""
    return {"Eye_L": (sx, s, 1.0), "Eye_R": (sx, s, 1.0)}, {"Eye_L": (look[0], look[1], 0.0), "Eye_R": (look[0], look[1], 0.0)}


def blink(t, *centers, width=0.075):
    return 1.0 - 0.92 * max([bump(t, c, width) for c in centers] + [0.0])


def merge(pose, scale, off):
    pose.setdefault("scale", {}).update(scale)
    pose.setdefault("off", {}).update(off)
    return pose


# ---------- Idle: revolotea en su sitio, mira a un lado y al otro, parpadea ----------

def idle(t):
    L = 3.6
    look = keys(t % L, 0, 0, 0.7, 0, 1.05, -16, 1.6, -16, 1.95, 11, 2.6, 11, 3.05, 0, L, 0)
    look_e = keys((t + 0.12) % L, 0, 0, 0.7, 0, 1.05, -16, 1.6, -16, 1.95, 11, 2.6, 11, 3.05, 0, L, 0)
    p, f = wings(t, L, 18, 5.0, 30.0, 7.0)
    br = 1.0 + 0.025 * wave(t, L, 3, 0.25)
    b = blink(t, 1.98)
    twitch = bump(t, 2.05, 0.12)
    p.update({
        "Root": (3.0 * wave(t, L, 2, 0.3) - 1.0, look, 4.0 * wave(t, L, 3, 0.15)),
        "Flame": (5.0 * wave(t, L, 3, 0.45), 0.0, 4.0 * wave(t, L, 2, 0.1) + 1.5 * wave(t, L, 15)),
        "Flame_Tip": (8.0 * wave(t, L, 3, 0.6), 0.0, 7.0 * wave(t, L, 2, 0.3) + 3.0 * wave(t, L, 21, 0.2)),
        "Antenna": (6.0 * wave(t, L, 3, 0.55) - 6.0 * twitch, 0.0, -2.0 + 2.0 * wave(t, L, 2, 0.2)),
        "Antenna_Tip": (10.0 * wave(t, L, 3, 0.75) + 14.0 * bump(t, 2.12, 0.14), 0.0, 4.0 * wave(t, L, 2, 0.45)),
        "Motes": motes(120.0 * t / L),
        "light": 1.2 + 0.07 * wave(t, L, 3, 0.1) + 0.035 * wave(t, L, 11, 0.3),
    })
    p["off"] = {"Root": (0.0, 0.0125 * (1.0 - math.cos(TAU * 3 * t / L)) - 0.0022 * f, 0.0),
                "Motes": (0.0, 0.006 * wave(t, L, 3, 0.3), 0.0)}
    p["scale"] = {"Body": (br * (1.0 - 0.008 * f), br * (1.0 + 0.012 * f), br * (1.0 - 0.008 * f)),
                  "Mouth": (1.0, 0.38, 1.0),
                  "Motes": (1.0 + 0.06 * wave(t, L, 3), 1.0, 1.0 + 0.06 * wave(t, L, 3))}
    sc, off = eyes(b, 1.0, (0.0013 * look_e / 16.0, 0.0))
    return merge(p, sc, off)


# ---------- Fly: inclinada hacia delante, aleteo amplio, llama y antenas hacia atras ----------

def fly(t):
    L = 0.6
    p, f = wings(t, L, 6, 0.0, 40.0, 14.0, tip=0.6)
    p.update({
        "Root": (18.0 + 2.0 * wave(t, L, 1, 0.2), 0.0, 3.0 * wave(t, L, 1, 0.25)),
        "Flame": (-8.0 + 2.0 * wave(t, L, 2, 0.3), 0.0, 3.0 * wave(t, L, 3, 0.1)),
        "Flame_Tip": (-10.0 + 4.0 * wave(t, L, 6, 0.2), 0.0, 4.0 * wave(t, L, 4, 0.4)),
        "Antenna": (-24.0 + 3.0 * wave(t, L, 2, 0.5), 0.0, -6.0),
        "Antenna_Tip": (-16.0 + 6.0 * wave(t, L, 6, 0.35), 0.0, -3.0),
        "Motes": motes(-120.0 * t / L, 26.0),
        "light": 1.3 + 0.05 * wave(t, L, 2),
    })
    p["off"] = {"Root": (0.0, 0.008 * wave(t, L, 1) - 0.003 * f, 0.0), "Motes": (0.0, 0.006, -0.018)}
    p["scale"] = {"Body": (0.97 - 0.006 * f, 1.045 + 0.01 * f, 0.97 - 0.006 * f), "Mouth": (1.0, 0.22, 1.0),
                  "Motes": (1.1, 1.0, 1.1)}
    sc, off = eyes(0.92)
    return merge(p, sc, off)


# ---------- Talk: habla por silabas (boca, latido del cuerpo y luz), asiente, parpadea en la pausa ----------

SYLLABLES = ((0.10, 0.07, 0.9), (0.30, 0.07, 0.6), (0.48, 0.08, 1.0), (0.72, 0.09, 0.7), (0.92, 0.07, 0.85),
             (1.32, 0.08, 0.8), (1.50, 0.07, 0.55), (1.68, 0.09, 1.0), (1.90, 0.07, 0.65), (2.12, 0.09, 0.9))
TALK_L = 2.4


def talk_open(t):
    t = t % TALK_L
    return min(1.0, sum(a * bump(t, c, w) for c, w, a in SYLLABLES))


def talk(t):
    L = TALK_L
    o = talk_open(t)
    p, f = wings(t, L, 12, 6.0, 26.0, 6.0)
    b = blink(t, 1.13)
    p.update({
        "Root": (5.0 * talk_open(t - 0.04) - 1.5, 6.0 * wave(t, L, 1, 0.2), 6.0 * wave(t, L, 2, 0.1)),
        "Flame": (4.0 * wave(t, L, 2, 0.35) - 3.0 * o, 0.0, 3.0 * wave(t, L, 3)),
        "Flame_Tip": (8.0 * wave(t, L, 2, 0.5) - 6.0 * talk_open(t - 0.08), 0.0,
                      6.0 * wave(t, L, 3, 0.2) + 2.5 * wave(t, L, 17)),
        "Antenna": (-7.0 * talk_open(t - 0.06) + 3.0 * wave(t, L, 2, 0.3), 0.0, -2.0 + 2.0 * wave(t, L, 1, 0.4)),
        "Antenna_Tip": (-12.0 * talk_open(t - 0.12) + 5.0 * wave(t, L, 2, 0.5), 0.0, 3.0 * wave(t, L, 2, 0.1)),
        "Motes": motes(120.0 * t / L),
        "light": 1.4 + 0.6 * o,
    })
    p["off"] = {"Root": (0.0, 0.006 * (1.0 - math.cos(TAU * 2 * t / L)) + 0.004 * o - 0.0018 * f, 0.0)}
    p["scale"] = {"Body": (1.0 + 0.06 * o, 1.0 + 0.09 * o, 1.0 + 0.06 * o),
                  "Mouth": (1.0 + 0.08 * o, 0.25 + 0.8 * o, 1.0),
                  "Motes": (1.0 + 0.12 * o, 1.0, 1.0 + 0.12 * o)}
    sc, off = eyes((1.0 - 0.12 * o) * b, 1.0, (0.0, 0.0004 * o))
    return merge(p, sc, off)


# ---------- Point: se encoge, se lanza 25 cm con la punta por delante, destella y vuelve ----------

def point(t):
    L = 1.2
    amp = keys(t, 0, 30, 0.3, 42, 0.8, 38, L, 30)
    p, f = wings(t, L, 10, 2.0, amp, 10.0, tip=0.6)
    sq = keys(t, 0, 1.0, 0.2, 1.1, 0.38, 0.9, 0.5, 1.06, 0.7, 1.0, 0.85, 1.03, L, 1.0)
    st = keys(t, 0, 1.0, 0.2, 0.88, 0.38, 1.14, 0.5, 0.95, 0.7, 1.0, 0.85, 1.03, L, 1.0)
    flame = keys(t, 0, 0, 0.22, 10, 0.40, -28, 0.55, 12, 0.7, -4, 0.85, 0, L, 0)
    flame2 = keys(t - 0.06, 0, 0, 0.22, 10, 0.40, -28, 0.55, 12, 0.7, -4, 0.85, 0, L, 0)
    ant = keys(t, 0, 0, 0.22, -6, 0.38, -14, 0.52, 30, 0.65, 22, 0.85, 22, L, 0)
    ant2 = keys(t - 0.07, 0, 0, 0.22, -6, 0.38, -14, 0.52, 30, 0.65, 22, 0.85, 22, L, 0)
    e = keys(t, 0, 1.0, 0.2, 0.75, 0.4, 1.18, 0.85, 1.12, L, 1.0)
    m = keys(t, 0, 0.28, 0.3, 0.28, 0.45, 0.85, 0.85, 0.7, 1.1, 0.28, L, 0.28)
    p.update({
        "Root": (keys(t, 0, 0, 0.22, -12, 0.40, 35, 0.52, 28, 0.8, 30, L, 0), 0.0, 0.0),
        "Flame": (flame, 0.0, 0.0),
        "Flame_Tip": (1.4 * flame2, 0.0, 0.0),
        "Antenna": (ant, 0.0, -3.0),
        "Antenna_Tip": (1.2 * (ant2 - ant) + 6.0, 0.0, 0.0),
        "Motes": motes(keys(t, 0, 0, 0.42, 20, 0.9, 100, L, 120)),
        "light": keys(t, 0, 1.2, 0.3, 1.3, 0.45, 2.2, 0.8, 1.8, L, 1.2),
    })
    p["off"] = {"Root": (0.0, keys(t, 0, 0, 0.22, 0.01, 0.42, -0.01, 0.8, 0, L, 0) - 0.002 * f,
                         keys(t, 0, 0, 0.22, -0.045, 0.42, 0.25, 0.8, 0.25, L, 0)),
                "Motes": (0.0, 0.0, keys(t, 0, 0, 0.42, -0.05, 0.7, 0.02, 0.9, 0, L, 0))}
    p["scale"] = {"Body": (sq, st, sq), "Mouth": (1.0 - 0.15 * (m - 0.28), m, 1.0)}
    sc, off = eyes(e, e)
    return merge(p, sc, off)


# ---------- Happy: se agacha, salta 12 cm dando una vuelta entera, aterriza con rebote; ojos felices ----------

def happy(t):
    L = 1.4
    p, f = wings(t, L, 14, 2.0, 42.0, 10.0, tip=0.6)
    sq = keys(t, 0, 1.0, 0.18, 1.13, 0.34, 0.9, 0.6, 1.03, 0.85, 1.0, 1.02, 1.12, 1.15, 0.97, L, 1.0)
    st = keys(t, 0, 1.0, 0.18, 0.85, 0.34, 1.15, 0.6, 0.98, 0.85, 1.0, 1.02, 0.88, 1.15, 1.04, L, 1.0)

    def ant_curve(x):
        return keys(x, 0, 0, 0.18, 14, 0.36, -18, 0.6, 12, 0.95, -6, 1.08, 20, 1.25, -5, L, 0)
    e = keys(t, 0, 1.0, 0.15, 1.0, 0.28, 0.3, 1.0, 0.3, 1.18, 1.05, L, 1.0)
    m = keys(t, 0, 0.28, 0.2, 0.28, 0.35, 1.0, 1.0, 0.95, 1.2, 0.28, L, 0.28)
    p.update({
        "Root": (keys(t, 0, 0, 0.18, 8, 0.4, -8, 0.95, 0, L, 0), keys(t, 0, 0, 0.2, -12, 0.95, 360, L, 360),
                 keys(t, 0, 0, 0.5, 10, 0.9, -6, 1.2, 0, L, 0)),
        "Flame": (0.6 * ant_curve(t - 0.03), 0.0, 4.0 * wave(t, L, 3)),
        "Flame_Tip": (0.9 * ant_curve(t - 0.09), 0.0, 6.0 * wave(t, L, 4, 0.2)),
        "Antenna": (ant_curve(t), 0.0, keys(t, 0, 0, 0.4, -14, 0.95, -10, L, 0)),
        "Antenna_Tip": (1.3 * (ant_curve(t - 0.07) - ant_curve(t)), 0.0, 0.0),
        "Motes": motes(keys(t, 0, 0, 1.0, 480, L, 480)),
        "light": keys(t, 0, 1.2, 0.2, 1.3, 0.5, 2.3, 1.0, 1.6, L, 1.2),
    })
    ms = keys(t, 0, 1.0, 0.3, 1.35, 1.0, 1.2, L, 1.0)
    p["off"] = {"Root": (0.0, keys(t, 0, 0, 0.18, -0.022, 0.52, 0.125, 0.95, 0.0, 1.05, -0.012, 1.25, 0.004, L, 0)
                         - 0.0025 * f, 0.0)}
    p["scale"] = {"Body": (sq, st, sq), "Mouth": (1.0 + 0.25 * (m - 0.28) / 0.72, m, 1.0), "Motes": (ms, 1.0, ms)}
    sc, off = eyes(e, 1.0 + 0.08 * (1.0 - e), (0.0, 0.0008 * (1.0 - e)))
    return merge(p, sc, off)


# ---------- Scared: encogida y temblando, se abraza con las alas, antenas caidas, mira a los lados ----------

def scared(t):
    L = 1.0
    p, f = wings(t, L, 6, -40.0, 5.0, 0.0, tip=0.5)
    p["Wing"] = (0.0, -25.0, p["Wing"][2])
    p["Wing_Tip"] = (0.0, 0.0, -12.0 + 3.0 * wave(t, L, 10, 0.3))
    glance = keys(t % L, 0, -1, 0.3, -1, 0.4, 1, 0.75, 1, 0.85, -1, L, -1)
    b = blink(t, 0.36, width=0.05)
    shiver = 1.0 + 0.025 * wave(t, L, 10, 0.25)
    p.update({
        "Root": (-12.0 + 1.5 * wave(t, L, 3, 0.2), 6.0 * glance, 2.5 * wave(t, L, 7, 0.3)),
        "Flame": (-14.0 + 2.0 * wave(t, L, 10), 0.0, 2.0 * wave(t, L, 7, 0.4)),
        "Flame_Tip": (-18.0 + 4.0 * wave(t, L, 10, 0.3), 0.0, 3.0 * wave(t, L, 7, 0.6)),
        "Antenna": (-24.0 + 2.0 * wave(t, L, 10, 0.1), 0.0, -16.0),
        "Antenna_Tip": (-30.0 + 4.0 * wave(t, L, 10, 0.5), 0.0, -8.0),
        "Motes": motes(-120.0 * t / L),
        "light": 0.5 + 0.04 * wave(t, L, 3) + 0.03 * wave(t, L, 13, 0.2),
    })
    p["off"] = {"Root": (0.0055 * wave(t, L, 10), -0.03 + 0.004 * wave(t, L, 2), 0.0)}
    mo = 0.75 + 0.08 * wave(t, L, 5)
    p["scale"] = {"Body": (0.8 * shiver, 0.78 * shiver, 0.8 * shiver), "Mouth": (0.65, mo, 1.0),
                  "Motes": (0.72, 1.0, 0.72)}
    sc, off = eyes(1.2 * b, 1.15, (0.0014 * glance, 0.0))
    return merge(p, sc, off)


CLIPS = [
    ("Idle", 3.6, idle, True),
    ("Fly", 0.6, fly, True),
    ("Talk", TALK_L, talk, True),
    ("Point", 1.2, point, False),
    ("Happy", 1.4, happy, False),
    ("Scared", 1.0, scared, True),
]
