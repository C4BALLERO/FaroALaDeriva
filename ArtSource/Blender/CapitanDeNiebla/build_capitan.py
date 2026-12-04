# Faro a la Deriva - F4-06. Capitan de Niebla (jefe 2, noche 10): modelo, rig y clips con Blender (reproducible).
# Ficha: docs/design/characters/Capitán de Niebla.md. Kit comun: ArtSource/Blender/PersonajesZona2/z2kit.py.
#
# Uso (desde la raiz del repositorio; unos segundos):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/CapitanDeNiebla/build_capitan.py -- [--preview=<png>]
# Genera:
#   ArtSource/Blender/CapitanDeNiebla/CapitanDeNiebla.blend y capitan_informe.json (tris, huesos, clips)
#   Assets/_Game/Art/Characters/CapitanDeNiebla/CapitanDeNiebla.fbx (+Y arriba, +Z adelante, 1 u = 1 m)
# Despues, en Unity: ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs (entrada "Capitan").
#
# Forma (style.md 3.3): 4 m, triangulo: tricornio de tres puntas arriba (forma dominante), hombros con charreteras y
# casaca abierta por delante que se ensancha hasta un bajo deshilachado con dos faldones largos detras; sin piernas
# (flota: el bajo queda a ~0,4 m del suelo). Nucleo: ojos verde espectral (#7DFFB2 en el material) y un brillo tenue
# en el filo del sable. Pivote en el suelo bajo el cuerpo, mira a +Z.
# Angulos (euler de Unity, grados, lado derecho; el izquierdo es espejo): en lo que cuelga (brazos, faldones)
# X - = hacia delante y X + = hacia atras; Z + = hacia fuera. En el tronco X + = inclinarse hacia delante.
#
# Rubber Hose (RH-06, docs/Dirección Rubber Hose.md): ojos ovalados mas grandes e inclinados con UV de ojo de dibujo
# (_ECO_EYE: anillo de tinta y pupila en cuna), mangas en arco de manguera con pesos de transicion ancha en el codo
# (z2kit.arc / hose_w), guantes de tres dedos con punta redonda (la izquierda en garra, la derecha cerrada sobre el
# sable) y squash/stretch con volumen constante en Hips (lleva todo el cuerpo; pivote en la cintura) para anticipar y
# recuperar, con el tricornio a destiempo. Duraciones y tiempos de impacto sin cambios (sablazo en 0,88 s); huesos y
# pivotes tampoco cambian. Las telas de dos caras (casaca, cuello alto y ala del tricornio) tienen grosor (thick): con las
# dos capas en el mismo sitio el contorno de la capa de atras salia a manchas sobre la de delante.

import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "PersonajesZona2"))
import z2kit as K                                                    # noqa: E402
from z2kit import keys, wave, math, smoothstep, lerp, sq             # noqa: E402

TAG = "CapitanDeNiebla"
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
FBX = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", TAG, TAG + ".fbx")

CORE = (1.0, 0.0, 0.0)
BODY = (0.0, 0.0, 0.0)
BLADE = (0.45, 0.0, 0.0)

WAIST_Y = 2.05
SHOULDER, ELBOW, WRIST = (0.56, 2.98, 0.0), (0.74, 2.38, 0.08), (0.82, 1.92, 0.18)
SPINE = [(0.0, 1.90, 0.0), (0.0, 2.30, 0.0), (0.0, 2.72, 0.02), (0.0, 3.12, 0.04)]


def side(p, sx):
    return (sx * p[0], p[1], p[2])


BONES = [
    ("Root", (0.0, 0.0, 0.0), None),
    ("Hips", SPINE[0], "Root"),
    ("Spine", SPINE[1], "Hips"),
    ("Chest", SPINE[2], "Spine"),
    ("Neck", SPINE[3], "Chest"),
    ("Head", (0.0, 3.28, 0.06), "Neck"),
    ("Hat", (0.0, 3.50, 0.04), "Head"),
]
for _sx, _t in ((-1.0, "L"), (1.0, "R")):
    BONES += [
        ("Coat_F_" + _t, (_sx * 0.26, 1.85, 0.30), "Hips"),
        ("Coat_S_" + _t, (_sx * 0.50, 1.85, 0.0), "Hips"),
        ("Coat_B_" + _t, (_sx * 0.22, 1.85, -0.36), "Hips"),
        ("Coat_B_%s2" % _t, (_sx * 0.34, 1.00, -0.62), "Coat_B_" + _t),
        ("Arm_" + _t, side(SHOULDER, _sx), "Chest"),
        ("Forearm_" + _t, side(ELBOW, _sx), "Arm_" + _t),
        ("Hand_" + _t, side(WRIST, _sx), "Forearm_" + _t),
    ]
