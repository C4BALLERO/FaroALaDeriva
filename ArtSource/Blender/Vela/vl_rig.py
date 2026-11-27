# Faro a la Deriva - Vela (Blender). Medidas, superficie del cuerpo y esqueleto (Generic, 16 huesos).
#
# Conserva las rutas del placeholder (Model/Root/Body, Model/Root/Wing_L, Model/Root/Wing_R) con rotacion identidad
# en reposo; los hijos Light, SpeechAnchor y TrailAnchor no son huesos: los conserva VelaBlenderSetup.cs dentro de Root.
#   Root                          revolotea, se inclina, gira (pivote en el centro del cuerpo)
#   |- Body                       gota: late con su escala
#   |  |- Flame -> Flame_Tip      punta de llama: se mece con retraso
#   |  |- Eye_L, Eye_R            ojos: parpadean (escala Y y Z) y miran (posicion)
#   |  |- Mouth                   boca: se abre al hablar (escala Y y Z)
#   |  |- Antenna_L -> _Tip       antenas con bombilla: rebotan con retraso
#   |  `- Antenna_R -> _Tip
#   |- Wing_L -> Wing_L_Tip       alas: aletean (giro Z) y se doblan en la punta
#   |- Wing_R -> Wing_R_Tip
#   `- Motes                      tres motas de luz que orbitan el abdomen (un solo hueso, centro de la orbita)
# Pivote en el centro del cuerpo (style.md 2.3), mira a +Z. 0,20 m de alto, 0,26 m de punta a punta de las alas.

import math
import bpy
from vl_util import U, smoothstep, vnorm, vsub, vcross

# ---------- Cuerpo: gota con la punta hacia arriba y un poco hacia atras (como la llama de una vela) ----------
BODY_BOTTOM = -0.080
BODY_TOP = 0.120
BODY_R = 0.056          # radio maximo (ancho 0,11 m)
BODY_DEPTH = 0.88       # seccion algo aplastada de delante a atras
S_MAX = 0.30            # altura relativa del ancho maximo


def s_of_y(y):
    return (y - BODY_BOTTOM) / (BODY_TOP - BODY_BOTTOM)


def y_of_s(s):
    return BODY_BOTTOM + s * (BODY_TOP - BODY_BOTTOM)


def radius(s):
    if s <= S_MAX:
        k = (S_MAX - s) / S_MAX
        return BODY_R * math.sqrt(max(0.0, 1.0 - k * k))
    u = (s - S_MAX) / (1.0 - S_MAX)
    return BODY_R * max(0.0, 1.0 - u ** 1.6) ** 1.8


def center_z(s):
    """La punta se va hacia atras."""
    return -0.030 * smoothstep(0.45, 1.0, s) ** 1.4


def surface(s, phi_deg, inset=0.0):
    """Punto de la superficie; phi = 0 delante (+Z), 90 a la derecha (+X). inset: hacia dentro (m)."""
    r = max(0.0, radius(s) - inset)
    a = math.radians(phi_deg)
    return (r * math.sin(a), y_of_s(s), center_z(s) + r * BODY_DEPTH * math.cos(a))


def front_z(x, y):
    s = s_of_y(y)
    r = radius(s)
    k = min(0.999, abs(x) / max(r, 1e-6))
    return center_z(s) + r * BODY_DEPTH * math.sqrt(1.0 - k * k)


def front_point(x, y, lift=0.0):
    """Punto de la cara delantera en (x, y) levantado 'lift' metros por la normal."""
    p = (x, y, front_z(x, y))
    if lift == 0.0:
        return p
    n = front_normal(x, y)
    return (p[0] + n[0] * lift, p[1] + n[1] * lift, p[2] + n[2] * lift)


def front_normal(x, y, e=0.0015):
    px = vsub((x + e, y, front_z(x + e, y)), (x - e, y, front_z(x - e, y)))
    py = vsub((x, y + e, front_z(x, y + e)), (x, y - e, front_z(x, y - e)))
    return vnorm(vcross(px, py))


# ---------- Cara ----------
EYE = (0.021, 0.013)            # centro del ojo derecho (x, y) sobre la cara delantera
EYE_SIZE = (0.0085, 0.0115)     # semiejes (ancho, alto): ojos grandes y amables
MOUTH = (0.0, -0.0125)
MOUTH_SIZE = (0.0068, 0.0052)
ANTENNA_BASE = (0.012, 0.043)
CHEEK = (0.034, -0.004)

# ---------- Alas ----------
SHOULDER = (0.026, 0.012, -0.030)     # ala derecha (dentro del cuerpo)
WING_LEN = 0.130
WING_HALF = 0.037
WING_LIFT = 12.0
WING_SWEEP = 35.0
WING_BEND = 0.55                       # donde se dobla la punta (fraccion del largo)


