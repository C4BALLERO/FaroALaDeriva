# Faro a la Deriva - F4-06. Bebedor de Luz: modelo, rig y clips con Blender (reproducible).
# Ficha: docs/design/characters/Bebedor de Luz.md. Kit comun: ArtSource/Blender/PersonajesZona2/z2kit.py.
#
# Uso (desde la raiz del repositorio; unos segundos):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/BebedorDeLuz/build_bebedor.py -- [--preview=<png>]
# Genera:
#   ArtSource/Blender/BebedorDeLuz/BebedorDeLuz.blend y bebedor_informe.json (tris, huesos, clips)
#   Assets/_Game/Art/Characters/BebedorDeLuz/BebedorDeLuz.fbx (+Y arriba, +Z adelante, 1 u = 1 m)
# Despues, en Unity: ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs (entrada "Bebedor").
#
# Forma (style.md 3.3): 2,0 m, gota invertida que flota con un cuello largo que se estira hacia la lampara; sin
# piernas. La bolsa del vientre es el nucleo (cian vacia; el material Bebedor_Lleno la pone amarilla). Pivote a los
# pies (la punta de la cola casi toca el suelo); la IA sube la raiz para volar hacia la lampara. "Mouth" es el punto
# que se pega a la lampara.
# Angulos de los clips (euler de Unity, grados): X + = hacia delante/abajo, Z + = hacia fuera en los brazos.
#
# Rubber Hose (RH-06, docs/Dirección Rubber Hose.md): ojos ovalados mas grandes con UV de ojo de dibujo (el material
# activa _ECO_EYE: anillo de tinta y pupila en cuna), brazos en arco de manguera con pesos de transicion ancha
# (z2kit.arc / hose_w) y squash/stretch con volumen constante en el hueso Body (lleva todo el cuerpo) para anticipar y
# recuperar. Las duraciones de los clips y los tiempos de impacto (lanzamiento a 0,42-0,45 s, mordisco hasta 0,7 s) no
# cambian; los huesos y sus pivotes tampoco.

import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "PersonajesZona2"))
import z2kit as K                                     # noqa: E402
from z2kit import keys, wave, bump, smoothstep, sq     # noqa: E402

TAG = "BebedorDeLuz"
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
FBX = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", TAG, TAG + ".fbx")

CORE = (1.0, 0.0, 0.0)
BODY = (0.0, 0.0, 0.0)

NECK = [(0.0, 1.22, 0.02), (0.0, 1.46, 0.10), (0.0, 1.66, 0.24), (0.0, 1.81, 0.38)]
TAIL = [(0.0, 0.42, 0.0), (0.0, 0.22, -0.03), (0.0, 0.02, -0.10)]
SHOULDER = (0.19, 1.08, 0.04)
HAND = (0.32, 0.72, 0.16)

BONES = [
    ("Root", (0.0, 0.0, 0.0), None),
    ("Body", (0.0, 0.80, 0.0), "Root"),
    ("Bag", (0.0, 0.60, 0.08), "Body"),
    ("Tail1", TAIL[0], "Body"),
    ("Tail2", TAIL[1], "Tail1"),
    ("Neck1", NECK[0], "Body"),
    ("Neck2", NECK[1], "Neck1"),
    ("Neck3", NECK[2], "Neck2"),
    ("Head", NECK[3], "Neck3"),
    ("Mouth", (0.0, 1.83, 0.56), "Head"),
    ("Arm_L", (-SHOULDER[0], SHOULDER[1], SHOULDER[2]), "Body"),
    ("Hand_L", (-HAND[0], HAND[1], HAND[2]), "Arm_L"),
    ("Arm_R", SHOULDER, "Body"),
    ("Hand_R", HAND, "Arm_R"),
]
MIRRORED = ["Arm", "Hand"]