BONES += [("Sword", (0.84, 1.80, 0.22), "Hand_R")]
MIRRORED = ["Coat_F", "Coat_S", "Coat_B", "Coat_B2", "Arm", "Forearm", "Hand"]

# Faldon: angulo de cada hueso (grados desde +Z hacia +X)
SECTORS = [("Coat_F_R", 42.0), ("Coat_S_R", 95.0), ("Coat_B_R", 155.0),
           ("Coat_B_L", 205.0), ("Coat_S_L", 265.0), ("Coat_F_L", 318.0)]


def hem_y(ph):
    """Altura del bajo segun el angulo: delante 0,55, lados 0,45, dos puntas detras (~0,12) con muesca en 180."""
    def ad(a, b):
        return abs((a - b + 180.0) % 360.0 - 180.0)
    tails = max(K.bump(ad(ph, 158.0), 0.0, 34.0), K.bump(ad(ph, 202.0), 0.0, 34.0))
    notch = K.bump(ad(ph, 180.0), 0.0, 10.0)
    return 0.50 - 0.38 * tails + 0.30 * notch


def coat_w(p, s):
    ph = math.degrees(math.atan2(p[0], p[2])) % 360.0
    ws = {}
    for name, a in SECTORS:
        d = abs((ph - a + 180.0) % 360.0 - 180.0)
        ws[name] = math.exp(-(d / 32.0) ** 2)
    tot = sum(ws.values())
    out = {}
    for name, v in ws.items():
        v /= tot
        if v < 0.02:
            continue
        if name.startswith("Coat_B"):
            k2 = smoothstep(0.35, 0.75, s)
            out[name] = out.get(name, 0.0) + v * (1.0 - k2)
            out[name + "2"] = out.get(name + "2", 0.0) + v * k2
        else:
            out[name] = out.get(name, 0.0) + v
    return K.blend_w({"Hips": 1.0}, out, smoothstep(0.03, 0.3, s))


