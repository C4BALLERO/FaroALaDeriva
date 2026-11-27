# Faro a la Deriva - Vela (Blender). Cuerpo en gota con la punta de llama y un surco de luciernaga.
#
# Color por cara (RGB = cuanto brilla, multiplica #FFF1B0 x 2,4 en el shader FaroALaDeriva/Vela Luz):
#   cuerpo 1 | surco del abdomen (segmento de luciernaga, sutil) 0,88/0,78/0,52
#   punta de llama: degradado hasta 1/0,72/0,32 (mas amarilla, como el haz). Las mejillas son calcomanias (vl_face).

import math
import vl_rig as R
from vl_util import smoothstep, lerp

C_BODY = (1.0, 1.0, 1.0)
C_GROOVE = (0.88, 0.78, 0.52)
C_FLAME = (1.0, 0.72, 0.32)

# Surco del abdomen (s relativa a la altura del cuerpo): un anillo hundido. Con dos se leia como una abeja.
GROOVES = (0.175,)
GROOVE_DEPTH = 0.0018


def body_weights(s):
    wf = smoothstep(0.50, 0.68, s)
    wt = smoothstep(0.78, 0.92, s)
    w = {}
    if wf < 1.0:
        w["Body"] = 1.0 - wf
    if wf * (1.0 - wt) > 0.0:
        w["Flame"] = wf * (1.0 - wt)
    if wf * wt > 0.0:
        w["Flame_Tip"] = wf * wt
    return w


def _flame_color(s):
    k = smoothstep(0.66, 0.90, s)
    return tuple(lerp(C_BODY[i], C_FLAME[i], k) for i in range(3))


def _flick(s):
    """La punta se tuerce un poco a un lado (llama viva, no simetrica)."""
    return 0.0045 * smoothstep(0.82, 1.0, s) ** 1.5


def build_body(mb, res):
    rings_s = res.body_rings
    na = res.body_around
    rows = []
    for s in rings_s:
        inset = sum(GROOVE_DEPTH * max(0.0, 1.0 - abs(s - g) / 0.012) for g in GROOVES) if res.grooves else 0.0
        row = []
        for k in range(na):
            phi = 360.0 * k / na
            p = R.surface(s, phi, inset)
            p = (p[0] + _flick(s), p[1], p[2])
            row.append(mb.v(p, body_weights(s)))
        rows.append((s, row))
    bottom = mb.v((0.0, R.BODY_BOTTOM, R.center_z(0.0)), body_weights(0.0))
    tip = mb.v((_flick(1.0), R.BODY_TOP, R.center_z(1.0)), body_weights(1.0))

    def axis(s):
        return (_flick(s), R.y_of_s(s), R.center_z(s))

    def color(idx, s0, s1):
        c = mb.center(idx)
        sm = 0.5 * (s0 + s1)
        if res.grooves and any(abs(sm - g) < 0.012 for g in GROOVES):
            return C_GROOVE
        return _flame_color(sm)

    s0, first = rows[0]
    for k in range(na):
        f = [bottom, first[(k + 1) % na], first[k]]
        mb.face(f, color(f, 0.0, s0), (0.0, -1.0, 0.0))
    for (sa, ra), (sb, rb) in zip(rows, rows[1:]):
        for k in range(na):
            k2 = (k + 1) % na
            q = [ra[k], ra[k2], rb[k2], rb[k]]
            c = mb.center(q)
            a = axis(0.5 * (sa + sb))
            mb.face(q, color(q, sa, sb), (c[0] - a[0], 0.0, c[2] - a[2]))
    sl, last = rows[-1]
    for k in range(na):
        f = [last[k], last[(k + 1) % na], tip]
        c = mb.center(f)
        a = axis(sl)
        mb.face(f, color(f, sl, 1.0), (c[0] - a[0], 0.6, c[2] - a[2] - 0.3))