def wing_axes(sx):
    """(direccion del ala, direccion de la cuerda, normal) en Unity para el ala sx (-1 izquierda, 1 derecha)."""
    lift, sw = math.radians(WING_LIFT), math.radians(WING_SWEEP)
    a = (sx * math.cos(lift), math.sin(lift), 0.0)
    b = (-sx * math.sin(lift), math.cos(lift), 0.0)
    # giro de barrido hacia atras alrededor de Y (Quaternion.Euler(0, sx * 35, 0))
    c, s = math.cos(sx * sw), math.sin(sx * sw)

    def rot(v):
        return (v[0] * c + v[2] * s, v[1], -v[0] * s + v[2] * c)

    d, ch = rot(a), rot(b)
    n = rot((0.0, 0.0, 1.0))
    return d, ch, n


def shoulder(sx):
    return (sx * SHOULDER[0], SHOULDER[1], SHOULDER[2])


def wing_tip_pivot(sx):
    d, _, _ = wing_axes(sx)
    p = shoulder(sx)
    return (p[0] + d[0] * WING_LEN * WING_BEND, p[1] + d[1] * WING_LEN * WING_BEND, p[2] + d[2] * WING_LEN * WING_BEND)


# ---------- Motas ----------
MOTE_Y = -0.050         # la orbita rodea el abdomen, por debajo de las alas
MOTE_ORBIT = 0.088
MOTE_TILT = 16.0
MOTE_COUNT = 3

# ---------- Esqueleto (nombre, pivote en Unity, padre) ----------
FLAME = (0.0, 0.050, center_z(s_of_y(0.050)))
FLAME_TIP = (0.0, 0.088, center_z(s_of_y(0.088)))


def _antenna_tip(sx):
    b = front_point(sx * ANTENNA_BASE[0], ANTENNA_BASE[1])
    return (b[0] + sx * 0.012, b[1] + 0.026, b[2] + 0.008)


BONES = [
    ("Root", (0.0, 0.0, 0.0), None),
    ("Body", (0.0, 0.0, 0.0), "Root"),
    ("Flame", FLAME, "Body"),
    ("Flame_Tip", FLAME_TIP, "Flame"),
    ("Mouth", front_point(MOUTH[0], MOUTH[1] + 0.0018, 0.0007), "Body"),
    ("Motes", (0.0, MOTE_Y, 0.0), "Root"),
]
for _sx, _t in ((-1, "L"), (1, "R")):
    BONES += [
        ("Eye_" + _t, front_point(_sx * EYE[0], EYE[1], 0.0009), "Body"),
        ("Antenna_" + _t, front_point(_sx * ANTENNA_BASE[0], ANTENNA_BASE[1]), "Body"),
        ("Antenna_%s_Tip" % _t, _antenna_tip(_sx), "Antenna_" + _t),
        ("Wing_" + _t, shoulder(_sx), "Root"),
        ("Wing_%s_Tip" % _t, wing_tip_pivot(_sx), "Wing_" + _t),
    ]

PIVOT = {n: p for n, p, _ in BONES}
PARENT = {n: q for n, _, q in BONES}


def _tangent_frame(x, y):
    """(arriba sobre la piel, normal) en Unity en el punto (x, y) de la cara delantera."""
    n = front_normal(x, y)
    k = n[1]
    up = vnorm((-n[0] * k, 1.0 - n[1] * k, -n[2] * k))
    return up, n


# Ojos y boca: unico hueso girado en reposo. Su eje Y sigue la piel hacia arriba y su Z es la normal, asi que la
# escala Y del clip los cierra pegados a la superficie (VelaBlenderSetup toma el giro de las bindposes).
ORIENT = {"Mouth": _tangent_frame(MOUTH[0], MOUTH[1] + 0.0018)}
for _sx, _t in ((-1, "L"), (1, "R")):
    ORIENT["Eye_" + _t] = _tangent_frame(_sx * EYE[0], EYE[1])


def build_armature(name="Model"):
    data = bpy.data.armatures.new(name + "_Rig")
    arm = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(arm)
    arm.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for bname, p, parent in BONES:
        e = data.edit_bones.new(bname)
        e.head = U(p)
        if bname in ORIENT:
            up, n = ORIENT[bname]
            e.tail = U((p[0] + up[0] * 0.02, p[1] + up[1] * 0.02, p[2] + up[2] * 0.02))
            e.align_roll(U(n))
        else:
            e.tail = U((p[0], p[1] + 0.02, p[2]))   # +Y: rotacion identidad en reposo
            e.roll = 0.0
        e.use_connect = False
        if parent:
            e.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    return arm
