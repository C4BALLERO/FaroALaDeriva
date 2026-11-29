# Faro a la Deriva - Islas fijas de la Zona 2 (F4-05), Blender. Paso "z2tex": texturas generadas por script (sin
# descargas), repetibles en las dos direcciones. Misma convención que ent_tex / ent_faro_tex:
#   T_<Mat>_Color.jpg (sRGB) · T_<Mat>_Normal.png (OpenGL, +Y) · T_<Mat>_Mask.png (R metálico, G oclusión, A suavidad)
# Materiales:
#   Z2Caliza    piedra caliza gastada de columnas, arco, estela, losas y altar: gris cálido con poros, grietas finas y
#               manchas de verdín de cobre (#5E8C7A, style.md 1.6, Zona 2). Luminancia media ~0,45 (como las rocas).
#   Z2RocaMina  roca de la mina del Tío: tierra roja del mineral (#8E3B2E) con estratos y vetas de óxido.
#   Z2Aguayo    tejido andino a franjas (magenta #B83A6B, verde #2E7D6B, naranja #C8643C en vez del amarillo, crema y
#               franjas oscuras) con rombos en la franja central. Solo color: la trama se ve en el propio color.
# Azar con numpy.random.default_rng(semilla): mismo resultado en cada ejecución.

import os

import numpy as np

import ent_faro_tex as F
import ent_tex as T
import ent_util as U

SIZE = 1024


def _hex(h):
    h = h.lstrip("#")
    return np.array([int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)])


