# Faro a la Deriva - Herramientas y armas realistas (Blender). Paso "herr" (decisión docs/decisiones/Entorno realista
# con texturas.md, paso 4): mallas de las herramientas y armas que se ven en la mano del guardafaros. Sustituyen a la
# malla del hijo "Model" de los prefabs *_Visual (ver ArtSource/Environment/Realista/HerramientasRealistaSetup.cs).
# Un FBX por modelo con una sola malla <Nombre> (sin LOD1: siempre van en la mano, cerca de la cámara):
#   Hacha_Real     Hacha_Visual: mango de madera, cabeza de sílex atada con cuerda (receta: Madera + Piedra)
#   Pico_Real      Pico_Visual: mango de madera, cabeza de hierro forjado (punta larga a -Y, corta a +Y) atada con cuerda
#   Red_Real       Red_Visual: mango, aro de rama doblada atado al mango y bolsa de red con alfa (cuelga a -Y)
#   Remo_Real      RemoGarrote_Visual: remo de madera gastada, puño forrado de cuerda y una ligadura de arreglo
#   Arpon_Real     Arpon_Visual: asta de madera, puño de cuerda, punta de sílex con dos aletas atada, lazo en el regatón
#   Espada_Real    EspadaFaro_Visual: alfanje de hierro forjado (filo a -Y), guarda y pomo de latón, puño de cuerda
#   Linterna_Real  Linterna_Visual: linterna sorda de latón con chimenea, puño de cuerda y lente de cristal (+Z)
# Las herramientas de metal (110-112) usan los mismos prefabs que las de madera (ToolData.visualPrefab).
# Medidas: las de ToolsVisualBuilder, WeaponsVisualBuilder, LinternaVisualBuilder y FloorsBuilder (largo, punto de
# agarre en el origen, hijo Tip): origen = centro del puño (radio del puño 2-2,8 cm, la mano en mitón del Guardafaro),
# +Z hacia la punta, -Y el lado que golpea.

import math
import os

from mathutils import Matrix, Vector

import ent_util as U
import ent_veg as V

OUT_MESH = os.path.join(U.REPO, "Assets", "_Game", "Art", "Tools", "Realista", "Meshes")

# Materiales (nombres de Unity). El cristal es el del faro (paso 3): solo se usa.
MAD, VIE, CUE = "M_Real_HerrMadera", "M_Real_HerrMaderaVieja", "M_Real_HerrCuerda"
PIE, HIE, LAT, RED = "M_Real_HerrPiedra", "M_Real_HerrHierro", "M_Real_HerrLaton", "M_Real_HerrRed"
CRI = "M_Real_FaroCristal"

MODELS = ["Hacha_Real", "Pico_Real", "Red_Real", "Remo_Real", "Arpon_Real", "Espada_Real", "Linterna_Real"]


def _models():
    import ent_herr_armas as A
    import ent_herr_piezas as P
    return {
        "Hacha_Real": ([MAD, PIE, CUE], P.hacha),
        "Pico_Real": ([MAD, HIE, CUE], P.pico),
        "Red_Real": ([MAD, CUE, RED], P.red),
        "Remo_Real": ([VIE, CUE], A.remo),
        "Arpon_Real": ([MAD, PIE, CUE], A.arpon),
        "Espada_Real": ([HIE, LAT, CUE], A.espada),
        "Linterna_Real": ([LAT, CUE, CRI], A.linterna),
    }


def build(name):
    import ent_models
    mats, fn = _models()[name]
    U.reset()
    mesh = V.Mesh(name, mats)
    fn(mesh)
    obj = mesh.finish()
    # Con W() y el exportador de ent_models (axis_forward='-Z'), Unity recibe la malla girada 180° en Y (medido en el
    # paso 3, ent_faro.build): se compensa girando 180° en el eje vertical de Blender (Z). HerramientasRealistaVerify
    # comprueba que la punta queda en +Z y el filo en -Y.
    obj.data.transform(Matrix.Rotation(math.pi, 4, 'Z'))
    used = sorted({p.material_index for p in obj.data.polygons})
    if used != list(range(len(mats))):
        raise RuntimeError("%s: materiales sin caras (%s de %s)" % (name, used, mats))
    ent_models._sort_by_material(obj)       # submalla 0, 1... en el orden de mats
    path = ent_models._export([obj], name, OUT_MESH)
    lo, hi = V.unity_bounds([obj])
    lo, hi = Vector((-hi.x, lo.y, -hi.z)), Vector((-lo.x, hi.y, -lo.z))   # V.unity_bounds no cuenta el giro de la exportación
    U.log("%s: %d tris | Unity min (%.3f, %.3f, %.3f) max (%.3f, %.3f, %.3f) -> %s"
          % (name, U.tris(obj), lo.x, lo.y, lo.z, hi.x, hi.y, hi.z, os.path.relpath(path, U.REPO)))