def fill(mb):
    # ---- casaca: falda abierta por delante, deshilachada en el bajo ----
    rows = [0.0, 0.12, 0.28, 0.46, 0.64, 0.80, 0.92, 1.0]
    nu = mb.n(30, 12)
    phs = [lerp(24.0, 336.0, i / nu) for i in range(nu + 1)]
    P, S = [], []
    for s in rows:
        row = []
        for i, ph in enumerate(phs):
            hy = hem_y(ph) + (0.05 if i % 2 else -0.04) * smoothstep(0.85, 1.0, s)
            y = lerp(WAIST_Y, hy, s)
            r = lerp(0.40, 0.98, s ** 0.85)
            a = math.radians(ph)
            row.append((r * math.sin(a), y, 0.86 * r * math.cos(a) - 0.04 * s))
        P.append(row)
        S.append(s)
    mb.grid(P, lambda j, i: (0.0, smoothstep(0.55, 1.0, rows[j]), 0.0),
            lambda p, j: coat_w(p, rows[j]),
            lambda c, j, i: (c[0], 0.0, c[2]), two_sided=True, thick=0.03)
    # Jirones de niebla bajo el bajo
    for ph in (60.0, 110.0, 150.0, 210.0, 250.0, 300.0):
        a = math.radians(ph)
        y = hem_y(ph)
        b = (0.95 * math.sin(a), y + 0.05, 0.82 * math.cos(a))
        tip = (1.0 * math.sin(a), max(0.03, y - 0.38), 0.86 * math.cos(a))
        mb.cone(b, tip, 0.09, 4, (0.0, 0.7, 0.0), coat_w(b, 1.0), attr_tip=(0.0, 1.0, 0.0))
    # ---- tronco, charreteras, bandolera y cuello alto ----
    sw = K.chain_w(SPINE, ["Hips", "Spine", "Chest", "Neck"])
    mb.ellip((0.0, 2.05, 0.0), (0.40, 0.12, 0.33), 14, 5, BODY, {"Hips": 1.0})
    mb.ellip((0.0, 2.60, 0.0), (0.46, 0.56, 0.32), 16, 10, BODY, sw, e=0.8)
    mb.ellip((0.0, 2.92, -0.02), (0.58, 0.18, 0.30), 16, 6, BODY, {"Chest": 1.0}, e=0.7)
    mb.tube([(-0.36, 3.02, 0.24), (-0.10, 2.70, 0.34), (0.16, 2.36, 0.33), (0.38, 2.10, 0.27)],
            [0.035] * 4, 5, BODY, sw)
    for sx, t in ((-1.0, "L"), (1.0, "R")):
        ep = (sx * 0.58, 3.04, 0.0)
        mb.ellip(ep, (0.21, 0.07, 0.19), 12, 5, BODY, {"Chest": 1.0})
        for k in range(5):
            a = math.radians(-70.0 + k * 35.0)
            b = (ep[0] + sx * 0.19 * math.cos(a) * 0.9, 3.00, 0.17 * math.sin(a))
            mb.cone(b, (b[0] + sx * 0.04, 2.84, b[2]), 0.03, 3, (0.0, 0.4, 0.0), {"Arm_" + t: 1.0},
                    attr_tip=(0.0, 0.9, 0.0))
    mb.lathe((0.0, 2.96, 0.03), [(0.0, 0.26), (0.20, 0.29), (0.42, 0.35)], 18, BODY,
             lambda p, j: {"Chest": 1.0} if j == 0 else {"Chest": 0.4, "Neck": 0.6}, phi=(38.0, 322.0),
             two_sided=True, thick=0.02)
    # ---- cabeza: rostro sin rasgos, ojos verdes y barba de bruma ----
    mb.ellip((0.0, 3.27, 0.06), (0.21, 0.23, 0.20), 14, 9, BODY, {"Head": 1.0}, lumpy=0.03, seed=7)
    # Ojos ovalados de dibujo (RH-06), inclinados hacia el centro, con UV de ojo para la pupila en cuna
    for sx in (-1.0, 1.0):
        mb.ellip((sx * 0.085, 3.32, 0.245), (0.05, 0.066, 0.03), 10, 7, CORE, {"Head": 1.0}, rot_e=(0.0, 0.0, sx * 14.0),
                 eye_uv=True)
    for x, l in ((-0.13, 0.22), (-0.05, 0.30), (0.04, 0.32), (0.12, 0.24)):
        b = (x, 3.13, 0.18)
        mb.cone(b, (x * 1.2, 3.13 - l, 0.22), 0.055, 4, (0.0, 0.5, 0.0), {"Head": 1.0}, attr_tip=(0.0, 1.0, 0.0))
    # ---- tricornio: copa y ala de tres puntas levantada en los lados ----
    mb.lathe((0.0, 3.42, 0.04), [(0.0, 0.27), (0.14, 0.265), (0.30, 0.22), (0.38, 0.13), (0.41, 0.0)], 16, BODY,
             {"Hat": 1.0})
    nb = mb.n(36, 15)
    corners = (0.0, 120.0, 240.0)

    def point(ph):
        d = min(abs((ph - c + 180.0) % 360.0 - 180.0) for c in corners)
        return K.bump(d, 0.0, 60.0)

    brim = []
    for k, f in enumerate((0.0, 0.5, 1.0)):
        row = []
        for i in range(nb):
            ph = 360.0 * i / nb
            pk = point(ph)
            r_out = 0.36 + 0.48 * pk
            r = lerp(0.26, r_out, f)
            y = 3.45 + f * (0.27 * (1.0 - pk) - 0.04 * pk) + 0.05 * math.sin(math.pi * f) * (1.0 - pk)
            a = math.radians(ph)
            row.append((r * math.sin(a), y, 0.04 + r * math.cos(a)))
        brim.append(row)
    mb.grid(brim, BODY, {"Hat": 1.0}, lambda c, j, i: (0.0, 1.0, 0.0), two_sided=True, closed_u=True, thick=0.025)
    # ---- brazos: mangas en arco de manguera con puno ancho; guante izquierdo en garra, el derecho con el sable ----
    for sx, t in ((-1.0, "L"), (1.0, "R")):
        sh, el, wr = side(SHOULDER, sx), side(ELBOW, sx), side(WRIST, sx)
        aw = K.hose_w([sh, el, wr], ["Arm_" + t, "Forearm_" + t, "Hand_" + t], [0.30, 0.06])
        path = K.arc(sh, (sx * 0.80, 2.42, 0.06), wr, 8) + [(sx * 0.825, 1.86, 0.19)]
        radii = [K.lerp(0.17, 0.13, k / 6.0) for k in range(7)] + [0.17, 0.15]
        mb.tube(path, radii, 10, BODY, aw, cap1=False)
        hc = (sx * 0.83, 1.78, 0.20)
        mb.ellip(hc, (0.09, 0.11, 0.08), 10, 6, BODY, {"Hand_" + t: 1.0})
        if t == "L":
            # garra: tres dedos de guante abiertos y curvados hacia dentro
            for dz in (-0.065, 0.0, 0.065):
                f0 = (hc[0], 1.72, hc[2] + dz)
                mb.finger([f0, (f0[0] - 0.015, 1.63, f0[2] + 0.03), (f0[0] - 0.04, 1.57, f0[2] + 0.07)], 0.034, 6,
                          BODY, {"Hand_L": 1.0})
        else:
            # tres dedos de guante cerrados sobre la empunadura del sable (por delante de ella)
            for k in range(3):
                y = 1.755 - 0.038 * k
                mb.finger([(0.91, y, 0.20), (0.925, y - 0.004, 0.26), (0.875, y - 0.008, 0.30)], 0.03, 6, BODY,
                          {"Hand_R": 1.0})
    # Sable curvo: hoja hacia abajo y adelante, filo con nucleo tenue
    base, ln = (0.84, 1.70, 0.25), 1.0
    d = K.vnorm((0.02, -0.92, 0.40))
    nrm = (1.0, 0.0, 0.0)
    perp = K.vnorm(K.vcross(nrm, d))
    left, right = [], []
    ns = mb.n(8, 4)
    for k in range(ns + 1):
        s = k / ns
        c = K.vadd(K.vadd(base, K.vmul(d, ln * s)), K.vmul(perp, 0.10 * s * s))
        wd = 0.075 * (1.0 - s ** 1.6) + 0.004
        left.append(K.vadd(c, K.vmul(perp, wd * 0.5)))
        right.append(K.vsub(c, K.vmul(perp, wd * 0.5)))
    mb.slab(left + right[::-1], (0.02, 0.0, 0.0), BLADE, {"Sword": 1.0})
    mb.ellip((0.84, 1.71, 0.24), (0.08, 0.03, 0.08), 8, 4, BODY, {"Sword": 1.0})


