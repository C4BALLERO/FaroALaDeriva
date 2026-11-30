# Faro a la Deriva - Guardafaro de Tripo: clips.
# Todos los clips se hornean en el armature reducido (22 huesos) a 60 fps, con claves en todos los huesos.
# - De Tripo (24 fps): Idle, Walk, Run (sin desplazamiento: se quita la deriva de la cadera), Attack (golpe de 'chop'
#   comprimido a 0,5 s con el impacto al 45 %), Hit ('hit_to_body_02') y Die ('defeat_03').
# - Del Guardafaro de Blender (Guardafaro.blend, rig Generic de 20 huesos): Jump, Fall, Swim, SwimIdle, Row, RowIdle,
#   Sit y Helm, retargeteados por rotaciones en espacio mundo con alineacion de reposo por hueso (los brazos del
#   Guardafaro de Blender cuelgan rectos y los de Tripo estan en A).
import bpy
from mathutils import Matrix, Quaternion, Vector
from gt_util import log, FPS, SRC_FPS, OLD_FPS

# (nombre, accion de Tripo, (f0, f1) o None, bucle, en el sitio)
TRIPO = [
    ("Idle", "idle", None, True, False),
    ("Walk", "walk", None, True, True),
    ("Run", "run", None, True, True),
    ("Hit", "hit_to_body_02", None, False, False),
    ("Die", "defeat_03", None, False, False),
]
# Golpe: tramo de 'chop' (fotogramas de Tripo) -> tiempos del clip (s). Impacto 0,225 s = 45 % de 0,5 s
# "old": golpe del Guardafaro de Blender (una mano, pensado para Hand_R_Socket: herramienta horizontal en el impacto).
# "chop": golpe de Tripo a dos manos; en el impacto deja el mango vertical en la mano derecha (no sirve con el socket).
ATTACK_FROM = "old"
ATTACK_SRC = "chop"
ATTACK_MAP = [(29.0, 0.0), (45.0, 0.16), (53.0, 0.225), (58.0, 0.30), (82.0, 0.5)]
ATTACK_LEN = 0.5
OLD = [("Attack", False), ("Jump", False), ("Fall", True), ("Swim", True), ("SwimIdle", True), ("Row", True), ("RowIdle", True),
       ("Sit", True), ("Helm", True)]


def _fcurves(action, arm):
    slot = action.slots.new(id_type='OBJECT', name=arm.name)
    layer = action.layers.new("Layer")
    strip = layer.strips.new(type='KEYFRAME')
    return strip.channelbag(slot, ensure=True).fcurves


def _set_action(obj, act):
    if obj.animation_data is None:
        obj.animation_data_create()
    obj.animation_data.action = act
    if act is not None and len(act.slots) > 0:
        obj.animation_data.action_slot = act.slots[0]


def _frame(sc, f):
    fi = int(f // 1)
    sc.frame_set(fi, subframe=float(f - fi))


def find_action(name):
    for a in bpy.data.actions:
        if a.name.split("|")[-1].split(".")[0] == name:
            return a
    raise KeyError(name)


class Baker:
    def __init__(self, arm):
        self.arm = arm
        self.lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
        self.rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
        self.parent = {b.name: (b.parent.name if b.parent else None) for b in arm.data.bones}
        self.order = [b.name for b in arm.data.bones]   # padres antes que hijos
        self.made = []

    def basis_from_world(self, mats):
        """mats: nombre -> matriz 4x4 en espacio armature (pose). Devuelve basis (q, loc) por hueso."""
        out = {}
        for n in self.order:
            M = mats[n]
            p = self.parent[n]
            if p is None:
                B = self.rest[n].inverted() @ M
                out[n] = (B.to_quaternion(), B.translation.copy())
            else:
                rel = self.rest[p].inverted() @ self.rest[n]
                R = rel.to_3x3().transposed() @ mats[p].to_3x3().transposed() @ M.to_3x3()
                out[n] = (R.to_quaternion(), Vector())
        return out

    def bake(self, name, length, sample, loop):
        """sample(t) -> dict hueso -> (q, loc) en basis. length en s."""
        act = bpy.data.actions.new("Guardafaro_" + name)
        act.use_fake_user = True
        fcs = _fcurves(act, self.arm)
        n = max(1, int(round(length * FPS)))
        series, prev = {}, {}
        for f in range(n + 1):
            t = 0.0 if (loop and f == n) else min(length, f / FPS)
            for bn, (q, loc) in sample(t).items():
                q = q.normalized()
                pq = prev.get(bn)
                if pq is not None and pq.dot(q) < 0.0:
                    q = -q
                prev[bn] = q
                s = series.setdefault(bn, ([], []))
                s[0].append((f, tuple(q)))
                s[1].append((f, tuple(loc)))
        for bn, (qs, ls) in series.items():
            for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3)):
                for i in range(count):
                    fc = fcs.new('pose.bones["%s"].%s' % (bn, path), index=i, group_name=bn)
                    fc.keyframe_points.add(len(data))
                    co = []
                    for (fr, v) in data:
                        co += [float(fr), float(v[i])]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [self.lin] * len(data))
                    fc.update()
            for i in range(3):
                fc = fcs.new('pose.bones["%s"].scale' % bn, index=i, group_name=bn)
                fc.keyframe_points.add(2)
                fc.keyframe_points.foreach_set("co", [0.0, 1.0, float(n), 1.0])
                fc.update()
        act.use_frame_range = True
        act.frame_start = 0
        act.frame_end = n
        act.use_cyclic = loop
        self.made.append((act.name, n, loop))
        return act


