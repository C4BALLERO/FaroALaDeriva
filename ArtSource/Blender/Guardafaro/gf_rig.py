# Faro a la Deriva - Guardafaro (Blender). Medidas y esqueleto (Generic, 20 huesos).
#
# Conserva las rutas del placeholder (Model/Hips/Torso/Head/Hat, Arm_L/R, Leg_L/R) con los mismos pivotes y rotacion
# identidad en reposo; anade codos, munecas, rodillas, tobillos y cuatro huesos para el faldon del abrigo:
#   Hips                       cadera (0,92 m)
#   |- Torso
#   |  |- Head -> Hat
#   |  |- Arm_L -> Forearm_L -> Hand_L
#   |  `- Arm_R -> Forearm_R -> Hand_R     (Hand_R_Socket lo crea GuardafaroBlenderSetup.cs dentro de Hand_R)
#   |- Leg_L -> Shin_L -> Foot_L
#   |- Leg_R -> Shin_R -> Foot_R
#   `- Coat_FL, Coat_FR, Coat_BL, Coat_BR  faldon: sigue a las piernas
# Pivote a los pies, mira a +Z, 1,80 m a la coronilla y 1,92 m con sombrero.

import math
import bpy
from gf_util import U

HIP_Y = 0.92
SHOULDER = (0.29, 1.40, 0.0)
ELBOW_Y = 1.08
WRIST_Y = 0.80
GRIP_Y = 0.74            # centro del puno (Hand_R_Socket)
GRIP_Z = 0.01
NECK_Y = 1.50
HAT_Y = 1.71
LEG_X = 0.12
KNEE_Y = 0.48
ANKLE_Y = 0.10
UPPER_ARM = SHOULDER[1] - ELBOW_Y
LOWER_ARM = ELBOW_Y - GRIP_Y
THIGH = HIP_Y - KNEE_Y
SHIN = KNEE_Y - ANKLE_Y

# (nombre, pivote en Unity, padre)
BONES = [
    ("Hips", (0, HIP_Y, 0), None),
    ("Torso", (0, HIP_Y, 0), "Hips"),
    ("Head", (0, NECK_Y, 0), "Torso"),
    ("Hat", (0, HAT_Y, 0), "Head"),
]
for _s, _t in ((-1, "L"), (1, "R")):
    BONES += [
        ("Arm_" + _t, (_s * SHOULDER[0], SHOULDER[1], 0), "Torso"),
        ("Forearm_" + _t, (_s * SHOULDER[0], ELBOW_Y, 0), "Arm_" + _t),
        ("Hand_" + _t, (_s * SHOULDER[0], WRIST_Y, 0), "Forearm_" + _t),
        ("Leg_" + _t, (_s * LEG_X, HIP_Y, 0), "Hips"),
        ("Shin_" + _t, (_s * LEG_X, KNEE_Y, 0), "Leg_" + _t),
        ("Foot_" + _t, (_s * LEG_X, ANKLE_Y, 0), "Shin_" + _t),
        ("Coat_F" + _t, (_s * 0.12, 0.90, 0.10), "Hips"),
        ("Coat_B" + _t, (_s * 0.12, 0.90, -0.10), "Hips"),
    ]

PIVOT = {n: p for n, p, _ in BONES}
PARENT = {n: q for n, _, q in BONES}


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
        e.tail = U((p[0], p[1] + 0.12, p[2]))   # +Y: rotacion identidad en reposo
        e.roll = 0.0
        e.use_connect = False
        if parent:
            e.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    return arm