# ---------- clips ----------

def idle(t):
    L = 3.0
    return {
        "Chest": (2.0 * wave(t, L, 1, 0.1), 0.0, 0.0),
        "Head": (0.0, 10.0 * wave(t, L, 1, 0.25), 0.0),
        "Hat": (0.0, 0.0, 2.0 * wave(t, L, 1, 0.5)),
        "Coat_F": (-3.0 * wave(t, L, 1, 0.1), 0.0, 0.0),
        "Coat_S": (0.0, 0.0, 4.0 * wave(t, L, 1, 0.3)),
        "Coat_B": (6.0 * wave(t, L, 1, 0.2), 0.0, 2.0 * wave(t, L, 1, 0.4)),
        "Coat_B2": (10.0 * wave(t, L, 1, 0.35), 0.0, 0.0),
        "Arm": (2.0 * wave(t, L, 1, 0.3), 0.0, 6.0 + 2.0 * wave(t, L, 1, 0.2)),
        "Forearm": (-15.0 + 3.0 * wave(t, L, 1, 0.4), 0.0, 0.0),
        "off": {"Root": (0.0, 0.08 * wave(t, L, 1), 0.0)},
        "scale": {"Hips": sq(1.0 + 0.02 * wave(t, L, 1, -0.1))},
    }


def move(t):
    L = 2.0
    return {
        "Root": (12.0 + 2.0 * wave(t, L, 2), 0.0, 2.0 * wave(t, L, 1)),
        "Head": (-10.0, 0.0, 0.0),
        "Hat": (-4.0, 0.0, 0.0),
        "Coat_F": (20.0 + 5.0 * wave(t, L, 2, 0.1), 0.0, 0.0),
        "Coat_S": (15.0 + 4.0 * wave(t, L, 2, 0.2), 0.0, 6.0),
        "Coat_B": (30.0 + 6.0 * wave(t, L, 2, 0.2), 0.0, 3.0 * wave(t, L, 1)),
        "Coat_B2": (20.0 + 10.0 * wave(t, L, 2, 0.4), 0.0, 0.0),
        "Arm": (12.0 + 3.0 * wave(t, L, 2, 0.3), 0.0, 8.0),
        "Forearm": (-20.0, 0.0, 0.0),
        "off": {"Root": (0.0, 0.06 * wave(t, L, 2), 0.0)},
        "scale": {"Hips": sq(1.03 + 0.015 * wave(t, L, 2, -0.1))},
    }


