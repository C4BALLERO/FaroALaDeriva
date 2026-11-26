# Faro a la Deriva - Guardafaro (Blender). Poses a huesos (FK, IK de brazos, faldon) y acciones del FBX.
#
# Una pose es un dict:
#   "Hueso": (x, y, z)         euler de Unity en grados, local (reposo = 0)
#   "hips": (x, y, z)          posicion de la cadera respecto a Model (por defecto 0, 0.92, 0)
#   "ground": True             baja o sube la cadera para que la suela mas baja quede en y = 0
#   "hands": {"L": (p, polo)}  IK: centro del puno en p (Model) con el codo hacia 'polo'
#   "scale": {"Hueso": (x, y, z)}   solo huesos sin hijos (faldon)
# El faldon (Coat_*) que la pose no define sigue a las piernas.

import math
import bpy
from mathutils import Quaternion, Vector, Matrix
from gf_util import U, Uq, euler
import gf_rig as R

FPS = 60
TAU = 2.0 * math.pi
COATS = ("Coat_FL", "Coat_FR", "Coat_BL", "Coat_BR")


def ik_two_bone(shoulder, target, pole, qparent, la=R.UPPER_ARM, lb=R.LOWER_ARM):
    """(q local del brazo, angulo X del antebrazo). Todo en Unity. El codo se dobla hacia 'pole'."""
    s, t = Vector(shoulder), Vector(target)
    d = t - s
    dist = min(max(d.length, abs(la - lb) + 1e-3), (la + lb) * 0.998)
    dn = d.normalized()
    p = Vector(pole)
    p = (p - dn * p.dot(dn)).normalized()
    ca = (la * la + dist * dist - lb * lb) / (2 * la * dist)
    a = math.acos(max(-1.0, min(1.0, ca)))
    u = dn * math.cos(a) + p * math.sin(a)
    f = (dn * dist - u * la)
    z = f - u * f.dot(u)
    z = z.normalized() if z.length > 1e-4 else (-p)
    y = -u
    x = y.cross(z).normalized()
    m = Matrix(((x.x, y.x, z.x), (x.y, y.y, z.y), (x.z, y.z, z.z)))
    ct = (dist * dist - la * la - lb * lb) / (2 * la * lb)
    bend = math.degrees(math.acos(max(-1.0, min(1.0, ct))))
    return qparent.inverted() @ m.to_quaternion(), -bend


class Poser:
    def __init__(self, arm):
        self.arm = arm
        self.order = [n for n, _, _ in R.BONES]

    def solve(self, pose):
        """dict hueso -> (q local Unity, offset local Unity, escala)."""
        q = {}
        for n in self.order:
            v = pose.get(n, (0.0, 0.0, 0.0))
            q[n] = v if isinstance(v, Quaternion) else euler(*v)
        hips = Vector(pose.get("hips", (0.0, R.HIP_Y, 0.0)))

        for tag, sx in (("L", -1), ("R", 1)):
            leg = pose.get("Leg_" + tag, (0, 0, 0))
            shin = pose.get("Shin_" + tag, (0, 0, 0))
            wind = pose.get("wind", 0.0)
            if "Coat_F" + tag not in pose:
                q["Coat_F" + tag] = euler(min(0.0, (leg[0] + 10.0) * 0.92), 0.0, 0.35 * leg[2])
            if "Coat_B" + tag not in pose:
                b = max(0.0, (leg[0] - 8.0) * 0.8, (shin[0] - 45.0) * 0.42 + leg[0] * 0.3)
                q["Coat_B" + tag] = euler(b + max(wind, 0.0), 0.0, 0.35 * leg[2])

        if pose.get("ground"):
            hips.y -= self.lowest(q, hips)

        hands = pose.get("hands")
        if hands:
            qt = q["Hips"] @ q["Torso"]
            for tag, (target, pole) in hands.items():
                sx = -1 if tag == "L" else 1
                sh = hips + qt @ Vector((sx * R.SHOULDER[0], R.SHOULDER[1] - R.HIP_Y, 0.0))
                qa, fx = ik_two_bone(sh, target, pole, qt)
                q["Arm_" + tag] = qa
                q["Forearm_" + tag] = euler(fx, 0, 0)

        out = {}
        sc = pose.get("scale", {})
        for n in self.order:
            off = (hips - Vector((0.0, R.HIP_Y, 0.0))) if n == "Hips" else Vector(pose.get("off", {}).get(n, (0, 0, 0)))
            out[n] = (q[n], off, sc.get(n, (1.0, 1.0, 1.0)))
        return out

    def lowest(self, q, hips):
        low = 1e9
        for tag, sx in (("L", -1), ("R", 1)):
            w = q["Hips"] @ q["Leg_" + tag]
            p = hips + q["Hips"] @ Vector((sx * R.LEG_X, 0, 0)) + w @ Vector((0, -R.THIGH, 0))
            w = w @ q["Shin_" + tag]
            p = p + w @ Vector((0, -R.SHIN, 0))
            w = w @ q["Foot_" + tag]
            for z in (-0.10, 0.06, 0.22):
                low = min(low, (p + w @ Vector((0, -R.ANKLE_Y, z))).y)
        return low


def _fcurves(action, arm):
    slot = action.slots.new(id_type='OBJECT', name=arm.name)
    layer = action.layers.new("Layer")
    strip = layer.strips.new(type='KEYFRAME')
    return strip.channelbag(slot, ensure=True).fcurves


def bake_actions(arm, poser):
    import gf_clips
    lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    if arm.animation_data is None:
        arm.animation_data_create()
    made = []
    for (name, length, fn, is_loop) in gf_clips.CLIPS:
        action = bpy.data.actions.new("Guardafaro_" + name)
        action.use_fake_user = True
        fcs = _fcurves(action, arm)
        n = int(round(length * FPS))
        series, prev = {}, {}
        for f in range(n + 1):
            t = 0.0 if (is_loop and f == n) else f / FPS
            for bname, (q, off, sc) in poser.solve(fn(t, poser)).items():
                bq = Uq(q)
                pq = prev.get(bname)
                if pq is not None and pq.dot(bq) < 0.0:
                    bq = -bq
                prev[bname] = bq
                ser = series.setdefault(bname, ([], [], []))
                ser[0].append((f, tuple(bq)))
                ser[1].append((f, tuple(U(off))))
                ser[2].append((f, tuple(sc)))
        for bname, (qs, ls, ss) in series.items():
            for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3), ("scale", ss, 3)):
                for idx in range(count):
                    fc = fcs.new('pose.bones["%s"].%s' % (bname, path), index=idx, group_name=bname)
                    fc.keyframe_points.add(len(data))
                    co = []
                    for (f, v) in data:
                        co += [float(f), float(v[idx])]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [lin] * len(data))
                    fc.update()
        action.use_frame_range = True
        action.frame_start = 0
        action.frame_end = n
        action.use_cyclic = is_loop
        made.append((action.name, n))
    return made
