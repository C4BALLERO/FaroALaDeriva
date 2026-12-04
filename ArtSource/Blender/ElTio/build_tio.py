# Faro a la Deriva - F4-06. El Tio de la mina: modelo, rig y clips con Blender (reproducible).
# Ficha: docs/design/characters/El Tío.md. Kit comun: ArtSource/Blender/PersonajesZona2/z2kit.py.
#
# Uso (desde la raiz del repositorio; unos segundos):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/ElTio/build_tio.py -- [--preview=<png>]
# Genera:
#   ArtSource/Blender/ElTio/ElTio.blend y tio_informe.json (tris, huesos, clips)
#   Assets/_Game/Art/Characters/ElTio/ElTio.fbx (+Y arriba, +Z adelante, 1 u = 1 m)
#   Assets/_Game/Art/Characters/ElTio/Textures/Tio_Paleta.png y Tio_Emision.png (paleta 4x4, 64 px)
# Despues, en Unity: ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs (entrada "Tio").
#
# El Tio es una figura de la cultura minera boliviana: un espiritu neutral y respetado, dueno del mineral, no un
# monstruo. Se modela como las figuras de barro de las bocaminas: sentado, macizo y sereno, de tierra roja, con
# cuernos, ojos grandes de mineral, boca abierta (donde los mineros le dejan ofrendas), barba corta, un aguayo sobre
# los hombros y serpentinas de la ch'alla. Nada de rasgos grotescos.
# Forma (style.md 3.2 y 3.3): figura sentada, cuadrada y estable; 1,6 m desde el asiento hasta la punta de los cuernos
# (~2,4 m de pie). Pivote en el asiento (bajo la cadera), mira a +Z: va como hijo de Ancla_Tio en Altar_Tio (los pies
# llegan a la tarima, 0,45 m mas abajo). Sombreado plano y una paleta de 4x4 colores: celdas en PALETTE.
# Clips: Idle (bucle), Bless (bendicion: ofrece la mano a la ofrenda y asiente) y Angry (enfado: se inclina con los
# cuernos por delante y aprieta los punos).

import os
import sys

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "PersonajesZona2"))
import z2kit as K                                     # noqa: E402
from z2kit import keys, wave, bump                     # noqa: E402

TAG = "ElTio"
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
ART = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", TAG)
FBX = os.path.join(ART, TAG + ".fbx")

# Paleta (style.md 1.6, mina del Tio): celda -> color
PALETTE = [
    "#8E3B2E",  # 0 tierra roja del mineral (cuerpo)
    "#6A2A22",  # 1 tierra roja en sombra (cejas, anillos de los cuernos)
    "#C9A27A",  # 2 cuerno (hueso calido, no amarillo)
    "#E0603A",  # 3 ojos de mineral (emisivos)
    "#B83A6B",  # 4 aguayo magenta
    "#2E7D6B",  # 5 aguayo verde
    "#C8643C",  # 6 aguayo naranja
    "#2A1512",  # 7 boca
    "#3B2A22",  # 8 barba
    "#E8DCC4",  # 9 dientes
    "#4A3328",  # 10 botas
    "#1A0E0C",  # 11 pupilas
    "#E8E2D0",  # 12 franjas claras del aguayo y serpentinas
    None, None, None,
]
EMISSIVE = [None, None, None, "#E0603A"]
BODY, SHADE, HORN, EYE, MAG, GREEN, ORANGE, MOUTH, BEARD, TEETH, BOOT, PUPIL, LIGHT = range(13)

SPINE = [(0.0, 0.15, -0.05), (0.0, 0.40, -0.05), (0.0, 0.70, -0.02), (0.0, 0.95, 0.0)]
HIP, KNEE, ANKLE = (0.20, 0.15, 0.0), (0.22, 0.12, 0.42), (0.22, -0.38, 0.46)
SHOULDER, ELBOW, WRIST = (0.40, 0.86, -0.02), (0.50, 0.52, 0.02), (0.29, 0.36, 0.26)


def side(p, sx):
    return (sx * p[0], p[1], p[2])