def attack(t):
    # RH-06: se enrosca (0-0,7, aplastado), sablazo en 0,88 (sin cambios) estirandose hacia delante, y al recuperarse
    # se pasa un poco (1,3) antes del reposo en 1,6; el tricornio llega a destiempo.
    return {
        "Spine": (keys(t, 0, 0, 0.55, -10, 0.88, 18, 1.3, -3, 1.6, 0), 0.0, 0.0),
        "Chest": (0.0, keys(t, 0, 0, 0.55, -30, 0.88, 30, 1.1, 25, 1.6, 0), 0.0),
        "Head": (keys(t, 0, 0, 0.88, 10, 1.6, 0), keys(t, 0, 0, 0.55, -15, 0.88, 20, 1.6, 0), 0.0),
        "Hat": (keys(t, 0, 0, 0.55, 6, 0.88, -10, 1.05, 8, 1.3, -3, 1.6, 0), 0.0, 0.0),
        "Arm_R": (keys(t, 0, 0, 0.55, -150, 0.7, -150, 0.88, -35, 1.1, -30, 1.35, 6, 1.6, 0), 0.0,
                  keys(t, 0, 0, 0.55, 20, 0.88, -30, 1.1, -25, 1.6, 0)),
        "Forearm_R": (keys(t, 0, -15, 0.55, -60, 0.88, -10, 1.6, -15), 0.0, 0.0),
        "Sword": (keys(t, 0, 0, 0.55, -30, 0.88, 20, 1.6, 0), 0.0, 0.0),
        "Arm_L": (keys(t, 0, 0, 0.55, -50, 0.88, 20, 1.6, 0), 0.0, keys(t, 0, 0, 0.55, -20, 0.88, -25, 1.6, 0)),
        "Forearm_L": (keys(t, 0, -15, 0.55, -40, 1.6, -15), 0.0, 0.0),
        "Coat_B": (keys(t, 0, 0, 0.55, -10, 0.88, 35, 1.3, 10, 1.6, 0), 0.0, 0.0),
        "Coat_B2": (keys(t, 0, 0, 0.6, -10, 0.95, 30, 1.35, 8, 1.6, 0), 0.0, 0.0),
        "Coat_F": (keys(t, 0, 0, 0.88, 25, 1.6, 0), 0.0, 0.0),
        "off": {"Root": (0.0, 0.0, keys(t, 0, 0, 0.55, -0.1, 0.88, 0.35, 1.1, 0.3, 1.3, -0.03, 1.6, 0))},
        "scale": {"Hips": sq(keys(t, 0, 1, 0.55, 0.92, 0.7, 0.9, 0.88, 1.1, 1.1, 1.05, 1.3, 0.97, 1.6, 1))},
    }


def summon(t):
    a = keys(t, 0, 0, 0.6, 1, 1.4, 1, 2.0, 0)
    sh = 1.5 * wave(t, 2.0, 10) * a
    return {
        "Chest": (-12.0 * a, 0.0, 0.0),
        "Head": (-25.0 * a, 0.0, 0.0),
        "Hat": (sh, 0.0, sh),
        "Arm": (-120.0 * a - 5.0 * K.bump(t, 1.0, 0.4), 0.0, 45.0 * a),
        "Forearm": (-15.0 - 5.0 * a, 0.0, 0.0),
        "Coat_S": (0.0, 0.0, 30.0 * a + 3.0 * wave(t, 2.0, 6) * a),
        "Coat_B": (25.0 * a, 0.0, 10.0 * a),
        "Coat_B2": (15.0 * a + 5.0 * wave(t, 2.0, 6, 0.2) * a, 0.0, 0.0),
        "Coat_F": (-20.0 * a, 0.0, -10.0 * a),
        # RH-06: se agacha (0,25) antes de alzarse (0,6) y se asienta pasandose un poco (1,7)
        "off": {"Root": (0.0, 0.4 * a + keys(t, 0, 0, 0.25, -0.12, 0.6, 0, 2.0, 0), 0.0)},
        "scale": {"Hips": sq(keys(t, 0, 1, 0.25, 0.9, 0.6, 1.1, 1.4, 1.06, 1.7, 0.96, 2.0, 1))},
    }


