# Faro a la Deriva - Trepador (arana de Tripo, RH-06): utilidades comunes (rutas, log, constantes).
import os
import time
import numpy as np
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
# Fuente: la arana importada en Tripo Studio, rigada alli como octopodo (34 huesos) y con su preset:octopod:walk.
SRC_FBX = os.path.join(REPO, "ArtSource", "Tripo", "Trepador_Arana_RH", "Trepador_Arana_Tripo_Walk.fbx")
ART = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "Trepador")
FBX_OUT = os.path.join(ART, "TrepadorTripo.fbx")
TEX_DIR = os.path.join(ART, "Textures")
NORMAL_OUT = os.path.join(TEX_DIR, "TrepadorTripo_Normal.png")
JSON_OUT = os.path.join(HERE, "trepador_tripo.json")
BLEND_OUT = os.path.join(HERE, "TrepadorTripo.blend")

# El FBX de Tripo mide 1,0 de ancho (patas abiertas), 0,91 de largo y 0,50 de alto, mirando a -Y (su izquierda es +X).
# Escala 1,45: 1,45 m de ancho, 1,33 m de largo y 0,73 m de alto, como el placeholder (1,48 x 1,42 x 0,68 m) y la
# ficha (style.md 3.3: 0,7 m de alto, 1,4 m de largo).
SCALE = 1.45
FPS = 30          # ecos: 30 fps bastan
TRIPO_FPS = 24    # el walk de Tripo viene a 24 fps

# Presupuesto (style.md 2.1, ecos medianos: 3.000 / 1.200). Objetivo de RH-06: ~1.500 / ~600 como la Chispa.
# Los ojos van aparte (dos esferas propias, ovaladas).
LOD0_TRIS = 1500
LOD1_TRIS = 600
EYE_SEG0, EYE_RING0 = 8, 6      # ojo del LOD0: 8 x 6 -> 80 tris (x2)
EYE_SEG1, EYE_RING1 = 6, 4      # ojo del LOD1: 6 x 4 -> 36 tris (x2)
EYE_RADIUS = 0.045              # m: ojos de dibujo grandes (style.md 3.4: exagerar el rasgo para los 20 m)
EYE_OVAL = (0.85, 1.2)          # Rubber Hose: ojo ovalado, mas alto que ancho
EYE_X = 0.052                   # m: separacion de cada ojo al plano medio (dos ojos en fila)
NORMAL_RES = 512
VOXEL = 0.008                   # m: cierre por voxeles antes de reducir (patas de ~4 cm de grosor)

_t0 = time.time()


def log(msg):
    print("[tr %6.1fs] %s" % (time.time() - _t0, msg), flush=True)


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