BONES = [
    ("Root", (0.0, 0.0, 0.0), None),
    ("Hips", SPINE[0], "Root"),
    ("Spine", SPINE[1], "Hips"),
    ("Chest", SPINE[2], "Spine"),
    ("Neck", SPINE[3], "Chest"),
    ("Head", (0.0, 1.10, 0.04), "Neck"),
    ("Jaw", (0.0, 1.02, 0.12), "Head"),
]
for _sx, _t in ((-1.0, "L"), (1.0, "R")):
    BONES += [
        ("Thigh_" + _t, side(HIP, _sx), "Hips"),
        ("Shin_" + _t, side(KNEE, _sx), "Thigh_" + _t),
        ("Foot_" + _t, side(ANKLE, _sx), "Shin_" + _t),
        ("Arm_" + _t, side(SHOULDER, _sx), "Chest"),
        ("Forearm_" + _t, side(ELBOW, _sx), "Arm_" + _t),
        ("Hand_" + _t, side(WRIST, _sx), "Forearm_" + _t),
    ]
MIRRORED = ["Thigh", "Shin", "Foot", "Arm", "Forearm", "Hand"]


def fill(mb):
    sw = K.chain_w(SPINE, ["Hips", "Spine", "Chest", "Neck"])
    # Tronco macizo: vientre, pecho y hombros (superelipsoides: masa cuadrada, como tallado)
    mb.ellip((0.0, 0.22, 0.0), (0.38, 0.20, 0.32), 12, 6, BODY, {"Hips": 1.0}, e=0.7)
    mb.ellip((0.0, 0.58, -0.02), (0.42, 0.36, 0.29), 14, 8, BODY, sw, e=0.6)
    mb.ellip((0.0, 0.86, -0.03), (0.46, 0.12, 0.26), 14, 5, BODY, {"Chest": 1.0}, e=0.7)
    # Aguayo sobre hombros y espalda, a franjas, anudado delante
    prof = [(0.50, 0.46), (0.58, 0.47), (0.66, 0.475), (0.74, 0.47), (0.82, 0.44), (0.89, 0.38), (0.95, 0.28)]
    bands = [MAG, LIGHT, GREEN, ORANGE, LIGHT, MAG]
    mb.lathe((0.0, 0.0, -0.03), prof, 18, lambda j, i: bands[min(j, len(bands) - 1)],
             lambda p, j: {"Chest": 1.0} if p[1] > 0.62 else {"Spine": 0.4, "Chest": 0.6}, sz=0.74,
             phi=(62.0, 298.0), two_sided=True)
    mb.ellip((0.0, 0.80, 0.25), (0.08, 0.065, 0.05), 8, 5, MAG, {"Chest": 1.0})
    for sx in (-1.0, 1.0):
        mb.slab([(sx * 0.02, 0.78, 0.28), (sx * 0.09, 0.62, 0.27), (sx * 0.04, 0.60, 0.27)], (0.0, 0.0, 0.02),
                GREEN if sx > 0 else ORANGE, {"Chest": 1.0})
    # Cuello y cabeza grande
    mb.ellip((0.0, 0.97, 0.0), (0.16, 0.10, 0.15), 10, 5, BODY, {"Neck": 1.0})
    mb.ellip((0.0, 1.14, 0.04), (0.25, 0.24, 0.22), 14, 9, BODY, {"Head": 1.0}, e=0.75)
    mb.ellip((0.0, 1.225, 0.20), (0.21, 0.045, 0.07), 10, 4, SHADE, {"Head": 1.0})
    mb.ellip((0.0, 1.08, 0.25), (0.05, 0.065, 0.055), 8, 5, BODY, {"Head": 1.0})
    for sx in (-1.0, 1.0):
        ex = sx * 0.095
        mb.ellip((ex, 1.15, 0.235), (0.06, 0.065, 0.045), 10, 6, EYE, {"Head": 1.0})
        mb.slab([(ex - 0.014, 1.178, 0.281), (ex + 0.014, 1.178, 0.281), (ex, 1.122, 0.281)], (0.0, 0.0, 0.008),
                PUPIL, {"Head": 1.0})
        # Orejas en punta y cuernos anillados que se abren hacia arriba
        mb.cone((sx * 0.22, 1.15, 0.0), (sx * 0.36, 1.23, -0.05), 0.05, 5, BODY, {"Head": 1.0})
        mb.tube([(sx * 0.13, 1.30, 0.02), (sx * 0.24, 1.40, 0.0), (sx * 0.31, 1.52, -0.03), (sx * 0.29, 1.62, -0.06)],
                [0.075, 0.055, 0.035, 0.0], 7, lambda j, k: HORN if j % 2 == 0 else SHADE, {"Head": 1.0}, cap0=False)
    # Boca abierta con dientes, barbilla y barba corta
    mb.ellip((0.0, 0.995, 0.205), (0.10, 0.045, 0.04), 10, 5, MOUTH, {"Head": 0.5, "Jaw": 0.5})
    mb.slab([(-0.07, 1.025, 0.236), (0.07, 1.025, 0.236), (0.07, 1.008, 0.238), (-0.07, 1.008, 0.238)],
            (0.0, 0.0, 0.01), TEETH, {"Head": 1.0})
    mb.ellip((0.0, 0.95, 0.16), (0.14, 0.06, 0.10), 10, 5, BODY, {"Jaw": 1.0})
    mb.cone((0.0, 0.93, 0.22), (0.0, 0.76, 0.26), 0.05, 6, BEARD, {"Jaw": 1.0})
    for sx, t in ((-1.0, "L"), (1.0, "R")):
        # Brazos con los codos abiertos y las manos de tres dedos sobre las rodillas
        sh, el, wr = side(SHOULDER, sx), side(ELBOW, sx), side(WRIST, sx)
        aw = K.chain_w([sh, el, wr], ["Arm_" + t, "Forearm_" + t, "Hand_" + t])
        mb.tube([sh, (sx * 0.48, 0.70, -0.02), el, (sx * 0.40, 0.42, 0.16), wr], [0.13, 0.115, 0.105, 0.095, 0.085],
                8, BODY, aw)
        hc = (sx * 0.26, 0.32, 0.34)
        mb.ellip(hc, (0.09, 0.055, 0.10), 8, 5, BODY, {"Hand_" + t: 1.0})
        for dx in (-0.045, 0.0, 0.045):
            f0 = (hc[0] + dx, 0.31, 0.41)
            mb.tube([f0, (f0[0], 0.29, 0.46), (f0[0], 0.25, 0.48)], [0.028, 0.024, 0.0], 5, BODY, {"Hand_" + t: 1.0},
                    cap0=False)
        # Piernas: muslos sobre el banco, rodillas, espinillas colgando y botas
        hp, kn, an = side(HIP, sx), side(KNEE, sx), side(ANKLE, sx)
        mb.tube([(hp[0], hp[1], -0.02), (sx * 0.21, 0.14, 0.20), kn], [0.16, 0.15, 0.13], 8, BODY,
                K.chain_w([hp, kn], ["Thigh_" + t, "Shin_" + t]))
        mb.ellip((kn[0], kn[1], kn[2] + 0.02), (0.13, 0.13, 0.12), 8, 5, BODY, {"Shin_" + t: 1.0})
        mb.tube([kn, (sx * 0.22, -0.12, 0.46), (sx * 0.22, -0.34, 0.47)], [0.12, 0.105, 0.095], 8, BODY,
                K.chain_w([kn, an], ["Shin_" + t, "Foot_" + t]))
        mb.ellip((sx * 0.22, -0.42, 0.54), (0.10, 0.07, 0.16), 8, 5, BOOT, {"Foot_" + t: 1.0}, e=0.8)
        # Serpentinas de la ch'alla sobre los hombros
        mb.tube([(sx * 0.30, 0.95, -0.10), (sx * 0.34, 0.96, 0.10), (sx * 0.33, 0.78, 0.25), (sx * 0.29, 0.56, 0.29),
                 (sx * 0.32, 0.42, 0.27)], [0.018] * 5, 4, ORANGE if sx > 0 else LIGHT, {"Chest": 1.0})
        mb.tube([(sx * 0.18, 0.97, -0.12), (sx * 0.21, 0.99, 0.09), (sx * 0.17, 0.82, 0.25), (sx * 0.13, 0.62, 0.30)],
                [0.016] * 4, 4, GREEN if sx > 0 else MAG, {"Chest": 1.0})