def hit(t):
    return {
        "Chest": (keys(t, 0, 0, 0.1, -14, 0.6, 0), 0.0, keys(t, 0, 0, 0.1, 6, 0.6, 0)),
        "Head": (keys(t, 0, 0, 0.12, -18, 0.6, 0), 0.0, 0.0),
        "Hat": (keys(t, 0, 0, 0.14, -14, 0.3, 4, 0.6, 0), 0.0, 0.0),
        "Coat_F": (keys(t, 0, 0, 0.12, -15, 0.35, 8, 0.6, 0), 0.0, 0.0),
        "Coat_B": (keys(t, 0, 0, 0.12, -15, 0.35, 8, 0.6, 0), 0.0, 0.0),
        "Arm": (keys(t, 0, 0, 0.1, 15, 0.6, 0), 0.0, keys(t, 0, 0, 0.1, 12, 0.6, 0)),
        "off": {"Root": (0.0, 0.0, keys(t, 0, 0, 0.1, -0.15, 0.6, 0))},
        "scale": {"Hips": sq(keys(t, 0, 1, 0.1, 0.9, 0.25, 1.05, 0.4, 0.98, 0.6, 1))},
    }


def stunned(t):
    L = 2.0
    return {
        "Root": (0.0, 0.0, 8.0 * wave(t, L, 1)),
        "Chest": (15.0, 0.0, 0.0),
        "Head": (0.0, 15.0 * wave(t, L, 1, 0.1), 14.0 * wave(t, L, 1, 0.3)),
        "Hat": (0.0, 0.0, 15.0 + 6.0 * wave(t, L, 1, 0.45)),
        "Arm": (8.0, 0.0, 4.0 + 4.0 * wave(t, L, 1, 0.2)),
        "Forearm": (-5.0, 0.0, 0.0),
        "Sword": (30.0, 0.0, 0.0),
        "Coat_B": (5.0 * wave(t, L, 1, 0.3), 0.0, 0.0),
        "Coat_B2": (8.0 * wave(t, L, 1, 0.45), 0.0, 0.0),
        "off": {"Root": (0.0, -0.15 + 0.04 * wave(t, L, 2), 0.0)},
        "scale": {"Hips": sq(1.0 + 0.03 * wave(t, L, 2, 0.25))},
    }


def die(t):
    return {
        "Root": (keys(t, 0, 0, 0.4, -10, 2.5, 25), 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.4, -30, 2.5, 10), 0.0, 0.0),
        "Hat": (keys(t, 0, 0, 2.5, 60), 0.0, keys(t, 0, 0, 2.5, -40)),
        "Arm": (keys(t, 0, 0, 0.4, -130, 2.5, -160), 0.0, keys(t, 0, 0, 0.4, 40, 2.5, 50)),
        "Sword": (keys(t, 0, 0, 2.5, 60), 0.0, 0.0),
        "Coat_F": (keys(t, 0, 0, 2.5, -30), 0.0, 0.0),
        "Coat_S": (0.0, 0.0, keys(t, 0, 0, 2.5, 40)),
        "Coat_B": (keys(t, 0, 0, 2.5, 40), 0.0, 0.0),
        "off": {"Root": (0.0, keys(t, 0, 0, 0.4, 0.25, 2.5, -2.4), 0.0),
                "Hat": (0.0, keys(t, 0, 0, 0.4, 0.25, 1.0, 0.5, 2.5, 1.4), 0.0)},
        "scale": {"Hips": sq(keys(t, 0, 1, 0.4, 1.08, 1.2, 0.94, 2.5, 0.9))},
    }


CLIPS = [
    ("Idle", 3.0, idle, True),
    ("Move", 2.0, move, True),
    ("Attack", 1.6, attack, False),
    ("Summon", 2.0, summon, False),
    ("Hit", 0.6, hit, False),
    ("Stunned", 2.0, stunned, True),
    ("Die", 2.5, die, False),
]


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    arm, objs, rep = K.build(TAG, BONES, [(TAG + "_LOD0", fill, 1.0), (TAG + "_LOD1", fill, 0.5)], CLIPS, MIRRORED,
                            outward=True)
    K.save_and_export(TAG, arm, objs, os.path.join(HERE, TAG + ".blend"), FBX, os.path.join(HERE, "capitan_informe.json"), rep)
    for o in a:
        if o.startswith("--preview="):
            K.preview(arm, o[10:], [(TAG + "_Idle", 0.0, 180.0), (TAG + "_Idle", 0.3, 90.0), (TAG + "_Idle", 0.3, 0.0),
                                    (TAG + "_Move", 0.5, 90.0), (TAG + "_Attack", 0.6, 150.0), (TAG + "_Attack", 0.9, 150.0),
                                    (TAG + "_Summon", 1.0, 180.0)], 4.2)
    K.log(TAG, "OK")


main()