def fill(mb):
    # Cuerpo: gota invertida, mas deshilachada hacia la punta de abajo
    prof = [(0.16, 0.0), (0.24, 0.06), (0.36, 0.12), (0.52, 0.18), (0.70, 0.23), (0.88, 0.26), (1.02, 0.265),
            (1.14, 0.24), (1.24, 0.18), (1.31, 0.10), (1.34, 0.0)]

    def body_w(p, j):
        y = p[1]
        w = {"Body": 1.0}
        if y < 0.55:
            w = K.blend_w(w, {"Tail1": 1.0}, smoothstep(0.55, 0.3, y))
        if y > 1.15:
            w = K.blend_w(w, {"Neck1": 1.0}, 0.6 * smoothstep(1.15, 1.32, y))
        return w

    mb.lathe((0.0, 0.0, 0.0), prof, 16, lambda j, i: (0.0, smoothstep(0.6, 0.2, prof[j][0]), 0.0), body_w, sz=0.85)
    # Bolsa de luz (nucleo) asomando por el vientre
    mb.ellip((0.0, 0.60, 0.10), (0.17, 0.20, 0.16), 14, 9, CORE, {"Bag": 1.0})
    # Gorguera de puntas alrededor de la base del cuello (lenguaje de los ecos: triangulos)
    for k in range(7):
        a = K.math.radians(-150.0 + k * 50.0)
        if abs(a) < K.math.radians(25.0):
            continue
        base = (0.17 * K.math.sin(a), 1.19, 0.15 * K.math.cos(a))
        tip = (0.33 * K.math.sin(a), 1.33, 0.29 * K.math.cos(a))
        mb.cone(base, tip, 0.045, 4, (0.0, 0.3, 0.0), {"Body": 0.5, "Neck1": 0.5}, attr_tip=(0.0, 0.8, 0.0))
    # Cuello largo
    mb.tube(NECK, [0.12, 0.10, 0.09, 0.085], 9, BODY, K.chain_w(NECK, ["Neck1", "Neck2", "Neck3", "Head"]),
            cap0=False, cap1=False)
    # Cabeza, embudo de la boca y ojos ovalados
    mb.ellip(NECK[3], (0.14, 0.13, 0.15), 12, 8, BODY, {"Head": 1.0}, lumpy=0.05, seed=3)
    mouth = [(0.0, 1.82, 0.47), (0.0, 1.83, 0.57), (0.0, 1.845, 0.66)]
    mb.tube(mouth, [0.07, 0.085, 0.125], 10, lambda j, k: (0.4, 0.0, 0.0) if j == 2 else BODY,
            lambda p, j: {"Head": 1.0} if j == 0 else {"Mouth": 1.0}, cap0=False)
    for k in range(6):
        a = K.math.radians(30.0 + k * 60.0)
        base = (0.12 * K.math.cos(a), 1.845 + 0.12 * K.math.sin(a), 0.66)
        tip = (0.07 * K.math.cos(a), 1.845 + 0.07 * K.math.sin(a), 0.72)
        mb.cone(base, tip, 0.02, 3, BODY, {"Mouth": 1.0})
    # Ojos ovalados de dibujo (RH-06): mas altos que anchos, con UV de ojo para la pupila en cuna
    for sx in (-1.0, 1.0):
        mb.ellip((sx * 0.08, 1.905, 0.47), (0.042, 0.056, 0.03), 10, 7, CORE, {"Head": 1.0}, eye_uv=True)
    # Brazos finos en arco de manguera (sin codo) que cuelgan, con tres garras
    for sx, t in ((-1.0, "L"), (1.0, "R")):
        sh = (sx * SHOULDER[0], SHOULDER[1], SHOULDER[2])
        hd = (sx * HAND[0], HAND[1], HAND[2])
        path = K.arc(sh, (sx * 0.34, 0.90, 0.08), hd, 7)
        radii = [K.lerp(0.05, 0.032, k / 6.0) for k in range(7)]
        mb.tube(path, radii, 6, BODY, K.hose_w([sh, hd], ["Arm_" + t, "Hand_" + t], [0.16]), cap0=False)
        for dx, dy, dz in ((-0.02, -0.15, 0.07), (0.04, -0.14, -0.02), (-0.05, -0.13, -0.06)):
            mb.cone(hd, (hd[0] + sx * dx, hd[1] + dy, hd[2] + dz), 0.02, 4, BODY, {"Hand_" + t: 1.0},
                    attr_tip=(0.0, 0.5, 0.0))
    # Jirones de la cola
    tw = K.chain_w(TAIL, ["Tail1", "Tail2", "Tail2"])
    for end in ((0.07, 0.03, -0.12), (-0.08, 0.06, -0.07), (0.0, 0.0, -0.18)):
        mid = (end[0] * 0.5, 0.17, end[2] * 0.6 - 0.02)
        mb.tube([(0.0, 0.30, 0.0), mid, end], [0.05, 0.03, 0.0], 5, lambda j, k: (0.0, 0.6 + 0.2 * j, 0.0), tw,
                cap0=False)


