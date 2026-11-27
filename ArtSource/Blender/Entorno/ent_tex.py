# Faro a la Deriva - Entorno realista (Blender). Paso "tex": texturas de Unity a partir de las de Poly Haven.
#   T_<Mat>_Color.jpg   color base (sRGB). Rocas: algo desaturadas y con el mismo brillo medio, para que encajen con la
#                       paleta (roca gris cálida, style.md) y se lean igual de noche con la luz del faro.
#   T_<Mat>_Normal.png|jpg  normal OpenGL (+Y, la que espera Unity): la horneada del kit (rocas, PNG) o la de Poly Haven
#                       (JPG, copia).
#   T_<Mat>_Mask.png    máscara de URP Lit (lineal): R = metálico, G = oclusión (AO), B = 0, A = suavidad (1 - rugosidad).
#                       Poly Haven trae "arm" = R AO, G rugosidad, B metálico: se reordena aquí. URP lee el metálico y la
#                       suavidad de _MetallicGlossMap (R y A) y la oclusión de _OcclusionMap (G): sirve la misma textura.
# Alga: el color del helecho virado a pardo oliva (comparte normal y máscara con el helecho).

import os
import shutil

import bpy
import numpy as np

import ent_util as U

# Mat -> (fuente, desaturación (1 = igual), luminancia media objetivo (None = igual), normal, máscara)
#   fuente: ("model", id) o ("tex", id)
#   normal: "bake" (kit/<id>_nor_bake.png) o "src"
#   máscara: "arm" o "ao_rough" (texturas sueltas) o None (la comparte con otro material)
TEX = {
    "Roca07": (("model", "rock_07"), 0.6, 0.45, "bake", "arm"),
    "Roca09": (("model", "rock_09"), 0.6, 0.45, "bake", "arm"),
    "Piedra01": (("model", "stone_01"), 0.6, 0.45, "bake", "arm"),
    "Penasco": (("model", "namaqualand_boulder_04"), 0.55, 0.45, "bake", "arm"),
    "Barril": (("model", "barrel_03"), 0.45, None, "src", "arm"),
    "Tablones": (("tex", "weathered_planks"), 1.0, None, "src", "ao_rough"),
    "Caja": (("model", "wooden_crate_02"), 0.9, None, "src", "arm"),
    "Helecho": (("model", "fern_02"), 0.9, None, "src", "arm"),
    "Alga": (("model", "fern_02"), "kelp", None, None, None),
    # Paso 2 (árboles): corteza anillada de cocotero (gris, algo más oscura para que no deslumbre de día) y corteza
    # fibrosa parda para el árbol tropical. Las hojas no salen de aquí: las genera ent_leaf (paso "leaf").
    "PalmaTronco": (("tex", "palm_tree_bark"), 0.9, 0.36, "src", "ao_rough"),
    "ArbolCorteza": (("tex", "palm_bark"), 1.0, None, "src", "ao_rough"),
}

KELP = np.array([1.08, 0.98, 0.5])   # tinte pardo oliva sobre la luminancia


def _src(kind, mid, suffix):
    if kind == "model":
        return os.path.join(U.PH_MODELS, mid, "textures", "%s_%s_1k.jpg" % (mid, suffix))
    return os.path.join(U.PH_TEX, mid, "%s_%s_1k.jpg" % (mid, suffix))


def _load(path):
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = 'Non-Color'      # píxeles tal cual están guardados
    w, h = img.size
    px = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(h, w, 4), w, h


def _save(px, w, h, path, fmt, alpha):
    img = bpy.data.images.new(os.path.basename(path), w, h, alpha=alpha)
    img.colorspace_settings.name = 'Non-Color'
    img.pixels.foreach_set(np.clip(px, 0.0, 1.0).astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = fmt
    img.save(quality=88 if fmt == 'JPEG' else 0)     # sin transformación de color (save_render la aplicaría)
    bpy.data.images.remove(img)


def _luma(rgb):
    return rgb[..., 0] * 0.2126 + rgb[..., 1] * 0.7152 + rgb[..., 2] * 0.0722


def _color(name, src, desat, target):
    out = os.path.join(U.OUT_TEX, "T_%s_Color.jpg" % name)
    path = _src(src[0], src[1], "diff")
    if desat == 1.0 and target is None:
        shutil.copyfile(path, out)
        return out, "copia"
    px, w, h = _load(path)
    rgb = px[..., :3]
    y = _luma(rgb)[..., None]
    if desat == "kelp":
        rgb = 0.8 * (y * KELP) + 0.2 * rgb
        note = "alga (tinte %s)" % KELP.tolist()
    else:
        rgb = y + (rgb - y) * desat
        note = "saturación x%.2f" % desat
    if target is not None:
        gain = target / max(1e-4, float(_luma(rgb).mean()))
        rgb = rgb * gain
        note += ", brillo x%.2f" % gain
    px[..., :3] = rgb
    px[..., 3] = 1.0
    _save(px, w, h, out, 'JPEG', False)
    return out, note


def _normal(name, src, mode):
    if mode == "bake":
        out = os.path.join(U.OUT_TEX, "T_%s_Normal.png" % name)
        shutil.copyfile(os.path.join(U.KIT_DIR, src[1] + "_nor_bake.png"), out)
    else:
        out = os.path.join(U.OUT_TEX, "T_%s_Normal.jpg" % name)
        shutil.copyfile(_src(src[0], src[1], "nor_gl"), out)
    return out


def _mask(name, src, mode):
    out = os.path.join(U.OUT_TEX, "T_%s_Mask.png" % name)
    if mode == "arm":
        arm, w, h = _load(_src(src[0], src[1], "arm"))
        ao, rough, metal = arm[..., 0], arm[..., 1], arm[..., 2]
    else:
        a, w, h = _load(_src(src[0], src[1], "ao"))
        r, _, _ = _load(_src(src[0], src[1], "rough"))
        ao, rough, metal = a[..., 0], r[..., 0], np.zeros_like(a[..., 0])
    px = np.stack([metal, ao, np.zeros_like(ao), 1.0 - rough], axis=-1)
    _save(px, w, h, out, 'PNG', True)
    return out, float(metal.mean()), float((1.0 - rough).mean())


def build(only):
    U.reset()
    U.ensure_dir(U.OUT_TEX)
    for name, (src, desat, target, normal, mask) in TEX.items():
        if only and name not in only:
            continue
        _, note = _color(name, src, desat, target)
        parts = ["color " + note]
        if normal:
            _normal(name, src, normal)
            parts.append("normal " + normal)
        if mask:
            _, metal, smooth = _mask(name, src, mask)
            parts.append("máscara %s (metálico medio %.2f, suavidad media %.2f)" % (mask, metal, smooth))
        U.log("T_%s: %s" % (name, "; ".join(parts)))
