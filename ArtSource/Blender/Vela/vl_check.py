# Faro a la Deriva - Vela (Blender). Prueba de cruces: en cada clip mira si algun vertice de los ojos, la boca, las
# antenas, las alas o las motas que esta FUERA del cuerpo en reposo se mete DENTRO de la gota del LOD0 deformado.
# Se ignoran los vertices que en reposo estan a menos de MARGIN de la piel: el borde hundido de ojos y boca, y las
# raices de alas y antenas (entran en el cuerpo a proposito y al girar se hunden un poco mas sin que se vea).
# "Dentro" = detras de la cara mas cercana del cuerpo (BVH, normal hacia fuera) mas de TOL metros.

import bpy
from mathutils.bvhtree import BVHTree

TOL = 0.002
BODY = ("cuerpo",)
PARTS = ("ojos", "boca", "antenas", "alas", "motas")
MARGIN = {"ojos": 0.0002, "boca": 0.0002, "antenas": 0.003, "alas": 0.003, "motas": 0.0}


def _eval(obj, body_polys):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    co = [v.co.copy() for v in me.vertices]
    polys = [tuple(me.polygons[i].vertices) for i in body_polys]
    ev.to_mesh_clear()
    return co, BVHTree.FromPolygons(co, polys)


def _depth(bvh, p):
    loc, nrm, _, _ = bvh.find_nearest(p)
    if loc is None:
        return 0.0
    return -(p - loc).dot(nrm)


def run(arm, obj, mb, ranges, samples=12):
    body = [i for i, t in enumerate(mb.tags) if t in BODY]
    scene = bpy.context.scene
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()
    co, bvh = _eval(obj, body)
    test = {k: [i for i in range(*ranges[k]) if _depth(bvh, co[i]) <= -MARGIN[k]] for k in PARTS if ranges[k][1] > ranges[k][0]}
    lines, worst = [], 0.0
    for act in [a for a in bpy.data.actions if a.name.startswith("Vela_")]:
        arm.animation_data.action = act
        arm.animation_data.action_slot = act.slots[0]
        f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
        res = {k: (0.0, 0, "") for k in test}
        for s in range(samples):
            f = f0 + (f1 - f0) * s / max(1, samples - 1)
            scene.frame_set(int(f), subframe=f - int(f))
            co, bvh = _eval(obj, body)
            for k, idx in test.items():
                d, fr, who = res[k]
                for i in idx:
                    dd = _depth(bvh, co[i])
                    if dd > d:
                        v = mb.verts[i]
                        d, fr, who = dd, int(f), "(%.3f, %.3f, %.3f)" % v
                res[k] = (d, fr, who)
        lines.append("%s: %s" % (act.name.replace("Vela_", ""),
                                 ", ".join("%s %.1f mm (f%d %s)" % (k, d * 1000, fr, who) if d > 0 else k + " 0"
                                           for k, (d, fr, who) in res.items())))
        worst = max([worst] + [d for d, _, _ in res.values()])
    arm.animation_data.action = None
    return lines, worst