def pb(u, c, w):
    """Campana periodica (u y c en fracciones de ciclo)."""
    d = abs((u - c + 0.5) % 1.0 - 0.5)
    return bump(d, 0.0, w)


def idle(t):
    L = 2.4
    w2 = wave(t, L, 2)
    return {
        "Root": (2.0 * wave(t, L, 1, 0.25), 0.0, 2.0 * wave(t, L, 1, 0.5)),
        "Neck1": (4.0 * wave(t, L, 1, 0.1), 6.0 * wave(t, L, 1, 0.3), 3.0 * wave(t, L, 1, 0.2)),
        "Neck2": (5.0 * wave(t, L, 1, 0.2), 5.0 * wave(t, L, 1, 0.4), 3.0 * wave(t, L, 1, 0.3)),
        "Neck3": (4.0 * wave(t, L, 1, 0.3), 4.0 * wave(t, L, 1, 0.5), 2.0 * wave(t, L, 1, 0.4)),
        "Head": (-6.0 * wave(t, L, 1, 0.3), -8.0 * wave(t, L, 1, 0.55), 0.0),
        "Arm": (6.0 * wave(t, L, 1, 0.15), 0.0, 6.0 + 4.0 * wave(t, L, 1, 0.3)),
        "Hand": (8.0 * wave(t, L, 1, 0.3), 0.0, 0.0),
        "Tail1": (8.0 * wave(t, L, 1, 0.35), 0.0, 6.0 * wave(t, L, 1, 0.6)),
        "Tail2": (12.0 * wave(t, L, 1, 0.5), 0.0, 10.0 * wave(t, L, 1, 0.75)),
        "off": {"Root": (0.0, 0.05 * wave(t, L, 1), 0.0)},
        "scale": {"Bag": (1.0 + 0.05 * w2, 1.0 + 0.05 * w2, 1.0 + 0.05 * w2),
                  "Mouth": (1.0 + 0.05 * wave(t, L, 2, 0.1),) * 3,
                  "Body": sq(1.0 + 0.025 * wave(t, L, 1, -0.1))},
    }


def move(t):
    L = 1.6
    return {
        "Root": (16.0 + 3.0 * wave(t, L, 2), 0.0, 3.0 * wave(t, L, 1)),
        "Neck1": (22.0 + 3.0 * wave(t, L, 2, 0.1), 6.0 * wave(t, L, 1), 0.0),
        "Neck2": (12.0 + 3.0 * wave(t, L, 2, 0.2), 4.0 * wave(t, L, 1, 0.1), 0.0),
        "Neck3": (-18.0, 2.0 * wave(t, L, 1, 0.2), 0.0),
        "Head": (-22.0 - 3.0 * wave(t, L, 2, 0.3), -8.0 * wave(t, L, 1, 0.1), 0.0),
        "Arm": (-40.0 + 8.0 * wave(t, L, 2, 0.2), 0.0, 12.0),
        "Hand": (-20.0 + 6.0 * wave(t, L, 2, 0.35), 0.0, 0.0),
        "Tail1": (-25.0 + 10.0 * wave(t, L, 2, 0.3), 0.0, 8.0 * wave(t, L, 1, 0.3)),
        "Tail2": (-30.0 + 15.0 * wave(t, L, 2, 0.5), 0.0, 12.0 * wave(t, L, 1, 0.5)),
        "off": {"Root": (0.0, 0.04 * wave(t, L, 2, 0.25), 0.0)},
        "scale": {"Bag": (1.0 + 0.03 * wave(t, L, 2),) * 3, "Body": sq(1.04 + 0.02 * wave(t, L, 2, 0.15))},
    }


