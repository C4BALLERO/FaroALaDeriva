# Faro a la Deriva - Chispa Gris (perro de Tripo): esqueleto cuadrupedo Generic de 20 huesos y pesos.
#   Hips (raiz) > Spine > Chest > Neck > Head > Jaw;  Hips > Tail1 > Tail2
#   Chest > Front_{L,R}_Upper > _Lower > _Paw;  Hips > Hind_{L,R}_Thigh > _Shin > _Foot
# Medidas en metros sobre la malla ya enderezada y escalada (cg_mesh.prepare): el perro mira a -Y, Z arriba,
# su izquierda es +X. Las patas de Tripo no estan pareadas (la delantera y la trasera izquierdas van ~5 cm por detras):
# cada hueso de pata va por el centro de su pata, medido en la malla.
# Pesos: automaticos (calor) y limpieza: sin pesos cruzados entre lados ni entre patas delanteras y traseras, mandibula
# solo bajo la linea de la boca, 4 huesos por vertice, normalizados; los vertices sin pesos copian los del vecino mas
# cercano con pesos.
# Rubber Hose (RH-06): arc_legs suaviza los pesos dentro de cada pata para que se doblen en arco.
import numpy as np
import bpy
from mathutils import Vector
from mathutils.kdtree import KDTree
from cg_util import log, set_active


def _leg_center(v, side, front, z, dz=0.008):
    s = v[(np.abs(v[:, 2] - z) < dz) & (np.sign(v[:, 0]) == (1 if side == "L" else -1)) & ((v[:, 1] < 0) == front)]
    return s.mean(axis=0), s


def landmarks(high):
    """Articulaciones medidas en la malla (enderezada y escalada)."""
    v = np.empty(len(high.data.vertices) * 3, dtype=np.float32)
    high.data.vertices.foreach_get("co", v)
    v = v.reshape(-1, 3)
    lm = {"legs": {}}
    for side in ("L", "R"):
        # delantera: hombro, codo, muneca, punta de los dedos
        c28, _ = _leg_center(v, side, True, 0.28)
        c16, _ = _leg_center(v, side, True, 0.16)
        c05, _ = _leg_center(v, side, True, 0.05)
        c01, s01 = _leg_center(v, side, True, 0.012)
        x = float(np.mean([c16[0], c05[0], c01[0]]))
        lm["legs"]["Front_" + side] = [
            Vector((x * 0.9, c28[1], 0.30)),
            Vector((x, c16[1] + 0.015, 0.18)),
            Vector((x, c05[1], 0.05)),
            Vector((x, float(s01[:, 1].min()) + 0.012, 0.008)),
        ]
        # trasera: cadera, rodilla (adelante), corvejon (atras), punta de los dedos
        h12, _ = _leg_center(v, side, False, 0.12)
        h16, _ = _leg_center(v, side, False, 0.16)
        h01, t01 = _leg_center(v, side, False, 0.012)
        x = float(np.mean([h16[0], h12[0], h01[0]]))
        hock = Vector((x, h12[1], 0.10))
        lm["legs"]["Hind_" + side] = [
            Vector((x * 0.9, 0.19, 0.31)),
            Vector((x, hock.y - 0.075, 0.20)),
            hock,
            Vector((x, float(t01[:, 1].min()) + 0.012, 0.008)),
        ]
    lm["spine"] = [Vector((0, 0.24, 0.36)), Vector((0, 0.08, 0.38)), Vector((0, -0.06, 0.39)), Vector((0, -0.17, 0.41))]
    lm["neck"] = [Vector((0, -0.17, 0.42)), Vector((0, -0.24, 0.49))]
    lm["head"] = [Vector((0, -0.24, 0.49)), Vector((0, -0.34, 0.43))]
    lm["jaw"] = [Vector((0, -0.245, 0.42)), Vector((0, -0.325, 0.392))]
    lm["tail0"] = Vector((0, 0.275, 0.425))
    lm["tail1"] = Vector((0, 0.345, 0.465))
    lm["ear_z"] = 0.57
    lm["neck_y"] = -0.18
    lm["mouth_z"] = 0.402      # linea de la boca: por debajo, mandibula
    for k, pts in lm["legs"].items():
        log("pata %s: %s" % (k, " | ".join("(%.3f, %.3f, %.3f)" % tuple(p) for p in pts)))
    return lm


