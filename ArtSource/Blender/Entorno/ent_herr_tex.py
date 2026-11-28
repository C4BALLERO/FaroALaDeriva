# Faro a la Deriva - Herramientas y armas realistas (Blender). Paso "herrtex": texturas de las herramientas y armas en
# mano (decisión docs/decisiones/Entorno realista con texturas.md, paso 4). Todas generadas por script (sin descargas)
# y repetibles en las dos direcciones (ruido periódico de ent_faro_tex). Misma convención que ent_tex:
#   T_<Mat>_Color.jpg|png  color base (sRGB); la red lleva alfa de recorte (PNG)
#   T_<Mat>_Normal.png     normal OpenGL (+Y), sacada de un mapa de alturas
#   T_<Mat>_Mask.png       lineal: R metálico, G oclusión, B 0, A suavidad
# Tamaño 512: son objetos de 0,3-1,8 m vistos en la mano (unos 2.000 px/m con las repeticiones de ent_herr).
# Materiales (ver ent_herr.MATS):
#   HerrMadera       mango tallado: madera parda con veta a lo largo (V) y brillo de la mano
#   HerrMaderaVieja  remo: madera gris gastada por el sol y la sal, grietas a lo largo (V)
#   HerrCuerda       cuerda de fibra: 8 cabos a lo ancho (U), cada uno con los torones en diagonal a lo largo (V)
#   HerrPiedra       sílex oscuro tallado: lascas concoideas con ondas y aristas claras, algo de córtex
#   HerrHierro       hierro forjado: gris metálico con marcas de martillo, cascarilla y óxido
#   HerrLaton        latón deslustrado (saturación < 50 %, style.md 1.5) con cardenillo en los huecos
#   HerrRed          malla de red en rombos (5 por repetición) con nudos; alfa = cuerda (recorte a 0,5)
# Lectura: ningún píxel en la banda amarilla del faro (tono 35-65°, S >= 50 %, V >= 60 %): _no_yellow de ent_leaf.
# Píxeles en fila 0 = abajo (v = 0), como Blender y las UV. Azar con numpy.random.default_rng(semilla).

import os

import numpy as np

import ent_faro_tex as F
import ent_util as U
from ent_leaf import _no_yellow
from ent_tex import _save

SIZE = 512
OUT_TEX = os.path.join(U.REPO, "Assets", "_Game", "Art", "Tools", "Realista", "Textures")


def _noise(rng, sy, sx=None):
    return F._noise(rng, sy, sx, SIZE, SIZE)


def _grid():
    """Coordenadas u (columna) y v (fila) en [0, 1)."""
    i = np.arange(SIZE) / SIZE
    return np.meshgrid(i, i)          # u, v (filas = v)


def _hex(h):
    h = h.lstrip("#")
    return np.array([int(h[k:k + 2], 16) / 255.0 for k in (0, 2, 4)])


