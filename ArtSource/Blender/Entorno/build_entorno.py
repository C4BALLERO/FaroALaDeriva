# Faro a la Deriva - Entorno realista: rocas, restos flotantes y plantas de fibra con modelos CC0 de Poly Haven
# (decisión docs/decisiones/Entorno realista con texturas.md, paso 1) y árboles y palmeras procedurales (paso 2). Reproducible: no edita ArtSource/PolyHaven/.
#
# Uso (desde la raíz del repositorio; cada paso tarda menos de un minuto o dos):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup
#       --python ArtSource/Blender/Entorno/build_entorno.py -- --step=<paso> [--only=<id>]
# Pasos, en orden:
#   kit     reduce cada modelo a LOD0/LOD1 y hornea la normal de las rocas -> ArtSource/Blender/Entorno/kit/
#           (--only=rock_07 para uno; sin --only, todos: lánzalo modelo a modelo si hay prisa)
#   models  monta los modelos del juego con piezas del kit y exporta los FBX (LOD0 + LOD1)
#           -> Assets/_Game/Art/Environment/Realista/Meshes/  (--only=Roca_Veta para uno)
#   tex     texturas de Unity (color, normal, máscara metálico/AO/suavidad) -> .../Realista/Textures/
#           (--only=PalmaTronco,ArbolCorteza para las cortezas de los árboles, paso 2)
#   leaf    texturas de hoja generadas por script (atlas de palmera y de árbol: color con alfa, normal, máscara)
#   trees   palmeras, árbol tropical y tocones procedurales (LOD0 + LOD1) -> .../Realista/Meshes/
#           (--only=Palmera para uno)
#   farotex texturas del faro (paso 3): sillería, encalado y hierro -> .../Realista/Textures/ (--only=FaroHierro)
#   faro    faro realista (paso 3): torre, pisos, linterna, obra y timón (LOD0 + LOD1) -> .../Realista/Meshes/Faro_*.fbx
#           (--only=Faro_Base para uno)
#   herrtex texturas de las herramientas y armas en mano (paso 4): madera, cuerda, piedra, hierro, latón y red
#           -> Assets/_Game/Art/Tools/Realista/Textures/ (--only=HerrCuerda para una)
#   herr    herramientas y armas en mano (paso 4), una malla por FBX (sin LOD1) -> Assets/_Game/Art/Tools/Realista/Meshes/
#           (--only=Hacha_Real para una)
#   z2tex   texturas de las islas fijas de la Zona 2 (F4-05): caliza, roca de la mina y aguayo -> .../Realista/Textures/
#   z2      piezas de las islas fijas de la Zona 2 (F4-05): ruinas y mina del Tío (LOD0 + LOD1)
#           -> .../Realista/Meshes/Z2_*.fbx (--only=Z2_Arco para una)
# Después, en Unity: ArtSource/Environment/Realista/EntornoRealistaSetup.cs y EntornoRealistaVerify.cs (pasos 1 y 2);
# FaroRealistaSetup.cs y FaroRealistaVerify.cs (paso 3, el faro); HerramientasRealistaSetup.cs y
# HerramientasRealistaVerify.cs (paso 4, herramientas y armas en mano); pasos z2tex y z2:
# ArtSource/Environment/Islands/FixedIslandsZona2Builder.cs y FixedIslandsZona2Verify.cs.
# Módulos: ent_util (rutas, mallas), ent_kit (reducción y horneado), ent_models (montajes), ent_planks (tablones),
# ent_tex (texturas), ent_leaf (texturas de hoja), ent_trees (árboles: ent_veg, ent_palm, ent_tree),
# ent_faro_tex (texturas del faro), ent_faro (faro: ent_faro_geo, ent_faro_torre, ent_faro_pisos, ent_faro_piezas),
# ent_herr_tex (texturas de herramientas), ent_herr (herramientas y armas: ent_herr_geo, ent_herr_piezas, ent_herr_armas),
# ent_z2_tex (texturas de la Zona 2), ent_z2 (islas fijas de la Zona 2: ent_z2_geo, ent_z2_ruinas, ent_z2_mina).

import os
import sys
import time

sys.dont_write_bytecode = True       # sin __pycache__ en el repositorio
HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

import ent_util as U   # noqa: E402


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    opts = {}
    for a in args:
        k, _, v = a.lstrip("-").partition("=")
        opts[k] = v
    step = opts.get("step", "")
    only = [s for s in opts.get("only", "").split(",") if s]
    t0 = time.time()
    if step == "kit":
        import ent_kit
        for mid in (only or list(ent_kit.KIT)):
            ent_kit.build(mid)
    elif step == "models":
        import ent_models
        for name in (only or list(ent_models.MODELS)):
            ent_models.build(name)
    elif step == "tex":
        import ent_tex
        ent_tex.build(only)
    elif step == "leaf":
        import ent_leaf
        ent_leaf.build(only)
    elif step == "trees":
        import ent_trees
        for name in (only or list(ent_trees.MODELS)):
            ent_trees.build(name)
    elif step == "farotex":
        import ent_faro_tex
        ent_faro_tex.build(only)
    elif step == "faro":
        import ent_faro
        for name in (only or list(ent_faro.MODELS)):
            ent_faro.build(name)
    elif step == "herrtex":
        import ent_herr_tex
        ent_herr_tex.build(only)
    elif step == "herr":
        import ent_herr
        for name in (only or list(ent_herr.MODELS)):
            ent_herr.build(name)
    elif step == "z2tex":
        import ent_z2_tex
        ent_z2_tex.build(only)
    elif step == "z2":
        import ent_z2
        for name in (only or list(ent_z2.MODELS)):
            ent_z2.build(name)
    else:
        raise SystemExit("--step=kit|models|tex|leaf|trees|farotex|faro|herrtex|herr|z2tex|z2")
    U.log("paso %s terminado en %.1f s" % (step, time.time() - t0))


main()
