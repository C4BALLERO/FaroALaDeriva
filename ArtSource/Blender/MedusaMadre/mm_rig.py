# Faro a la Deriva - Medusa Madre (Blender). Medidas y esqueleto (rig Generic, 70 huesos; limite de jefes: 75).
#
# Jerarquia (los nombres son los de los transforms en Unity):
#   Root                              flota, se inclina, se hunde
#   |- Bell                           campana: late con su escala
#   |  |- BeamTarget                  (punto) centro de la campana
#   |  |- Spikes                      corona de la fase 2 (escala 0 en la fase 1)
#   |  `- Bell_Rim_0..7               borde: se contrae en cada latido
#   |     `- Tentacle_00..15 -> _1    16 tentaculos finos (cuelgan del hueso del borde mas cercano)
#   |- Core                           nucleo
#   |  |- WeakPoint                   (punto) punto debil
#   |  `- SummonOrigin                (punto) origen de Chispas y proyectiles
#   |- OralArms -> OralArm_0..3 -> _1 -> _2
#   `- TentacleL / TentacleR -> _1 -> _2 -> _Tip -> Hitbox_Tentacle{L,R}
# Los "puntos" son huesos sin pesos (use_deform = False).

import math
from mm_util import U, horiz, vadd, vmul, vsub, vlen, vnorm

# ---------- Medidas (Unity) ----------
BELL_CENTER_Y = 6.0
BELL_A = 4.15          # radio horizontal del elipsoide de la campana
BELL_B = 4.6           # radio vertical (cima a 10,6 m)
RIM_PHI = 102.0        # angulo del borde (grados desde la cima)
LOBES = 16
RIBS = 8


def bell_profile(phi_deg, theta_deg=0.0):
    """(radio, altura) de la cara exterior de la campana. Cupula de calabaza: 8 gajos entre los nervios y borde
    algo abierto."""
    p = math.radians(phi_deg)
    r = BELL_A * math.sin(p)
    y = BELL_CENTER_Y + BELL_B * math.cos(p)
    r += 0.22 * (phi_deg / RIM_PHI) ** 4                      # el borde se abre un poco
    gore = 0.5 - 0.5 * math.cos(math.radians(theta_deg * RIBS))  # 0 en los nervios, 1 en medio del gajo
    r *= 1.0 - 0.045 * gore * math.sin(p)
    return r, y


def rim_point(theta_deg):
    r, y = bell_profile(RIM_PHI, theta_deg)
    d = horiz(theta_deg)
    return (d[0] * r, y, d[2] * r)


# Tentaculos finos
THIN_COUNT = 16
THIN_ROOT_R = 3.9
THIN_ROOT_Y = 5.05
THIN_MID = (0.30, 0.85)     # (desplazamiento hacia fuera, altura) de la articulacion
THIN_TIP = (0.45, -3.4)


THIN_FRONT_GAP = 38.0      # grados a cada lado de +Z sin tentaculos finos: desde la cubierta no tapan el nucleo


def thin_theta(i):
    return THIN_FRONT_GAP + (360.0 - 2.0 * THIN_FRONT_GAP) * i / (THIN_COUNT - 1)


def thin_points(i):
    th = thin_theta(i)
    d = horiz(th)
    r0 = THIN_ROOT_R
    p0 = (d[0] * r0, THIN_ROOT_Y, d[2] * r0)
    p1 = (d[0] * (r0 + THIN_MID[0]), THIN_MID[1], d[2] * (r0 + THIN_MID[0]))
    p2 = (d[0] * (r0 + THIN_TIP[0]), THIN_TIP[1], d[2] * (r0 + THIN_TIP[0]))
    return p0, p1, p2


def thin_rim(i):
    return int(round(thin_theta(i) / 45.0)) % 8


# Tentaculos de ataque: postura del golpe (lado izquierdo, x < 0). Las longitudes de los tramos salen de aqui y el
# reposo cuelga recto hacia abajo con esas longitudes.
DECK_Y = 1.2
SLAM_TARGET_L = (-2.05, DECK_Y, 8.76)       # donde el tentaculo cruza la altura de la cubierta en el impacto
FARO_CENTER = (0.0, DECK_Y, 13.5)          # centro del faro a la distancia de combate (13,5 m)
# Arranque de los tentaculos de ataque: abiertos hacia los lados (antes a x = 1,46) para que, vistos desde los lados
# de la cubierta, no tapen el nucleo. La cadena sigue cayendo en SLAM_TARGET (las longitudes salen del golpe).
ATTACK_ROOT_L = (-2.0, 4.6, 3.0)


def slam_points(side):
    """Articulaciones del tentaculo de ataque en el impacto (1,0 s). side = -1 izquierda, +1 derecha."""
    p0 = ATTACK_ROOT_L
    p1 = (-1.70, 3.90, 6.10)
    p2 = (-1.95, 2.40, 7.60)
    p3 = SLAM_TARGET_L
    to_c = vnorm(vsub(FARO_CENTER, p3))
    p4 = vadd(p3, vmul(to_c, 2.0))
    p4 = (p4[0], DECK_Y + 0.2, p4[2])
    pts = [p0, p1, p2, p3, p4]
    if side > 0:
        pts = [(-p[0], p[1], p[2]) for p in pts]
    return pts