def _save_set(name, rgb, height, ao, smooth, k=5.0, metal=None):
    h, w = height.shape
    rgb = np.clip(rgb, 0, 1)
    T._save(np.concatenate([rgb, np.ones((h, w, 1))], axis=-1), w, h,
            os.path.join(U.OUT_TEX, "T_%s_Color.jpg" % name), 'JPEG', False)
    gy, gx = np.gradient(height)
    n = np.stack([-gx * k, -gy * k, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    T._save(np.concatenate([n * 0.5 + 0.5, np.ones((h, w, 1))], axis=-1), w, h,
            os.path.join(U.OUT_TEX, "T_%s_Normal.png" % name), 'PNG', False)
    metal = np.zeros((h, w)) if metal is None else metal
    mask = np.stack([metal, np.clip(ao, 0, 1), np.zeros((h, w)), np.clip(smooth, 0, 1)], axis=-1)
    T._save(mask, w, h, os.path.join(U.OUT_TEX, "T_%s_Mask.png" % name), 'PNG', True)
    U.log("T_%s: luminancia media %.2f, suavidad media %.2f" % (name, float(T._luma(rgb).mean()),
                                                                  float(np.clip(smooth, 0, 1).mean())))


def caliza():
    rng = np.random.default_rng(4101)
    base = _hex("#8F897D") * 0.98
    broad = F._noise(rng, 90) * 0.06 + F._noise(rng, 30) * 0.05
    fine = F._noise(rng, 3) * 0.05 + F._noise(rng, 1.2) * 0.04
    rgb = base[None, None, :] * (1.0 + broad[..., None] + fine[..., None])
    # Poros y alveolos de la sal
    pores = F._smooth(F._noise(rng, 2.0), 1.6, 2.6)
    rgb = F._mix(rgb, rgb * 0.62, pores * 0.8)
    # Grietas finas (crestas de ruido estirado)
    crack_n = np.abs(F._noise(rng, 40, 12))
    cracks = 1.0 - F._smooth(crack_n, 0.0, 0.06)
    cracks *= F._smooth(F._noise(rng, 60), -0.2, 0.8)
    rgb = F._mix(rgb, rgb * 0.55, cracks * 0.7)
    # Verdín de cobre en manchas (style.md: Zona 2) y líquen claro
    verd = F._smooth(F._noise(rng, 70) * 0.7 + F._noise(rng, 10) * 0.3, 0.7, 1.6)
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#5E8C7A") * 0.85, verd * 0.65)
    lich = F._smooth(F._noise(rng, 6), 1.9, 2.5) * 0.5
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#B9B6A8"), lich)
    height = broad * 0.6 + fine * 0.8 - pores * 0.5 - cracks * 0.6
    ao = 1.0 - 0.35 * pores - 0.3 * cracks
    smooth = 0.28 + 0.06 * F._noise(rng, 20) - 0.1 * verd
    _save_set("Z2Caliza", rgb, height, ao, smooth, k=6.0)


def roca_mina():
    rng = np.random.default_rng(4201)
    h = w = SIZE
    v = np.linspace(0.0, 1.0, h, endpoint=False)[:, None] * np.ones((1, w))
    warp = F._noise(rng, 50) * 0.04 + F._noise(rng, 12) * 0.01
    # Estratos horizontales (periódicos: 7 bandas por repetición)
    strata = np.sin((v + warp) * 2 * np.pi * 7.0) * 0.5 + np.sin((v + warp * 1.3) * 2 * np.pi * 17.0) * 0.25
    red = _hex("#8E3B2E")
    dark = _hex("#4A2620")
    ochre = _hex("#9A6A52")                                   # óxido, como la veta de metal (sin amarillo)
    tone = F._smooth(strata + F._noise(rng, 25) * 0.4, -0.8, 0.9)
    rgb = F._mix(np.ones((h, w, 3)) * dark, np.ones((h, w, 3)) * red, tone)
    grain = F._noise(rng, 1.5) * 0.06 + F._noise(rng, 5) * 0.05
    rgb = rgb * (1.0 + grain[..., None])
    vein = F._smooth(np.abs(F._noise(rng, 30, 8)), 0.0, 0.08)
    vein = (1.0 - vein) * F._smooth(F._noise(rng, 40), 0.2, 1.0)
    rgb = F._mix(rgb, np.ones_like(rgb) * ochre, vein * 0.7)
    chips = F._smooth(F._noise(rng, 4) * 0.6 + F._noise(rng, 14) * 0.4, 0.9, 1.6)
    rgb = F._mix(rgb, rgb * 0.55, chips * 0.6)
    height = strata * 0.25 + F._noise(rng, 18) * 0.35 + grain * 0.8 - chips * 0.5
    ao = 1.0 - 0.3 * chips - 0.1 * (1.0 - tone)
    smooth = 0.22 + 0.05 * F._noise(rng, 20) + 0.08 * vein
    _save_set("Z2RocaMina", rgb, height, ao, smooth, k=7.0)


def aguayo():
    rng = np.random.default_rng(4301)
    h = w = 512
    # Franjas a lo largo de U: la V cruza el tejido (fila 0 = abajo). Repetición: una franja completa por V = 1.
    bands = [("#2A2230", 0.03), ("#B83A6B", 0.12), ("#E6D9C2", 0.015), ("#2E7D6B", 0.06), ("#E6D9C2", 0.015),
             ("#C8643C", 0.08), ("#2A2230", 0.02), ("#B83A6B", 0.05), ("DIAMOND", 0.2), ("#B83A6B", 0.05),
             ("#2A2230", 0.02), ("#C8643C", 0.08), ("#E6D9C2", 0.015), ("#2E7D6B", 0.06), ("#E6D9C2", 0.015),
             ("#B83A6B", 0.12), ("#2A2230", 0.03)]
    total = sum(b for _, b in bands)
    rgb = np.zeros((h, w, 3))
    y = np.arange(h)[:, None] * np.ones((1, w))
    x = np.ones((h, 1)) * np.arange(w)[None, :]
    acc = 0.0
    for col, size in bands:
        r0, r1 = int(round(acc / total * h)), int(round((acc + size) / total * h))
        acc += size
        if col == "DIAMOND":
            # Rombos (verde y naranja sobre magenta oscuro), 8 por repetición en U
            cy = (r0 + r1) * 0.5
            hh = (r1 - r0) * 0.5
            period = w / 8.0
            dx = np.abs(((x + period * 0.5) % period) - period * 0.5) / (period * 0.5)
            dy = np.abs(y - cy) / hh
            d = dx + dy
            seg = rgb[r0:r1]
            seg[:] = _hex("#7A2A4B")
            dd = d[r0:r1]
            seg[dd < 0.85] = _hex("#E6D9C2")
            seg[dd < 0.7] = _hex("#2E7D6B")
            seg[dd < 0.45] = _hex("#C8643C")
            seg[dd < 0.18] = _hex("#2A2230")
        else:
            rgb[r0:r1] = _hex(col)
    # Trama: hilos (rayado fino en las dos direcciones) y desgaste
    weave = 0.07 * np.sin(x * np.pi * 0.5) * np.sin(y * np.pi * 0.5) + 0.04 * np.sin(x * np.pi)
    wear = F._noise(rng, 30, h=h, w=w) * 0.05 + F._noise(rng, 2, h=h, w=w) * 0.04
    rgb = rgb * (1.0 + weave[..., None] + wear[..., None])
    rgb = np.clip(rgb, 0, 1)
    T._save(np.concatenate([rgb, np.ones((h, w, 1))], axis=-1), w, h,
            os.path.join(U.OUT_TEX, "T_Z2Aguayo_Color.jpg"), 'JPEG', False)
    U.log("T_Z2Aguayo: %d franjas, luminancia media %.2f" % (len(bands), float(T._luma(rgb).mean())))


TEX = {"Z2Caliza": caliza, "Z2RocaMina": roca_mina, "Z2Aguayo": aguayo}


def build(only):
    U.reset()
    U.ensure_dir(U.OUT_TEX)
    for name, fn in TEX.items():
        if only and name not in only:
            continue
        fn()
