# Faro a la Deriva - Entorno realista (Blender). Paso "leaf": texturas de hoja generadas por script (sin descargas).
# Dos atlas de 1024 con color (sRGB + alfa de recorte), normal OpenGL (+Y) y máscara de URP Lit (R metálico, G AO,
# A suavidad), con el mismo formato que ent_tex:
#   T_PalmaHoja   u 0-0,72: hoja pinnada de cocotero (raquis vertical, base abajo, punta arriba; foliolos a los lados)
#                 u 0,76-1, v 0,52-1: cáscara de coco (opaca)     u 0,76-1, v 0-0,48: corte del tronco de palmera (disco)
#   T_ArbolHoja   cuadrantes de 512: A (0-0,5 / 0,5-1), B (0,5-1 / 0,5-1), C (0-0,5 / 0-0,5) ramilletes de hojas anchas
#                 sobre una ramita (base abajo, con 20 px de margen); D (0,5-1 / 0-0,5): corte del tocón (disco)
# Entre la hoja y las zonas opacas queda un margen transparente (y fuera de los discos el alfa es 0): en los mipmaps
# lejanos el alfa opaco del coco o del corte no se mete en el borde de las tarjetas de hojas.
# Las mallas (ent_palm, ent_tree) usan estas mismas regiones: si cambian aquí, cambian allí (REGIONS).
# Lectura: verdes y pardos apagados; ningún píxel en la banda amarilla del faro (tono 35-65°, S >= 50 %, V >= 60 %):
# _no_yellow() baja la saturación de lo que caiga dentro. Píxeles en fila 0 = abajo (v = 0), como Blender y las UV.

import math
import os
import random

import numpy as np

import ent_util as U
from ent_tex import _save

SIZE = 1024

# Regiones en UV (u0, v0, u1, v1), compartidas con los modelos
REGIONS = {
    "palm_frond": (0.0, 0.0, 0.72, 1.0),
    "coconut": (0.76, 0.52, 1.0, 1.0),
    "palm_cut": (0.76, 0.0, 1.0, 0.48),
    "tree_leaf_a": (0.0, 0.5, 0.5, 1.0),
    "tree_leaf_b": (0.5, 0.5, 1.0, 1.0),
    "tree_leaf_c": (0.0, 0.0, 0.5, 0.5),
    "tree_cut": (0.5, 0.0, 1.0, 0.5),
}
# Disco del corte: centro y radio en UV (el tocón proyecta su cara superior aquí)
PALM_CUT_DISC = (0.88, 0.24, 0.108)
TREE_CUT_DISC = (0.75, 0.25, 0.2)
TREE_CARD_INSET = 0.025       # margen de UV de las tarjetas del árbol dentro de su cuadrante
CLUSTER_MARGIN = 20           # px sin dibujar en el borde de cada cuadrante de hojas


class Canvas:
    def __init__(self, n=SIZE):
        self.n = n
        self.col = np.zeros((n, n, 3), np.float32)
        self.a = np.zeros((n, n), np.float32)
        self.h = np.zeros((n, n), np.float32)
        self.sm = np.full((n, n), 0.35, np.float32)
        self.ao = np.ones((n, n), np.float32)

    def px(self, region):
        u0, v0, u1, v1 = region
        return int(u0 * self.n), int(v0 * self.n), int(u1 * self.n), int(v1 * self.n)


# ---------- Ruido ----------

