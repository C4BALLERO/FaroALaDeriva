# Faro a la Deriva - Faro realista (Blender). Paso "farotex": texturas del faro (decisión
# docs/decisiones/Entorno realista con texturas.md, paso 3). Misma convención que ent_tex (paso "tex"):
#   T_<Mat>_Color.jpg   color base (sRGB)
#   T_<Mat>_Normal.*    normal OpenGL (+Y)
#   T_<Mat>_Mask.png    lineal: R metálico, G oclusión, B 0, A suavidad
# Materiales:
#   FaroSilleria  sillería marina de la base, escaleras y cornisas: seaworn_sandstone_brick de Poly Haven, desaturada y con
#                 el brillo medio de las rocas (gris cálido, style.md), para que no tire a amarillo.
#   FaroEncalado  fuste encalado: white_plaster_rough_02 de Poly Haven pasado a blanco roto (la original es verde de musgo)
#                 + desgaste del encalado, humedad y costra de sal abajo y chorretones de suciedad bajo la cornisa.
#                 La V de la textura recorre la altura de un tramo de muro (abajo = 0): no se repite en vertical; en
#                 horizontal sí (ruido periódico). La pintura de las franjas (M_Real_FaroPintura) reutiliza esta textura
#                 teñida desde el material.
#   FaroHierro    hierro pintado de negro con desconchones de óxido, generado por script (sin descarga).
# Todo el azar con numpy.random.default_rng(semilla): mismo resultado en cada ejecución.

import os

import numpy as np

import ent_tex as T
import ent_util as U

SIZE = 1024


def _blur(a, sy, sx=None):
    """Desenfoque gaussiano periódico (FFT): el resultado sigue siendo repetible en las dos direcciones."""
    sx = sy if sx is None else sx
    h, w = a.shape
    fy = np.fft.fftfreq(h)[:, None]
    fx = np.fft.fftfreq(w)[None, :]
    g = np.exp(-2.0 * np.pi ** 2 * ((sx * fx) ** 2 + (sy * fy) ** 2))
    return np.real(np.fft.ifft2(np.fft.fft2(a) * g))


def _noise(rng, sy, sx=None, h=SIZE, w=SIZE):
    """Ruido periódico normalizado (media 0, desviación 1)."""
    a = _blur(rng.standard_normal((h, w)), sy, sx)
    return (a - a.mean()) / max(1e-6, a.std())


