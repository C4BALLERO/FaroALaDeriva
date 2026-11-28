# Faro a la Deriva - Faro realista (Blender). Paso "faro" (decisión docs/decisiones/Entorno realista con texturas.md,
# paso 3): mallas realistas del faro que se ponen ENCIMA de las piezas low-poly de la escena Mar (sus MeshRenderer se
# apagan; colliders, puntos, componentes de red, nombres y GUID no cambian). Ver ArtSource/Environment/Realista/
# FaroRealistaSetup.cs.
#
# Un FBX por modelo con <Nombre>_LOD0 y <Nombre>_LOD1 (mismos materiales y en el mismo orden: submalla 0, 1...):
#   Faro_Base          Piso1_Base: casco de sillería, cubierta de tablones, barandilla de hierro, rampa, torre del piso 1
#                      (zócalo de sillería, fuste encalado con puerta y ventanas, franja pintada, ménsulas y losa) y bolardo.
#                      Pivote = raíz del faro.
#   Faro_Piso2         Piso2_Taller: escalera de peldaños, galería de tablones, barandillas, puntales, columna. Pivote = faro.
#   Faro_Piso2_Remate  Franja y tejado del piso 2 (se apagan con el piso 3: van bajo Torre_Piso2/Tejado). Pivote = faro.
#   Faro_Piso3         Piso3_Timon: escalera, cubierta, barandillas, puntales, columna, franja y tejado. Pivote = faro.
#   Faro_Linterna      Linterna del haz: base, cristales con montantes, cúpula y remate. Pivote = Linterna_Haz.
#   Faro_Obra          Obra de un piso (sin construir): sillares, tablones, cubeta de mortero y andamio. Pivote = obra.
#   Faro_Timon_Rueda   Rueda del timón (gira con HelmWheelVisual). Pivote = Timon/Rueda.
#   Faro_Timon_Pedestal Pedestal (bitácora) del timón. Pivote = Timon.
# Medidas: las de LighthouseBuilder y FloorsBuilder (docs/design/Pisos del faro.md), en metros y en el espacio local
# del faro (pivote en el nivel medio del mar; rumbo 0 = +Z, 90 = +X).

import math
import os

from mathutils import Matrix, Vector

import ent_util as U
import ent_veg as V

# Materiales (nombres de Unity). Madera: el material de tablones del paso 1 (weathered_planks).
SIL, ENC, PIN = "M_Real_FaroSilleria", "M_Real_FaroEncalado", "M_Real_FaroPintura"
MAD, HIE, CRI = "M_Real_Tablones", "M_Real_FaroHierro", "M_Real_FaroCristal"

# ---- Medidas (LighthouseBuilder) ----
DECK_APOTHEM, DECK_TOP, HULL_BOTTOM = 6.5, 1.2, -1.8
RAIL_CENTER, RAIL_HEIGHT = 6.4, 1.0
RAMP_SIDE, RAMP_GAP, RAMP_WIDTH, RAMP_THICK, RAMP_SLOPE, RAMP_BOTTOM = 3, 1.8, 1.6, 0.3, 33.0, -2.1
TOWER_APOTHEM, WALL_THICK, TOWER_TOP = 2.6, 0.3, 4.8
DOOR_SIDE, DOOR_W, DOOR_H = 4, 1.3, 2.3
ROOF_APOTHEM, ROOF_TOP = 2.9, 5.1
TRIM_Y0 = 4.5
# ---- Medidas (FloorsBuilder) ----
FLOOR2, GALLERY_APOTHEM, GALLERY_THICK = 5.1, 4.5, 0.3
RAMP_START, RAMP_END, RAMP_OUTER, GAP_START = 210.0, 345.0, 3.8, 260.0
RAIL_T, RAMP_RAIL_T, RAMP_RAIL_START = 0.12, 0.1, 222.0
COLUMN2_APOTHEM, COLUMN2_TOP, ROOF2_APOTHEM, ROOF2_TOP = 1.6, 8.1, 1.9, 8.4
STAIR3_START, STAIR3_END, STAIR3_OUTER, STAIR3_RAIL_START = 175.0, 345.0, 2.6, 190.0
FLOOR3, DECK3_APOTHEM, HOLE3_START = 8.4, 3.6, 222.0
PILLAR3_APOTHEM, PILLAR3_TOP, ROOF3_APOTHEM, ROOF3_TOP = 1.0, 10.4, 1.3, 10.7


def ramp_top(b):
    t = (b - RAMP_START) / (RAMP_END - RAMP_START)
    return DECK_TOP + (FLOOR2 - DECK_TOP) * min(1.0, max(0.0, t))


def stair3_top(b):
    t = (b - STAIR3_START) / (STAIR3_END - STAIR3_START)
    return FLOOR2 + (FLOOR3 - FLOOR2) * min(1.0, max(0.0, t))


def _models():
    import ent_faro_piezas as Z
    import ent_faro_pisos as F
    import ent_faro_torre as B
    return {
        "Faro_Base": ([SIL, ENC, PIN, MAD, HIE], B.base),
        "Faro_Obra": ([SIL, MAD], B.obra),
        "Faro_Piso2": ([SIL, ENC, MAD, HIE], F.piso2),
        "Faro_Piso2_Remate": ([SIL, PIN], F.remate2),
        "Faro_Piso3": ([SIL, ENC, PIN, MAD, HIE], F.piso3),
        "Faro_Linterna": ([HIE, CRI, PIN], Z.linterna),
        "Faro_Timon_Rueda": ([MAD, HIE], Z.rueda),
        "Faro_Timon_Pedestal": ([SIL, MAD, HIE], Z.pedestal),
    }


MODELS = ["Faro_Base", "Faro_Obra", "Faro_Piso2", "Faro_Piso2_Remate", "Faro_Piso3", "Faro_Linterna",
          "Faro_Timon_Rueda", "Faro_Timon_Pedestal"]


def build(name):
    mats, fn = _models()[name]
    U.reset()
    pairs = []
    for lod in (0, 1):
        mesh = V.Mesh("%s_LOD%d" % (name, lod), mats)
        fn(mesh, lod)
        obj = mesh.finish()
        # Con W() y el exportador de ent_models (axis_forward='-Z'), Unity recibe la malla girada 180° en Y (medido: la
        # rampa salía en -X/+Z en vez de +X/-Z). En las rocas y los árboles no importaba; aquí sí (puerta, escaleras,
        # colliders): se compensa girando 180° en el eje vertical de Blender (Z).
        obj.data.transform(Matrix.Rotation(math.pi, 4, 'Z'))
        used = sorted({p.material_index for p in obj.data.polygons})
        if used != list(range(len(mats))):
            raise RuntimeError("%s LOD%d: materiales sin caras (%s de %s)" % (name, lod, used, mats))
        pairs.append((obj, mesh))
    path = V.export(pairs, name)
    lo, hi = V.unity_bounds([pairs[0][0]])
    lo, hi = Vector((-hi.x, lo.y, -hi.z)), Vector((-lo.x, hi.y, -lo.z))   # V.unity_bounds no cuenta el giro de la exportación
    U.log("%s: LOD0 %d tris, LOD1 %d tris | Unity min (%.2f, %.2f, %.2f) max (%.2f, %.2f, %.2f) -> %s"
          % (name, U.tris(pairs[0][0]), U.tris(pairs[1][0]), lo.x, lo.y, lo.z, hi.x, hi.y, hi.z,
             os.path.relpath(path, U.REPO)))