def _noise(h, w, cy, cx, rng):
    """Ruido de valor suave (h x w) con una rejilla de cy x cx celdas."""
    g = rng.random((cy + 2, cx + 2)).astype(np.float32)
    ys = np.linspace(0, cy, h, endpoint=False)
    xs = np.linspace(0, cx, w, endpoint=False)
    yi, xi = ys.astype(int), xs.astype(int)
    fy, fx = ys - yi, xs - xi
    fy = (fy * fy * (3 - 2 * fy))[:, None]
    fx = (fx * fx * (3 - 2 * fx))[None, :]
    a = g[yi][:, xi]
    b = g[yi][:, xi + 1]
    c = g[yi + 1][:, xi]
    d = g[yi + 1][:, xi + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def _fbm(h, w, cy, cx, rng, octaves=4):
    out = np.zeros((h, w), np.float32)
    amp, tot = 1.0, 0.0
    for _ in range(octaves):
        out += _noise(h, w, cy, cx, rng) * amp
        tot += amp
        amp *= 0.5
        cy, cx = cy * 2, cx * 2
    return out / tot


def _blur(img, r):
    """Desenfoque de caja (radio r) por sumas acumuladas en los dos ejes."""
    if r < 1:
        return img
    out = img
    for axis in (0, 1):
        pad = [(0, 0)] * img.ndim
        pad[axis] = (r + 1, r)
        c = np.cumsum(np.pad(out, pad, mode='edge'), axis=axis, dtype=np.float64)
        hi = np.take(c, range(2 * r + 1, c.shape[axis]), axis=axis)
        lo = np.take(c, range(0, c.shape[axis] - 2 * r - 1), axis=axis)
        out = ((hi - lo) / (2 * r + 1)).astype(np.float32)
    return out


# ---------- Dibujo ----------

def _grid(cv, x0, y0, x1, y1, clip):
    cx0, cy0, cx1, cy1 = clip
    x0, y0 = max(int(x0), cx0), max(int(y0), cy0)
    x1, y1 = min(int(x1) + 1, cx1), min(int(y1) + 1, cy1)
    if x1 <= x0 or y1 <= y0:
        return None
    ys, xs = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    return (slice(y0, y1), slice(x0, x1)), xs + 0.5, ys + 0.5


def blade(cv, p0, ang, length, hw, color, clip, kind, rng, bend=0.0, smooth=0.35, shadow=0.0, depth=1.0):
    """Hoja o foliolo de p0 en la dirección 'ang' (radianes desde +v, positivo hacia +u). kind: palm | broad | stem."""
    d = (math.sin(ang), math.cos(ang))
    n = (d[1], -d[0])
    tip = (p0[0] + d[0] * length, p0[1] + d[1] * length)
    m = hw + abs(bend) * length + 2
    g = _grid(cv, min(p0[0], tip[0]) - m, min(p0[1], tip[1]) - m, max(p0[0], tip[0]) + m, max(p0[1], tip[1]) + m, clip)
    if g is None:
        return
    sl, xs, ys = g
    rx, ry = xs - p0[0], ys - p0[1]
    t = (rx * d[0] + ry * d[1]) / length
    s = rx * n[0] + ry * n[1] - bend * length * t * t
    tt = np.clip(t, 0.0, 1.0)
    if kind == "palm":
        width = hw * np.power(np.maximum(np.sin(np.pi * np.clip(tt * 0.93 + 0.07, 0, 1)), 0.0), 0.55) * (1.0 - 0.45 * tt)
    elif kind == "broad":
        width = hw * np.power(np.maximum(np.sin(np.pi * np.power(tt, 0.85)), 0.0), 0.7) * (1.0 - 0.2 * tt)
    else:  # stem: tallo de anchura decreciente
        width = hw * (1.0 - 0.6 * tt) + 0.6
    inside = (t >= 0.0) & (t <= 1.0)
    cov = np.clip(width - np.abs(s) + 0.5, 0.0, 1.0) * inside
    if not cov.any():
        return
    rel = np.clip(np.abs(s) / np.maximum(width, 1e-3), 0.0, 1.0)
    col = np.array(color, np.float32)
    if kind == "palm":
        hgt = (1.0 - rel) * hw * 0.5
        shade = (0.78 + 0.3 * (1.0 - rel))[..., None] * col
        rib = np.exp(-(s / 0.9) ** 2)[..., None]
        shade = shade * (1.0 + 0.25 * rib)
    elif kind == "broad":
        veins = (np.mod(t * 7.0 - rel * 1.3, 1.0) < 0.1) & (rel < 0.9) & (rel > 0.06)
        hgt = (1.0 - rel ** 2) * hw * 0.3 - 1.4 * np.exp(-(s / 1.6) ** 2) - 0.35 * veins
        shade = (0.8 + 0.22 * (1.0 - rel ** 2))[..., None] * col
        rib = np.exp(-(s / 1.3) ** 2)[..., None]
        shade = shade * (1.0 - rib) + (col * 1.45 + 0.02) * rib
        shade = shade * (1.0 - 0.06 * veins[..., None])
    else:
        hgt = np.sqrt(np.clip(1.0 - rel ** 2, 0, 1)) * hw * 0.8
        shade = (0.7 + 0.35 * np.sqrt(np.clip(1.0 - rel ** 2, 0, 1)))[..., None] * col
    shade = shade * depth
    if kind == "palm" and rng.random() < 0.3:      # puntas secas
        brown = np.array((0.30, 0.22, 0.13), np.float32)
        k = np.clip((t - 0.86) / 0.1, 0, 1)[..., None]
        shade = shade * (1 - k) + brown * k
    if shadow > 0:                                    # sombra sobre lo ya pintado (volumen del ramillete)
        sh = np.clip(width * 1.25 - np.abs(s + 5.0) + 3.0, 0.0, 3.0) / 3.0 * inside
        cv.col[sl] *= (1.0 - shadow * sh * cv.a[sl])[..., None]
        cv.ao[sl] *= 1.0 - 0.35 * shadow * sh * cv.a[sl]
    c3 = cov[..., None]
    cv.col[sl] = cv.col[sl] * (1 - c3) + shade * c3
    top = cov > 0.5
    cv.h[sl] = np.where(top, hgt, cv.h[sl])
    cv.sm[sl] = np.where(top, smooth, cv.sm[sl])
    cv.ao[sl] = np.where(top, 1.0, cv.ao[sl])
    cv.a[sl] = np.maximum(cv.a[sl], cov)


# ---------- Hoja de palmera ----------

PALM_GREENS = [(0.24, 0.35, 0.12), (0.28, 0.37, 0.12), (0.19, 0.30, 0.11), (0.31, 0.38, 0.14), (0.22, 0.33, 0.15)]


def _palm_frond(cv, rng):
    x0, y0, x1, y1 = cv.px(REGIONS["palm_frond"])
    clip = (x0, y0, x1, y1)
    cx = (x0 + x1) * 0.5
    half = (x1 - x0) * 0.5 - 6
    hgt = y1 - y0
    per_side = 84
    for side in (-1, 1):
        for i in range(per_side):
            # Pecíolo desnudo hasta v = 0,1; foliolos más largos hacia el centro de la hoja y cortos en la punta
            v = 0.1 + (i + rng.uniform(-0.3, 0.3)) * (0.88 / per_side)
            if rng.random() < 0.05:
                continue                                  # foliolo caído
            q = (v - 0.1) / 0.88
            prof = math.sin(math.pi * min(1.0, q * 0.92 + 0.08)) ** 0.7 * (1.0 - 0.25 * q) + 0.05
            a = math.radians(rng.uniform(-4, 4) + 56 - 16 * q)
            length = 520 * prof * rng.uniform(0.9, 1.08)
            length = min(length, half / math.sin(a) * 0.98, (y1 - 4 - (y0 + v * hgt)) / max(0.2, math.cos(a)))
            if rng.random() < 0.08:
                length *= rng.uniform(0.45, 0.7)          # roto
            if length < 12:
                continue
            hw = 8.5 * (0.75 + 0.45 * prof)
            base = rng.choice(PALM_GREENS)
            k = rng.uniform(0.88, 1.12)
            col = tuple(c * k for c in base)
            p0 = (cx + side * 2.0, y0 + v * hgt)
            blade(cv, p0, side * a, length, hw, col, clip, "palm", rng, bend=-side * 0.05, smooth=0.38)
    # Raquis encima de la base de los foliolos
    blade(cv, (cx, y0 - 2), 0.0, hgt * 0.995, 7.0, (0.40, 0.43, 0.24), clip, "stem", rng, smooth=0.3)
    # AO: más oscuro junto al raquis
    xs = np.arange(x0, x1, dtype=np.float32)
    near = 0.72 + 0.28 * np.clip(np.abs(xs - cx) / 140.0, 0, 1)
    cv.ao[y0:y1, x0:x1] *= near[None, :]


# ---------- Coco y cortes ----------

def _coconut(cv, rng):
    x0, y0, x1, y1 = cv.px(REGIONS["coconut"])
    h, w = y1 - y0, x1 - x0
    big = _fbm(h, w, 3, 2, rng, 3)
    fib = _fbm(h, w, 6, 48, rng, 3)
    green = np.array((0.30, 0.34, 0.13), np.float32)
    brown = np.array((0.31, 0.23, 0.12), np.float32)
    k = np.clip((big - 0.42) * 3.0, 0, 1)[..., None]
    col = green * (1 - k) + brown * k
    col = col * (0.8 + 0.35 * fib)[..., None]
    v = np.linspace(0, 1, h, dtype=np.float32)[:, None, None]
    cap = np.clip((v - 0.86) / 0.1, 0, 1)                   # pedúnculo arriba, más oscuro
    col = col * (1 - cap) + np.array((0.20, 0.15, 0.09), np.float32) * cap
    cv.col[y0:y1, x0:x1] = col
    cv.a[y0:y1, x0:x1] = 1.0
    cv.h[y0:y1, x0:x1] = fib * 3.0 + big * 2.0
    cv.sm[y0:y1, x0:x1] = 0.33
    cv.ao[y0:y1, x0:x1] = 0.85 + 0.15 * big


def _disc_coords(cv, region, disc):
    x0, y0, x1, y1 = cv.px(region)
    ys, xs = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    cx, cy, r = disc[0] * cv.n, disc[1] * cv.n, disc[2] * cv.n
    dx, dy = xs + 0.5 - cx, ys + 0.5 - cy
    rho = np.sqrt(dx * dx + dy * dy) / r
    ang = np.arctan2(dy, dx)
    return (slice(y0, y1), slice(x0, x1)), rho, ang, x1 - x0, y1 - y0


def _palm_cut(cv, rng):
    sl, rho, ang, w, h = _disc_coords(cv, REGIONS["palm_cut"], PALM_CUT_DISC)
    fib = _fbm(h, w, 16, 16, rng, 3)
    specks = (rng.random((h, w)) < (0.02 + 0.05 * np.clip(rho, 0, 1))).astype(np.float32)
    specks = np.clip(_blur(specks, 1) * 4.0, 0, 1)
    inner = np.array((0.60, 0.52, 0.38), np.float32)
    rim = np.array((0.34, 0.31, 0.27), np.float32)
    col = inner * (0.85 + 0.25 * fib)[..., None]
    col = col * (1.0 - 0.45 * specks)[..., None]
    k = np.clip((rho - 0.86) / 0.06, 0, 1)[..., None]
    col = col * (1 - k) + rim * (0.8 + 0.3 * fib)[..., None] * k
    cv.col[sl] = col
    cv.a[sl] = np.clip((1.04 - rho) * 60.0, 0, 1)
    cv.h[sl] = fib * 2.0 - specks * 1.5 + np.clip((rho - 0.86) / 0.06, 0, 1) * 2.0
    cv.sm[sl] = 0.15
    cv.ao[sl] = 0.8 + 0.2 * np.clip(1.0 - rho, 0, 1)


def _tree_cut(cv, rng):
    sl, rho, ang, w, h = _disc_coords(cv, REGIONS["tree_cut"], TREE_CUT_DISC)
    warp = _fbm(h, w, 6, 6, rng, 3)
    fine = _fbm(h, w, 40, 40, rng, 2)
    rings = 0.5 + 0.5 * np.sin((rho * 14.0 + warp * 1.2) * 2 * np.pi)
    light = np.array((0.62, 0.49, 0.34), np.float32)
    dark = np.array((0.46, 0.33, 0.21), np.float32)
    k = (rings ** 3)[..., None]
    col = light * (1 - k) + dark * k
    col = col * (0.9 + 0.15 * fine)[..., None]
    pith = np.clip(1.0 - rho / 0.06, 0, 1)[..., None]
    col = col * (1 - pith) + np.array((0.30, 0.21, 0.13), np.float32) * pith
    crack = np.zeros_like(rho)
    for a in [rng.uniform(-math.pi, math.pi) for _ in range(3)]:
        da = np.abs(np.angle(np.exp(1j * (ang - a))))
        crack = np.maximum(crack, np.clip(1.0 - da * rho * 260.0 / 2.0, 0, 1) * (rho < rng.uniform(0.5, 0.8)) * (rho > 0.05))
    col = col * (1.0 - 0.6 * crack)[..., None]
    k2 = np.clip((rho - 0.9) / 0.04, 0, 1)[..., None]
    col = col * (1 - k2) + np.array((0.24, 0.18, 0.12), np.float32) * (0.8 + 0.3 * fine)[..., None] * k2
    cv.col[sl] = col
    cv.a[sl] = np.clip((1.04 - rho) * 60.0, 0, 1)
    cv.h[sl] = rings * 0.8 + fine * 0.8 - crack * 3.0 + k2[..., 0] * 2.5
    cv.sm[sl] = 0.18
    cv.ao[sl] = 0.82 + 0.18 * np.clip(1.0 - rho, 0, 1) - 0.3 * crack


# ---------- Ramillete de hojas anchas ----------

TREE_GREENS = [(0.13, 0.25, 0.08), (0.16, 0.29, 0.09), (0.11, 0.22, 0.08), (0.20, 0.33, 0.10), (0.27, 0.38, 0.12)]


def _tree_cluster(cv, region, rng):
    x0, y0, x1, y1 = cv.px(region)
    m = CLUSTER_MARGIN
    clip = (x0 + m, y0 + m, x1 - m, y1 - m)
    w = x1 - x0
    # Ramita: curva suave de la base (abajo) a la punta
    pts = []
    bx = x0 + w * 0.5 + rng.uniform(-20, 20)
    sway = rng.uniform(-40, 40)
    for i in range(9):
        t = i / 8.0
        pts.append((bx + sway * t * t, y0 + m + 2 + t * (w * 0.74)))
    leaves = []
    count = rng.randint(12, 15)
    for k in range(count):
        t = 0.12 + 0.88 * (k / (count - 1))
        i = min(7, int(t * 8))
        f = t * 8 - i
        p = (pts[i][0] + (pts[i + 1][0] - pts[i][0]) * f, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * f)
        tw = math.atan2(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1])
        side = 1 if k % 2 == 0 else -1
        last = k == count - 1
        a = tw + (rng.uniform(-0.15, 0.15) if last else side * math.radians(rng.uniform(45, 78)))
        size = 0.75 + 0.35 * math.sin(math.pi * min(1.0, t * 1.1))
        length = rng.uniform(140, 185) * size
        hw = rng.uniform(36, 50) * size
        leaves.append((rng.random(), p, a, length, hw, side))
    # Orden de profundidad aleatorio: las de atrás más oscuras y con la sombra de las de delante
    leaves.sort(key=lambda l: l[0])
    for n, (_, p, a, length, hw, side) in enumerate(leaves):
        depth = 0.72 + 0.28 * (n / max(1, len(leaves) - 1))
        col = rng.choice(TREE_GREENS)
        p0 = (p[0] + math.sin(a) * 6, p[1] + math.cos(a) * 6)
        blade(cv, p0, a, length, hw, col, clip, "broad", rng, bend=side * rng.uniform(0.0, 0.06), smooth=0.42,
              shadow=0.45, depth=depth)
    for i in range(8):
        a = math.atan2(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1])
        seg = math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1])
        blade(cv, pts[i], a, seg + 1.5, 5.0 - 3.0 * i / 8.0, (0.30, 0.22, 0.14), clip, "stem", rng, smooth=0.25)