def attack_lengths():
    pts = slam_points(-1)
    return [vlen(vsub(pts[i + 1], pts[i])) for i in range(4)]


def attack_rest_points(side):
    root = ATTACK_ROOT_L if side < 0 else (-ATTACK_ROOT_L[0], ATTACK_ROOT_L[1], ATTACK_ROOT_L[2])
    pts = [root]
    y = root[1]
    for l in attack_lengths():
        y -= l
        pts.append((root[0], y, root[2]))
    return pts


# Brazos orales
ORAL_COUNT = 4
ORAL_JOINTS = [(0.55, 4.30), (0.90, 2.40), (1.15, 0.50), (1.30, -1.30)]   # (radio, altura)


def oral_theta(k):
    return 45.0 + 90.0 * k


# Giro de cada brazo al bajar: los dos de delante se apartan del frente y los de atras de la espalda; asi ninguno
# cruza por delante del nucleo y no chocan entre si.
ORAL_TWIST = [12.0, -12.0, 12.0, -12.0]


def oral_points(k, twist=None):
    if twist is None:
        twist = ORAL_TWIST[k]
    pts = []
    for j, (r, y) in enumerate(ORAL_JOINTS):
        d = horiz(oral_theta(k) + twist * j)
        pts.append((d[0] * r, y, d[2] * r))
    return pts


# Corona de la fase 2: mm_spikes.SPIKE_RINGS

# Puntos (Unity), iguales a los del placeholder: los usa la IA (MedusaMadreData) y BossBuilder.
BEAM_TARGET = (0.0, 7.5, 0.0)
WEAK_POINT = (0.0, 5.2, 0.0)
SUMMON_ORIGIN = (0.0, 3.8, 1.2)
CORE_CENTER = (0.0, 5.2, 0.0)
CORE_RADIUS = 1.05


def bone_defs():
    """Lista ordenada (padres antes que hijos) de (nombre, cabeza, cola, padre, deform, conectado)."""
    b = []
    b.append(("Root", (0, 5.2, 0), (0, 6.2, 0), None, True, False))
    b.append(("Bell", (0, BELL_CENTER_Y, 0), (0, BELL_CENTER_Y + 1.2, 0), "Root", True, False))
    b.append(("BeamTarget", BEAM_TARGET, vadd(BEAM_TARGET, (0, 0.4, 0)), "Bell", False, False))
    b.append(("Spikes", (0, 6.2, 0), (0, 7.0, 0), "Bell", True, False))
    for k in range(8):
        th = 45.0 * k
        h = rim_point(th)
        d = horiz(th)
        t = vadd(h, (d[0] * 0.35, -0.6, d[2] * 0.35))
        b.append(("Bell_Rim_%d" % k, h, t, "Bell", True, False))
    for i in range(THIN_COUNT):
        p0, p1, p2 = thin_points(i)
        b.append(("Tentacle_%02d" % i, p0, p1, "Bell_Rim_%d" % thin_rim(i), True, False))
        b.append(("Tentacle_%02d_1" % i, p1, p2, "Tentacle_%02d" % i, True, True))
    b.append(("Core", CORE_CENTER, vadd(CORE_CENTER, (0, 0.7, 0)), "Root", True, False))
    b.append(("WeakPoint", WEAK_POINT, vadd(WEAK_POINT, (0, 0.3, 0)), "Core", False, False))
    b.append(("SummonOrigin", SUMMON_ORIGIN, vadd(SUMMON_ORIGIN, (0, 0, 0.3)), "Core", False, False))
    b.append(("OralArms", (0, 4.5, 0), (0, 4.1, 0), "Root", True, False))
    for k in range(ORAL_COUNT):
        pts = oral_points(k)
        parent = "OralArms"
        for j in range(3):
            name = "OralArm_%d" % k + ("" if j == 0 else "_%d" % j)
            b.append((name, pts[j], pts[j + 1], parent, True, j > 0))
            parent = name
    for side, tag in ((-1, "L"), (1, "R")):
        pts = attack_rest_points(side)
        names = ["Tentacle" + tag, "Tentacle%s_1" % tag, "Tentacle%s_2" % tag, "Tentacle%s_Tip" % tag]
        parent = "Root"
        for j in range(4):
            b.append((names[j], pts[j], pts[j + 1], parent, True, j > 0))
            parent = names[j]
        hit = vadd(pts[3], vmul(vsub(pts[4], pts[3]), 0.5))
        b.append(("Hitbox_Tentacle" + tag, hit, vadd(hit, (0, -0.3, 0)), names[3], False, False))
    return b


def build_armature(bpy, name="MedusaMadre"):
    arm_data = bpy.data.armatures.new(name + "_Rig")
    arm = bpy.data.objects.new(name, arm_data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones
    for (bname, head, tail, parent, deform, connect) in bone_defs():
        e = eb.new(bname)
        e.head = U(head)
        e.tail = U(tail)
        e.roll = 0.0
        e.use_deform = deform
        if parent:
            e.parent = eb[parent]
            e.use_connect = connect
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    return arm