def attack(t):
    # Anticipa (0-0,3: se encoge y echa el cuello atras), se lanza con el cuello (0,3-0,45, se estira), muerde (hasta
    # 0,7) y vuelve con una recuperacion que se pasa un poco (0,86) antes de asentarse. Tiempos de impacto sin cambios.
    return {
        "Root": (keys(t, 0, 0, 0.3, -10, 0.45, 14, 0.7, 12, 0.86, -3, 1.0, 0), 0.0, 0.0),
        "Neck1": (keys(t, 0, 0, 0.3, -26, 0.42, 40, 0.7, 36, 0.86, -6, 1.0, 0), 0.0, 0.0),
        "Neck2": (keys(t, 0, 0, 0.3, -18, 0.44, 22, 0.7, 20, 0.86, -4, 1.0, 0), 0.0, 0.0),
        "Neck3": (keys(t, 0, 0, 0.3, -12, 0.45, -10, 0.7, -8, 1.0, 0), 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.3, -16, 0.45, -30, 0.7, -26, 0.86, 5, 1.0, 0), 0.0, 0.0),
        "Arm": (keys(t, 0, 0, 0.3, -20, 0.45, -70, 0.7, -65, 0.86, 8, 1.0, 0), 0.0, keys(t, 0, 0, 0.3, 24, 0.45, 8, 1.0, 0)),
        "Hand": (keys(t, 0, 0, 0.3, 15, 0.45, -30, 0.7, -30, 0.86, 10, 1.0, 0), 0.0, 0.0),
        "Tail1": (keys(t, 0, 0, 0.3, 10, 0.45, -30, 0.7, -25, 0.88, 6, 1.0, 0), 0.0, 0.0),
        "Tail2": (keys(t, 0, 0, 0.3, 15, 0.5, -35, 0.75, -30, 0.92, 10, 1.0, 0), 0.0, 0.0),
        "off": {"Root": (0.0, 0.0, keys(t, 0, 0, 0.3, -0.07, 0.45, 0.14, 0.7, 0.12, 0.86, -0.02, 1.0, 0))},
        "scale": {"Mouth": (keys(t, 0, 1, 0.3, 0.85, 0.42, 1.45, 0.55, 1.1, 0.62, 1.35, 0.7, 1.1, 1.0, 1),) * 3,
                  "Body": sq(keys(t, 0, 1, 0.3, 0.88, 0.45, 1.13, 0.7, 1.05, 0.84, 0.95, 1.0, 1))},
    }


def drink(t):
    # Pegado a la lampara: dos tragos por ciclo; el bulto baja por el cuello hasta la bolsa
    L = 1.2
    u = (2.0 * t / L) % 1.0
    g = {k: pb(u, c, 0.18) for k, c in (("Mouth", 0.08), ("Neck3", 0.25), ("Neck2", 0.4), ("Neck1", 0.55), ("Bag", 0.72))}
    return {
        "Root": (10.0, 0.0, 2.0 * wave(t, L, 4)),
        "Neck1": (30.0 + 2.0 * g["Neck1"], 0.0, 0.0),
        "Neck2": (18.0, 0.0, 0.0),
        "Neck3": (-6.0 - 3.0 * g["Neck3"], 0.0, 0.0),
        "Head": (-26.0 + 4.0 * g["Mouth"], 0.0, 0.0),
        "Arm": (-60.0 + 4.0 * wave(t, L, 2, 0.4), 0.0, 6.0),
        "Hand": (-35.0, 0.0, 0.0),
        "Tail1": (-6.0 + 6.0 * wave(t, L, 2, 0.6), 0.0, 4.0 * wave(t, L, 1)),
        "Tail2": (-8.0 + 10.0 * wave(t, L, 2, 0.8), 0.0, 8.0 * wave(t, L, 1, 0.3)),
        "off": {"Root": (0.0, 0.02 * wave(t, L, 2, 0.6), 0.10)},
        "scale": {"Mouth": (1.05 + 0.3 * g["Mouth"],) * 3,
                  "Neck3": (1.0 + 0.3 * g["Neck3"], 1.0, 1.0 + 0.3 * g["Neck3"]),
                  "Neck2": (1.0 + 0.3 * g["Neck2"], 1.0, 1.0 + 0.3 * g["Neck2"]),
                  "Neck1": (1.0 + 0.25 * g["Neck1"], 1.0, 1.0 + 0.25 * g["Neck1"]),
                  "Bag": (1.0 + 0.14 * g["Bag"],) * 3,
                  "Body": sq(1.0 - 0.04 * g["Bag"])},
    }


def hit(t):
    return {
        "Root": (keys(t, 0, 0, 0.08, -18, 0.5, 0), 0.0, keys(t, 0, 0, 0.1, 6, 0.5, 0)),
        "Neck1": (keys(t, 0, 0, 0.1, -20, 0.5, 0), 0.0, 0.0),
        "Neck2": (keys(t, 0, 0, 0.12, -10, 0.5, 0), 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.12, -15, 0.5, 0), 0.0, keys(t, 0, 0, 0.12, -10, 0.5, 0)),
        "Arm": (keys(t, 0, 0, 0.08, -35, 0.5, 0), 0.0, keys(t, 0, 0, 0.08, 30, 0.5, 0)),
        "Tail1": (keys(t, 0, 0, 0.1, 20, 0.5, 0), 0.0, 0.0),
        "off": {"Root": (0.0, 0.0, keys(t, 0, 0, 0.08, -0.12, 0.5, 0))},
        "scale": {"Bag": (keys(t, 0, 1, 0.08, 1.15, 0.2, 0.92, 0.5, 1),) * 3,
                  "Body": sq(keys(t, 0, 1, 0.08, 0.87, 0.2, 1.07, 0.34, 0.98, 0.5, 1))},
    }