# ---------- Salida ----------

def _no_yellow(col):
    """Baja la saturación de los píxeles en la banda amarilla reservada al faro (tono 35-65°, S >= 0,5, V >= 0,6)."""
    r, g, b = col[..., 0], col[..., 1], col[..., 2]
    mx = col.max(axis=-1)
    mn = col.min(axis=-1)
    s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    h = np.zeros_like(mx)
    d = np.maximum(mx - mn, 1e-6)
    h = np.where(mx == r, ((g - b) / d) % 6, h)
    h = np.where(mx == g, (b - r) / d + 2, h)
    h = np.where(mx == b, (r - g) / d + 4, h)
    h = h * 60.0
    bad = (h >= 34) & (h <= 66) & (s >= 0.48) & (mx >= 0.58)
    k = np.where(bad, 0.46 / np.maximum(s, 1e-6), 1.0)[..., None]
    out = mx[..., None] - (mx[..., None] - col) * k
    return out, int(bad.sum())


def _finish(cv, name, strength):
    a = np.clip(cv.a, 0, 1)
    col = np.clip(cv.col, 0, 1)
    # Relleno del fondo transparente con el color de alrededor (sin halos oscuros con los mipmaps)
    prem = col * a[..., None]
    fill = col.copy()
    have = a > 0.5
    for r in (2, 6, 16, 48):
        num = _blur(prem, r)
        den = _blur(a, r)[..., None]
        est = num / np.maximum(den, 1e-4)
        missing = ~have & (den[..., 0] > 1e-3)
        fill[missing] = est[missing]
        have = have | missing
    col = col * a[..., None] + fill * (1 - a[..., None])
    col, fixed = _no_yellow(col)
    rgba = np.concatenate([col, a[..., None]], axis=-1)
    _save(rgba, cv.n, cv.n, os.path.join(U.OUT_TEX, "T_%s_Color.png" % name), 'PNG', True)
    # Normal OpenGL desde la altura (filas hacia arriba = +V = +Y)
    h = _blur(cv.h, 1)
    gx = np.zeros_like(h)
    gy = np.zeros_like(h)
    gx[:, 1:-1] = (h[:, 2:] - h[:, :-2]) * 0.5
    gy[1:-1, :] = (h[2:, :] - h[:-2, :]) * 0.5
    nrm = np.stack([-gx * strength, -gy * strength, np.ones_like(h)], axis=-1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    nrm = nrm * 0.5 + 0.5
    nrm = np.concatenate([nrm, np.ones_like(h)[..., None]], axis=-1)
    _save(nrm, cv.n, cv.n, os.path.join(U.OUT_TEX, "T_%s_Normal.png" % name), 'PNG', False)
    ao = np.where(a > 0.01, np.clip(cv.ao, 0, 1), 1.0)
    mask = np.stack([np.zeros_like(ao), ao, np.zeros_like(ao), np.clip(cv.sm, 0, 1)], axis=-1)
    _save(mask, cv.n, cv.n, os.path.join(U.OUT_TEX, "T_%s_Mask.png" % name), 'PNG', True)
    U.log("T_%s: color + alfa (%.1f %% opaco, %d píxeles desaturados), normal y máscara" % (name, (a > 0.5).mean() * 100, fixed))


def build(only):
    U.reset()
    U.ensure_dir(U.OUT_TEX)
    if not only or "PalmaHoja" in only:
        rng = random.Random(4101)
        nrng = np.random.default_rng(4101)
        cv = Canvas()
        _palm_frond(cv, rng)
        _coconut(cv, nrng)
        _palm_cut(cv, nrng)
        _finish(cv, "PalmaHoja", 0.9)
    if not only or "ArbolHoja" in only:
        rng = random.Random(4202)
        nrng = np.random.default_rng(4202)
        cv = Canvas()
        for key in ("tree_leaf_a", "tree_leaf_b", "tree_leaf_c"):
            _tree_cluster(cv, REGIONS[key], rng)
        _tree_cut(cv, nrng)
        _finish(cv, "ArbolHoja", 0.8)
