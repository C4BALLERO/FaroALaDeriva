# Faro a la Deriva - Entorno realista: rocas, restos flotantes y plantas de fibra con modelos CC0 de Poly Haven
# (decisión docs/decisiones/Entorno realista con texturas.md, paso 1). Reproducible: no edita ArtSource/PolyHaven/.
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
# Después, en Unity: ArtSource/Environment/Realista/EntornoRealistaSetup.cs y EntornoRealistaVerify.cs.
# Módulos: ent_util (rutas, mallas), ent_kit (reducción y horneado), ent_models (montajes), ent_planks (tablones),
# ent_tex (texturas).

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
    else:
        raise SystemExit("--step=kit|models|tex")
    U.log("paso %s terminado en %.1f s" % (step, time.time() - t0))


main()