LEG_BONES = {"Front": ("Upper", "Lower", "Paw"), "Hind": ("Thigh", "Shin", "Foot")}


def leg_bone_names(leg):
    kind, side = leg.split("_")
    return [leg + "_" + n for n in LEG_BONES[kind]]


def build_armature(lm):
    arm_data = bpy.data.armatures.new("Model")
    arm = bpy.data.objects.new("Model", arm_data)
    bpy.context.scene.collection.objects.link(arm)
    set_active(arm)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = arm_data.edit_bones

    def bone(name, h, t, parent=None, connect=False):
        b = eb.new(name)
        b.head = h; b.tail = t; b.roll = 0.0
        if parent:
            b.parent = eb[parent]
            b.use_connect = connect
        return b

    sp = lm["spine"]
    bone("Hips", sp[0], sp[1])
    bone("Spine", sp[1], sp[2], "Hips", True)
    bone("Chest", sp[2], sp[3], "Spine", True)
    bone("Neck", lm["neck"][0], lm["neck"][1], "Chest")
    bone("Head", lm["head"][0], lm["head"][1], "Neck", True)
    bone("Jaw", lm["jaw"][0], lm["jaw"][1], "Head")
    t0, t1 = lm["tail0"], lm["tail1"]
    bone("Tail1", t0, (t0 + t1) * 0.5, "Hips")
    bone("Tail2", (t0 + t1) * 0.5, t1, "Tail1", True)
    for leg, pts in lm["legs"].items():
        names = leg_bone_names(leg)
        parent = "Chest" if leg.startswith("Front") else "Hips"
        bone(names[0], pts[0], pts[1], parent)
        bone(names[1], pts[1], pts[2], names[0], True)
        bone(names[2], pts[2], pts[3], names[1], True)
    bpy.ops.object.mode_set(mode='OBJECT')
    for pb in arm.pose.bones:
        pb.rotation_mode = 'QUATERNION'
    log("esqueleto: %d huesos (%s)" % (len(arm_data.bones), ", ".join(b.name for b in arm_data.bones)))
    return arm


def _bone_side(name):
    if "_L_" in name:
        return 1
    if "_R_" in name:
        return -1
    return 0