# ---------- clips ----------

def idle(t):
    L = 4.0
    b = wave(t, L, 1)
    return {
        "Spine": (1.5 * b, 0.0, 0.0),
        "Head": (-1.5 * b, 5.0 * wave(t, L, 1, 0.3), 2.5 * wave(t, L, 1, 0.6)),
        "Jaw": (2.0 + wave(t, L, 2, 0.1), 0.0, 0.0),
        "Arm": (wave(t, L, 1, 0.2), 0.0, 0.0),
        "Hand": (3.0 * max(0.0, wave(t, L, 2, 0.2)), 0.0, 0.0),
        "scale": {"Chest": (1.0 + 0.015 * b, 1.0 + 0.01 * b, 1.0 + 0.015 * b)},
    }


def bless(t):
    a = keys(t, 0, 0, 0.6, 1, 1.8, 1, 2.6, 0)
    return {
        "Spine": (6.0 * a, 0.0, 0.0),
        "Head": (keys(t, 0, 0, 0.6, 0, 0.9, 14, 1.3, 0, 1.6, 10, 1.9, 0, 2.6, 0), 0.0, 0.0),
        "Jaw": (2.0 + 6.0 * a, 0.0, 0.0),
        "Arm_R": (-40.0 * a - 8.0 * bump(t, 1.2, 0.3), 0.0, 8.0 * a),
        "Forearm_R": (0.0, 0.0, 0.0),
        "Hand_R": (-10.0 * a, 0.0, 0.0),
        "Arm_L": (-15.0 * a, 0.0, -20.0 * a),
        "Forearm_L": (-20.0 * a, 0.0, 0.0),
        "Hand_L": (10.0 * a, 0.0, 0.0),
    }


