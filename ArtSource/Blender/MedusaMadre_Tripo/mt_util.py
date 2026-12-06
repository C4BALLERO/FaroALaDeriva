# Faro a la Deriva - Medusa Madre (medusa de Tripo, RH-06): utilidades comunes (rutas, medidas, log, ejes).
# Se trabaja en Blender con la medusa ya colocada: 1 unidad = 1 m, Z arriba, mira a -Y (hacia el faro), su izquierda
# es +X. En Unity: x = -X, y = Z, z = -Y (to_unity / from_unity).
import os
import time
import numpy as np
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
# Fuente: la medusa rosa con espinas importada en Tripo Studio, rigada alli (topologia aquatic, 94 huesos) y con su
# preset:aquatic:march (fotogramas 1-30 a 24 fps).
SRC_FBX = os.path.join(REPO, "ArtSource", "Tripo", "MedusaMadre_RH", "MedusaMadre_Tripo_March.fbx")
ART = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "MedusaMadre")
FBX_OUT = os.path.join(ART, "MedusaMadreTripo.fbx")
JSON_OUT = os.path.join(HERE, "medusa_madre_tripo.json")
BLEND_OUT = os.path.join(HERE, "MedusaMadreTripo.blend")
TRIPO_MODEL = "01a242bd-27ae-7ead-8db1-843ddc40b760"
TRIPO_IMPORTED = "01a242bc-8652-7ea1-909c-b25564307bdd"

FPS = 30
TRIPO_FPS = 24

# Escala y altura. El FBX de Tripo mide 0,88 x 0,90 x 1,0 (cuernos incluidos): campana de radio ~0,29 entre z 0,46
# (borde) y 0,86 (cupula), corona hasta 1,0 y hebras colgando hasta 0. Escala 13,5: campana de 7,8 m de diametro
# (ficha y style.md 3.3: 8 m) y 13,5 m de alto en total (14 m). La altura se fija para que el centro del manubrio
# (el nucleo, punto debil) quede en WeakPoint (0; 5,2; 0) como en el contrato (MedusaMadreData).
SCALE = 13.5
WEAK_POINT_Y = 5.2

# Contrato de la IA (MedusaMadreData y prefab; en Unity, metros)
BEAM_TARGET = (0.0, 7.5, 0.0)
WEAK_POINT = (0.0, 5.2, 0.0)
SUMMON_ORIGIN = (0.0, 3.8, 1.2)
SLAM_L = (-2.05, 1.2, 8.76)          # SlamTarget_L (el R es el reflejo en x)
DECK_Y = 1.2
DECK_R = 6.5
TOWER_R = 2.6
FARO = (0.0, 13.5)                   # (x, z) del centro del faro con la Medusa a 13,5 m
ATTACK_IMPACT = 1.0
ATTACK_WINDOW_END = 2.4
SLAM_LENGTH = 2.0                    # MedusaMadreData.slamLength: capsula del golpe desde SlamTarget hacia el faro

# Presupuesto (style.md 2.1, jefes): 15.000 / 6.000 (limite duro). Objetivo con margen.
LOD0_TRIS = 13000
LOD1_TRIS = 5200
EYE_SEG0, EYE_RING0 = 14, 10
EYE_SEG1, EYE_RING1 = 8, 6
EYE_RADIUS = 0.62                    # m: ojos de dibujo grandes (se ven a 20 m y de noche)
EYE_OVAL = (0.82, 1.22)              # Rubber Hose: ojo ovalado, mas alto que ancho
EYE_X = 0.80                         # m: separacion de cada ojo al plano medio
EYE_Z = 6.35                         # m: altura del centro de los ojos (frente de la campana, sobre el borde)

_t0 = time.time()


def log(msg):
    print("[mt %6.1fs] %s" % (time.time() - _t0, msg), flush=True)


def tris(obj):
    me = obj.data
    me.calc_loop_triangles()
    return len(me.loop_triangles)


def verts_np(obj):
    co = np.empty(len(obj.data.vertices) * 3, dtype=np.float64)
    obj.data.vertices.foreach_get("co", co)
    return co.reshape(-1, 3)


def set_active(obj, select_only=True):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    if select_only:
        for o in bpy.context.view_layer.objects:
            o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def tripo_name(n):
    """Nombres de Tripo sin '::' (Unity y el SDK de FBX lo tratan como espacio de nombres): tripo::Root -> tripo_Root."""
    return n.replace("::", "_")


def to_unity(v):
    return [round(-float(v[0]), 5), round(float(v[2]), 5), round(-float(v[1]), 5)]


def from_unity(u):
    from mathutils import Vector
    return Vector((-u[0], -u[2], u[1]))


def signed_volume(obj):
    me = obj.data
    me.calc_loop_triangles()
    co = verts_np(obj)
    tv = np.empty(len(me.loop_triangles) * 3, dtype=np.int64)
    me.loop_triangles.foreach_get("vertices", tv)
    tv = tv.reshape(-1, 3)
    a, b, c = co[tv[:, 0]], co[tv[:, 1]], co[tv[:, 2]]
    return float(np.einsum("ij,ij->i", a, np.cross(b, c)).sum() / 6.0)