def _smooth(x, lo, hi):
    t = np.clip((x - lo) / (hi - lo), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def _mix(a, b, t):
    return a + (b - a) * t[..., None]


# ---------- Sillería ----------

def silleria():
    name = "FaroSilleria"
    src = ("tex", "seaworn_sandstone_brick")
    _, note = T._color(name, src, 0.7, 0.45)
    T._normal(name, src, "src")
    _, metal, smooth = T._mask(name, src, "ao_rough")
    U.log("T_%s: color %s; normal Poly Haven; máscara ao_rough (suavidad media %.2f)" % (name, note, smooth))


# ---------- Encalado ----------

def encalado():
    name = "FaroEncalado"
    rng = np.random.default_rng(1307)
    base = os.path.join(U.PH_TEX, "white_plaster_rough_02", "white_plaster_rough_02_%s_1k.jpg")
    px, w, h = T._load(base % "diff")
    lum = T._luma(px[..., :3])
    detail = lum - _blur(lum, 30)                       # grietas, poros y relieve fino
    broad = _blur(lum, 30) - lum.mean()                 # manchas grandes de la original
    v = np.linspace(0.0, 1.0, h)[:, None] * np.ones((1, w))   # fila 0 = abajo (Blender)

    white = np.array([0.71, 0.705, 0.675])          # blanco roto: el faro no deslumbra (la luz es lo más brillante)
    rgb = white[None, None, :] * (1.0 + 1.6 * detail[..., None] + 0.35 * broad[..., None])

    # Encalado gastado: aparece la capa gris de debajo en manchas
    wear = _noise(rng, 26) * 0.7 + _noise(rng, 7) * 0.3
    thin = _smooth(wear, 1.0, 1.7)
    rgb = _mix(rgb, rgb * np.array([0.86, 0.85, 0.82]), thin * 0.8)

    # Humedad del pie del muro: gris verdoso apagado, borde irregular
    edge = 0.16 + 0.05 * _noise(rng, 18, 30)[0:1, :] * np.ones((h, 1)) + 0.02 * _noise(rng, 4)
    damp = 1.0 - _smooth(v, edge - 0.08, edge + 0.04)
    rgb = _mix(rgb, rgb * np.array([0.6, 0.63, 0.6]), damp * 0.85)

    # Costra de sal: franja blanquecina y granulosa justo encima de la humedad, y eflorescencias sueltas
    salt_band = np.exp(-((v - (edge + 0.07)) / 0.05) ** 2)
    grain = _smooth(_noise(rng, 2.5), 0.2, 1.4)
    salt = np.clip(salt_band * (0.5 + 0.8 * _noise(rng, 12)) * grain, 0, 1)
    salt += _smooth(_noise(rng, 9), 2.0, 2.8) * grain * 0.8
    salt = np.clip(salt, 0, 1)
    rgb = _mix(rgb, np.ones_like(rgb) * np.array([0.9, 0.9, 0.88]), salt * 0.8)

    # Chorretones de suciedad que bajan de la cornisa (más fuertes arriba)
    streak = _smooth(_noise(rng, 160, 5.0), 1.0, 2.4) * _smooth(v, 0.35, 1.0)
    streak *= _smooth(_noise(rng, 60, 30), -0.3, 1.2)
    rgb = _mix(rgb, rgb * np.array([0.7, 0.67, 0.63]), np.clip(streak, 0, 1) * 0.6)

    rgb = np.clip(rgb, 0.0, 1.0)
    out = np.concatenate([rgb, np.ones((h, w, 1))], axis=-1)
    T._save(out, w, h, os.path.join(U.OUT_TEX, "T_%s_Color.jpg" % name), 'JPEG', False)

    # Normal: la de Poly Haven (el desgaste y la sal no cambian el relieve)
    import shutil
    shutil.copyfile(base % "nor_gl", os.path.join(U.OUT_TEX, "T_%s_Normal.jpg" % name))

    # Máscara: oclusión de Poly Haven; suavidad baja (cal mate), aún más baja en la sal, algo más alta en la humedad
    ao, _, _ = T._load(base % "ao")
    rough, _, _ = T._load(base % "rough")
    smooth = np.clip(1.0 - rough[..., 0], 0.0, 1.0) * 0.6
    smooth = smooth * (1.0 - 0.6 * salt) + 0.12 * damp
    mask = np.stack([np.zeros((h, w)), ao[..., 0], np.zeros((h, w)), np.clip(smooth, 0, 1)], axis=-1)
    T._save(mask, w, h, os.path.join(U.OUT_TEX, "T_%s_Mask.png" % name), 'PNG', True)
    U.log("T_%s: blanco roto (luminancia media %.2f), humedad, sal y chorretones; normal Poly Haven; suavidad media %.2f"
          % (name, float(T._luma(rgb).mean()), float(smooth.mean())))


# ---------- Hierro pintado ----------

def hierro():
    name = "FaroHierro"
    rng = np.random.default_rng(2203)
    h = w = SIZE
    paint = np.array([0.16, 0.17, 0.17])
    rust_a = np.array([0.34, 0.19, 0.11])
    rust_b = np.array([0.22, 0.13, 0.09])

    var = _noise(rng, 40) * 0.04 + _noise(rng, 3) * 0.02
    rgb = paint[None, None, :] * (1.0 + var[..., None])

    # Desconchones: la pintura salta y deja óxido
    chip_n = _noise(rng, 22) * 0.5 + _noise(rng, 7) * 0.3 + _noise(rng, 2) * 0.2
    chips = _smooth(chip_n, 0.85, 1.25)
    rust_tone = _smooth(_noise(rng, 10), -1.0, 1.0)
    rust = _mix(np.ones_like(rgb) * rust_b, np.ones_like(rgb) * rust_a, rust_tone)
    rgb = _mix(rgb, rust, chips)
    # Chorretones de óxido sobre la pintura
    streak = _smooth(_noise(rng, 70, 2.0), 0.9, 2.2) * 0.45
    rgb = _mix(rgb, rgb * 0.6 + rust * 0.4, streak)
    # Polvo de sal en los huecos
    dust = _smooth(_noise(rng, 10), 0.8, 2.2) * 0.1
    rgb = _mix(rgb, np.ones_like(rgb) * np.array([0.45, 0.45, 0.43]), dust)
    rgb = np.clip(rgb, 0, 1)
    T._save(np.concatenate([rgb, np.ones((h, w, 1))], axis=-1), w, h,
            os.path.join(U.OUT_TEX, "T_%s_Color.jpg" % name), 'JPEG', False)

    # Relieve: el óxido abulta y la capa de pintura tiene borde; normal OpenGL (+Y arriba = filas crecientes)
    height = chips * 0.5 + _noise(rng, 1.5) * 0.08 * (0.3 + chips) + _noise(rng, 20) * 0.15
    gy, gx = np.gradient(height)
    k = 6.0
    n = np.stack([-gx * k, -gy * k, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    T._save(np.concatenate([n * 0.5 + 0.5, np.ones((h, w, 1))], axis=-1), w, h,
            os.path.join(U.OUT_TEX, "T_%s_Normal.png" % name), 'PNG', False)

    ao = 1.0 - 0.25 * chips - 0.15 * dust
    smooth = 0.5 * (1.0 - chips) + 0.12 * chips - 0.2 * dust + 0.03 * _noise(rng, 20)
    metal = 0.15 * _smooth(chip_n, 1.45, 1.6)          # borde del desconchón: metal casi limpio
    mask = np.stack([metal, ao, np.zeros((h, w)), np.clip(smooth, 0, 1)], axis=-1)
    T._save(mask, w, h, os.path.join(U.OUT_TEX, "T_%s_Mask.png" % name), 'PNG', True)
    U.log("T_%s: pintura negra con %.0f %% de óxido; normal generada; suavidad media %.2f"
          % (name, float(chips.mean() * 100), float(np.clip(smooth, 0, 1).mean())))


TEX = {"FaroSilleria": silleria, "FaroEncalado": encalado, "FaroHierro": hierro}


def build(only):
    U.reset()
    U.ensure_dir(U.OUT_TEX)
    for name, fn in TEX.items():
        if only and name not in only:
            continue
        fn()