# ---------------- Tripo ----------------
def bake_tripo(baker, src):
    """src: copia del armature original de Tripo (mismo reposo en los huesos que quedan)."""
    sc = bpy.context.scene
    keep = baker.order
    rest_h = src.data.bones["Hips"].matrix_local
    speeds = {}

    def sampler(act, f0, warp, inplace, d0, d1, L):
        def s(t):
            f = warp(t)
            _frame(sc, f)
            out = {}
            for n in keep:
                pb = src.pose.bones[n]
                if n == "Hips":
                    M = pb.matrix.copy()
                    if inplace:
                        k = (f - f0) / max(1e-6, (d1[2] - f0))
                        # deriva lineal de la cadera y desfase inicial respecto al reposo (el clip run empieza adelantado)
                        rx, ry = rest_h.translation.x, rest_h.translation.y
                        drift = d0[0] + (d1[0] - d0[0]) * k - rx, d0[1] + (d1[1] - d0[1]) * k - ry
                        M.translation.x -= drift[0]
                        M.translation.y -= drift[1]
                    B = rest_h.inverted() @ M
                    out[n] = (B.to_quaternion(), B.translation.copy())
                else:
                    out[n] = (pb.matrix_basis.to_quaternion(), pb.matrix_basis.translation.copy())
            return out
        return s

    for (name, aname, rng, loop, inplace) in TRIPO:
        act = find_action(aname)
        _set_action(src, act)
        f0, f1 = (rng if rng else act.frame_range)
        L = (f1 - f0) / SRC_FPS
        _frame(sc, f0); h0 = src.pose.bones["Hips"].head.copy()
        _frame(sc, f1); h1 = src.pose.bones["Hips"].head.copy()
        d0, d1 = (h0.x, h0.y), (h1.x, h1.y, f1)
        speeds[name] = (h1.xy - h0.xy).length / L     # unidades de Tripo por segundo
        baker.bake(name, L, sampler(act, f0, (lambda t, f0=f0: f0 + t * SRC_FPS), inplace, d0, d1, L), loop)
        log("clip %s <- Tripo '%s' %.2f s%s" % (name, aname, L, " (en el sitio, %.2f u/s)" % speeds[name] if inplace else ""))

    if ATTACK_FROM != "chop":
        _set_action(src, None)
        return speeds
    act = find_action(ATTACK_SRC)
    _set_action(src, act)

    def warp(t):
        for (fa, ta), (fb, tb) in zip(ATTACK_MAP, ATTACK_MAP[1:]):
            if t <= tb:
                return fa + (fb - fa) * (t - ta) / (tb - ta)
        return ATTACK_MAP[-1][0]
    baker.bake("Attack", ATTACK_LEN, sampler(act, 0, warp, False, (0, 0), (0, 0, 1), ATTACK_LEN), False)
    log("clip Attack <- Tripo '%s' fotogramas %d-%d comprimidos a %.2f s (impacto %.3f s)" %
        (ATTACK_SRC, ATTACK_MAP[0][0], ATTACK_MAP[-1][0], ATTACK_LEN, ATTACK_MAP[2][1]))
    _set_action(src, None)
    return speeds


# ---------------- Guardafaro de Blender ----------------
def _frame3(d, ref):
    y = d.normalized()
    x = (ref - y * ref.dot(y)).normalized()
    z = x.cross(y)
    m = Matrix((x, y, z)).transposed()   # columnas x, y, z
    return m


def load_old(path):
    with bpy.data.libraries.load(path, link=False) as (src, dst):
        dst.objects = ["Model"]
        dst.actions = [a for a in src.actions if a.startswith("Guardafaro_")]
    old = dst.objects[0]
    old.name = "OldRig"
    bpy.context.scene.collection.objects.link(old)
    bpy.context.view_layer.update()
    for a in dst.actions:
        a.name = "Old_" + a.name
    return old


