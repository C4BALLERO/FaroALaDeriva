# Faro a la Deriva - Guardafaro de Tripo: rig.
# 1. Cierra la mano derecha en puno (agarre de herramientas y armas) y deja la izquierda medio cerrada; la pose se
#    hornea en la malla y pasa a ser el reposo.
# 2. Quita los huesos que no hacen falta (dedos, ojos, Neck_Twist_A, puntas *End) y pasa sus pesos al padre que queda:
#    67 -> 22 huesos (Avatar Humanoid sin dedos).
# 3. Calcula el punto de agarre (Hand_R_Socket) en el centro del puno.
import math
import bpy
from mathutils import Matrix, Vector
from gt_util import log, set_active

FINGERS = ("Thumb", "Index", "Middle", "Ring", "Pinky")
JOINTS = ("Proximal", "Intermediate", "Distal")
# Angulos de cierre (grados) por articulacion
CURL_R = {"Thumb": (25, 30, 25), "Index": (75, 85, 55), "Middle": (80, 85, 55), "Ring": (82, 85, 55), "Pinky": (84, 85, 55)}
CURL_L = {"Thumb": (10, 12, 10), "Index": (28, 35, 25), "Middle": (32, 38, 25), "Ring": (36, 40, 25), "Pinky": (40, 42, 25)}

KEEP = ("Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
        "Left_Shoulder", "Left_UpperArm", "Left_LowerArm", "Left_Hand",
        "Right_Shoulder", "Right_UpperArm", "Right_LowerArm", "Right_Hand",
        "Left_UpperLeg", "Left_LowerLeg", "Left_Foot", "Left_Toes",
        "Right_UpperLeg", "Right_LowerLeg", "Right_Foot", "Right_Toes")

GRIP_RADIUS = 0.028   # m, radio del mango de las armas actuales (ficha)


def _upd():
    bpy.context.view_layer.update()


def hand_axes(arm, side):
    """Ejes de la mano en reposo (espacio armature): f = hacia los dedos, a = del menique al indice, n = palma."""
    b = arm.data.bones
    hand = b[side + "_Hand"]
    f = (b[side + "_MiddleProximal"].head_local - hand.head_local).normalized()
    a = (b[side + "_IndexProximal"].head_local - b[side + "_PinkyProximal"].head_local)
    a = (a - f * a.dot(f)).normalized()
    n = f.cross(a).normalized()
    # la palma mira hacia el cuerpo (x hacia el centro)
    if n.x * hand.head_local.x > 0:
        n = -n
    return f, a, n


def _rotate_pose_bone(arm, pb, axis, ang):
    _upd()
    m = pb.matrix.copy()
    piv = m.translation.copy()
    r = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(ang), 4, axis) @ Matrix.Translation(-piv)
    pb.matrix = r @ m
    _upd()


def curl_hands(arm):
    """Pone la pose de las manos (sin animacion activa)."""
    if arm.animation_data:
        arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.matrix_basis = Matrix.Identity(4)
    _upd()
    for side, curl in (("Right", CURL_R), ("Left", CURL_L)):
        f, a, n = hand_axes(arm, side)
        axis = f.cross(n).normalized()   # gira los dedos de f hacia la palma
        for fing in FINGERS:
            ax = axis
            if fing == "Thumb":
                # el pulgar se cierra sobre el indice: gira alrededor de la direccion de los dedos
                tb = arm.data.bones[side + "_ThumbProximal"]
                td = (tb.tail_local - tb.head_local).normalized()
                ax = td.cross(n).normalized()
            for j, ang in zip(JOINTS, curl[fing]):
                _rotate_pose_bone(arm, arm.pose.bones[side + "_" + fing + j], ax, ang)
    log("manos: puno derecho y mano izquierda relajada")


def socket_frame(arm):
    """Centro del puno derecho y ejes del mango en la pose actual (espacio armature, unidades de Tripo)."""
    _upd()
    p = arm.pose.bones
    f, a, n = hand_axes(arm, "Right")
    knuckles = [p["Right_" + k + "Proximal"].head for k in ("Index", "Middle", "Ring", "Pinky")]
    mids = [p["Right_" + k + "Intermediate"].head for k in ("Index", "Middle", "Ring", "Pinky")]
    k = sum(knuckles, Vector()) / 4
    m = sum(mids, Vector()) / 4
    # el mango pasa entre la palma y las falanges cerradas: punto medio de nudillos y segundas articulaciones,
    # desplazado hacia la palma
    center = (k + m) * 0.5
    # eje del mango (+Z del socket): del menique al indice, recalculado con la pose
    ia = (p["Right_IndexProximal"].head - p["Right_PinkyProximal"].head).normalized()
    up = (p["Right_Hand"].head - p["Right_MiddleProximal"].head)
    up = (up - ia * up.dot(ia)).normalized()
    return center, ia, up


def apply_pose_as_rest(arm, meshes):
    """Hornea la pose actual en las mallas y la pone como reposo del armature."""
    for me_obj in meshes:
        set_active(me_obj)
        mod = next(m for m in me_obj.modifiers if m.type == 'ARMATURE')
        name = mod.name
        bpy.ops.object.modifier_apply(modifier=name)
        mod = me_obj.modifiers.new(name, 'ARMATURE')
        mod.object = arm
    set_active(arm)
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.select_all(action='SELECT')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')


def reduce_bones(arm, meshes):
    """Quita los huesos que no estan en KEEP y pasa sus pesos al antecesor que queda."""
    bones = arm.data.bones
    target = {}
    for b in bones:
        t = b
        while t is not None and t.name not in KEEP:
            t = t.parent
        target[b.name] = t.name if t else "Hips"
    for me_obj in meshes:
        vg = me_obj.vertex_groups
        for name in KEEP:
            if name not in vg:
                vg.new(name=name)
        idx = {g.name: g.index for g in vg}
        for v in me_obj.data.vertices:
            add = {}
            for g in v.groups:
                gname = vg[g.group].name
                if gname not in KEEP and g.weight > 0:
                    t = target.get(gname, "Hips")
                    add[t] = add.get(t, 0.0) + g.weight
            for t, w in add.items():
                vg[t].add([v.index], w, 'ADD')
        for g in list(vg):
            if g.name not in KEEP:
                vg.remove(g)
        # 4 influencias como mucho y normalizadas (SkinQuality.Bone4)
        set_active(me_obj)
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    set_active(arm)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm.data.edit_bones
    for b in list(eb):
        if b.name not in KEEP:
            eb.remove(b)
    bpy.ops.object.mode_set(mode='OBJECT')
    log("huesos: %d (%s)" % (len(arm.data.bones), ", ".join(b.name for b in arm.data.bones)))
