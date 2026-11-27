# Faro a la Deriva - Guardafaro (Blender). Formas y pesos compartidos por las piezas (coordenadas de Unity).

import math
from gf_util import lerp, smoothstep
from gf_parts import se

TORSO_RINGS = [(0.90, .252, .205), (1.00, .243, .196), (1.14, .250, .196), (1.29, .250, .186),
               (1.380, .262, .168), (1.436, .222, .140), (1.480, .115, .104)]
SKIRT_RINGS = [(0.93, .262, .214), (0.82, .286, .237), (0.70, .317, .268), (0.56, .357, .308), (0.42, .402, .352)]
SKIRT_EXP = 2.15

# Cabeza: (y, rx, rz, cz, exponente). Termina en 1,724 m: por encima la tapa el sombrero.
HEAD = [(1.500, .046, .050, .034, 2.2), (1.522, .080, .092, .030, 2.9), (1.556, .103, .108, .019, 3.1),
        (1.598, .113, .117, .011, 2.7), (1.640, .121, .123, .005, 2.35), (1.690, .124, .127, .000, 2.3),
        (1.724, .121, .126, -.003, 2.3)]


def mixw(a, b, t):
    d = {}
    if t < 0.999:
        d[a] = 1.0 - t
    if t > 0.001:
        d[b] = d.get(b, 0.0) + t
    return d


def w_torso(p):
    return mixw("Hips", "Torso", smoothstep(0.88, 1.02, p[1]))


def w_neck(p):
    """Igual que el cuello: Torso abajo (1,43 m), mitad en 1,49 m y Head arriba (1,55 m)."""
    return mixw("Torso", "Head", min(1.0, max(0.0, (p[1] - 1.43) / 0.12)))


def w_skirt(p, side=0):
    """Faldon. side (+1 derecha, -1 izquierda): cada mitad sigue a su pierna (abertura delantera y trasera)."""
    t = 1.0 - smoothstep(0.79, 0.92, p[1])
    if t < 0.001:
        return {"Hips": 1.0}
    f = smoothstep(-0.16, 0.16, p[2])
    r = smoothstep(-0.10, 0.10, p[0] + side * 0.09)
    d = {"Coat_FR": t * f * r, "Coat_FL": t * f * (1 - r), "Coat_BR": t * (1 - f) * r, "Coat_BL": t * (1 - f) * (1 - r)}
    if t < 0.999:
        d["Hips"] = 1.0 - t
    return {k: v for k, v in d.items() if v > 0.004}


def interp_rings(table, y):
    t = sorted(table)
    for i in range(len(t) - 1):
        if t[i][0] <= y <= t[i + 1][0]:
            u = (y - t[i][0]) / (t[i + 1][0] - t[i][0])
            return lerp(t[i][1], t[i + 1][1], u), lerp(t[i][2], t[i + 1][2], u)
    return (t[0][1], t[0][2]) if y < t[0][0] else (t[-1][1], t[-1][2])


def torso_front(x, y):
    """z del pecho a (x, y)."""
    rx, rz = interp_rings(TORSO_RINGS, y)
    return rz * (1.0 - min(0.98, abs(x / rx)) ** 2.35) ** (1 / 2.35)


def skirt_frame(a_deg, y, off=0.0):
    """Punto del faldon (capa exterior) y base local (tangente, arriba por la pendiente, normal)."""
    rx, rz = interp_rings(SKIRT_RINGS, y)
    sx, sz = se(math.radians(a_deg), SKIRT_EXP)
    p = (rx * sx, y, rz * sz)
    nx, nz = p[0] / (rx * rx), p[2] / (rz * rz)
    l = math.hypot(nx, nz)
    nx, nz = nx / l, nz / l
    slope = 0.22                                   # el faldon se abre hacia abajo
    ez = (nx, slope, nz)
    l = math.sqrt(nx * nx + slope * slope + nz * nz)
    ez = (ez[0] / l, ez[1] / l, ez[2] / l)
    ex = (nz, 0.0, -nx)
    ey = (ez[1] * ex[2] - ez[2] * ex[1], ez[2] * ex[0] - ez[0] * ex[2], ez[0] * ex[1] - ez[1] * ex[0])
    if ey[1] < 0:
        ey = tuple(-k for k in ey)
    p = tuple(p[k] + ez[k] * off for k in range(3))
    return p, (ex, ey, ez)


def head_params(y):
    t = HEAD
    if y <= t[0][0]:
        return t[0][1:]
    for i in range(len(t) - 1):
        if y <= t[i + 1][0]:
            u = (y - t[i][0]) / (t[i + 1][0] - t[i][0])
            return tuple(lerp(t[i][k], t[i + 1][k], u) for k in range(1, 5))
    return t[-1][1:]


def head_pt(a_deg, y, off=0.0):
    rx, rz, cz, e = head_params(y)
    sx, sz = se(math.radians(a_deg), e)
    return ((rx + off) * sx, y, cz + (rz + off) * sz)


def head_front(x, y):
    """z de la cara a (x, y)."""
    rx, rz, cz, e = head_params(y)
    return cz + rz * (1.0 - min(0.98, abs(x / rx)) ** e) ** (1 / e)