def bake_old(baker, old, tgt, socket=None):
    """Retarget de los clips del Guardafaro de Blender al armature de Tripo (tgt, en reposo)."""
    sc = bpy.context.scene
    W = old.matrix_world
    ob = old.data.bones

    def J(n):
        return W @ ob[n].head_local

    fwd = Vector((0, -1, 0)); up = Vector((0, 0, 1))
    tb = tgt.data.bones

    def T(n):
        return tb[n].head_local

    def horiz(v):
        v = Vector((v.x, v.y, 0.0))
        return v.normalized()

    # Marcos anatomicos de reposo (direccion del hueso + referencia) en los dos rigs
    pairs = {}
    for s, o in (("Left", "L"), ("Right", "R")):
        pairs[s + "_UpperArm"] = ("Arm_" + o, _frame3(J("Forearm_" + o) - J("Arm_" + o), fwd), _frame3(T(s + "_LowerArm") - T(s + "_UpperArm"), fwd))
        pairs[s + "_LowerArm"] = ("Forearm_" + o, _frame3(J("Hand_" + o) - J("Forearm_" + o), fwd), _frame3(T(s + "_Hand") - T(s + "_LowerArm"), fwd))
        hand_new = tb[s + "_Hand"].tail_local - tb[s + "_Hand"].head_local
        pairs[s + "_Hand"] = ("Hand_" + o, _frame3(J("Hand_" + o) - J("Forearm_" + o), fwd), _frame3(hand_new, fwd))
        pairs[s + "_UpperLeg"] = ("Leg_" + o, _frame3(J("Shin_" + o) - J("Leg_" + o), fwd), _frame3(T(s + "_LowerLeg") - T(s + "_UpperLeg"), fwd))
        pairs[s + "_LowerLeg"] = ("Shin_" + o, _frame3(J("Foot_" + o) - J("Shin_" + o), fwd), _frame3(T(s + "_Foot") - T(s + "_LowerLeg"), fwd))
        pairs[s + "_Foot"] = ("Foot_" + o, _frame3(fwd, up), _frame3(horiz(T(s + "_Toes") - T(s + "_Foot")), up))
    A = {n: (fo @ fn.transposed()) for n, (_, fo, fn) in pairs.items()}
    if socket is not None:
        # Mano derecha: se alinea el mango del puno (Hand_R_Socket, eje +Z) con el Hand_R_Socket del Guardafaro de Blender
        # (Euler 30, 0, 0 en Unity: adelante y 30 grados hacia abajo con la mano colgando). Asi el golpe retargeteado deja
        # la herramienta horizontal en el impacto, como antes; la muneca se dobla lo que haga falta.
        def F(fwd, upv):
            z = fwd.normalized(); y = (upv - z * upv.dot(z)).normalized(); x = y.cross(z)
            return Matrix((x, y, z)).transposed()
        old_fwd = Vector((0.0, -0.8660254, -0.5)); old_up = Vector((0.0, -0.5, 0.8660254))
        A["Right_Hand"] = F(old_fwd, old_up) @ F(socket[0], socket[1]).transposed()

    rest_old = {b.name: (W @ b.matrix_local).to_3x3() for b in ob}
    rest_new = {b.name: b.matrix_local.copy() for b in tb}
    k = T("Hips").z / J("Hips").z       # escala de la cadera
    log("retarget: cadera Tripo %.3f / Blender %.3f -> k = %.3f" % (T("Hips").z, J("Hips").z, k))

    def sampler(act):
        def s(t):
            _frame(sc, t * OLD_FPS)
            D = {}
            for b in old.pose.bones:
                D[b.name] = (W @ b.matrix).to_3x3() @ rest_old[b.name].transposed()

            def q(m):
                return m.to_quaternion()

            def frac(a, b, x):   # a * (a^-1 b)^x
                rel = q(a.transposed() @ b)
                return a @ Quaternion().slerp(rel, x).to_matrix()

            hips = D["Hips"]; torso = D["Torso"]; head = D["Head"]
            ND = {
                "Hips": hips,
                "Spine": frac(hips, torso, 1.0 / 3.0),
                "Chest": frac(hips, torso, 2.0 / 3.0),
                "UpperChest": torso,
                "Left_Shoulder": torso, "Right_Shoulder": torso,
                "Neck": frac(torso, head, 0.5),
                "Head": head,
            }
            for n, (on, _, _) in pairs.items():
                ND[n] = D[on] @ A[n]
            ND["Left_Toes"] = ND["Left_Foot"]
            ND["Right_Toes"] = ND["Right_Foot"]
            mats = {}
            for n in baker.order:
                R = ND[n] @ rest_new[n].to_3x3()
                M = R.to_4x4()
                if n == "Hips":
                    p = W @ old.pose.bones["Hips"].head
                    M.translation = T("Hips") + (p - J("Hips")) * k
                mats[n] = M
            return baker.basis_from_world(mats)
        return s

    for (name, loop) in OLD:
        if name == "Attack" and ATTACK_FROM == "chop":
            continue
        act = bpy.data.actions["Old_Guardafaro_" + name]
        _set_action(old, act)
        L = (act.frame_range[1] - act.frame_range[0]) / OLD_FPS
        baker.bake(name, L, sampler(act), loop)
        log("clip %s <- Guardafaro de Blender %.2f s (retarget)" % (name, L))
    _set_action(old, None)