def _write(name, rgb, height, k, metal, ao, smooth, alpha=None):
    """Guarda color, normal (de 'height', fuerza k) y máscara. Devuelve el resumen para el registro."""
    rgb, fixed = _no_yellow(np.clip(rgb, 0, 1))
    rgb = np.clip(rgb, 0, 1)
    if alpha is None:
        _save(np.concatenate([rgb, np.ones((SIZE, SIZE, 1))], axis=-1), SIZE, SIZE,
              os.path.join(OUT_TEX, "T_%s_Color.jpg" % name), 'JPEG', False)
    else:
        _save(np.concatenate([rgb, alpha[..., None]], axis=-1), SIZE, SIZE,
              os.path.join(OUT_TEX, "T_%s_Color.png" % name), 'PNG', True)
    # Gradiente periódico (la textura se repite: sin costura en el borde)
    gx = (np.roll(height, -1, axis=1) - np.roll(height, 1, axis=1)) * 0.5
    gy = (np.roll(height, -1, axis=0) - np.roll(height, 1, axis=0)) * 0.5
    n = np.stack([-gx * k, -gy * k, np.ones_like(height)], axis=-1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    _save(np.concatenate([n * 0.5 + 0.5, np.ones((SIZE, SIZE, 1))], axis=-1), SIZE, SIZE,
          os.path.join(OUT_TEX, "T_%s_Normal.png" % name), 'PNG', False)
    mask = np.stack([np.clip(metal, 0, 1) * np.ones((SIZE, SIZE)), np.clip(ao, 0, 1), np.zeros((SIZE, SIZE)),
                     np.clip(smooth, 0, 1)], axis=-1)
    _save(mask, SIZE, SIZE, os.path.join(OUT_TEX, "T_%s_Mask.png" % name), 'PNG', True)
    lum = float(F.T._luma(rgb).mean())
    return "luminancia %.2f, suavidad %.2f, metálico %.2f, %d px corregidos de la banda amarilla" % (
        lum, float(np.clip(smooth, 0, 1).mean()), float(np.mean(metal)), fixed)


# ---------- Madera ----------

def madera():
    rng = np.random.default_rng(4101)
    u, v = _grid()
    # Veta: bandas a lo largo de V (anillos cortados), deformadas por ruido estirado en V
    warp = _noise(rng, 70, 6) * 0.05 + _noise(rng, 20, 2) * 0.012
    rings = 0.5 + 0.5 * np.sin(2 * np.pi * (11 * u + warp * 11))
    rings = rings ** 2.2
    fine = _noise(rng, 30, 0.8)                         # poros finos estirados
    base = _hex("#5A3A26")
    dark = _hex("#2F1E14")
    light = _hex("#7A5236")
    tone = 0.5 + 0.18 * _noise(rng, 50, 25)
    rgb = F._mix(np.ones((SIZE, SIZE, 3)) * base, np.ones((SIZE, SIZE, 3)) * light, np.clip(tone, 0, 1))
    rgb = F._mix(rgb, np.ones_like(rgb) * dark, np.clip(rings * 0.55 + 0.08 * fine, 0, 1))
    # Zonas pulidas por la mano (más claras y lisas) y suciedad en los poros
    polish = F._smooth(_noise(rng, 40, 20), 0.3, 1.6)
    rgb = rgb * (1.0 + 0.12 * polish[..., None])
    # Rasguños finos de través
    scratch = F._smooth(_noise(rng, 0.7, 25), 2.2, 3.2)
    rgb = F._mix(rgb, rgb * 1.25, scratch * 0.5)
    height = -rings * 0.6 + fine * 0.08 - scratch * 0.3
    ao = 1.0 - 0.25 * rings
    smooth = 0.28 + 0.18 * polish - 0.1 * rings
    return _write("HerrMadera", rgb, height, 2.5, 0.0, ao, smooth)


def madera_vieja():
    rng = np.random.default_rng(4202)
    u, v = _grid()
    warp = _noise(rng, 90, 8) * 0.06
    rings = (0.5 + 0.5 * np.sin(2 * np.pi * (7 * u + warp * 7))) ** 3.0
    grain = _noise(rng, 45, 0.7)
    base = _hex("#7A7166")         # gris pardo blanqueado por el sol
    dark = _hex("#3F372F")
    rgb = np.ones((SIZE, SIZE, 3)) * base * (1.0 + 0.10 * _noise(rng, 60, 30)[..., None])
    rgb = F._mix(rgb, np.ones_like(rgb) * dark, np.clip(rings * 0.45 + 0.12 * F._smooth(grain, 0.5, 2.0), 0, 1))
    # Grietas largas a lo largo de V
    crack = F._smooth(_noise(rng, 110, 1.1), 2.0, 2.9) * F._smooth(_noise(rng, 60, 30), -0.2, 0.8)
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#1F1A16"), np.clip(crack, 0, 1) * 0.9)
    # Restos de pintura gris azulada (el remo era de un bote) y sal en manchas
    paint = F._smooth(_noise(rng, 26, 18) * 0.7 + _noise(rng, 5) * 0.3, 1.1, 1.5)
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#5E676A"), paint * 0.5)
    salt = F._smooth(_noise(rng, 12), 1.6, 2.6) * 0.35
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#A9A69E"), salt)
    height = -rings * 0.5 + grain * 0.12 - crack * 1.2 + paint * 0.15
    ao = 1.0 - 0.2 * rings - 0.5 * crack
    smooth = 0.12 + 0.18 * paint - 0.05 * salt
    return _write("HerrMaderaVieja", rgb, height, 3.0, 0.0, ao, smooth)


# ---------- Cuerda ----------

CORDS = 8          # cabos a lo ancho (U): en las ligaduras, 1 vuelta = 1/8 de la textura
PLIES = 24         # torones a lo largo (V) por textura


def cuerda():
    rng = np.random.default_rng(4303)
    u, v = _grid()
    cu = (u * CORDS) % 1.0                                  # posición dentro del cabo (0-1)
    profile = np.sqrt(np.clip(1.0 - (2.0 * cu - 1.0) ** 2, 0, 1))
    shift = (np.floor(u * CORDS) * 0.37) % 1.0            # cada cabo con su fase
    ply_phase = (PLIES * v + 1.0 * cu + shift) % 1.0      # torones en diagonal
    ply = np.sin(np.pi * ply_phase) ** 0.6
    fiber = _noise(rng, 6, 0.6) * 0.5 + _noise(rng, 1.5, 0.4) * 0.5
    height = profile * (0.55 + 0.45 * ply) + fiber * 0.05
    base = _hex("#8E7A5A")
    dark = _hex("#3A3024")
    tone = np.clip(0.9 + 0.07 * _noise(rng, 40, 10) + 0.06 * fiber, 0, 1.2)
    rgb = F._mix(np.ones((SIZE, SIZE, 3)) * dark, np.ones((SIZE, SIZE, 3)) * base, np.clip(height, 0, 1))
    rgb = rgb * tone[..., None]
    # Suciedad y algas secas en algunos tramos
    dirt = F._smooth(_noise(rng, 30, 12), 1.4, 2.4) * 0.35
    rgb = F._mix(rgb, rgb * np.array([0.78, 0.82, 0.72]), dirt)
    ao = 0.45 + 0.55 * np.clip(height, 0, 1)
    smooth = 0.08 + 0.06 * np.clip(height, 0, 1) - 0.04 * dirt
    return _write("HerrCuerda", rgb, height, 5.0, 0.0, ao, smooth)


# ---------- Piedra ----------

def _voronoi(rng, n):
    """Voronoi periódico: distancia al punto más cercano (d1), al segundo (d2) e índice de celda."""
    u, v = _grid()
    pts = rng.random((n, 2))
    d1 = np.full((SIZE, SIZE), 9.0)
    d2 = np.full((SIZE, SIZE), 9.0)
    idx = np.zeros((SIZE, SIZE), dtype=np.int32)
    for k, (px, py) in enumerate(pts):
        dx = np.abs(u - px)
        dx = np.minimum(dx, 1.0 - dx)
        dy = np.abs(v - py)
        dy = np.minimum(dy, 1.0 - dy)
        d = np.sqrt(dx * dx + dy * dy)
        closer = d < d1
        d2 = np.where(closer, d1, np.minimum(d2, d))
        idx = np.where(closer, k, idx)
        d1 = np.where(closer, d, d1)
    return d1, d2, idx


def piedra():
    rng = np.random.default_rng(4404)
    d1, d2, idx = _voronoi(rng, 34)
    phase = rng.random(34)[idx] * 6.28
    edge = 1.0 - F._smooth(d2 - d1, 0.0, 0.006)               # arista entre lascas
    scoop = -(d1 * 9.0) ** 2 * 0.2                             # cada lasca, una concavidad
    ripple = np.sin(d1 * 260.0 + phase) * np.exp(-d1 * 7.0) * 0.09
    grain = _noise(rng, 1.2) * 0.04
    height = scoop + ripple + grain + edge * 0.12
    base = _hex("#4A4947")
    rgb = np.ones((SIZE, SIZE, 3)) * base * (1.0 + 0.15 * _noise(rng, 30)[..., None] + 0.2 * grain[..., None] * 5)
    tint = rng.random(34)[idx]
    rgb = rgb * (0.9 + 0.2 * tint[..., None])
    rgb = F._mix(rgb, rgb * 1.5, edge * 0.25)                  # aristas algo más claras (golpes)
    cortex = F._smooth(_noise(rng, 45) * 0.7 + _noise(rng, 8) * 0.3, 1.1, 1.6)
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#6C675F"), cortex * 0.85)
    height = height * (1.0 - cortex) + cortex * (0.1 + _noise(rng, 2) * 0.06)
    ao = 1.0 - 0.3 * F._smooth(-scoop, 0.05, 0.3) - 0.1 * edge
    smooth = (0.5 - 0.15 * edge) * (1.0 - cortex) + 0.1 * cortex
    return _write("HerrPiedra", rgb, height, 4.0, 0.0, ao, smooth)


# ---------- Metales ----------

def hierro():
    rng = np.random.default_rng(4505)
    d1, d2, idx = _voronoi(rng, 60)
    dents = -(np.clip(1.0 - d1 * 14.0, 0, 1) ** 2) * 0.25          # marcas de martillo
    scale_n = _noise(rng, 18) * 0.6 + _noise(rng, 4) * 0.4
    scale = F._smooth(scale_n, 0.4, 1.2)                          # cascarilla oscura de la forja
    rust_n = _noise(rng, 22) * 0.55 + _noise(rng, 6) * 0.3 + _noise(rng, 1.5) * 0.15
    rust = F._smooth(rust_n, 0.9, 1.5)
    metal_c = _hex("#5E6062") * (1.0 + 0.06 * _noise(rng, 40)[..., None])
    rgb = F._mix(metal_c, np.ones((SIZE, SIZE, 3)) * _hex("#2E2F30"), scale * 0.7)
    rust_c = F._mix(np.ones((SIZE, SIZE, 3)) * _hex("#3E271B"), np.ones((SIZE, SIZE, 3)) * _hex("#6A3F26"),
                    F._smooth(_noise(rng, 6), -1.0, 1.0))
    rgb = F._mix(rgb, rust_c, rust)
    # Rayas de afilado y de uso, más claras, de través
    scratch = F._smooth(_noise(rng, 0.6, 20), 2.0, 3.0)
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#8A8C8E"), scratch * (1.0 - rust) * 0.6)
    height = dents + rust * 0.35 + _noise(rng, 1.2) * 0.04 * (0.3 + rust) - scratch * 0.08
    metal = (0.85 - 0.25 * scale) * (1.0 - rust)
    ao = 1.0 - 0.25 * rust - 0.15 * F._smooth(-dents, 0.05, 0.2)
    smooth = (0.5 - 0.2 * scale + 0.15 * scratch) * (1.0 - rust) + 0.12 * rust
    return _write("HerrHierro", rgb, height, 4.0, metal, ao, smooth)


def laton():
    rng = np.random.default_rng(4606)
    tarnish = F._smooth(_noise(rng, 14) * 0.5 + _noise(rng, 4) * 0.3 + _noise(rng, 1.2) * 0.2, -0.6, 1.2)
    base = _hex("#8F7650")          # latón de style.md (S 44 %)
    dark = _hex("#4E4231")          # deslustrado
    rgb = F._mix(np.ones((SIZE, SIZE, 3)) * base, np.ones((SIZE, SIZE, 3)) * dark, tarnish * 0.4)
    # Cardenillo en los huecos (verde gris apagado)
    verd_n = _noise(rng, 10) * 0.6 + _noise(rng, 2.5) * 0.4
    verd = F._smooth(verd_n, 1.3, 2.1) * F._smooth(tarnish, 0.4, 0.9)
    rgb = F._mix(rgb, np.ones_like(rgb) * _hex("#58766A"), verd * 0.85)
    # Rayas finas de pulido y abolladuras
    scratch = F._smooth(_noise(rng, 0.6, 18), 2.0, 3.0)
    rgb = F._mix(rgb, rgb * 1.18, scratch * (1.0 - verd) * 0.6)
    dents = F._smooth(_noise(rng, 14), 1.4, 2.4)
    height = -dents * 0.3 + verd * 0.25 + _noise(rng, 1.0) * 0.02 - scratch * 0.05
    metal = 0.9 * (1.0 - verd) + 0.1 * verd
    ao = 1.0 - 0.2 * tarnish - 0.2 * verd
    smooth = (0.58 - 0.25 * tarnish + 0.1 * scratch) * (1.0 - verd) + 0.15 * verd
    return _write("HerrLaton", rgb, height, 3.0, metal, ao, smooth)


# ---------- Red ----------

CELLS = 5          # rombos por repetición de textura (en U y en V)


def red():
    rng = np.random.default_rng(4707)
    u, v = _grid()
    jit = _noise(rng, 30) * 0.012
    a = (CELLS * (u + v) + jit * CELLS) % 1.0
    b = (CELLS * (u - v) + jit * CELLS) % 1.0
    da = np.minimum(a, 1.0 - a)
    db = np.minimum(b, 1.0 - b)
    w = 0.085          # cabo grueso: la red se tiene que leer a 5-10 m
    line_a = 1.0 - F._smooth(da, w * 0.6, w)
    line_b = 1.0 - F._smooth(db, w * 0.6, w)
    knot = 1.0 - F._smooth(np.sqrt(da * da + db * db), w * 1.0, w * 1.7)   # nudos en los cruces
    cord = np.clip(np.maximum(np.maximum(line_a, line_b), knot), 0, 1)
    twist = 0.5 + 0.5 * np.sin(2 * np.pi * (CELLS * 9 * (u - v)))
    fiber = _noise(rng, 1.0) * 0.5
    height = cord * (0.7 + 0.3 * twist) + knot * 0.4 + fiber * 0.05
    base = _hex("#75644B")
    rgb = np.ones((SIZE, SIZE, 3)) * base * (0.75 + 0.35 * np.clip(height, 0, 1)[..., None])
    rgb = rgb * (1.0 + 0.12 * _noise(rng, 25)[..., None])
    alpha = np.clip((cord - 0.5) * 4.0 + 0.5, 0, 1)
    ao = 0.5 + 0.5 * np.clip(height, 0, 1)
    smooth = 0.08 + 0.05 * cord
    return _write("HerrRed", rgb, height, 4.0, 0.0, ao, smooth, alpha=alpha)


TEX = {"HerrMadera": madera, "HerrMaderaVieja": madera_vieja, "HerrCuerda": cuerda, "HerrPiedra": piedra,
       "HerrHierro": hierro, "HerrLaton": laton, "HerrRed": red}


def build(only):
    U.reset()
    U.ensure_dir(OUT_TEX)
    for name, fn in TEX.items():
        if only and name not in only:
            continue
        U.log("T_%s: %s" % (name, fn()))