def stunned(t):
    L = 1.6
    return {
        "Root": (6.0 * wave(t, L, 1, 0.25), 0.0, 10.0 * wave(t, L, 1)),
        "Neck1": (35.0 + 5.0 * wave(t, L, 1, 0.2), 0.0, 0.0),
        "Neck2": (25.0, 0.0, 6.0 * wave(t, L, 1, 0.4)),
        "Neck3": (10.0, 0.0, 0.0),
        "Head": (0.0, 25.0 * wave(t, L, 1, 0.25), 10.0 * wave(t, L, 1)),
        "Arm": (10.0, 0.0, 2.0 + 4.0 * wave(t, L, 1, 0.5)),
        "Hand": (15.0, 0.0, 0.0),
        "Tail1": (6.0 * wave(t, L, 1, 0.5), 0.0, 8.0 * wave(t, L, 1, 0.3)),
        "Tail2": (8.0 * wave(t, L, 1, 0.7), 0.0, 12.0 * wave(t, L, 1, 0.5)),
        "off": {"Root": (0.0, -0.08 + 0.03 * wave(t, L, 2), 0.0)},
        "scale": {"Bag": (0.92 + 0.04 * wave(t, L, 2),) * 3, "Body": sq(1.0 + 0.04 * wave(t, L, 2, 0.25))},
    }


def die(t):
    s = keys(t, 0, 1, 0.3, 1.05, 1.4, 0.55)
    return {
        "Root": (keys(t, 0, 0, 0.3, -15, 1.4, 25), 0.0, keys(t, 0, 0, 1.4, 12)),
        "Neck1": (keys(t, 0, 0, 0.3, -30, 1.4, 60), 0.0, 0.0),
        "Neck2": (keys(t, 0, 0, 0.3, -15, 1.4, 40), 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.3, -20, 1.4, 30), 0.0, 0.0),
        "Arm": (keys(t, 0, 0, 0.3, -80, 1.4, 10), 0.0, keys(t, 0, 0, 0.3, 40, 1.4, 5)),
        "Tail1": (keys(t, 0, 0, 0.3, 20, 1.4, -20), 0.0, 0.0),
        "off": {"Root": (0.0, keys(t, 0, 0, 0.25, 0.12, 1.4, -0.45), 0.0)},
        "scale": {"Root": (s, s, s), "Bag": (keys(t, 0, 1, 0.25, 1.3, 1.4, 0.3),) * 3,
                  "Body": sq(keys(t, 0, 1, 0.25, 1.1, 0.6, 0.9, 1.4, 0.95))},
    }


CLIPS = [
    ("Idle", 2.4, idle, True),
    ("Move", 1.6, move, True),
    ("Attack", 1.0, attack, False),
    ("Drink", 1.2, drink, True),
    ("Hit", 0.5, hit, False),
    ("Stunned", 1.6, stunned, True),
    ("Die", 1.4, die, False),
]


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    arm, objs, rep = K.build(TAG, BONES, [(TAG + "_LOD0", fill, 1.0), (TAG + "_LOD1", fill, 0.5)], CLIPS, MIRRORED,
                            outward=True)
    K.save_and_export(TAG, arm, objs, os.path.join(HERE, TAG + ".blend"), FBX, os.path.join(HERE, "bebedor_informe.json"), rep)
    for o in a:
        if o.startswith("--preview="):
            K.preview(arm, o[10:], [(TAG + "_Idle", 0.0, 180.0), (TAG + "_Idle", 0.3, 90.0), (TAG + "_Move", 0.4, 90.0),
                                    (TAG + "_Attack", 0.5, 90.0), (TAG + "_Drink", 0.3, 90.0), (TAG + "_Stunned", 0.4, 150.0),
                                    (TAG + "_Die", 1.0, 120.0)], 2.1)
    K.log(TAG, "OK")


main()
