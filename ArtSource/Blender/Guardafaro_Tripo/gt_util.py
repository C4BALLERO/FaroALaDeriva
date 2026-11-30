# Faro a la Deriva - Guardafaro de Tripo: utilidades comunes (rutas, log, constantes).
import os
import time
import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC_FBX = os.path.join(REPO, "ArtSource", "Tripo", "Guardafaro", "tripo_convert_9650e948-6af2-4f95-9ab8-f1de859da819.fbx")
OLD_BLEND = os.path.join(REPO, "ArtSource", "Blender", "Guardafaro", "Guardafaro.blend")
ART = os.path.join(REPO, "Assets", "_Game", "Art", "Characters", "Guardafaro")
FBX_OUT = os.path.join(ART, "GuardafaroTripo.fbx")
TEX_DIR = os.path.join(ART, "Textures")
ALBEDO_OUT = os.path.join(TEX_DIR, "GuardafaroTripo_Albedo.png")
NORMAL_OUT = os.path.join(TEX_DIR, "GuardafaroTripo_Normal.png")
MASK_OUT = os.path.join(TEX_DIR, "GuardafaroTripo_Mask.png")
JSON_OUT = os.path.join(HERE, "guardafaro_tripo.json")
BLEND_OUT = os.path.join(HERE, "GuardafaroTripo.blend")

# El FBX de Tripo mide 1,0 (suela a copa del sombrero). El guardafaro mide 1,92 m con sombrero (ficha).
SCALE = 1.92
FPS = 60          # clips de salida (como el Guardafaro de Blender)
SRC_FPS = 24      # clips de Tripo
OLD_FPS = 60      # clips del Guardafaro de Blender

# Presupuesto (style.md 2.1): 5.000 tris (objetivo 3.500) y LOD1 2.000
LOD0_TRIS = 4200
LOD1_TRIS = 1800
ALBEDO_RES = 2048
NORMAL_RES = 1024
MASK_RES = 1024

_t0 = time.time()


def log(msg):
    print("[gt %6.1fs] %s" % (time.time() - _t0, msg), flush=True)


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
