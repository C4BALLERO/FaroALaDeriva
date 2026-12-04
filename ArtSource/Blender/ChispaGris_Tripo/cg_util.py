# Faro a la Deriva - Chispa Gris (perro de Tripo): utilidades comunes (rutas, log, constantes).
import os
import time
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC_FBX = os.path.join(REPO, "ArtSource", "Tripo", "ChispaGris_Perro", "tripo_convert_1c9b2aa9-a495-4e49-b877-69071e250387.fbx")
ART = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "ChispaGris")
FBX_OUT = os.path.join(ART, "ChispaGrisTripo.fbx")
TEX_DIR = os.path.join(ART, "Textures")
NORMAL_OUT = os.path.join(TEX_DIR, "ChispaGrisTripo_Normal.png")
JSON_OUT = os.path.join(HERE, "chispa_tripo.json")
BLEND_OUT = os.path.join(HERE, "ChispaGrisTripo.blend")

# El FBX de Tripo mide 0,892 de alto (suelo a la oreja) y 1,0 de largo (hocico a la cola), mirando a -Y.
# Escala 0,68: 0,61 m de alto y 0,68 m de largo, dentro de la esfera de 0,35 m de la Chispa (centro a 0,3 m), como la
# bola del placeholder (0,6 m de alto, 0,9 m de largo con la cola).
SCALE = 0.68
FPS = 30          # ecos: 30 fps bastan (hasta 40 a la vez)

# Presupuesto (style.md 2.1, ecos pequenos): 1.500 / 600 tris, <= 20 huesos. El ojo va aparte (esfera propia).
LOD0_TRIS = 1500
LOD1_TRIS = 600
EYE_SEG0, EYE_RING0 = 10, 6     # ojo del LOD0: 10 x 6 -> 100 tris
EYE_SEG1, EYE_RING1 = 6, 4      # ojo del LOD1: 6 x 4 -> 36 tris
EYE_SCALE = 1.45                # ojo un 45 % mayor que el de Tripo (style.md 3.4: exagerar el rasgo para los 20 m)
EYE_OVAL = (0.85, 1.2)          # Rubber Hose (RH-06): ojo ovalado, mas alto que ancho (factor en x e y del ojo)
NORMAL_RES = 512

_t0 = time.time()


def log(msg):
    print("[cg %6.1fs] %s" % (time.time() - _t0, msg), flush=True)


def tris(obj):
    me = obj.data
    me.calc_loop_triangles()
    return len(me.loop_triangles)


def set_active(obj, select_only=True):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')
    if select_only:
        for o in bpy.context.view_layer.objects:
            o.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