def angry(t):
    L = 2.2
    a = keys(t, 0, 0, 0.35, 1, 1.6, 1, 2.2, 0)
    return {
        "Spine": (18.0 * a, 0.0, 0.0),
        "Chest": (10.0 * a, 6.0 * wave(t, L, 7) * a, 0.0),
        "Head": (20.0 * a, 0.0, 0.0),
        "Jaw": (2.0 + 18.0 * a, 0.0, 0.0),
        "Arm": (-20.0 * a, 0.0, 30.0 * a),
        "Forearm": (-30.0 * a, 0.0, 0.0),
        "Hand": (20.0 * a, 0.0, 0.0),
        "off": {"Root": (0.0, 0.03 * a, 0.0)},
    }


CLIPS = [
    ("Idle", 4.0, idle, True),
    ("Bless", 2.6, bless, False),
    ("Angry", 2.2, angry, False),
]


def main():
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    K.PREVIEW_PALETTE = PALETTE
    arm, objs, rep = K.build(TAG, BONES, [(TAG + "_LOD0", fill, 1.0), (TAG + "_LOD1", fill, 0.5)], CLIPS, MIRRORED,
                             smooth=False)
    os.makedirs(os.path.join(ART, "Textures"), exist_ok=True)
    K.write_palette(os.path.join(ART, "Textures", "Tio_Paleta.png"), PALETTE)
    K.write_palette(os.path.join(ART, "Textures", "Tio_Emision.png"), EMISSIVE)
    K.save_and_export(TAG, arm, objs, os.path.join(HERE, TAG + ".blend"), FBX, os.path.join(HERE, "tio_informe.json"), rep)
    for o in a:
        if o.startswith("--preview="):
            K.preview(arm, o[10:], [(TAG + "_Idle", 0.0, 180.0), (TAG + "_Idle", 0.5, 90.0), (TAG + "_Idle", 0.5, 0.0),
                                    (TAG + "_Bless", 1.2, 150.0), (TAG + "_Bless", 1.2, 90.0), (TAG + "_Angry", 1.0, 150.0),
                                    (TAG + "_Angry", 1.0, 90.0)], 2.2)
    K.log(TAG, "OK")


main()