def skin(arm, body, lm):
    """Pesos automaticos + limpieza. Devuelve el numero de vertices que heredaron pesos de un vecino."""
    set_active(body)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    me = body.data
    groups = {g.index: g.name for g in body.vertex_groups}
    for b in arm.data.bones:
        if body.vertex_groups.get(b.name) is None:
            body.vertex_groups.new(name=b.name)
    vg = {g.name: g for g in body.vertex_groups}
    co = np.array([tuple(v.co) for v in me.vertices])

    # pesos actuales -> diccionario por vertice
    W = []
    for v in me.vertices:
        W.append({groups[g.group]: g.weight for g in v.groups if g.weight > 1e-4 and g.group in groups})

    front_y = max(p[0].y for k, p in lm["legs"].items() if k.startswith("Front"))
    hind_y = min(p[0].y for k, p in lm["legs"].items() if k.startswith("Hind"))
    mid_y = 0.5 * (front_y + hind_y)
    for i, w in enumerate(W):
        x, y, z = co[i]
        for name in list(w):
            s = _bone_side(name)
            # lado contrario (con 1,5 cm de margen en el centro)
            if s != 0 and s * x < -0.015:
                del w[name]; continue
            # patas delanteras en la grupa / traseras en el pecho
            if name.startswith("Front") and y > mid_y:
                del w[name]; continue
            if name.startswith("Hind") and y < mid_y:
                del w[name]; continue
            # patas: nada por encima del lomo bajo
            if (name.startswith("Front") or name.startswith("Hind")) and z > 0.36:
                del w[name]; continue
            # mandibula: solo bajo la linea de la boca y por delante del cuello
            if name == "Jaw" and (z > lm["mouth_z"] or y > -0.235):
                w["Head"] = w.get("Head", 0.0) + w.pop(name); continue
            # cola: solo detras de la grupa
            if name.startswith("Tail") and y < lm["tail0"].y - 0.03:
                del w[name]; continue
        # 4 huesos como mucho, normalizado
        items = sorted(w.items(), key=lambda kv: -kv[1])[:4]
        tot = sum(x for _, x in items)
        W[i] = {k: x / tot for k, x in items if x / tot > 0.01} if tot > 1e-6 else {}

    # vertices sin pesos: los del vecino mas cercano con pesos
    kd = KDTree(len(co))
    n_ok = 0
    for i, w in enumerate(W):
        if w:
            kd.insert(Vector(co[i]), i); n_ok += 1
    kd.balance()
    fixed = 0
    for i, w in enumerate(W):
        if not w:
            _, j, _ = kd.find(Vector(co[i]))
            W[i] = dict(W[j]); fixed += 1
    # renormaliza despues de quitar los menores de 1 %
    for i, w in enumerate(W):
        tot = sum(w.values())
        W[i] = {k: x / tot for k, x in w.items()}

    # suavizado ligero (media con las vecinas por arista, 2 pasadas) y otra vez 4 huesos y normalizado
    nb = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        nb[a].append(b); nb[b].append(a)
    for _ in range(2):
        out = []
        for i, w in enumerate(W):
            if not nb[i]:
                out.append(w); continue
            acc = {k: 0.6 * x for k, x in w.items()}
            f = 0.4 / len(nb[i])
            for j in nb[i]:
                for k, x in W[j].items():
                    acc[k] = acc.get(k, 0.0) + f * x
            out.append(acc)
        W = out
    for i, w in enumerate(W):
        items = sorted(w.items(), key=lambda kv: -kv[1])[:4]
        items = [(k, x) for k, x in items if x > 0.01] or items[:1]
        tot = sum(x for _, x in items)
        W[i] = {k: x / tot for k, x in items}
    W = arc_legs(W, nb)
    for g in body.vertex_groups:
        g.remove(range(len(me.vertices)))
    for i, w in enumerate(W):
        for name, x in w.items():
            vg[name].add([i], x, 'REPLACE')
    # quita los grupos vacios no: Unity necesita los mismos huesos en las dos LOD (se queda con todos)
    unweighted = sum(1 for v in me.vertices if not v.groups)
    per_bone = {g.name: 0 for g in body.vertex_groups}
    for v in me.vertices:
        for g in v.groups:
            per_bone[body.vertex_groups[g.group].name] += 1
    log("pesos %s: %d vertices, %d sin pesos de origen (copiados del vecino), %d sin pesos al final; por hueso: %s" %
        (body.name, len(me.vertices), fixed, unweighted, ", ".join("%s %d" % kv for kv in per_bone.items())))
    return fixed


LEG_ARC_PASSES = 5      # Rubber Hose (RH-06): pasadas de suavizado solo dentro de cada pata


def arc_legs(W, nb):
    """Rubber Hose (RH-06): patas en arco. Suaviza los pesos solo entre los huesos de una misma pata (vertices cuyo
    peso es todo de esa pata), asi codo, rodilla y corvejon se doblan en una curva larga en vez de un pico.
    No mezcla patas entre si ni con el tronco (la union pata-tronco queda como estaba)."""
    def leg_of(w):
        legs = {k.rsplit("_", 1)[0] for k in w if k.startswith(("Front_", "Hind_"))}
        if len(legs) != 1 or any(not k.startswith(("Front_", "Hind_")) for k in w):
            return None
        return legs.pop()
    for _ in range(LEG_ARC_PASSES):
        out = []
        for i, w in enumerate(W):
            leg = leg_of(w)
            mates = [j for j in nb[i] if leg is not None and leg_of(W[j]) == leg]
            if not mates:
                out.append(w); continue
            acc = {k: 0.5 * x for k, x in w.items()}
            f = 0.5 / len(mates)
            for j in mates:
                for k, x in W[j].items():
                    acc[k] = acc.get(k, 0.0) + f * x
            items = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
            tot = sum(x for _, x in items)
            out.append({k: x / tot for k, x in items})
        W = out
    return W


def eye_weights(eye):
    g = eye.vertex_groups.new(name="Head")
    g.add(list(range(len(eye.data.vertices))), 1.0, 'REPLACE')
