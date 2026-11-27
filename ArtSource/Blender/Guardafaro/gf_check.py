# Faro a la Deriva - Guardafaro (Blender). Prueba de cruces: en cada clip mira si algun vertice de la bufanda,
# o el morral (con la llave) queda dentro del cuerpo (abrigo sin forro, cabeza, brazos y piernas) del LOD0 deformado.
# "Dentro" = detras de la cara mas cercana del cuerpo (BVH, normal hacia fuera) mas de TOL metros.

import bpy
from mathutils.bvhtree import BVHTree

TOL = 0.005
BODY = ("abrigo", "cabeza", "brazo_L", "brazo_R", "pierna_L", "pierna_R")
ACCESSORIES = ("bufanda", "morral")


def run(arm, obj, mb, ranges, samples=10):
    body = [i for i, t in enumerate(mb.tags) if t in BODY]
    acc = {k: range(*ranges[k]) for k in ACCESSORIES if ranges[k][1] > ranges[k][0]}
    scene = bpy.context.scene
    lines, worst = [], 0.0
    for act in [a for a in bpy.data.actions if a.name.startswith("Guardafaro_")]:
        arm.animation_data.action = act
        arm.animation_data.action_slot = act.slots[0]
        f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
        res = {k: (0.0, 0, "") for k in acc}
        for s in range(samples):
            f = f0 + (f1 - f0) * s / max(1, samples - 1)
            scene.frame_set(int(f), subframe=f - int(f))
            dg = bpy.context.evaluated_depsgraph_get()
            ev = obj.evaluated_get(dg)
            me = ev.to_mesh()
            co = [v.co.copy() for v in me.vertices]
            polys = [tuple(me.polygons[i].vertices) for i in body]
            ev.to_mesh_clear()
            bvh = BVHTree.FromPolygons(co, polys)
            for k, idx in acc.items():
                d, fr, who = res[k]
                for i in idx:
                    loc, nrm, pi, _ = bvh.find_nearest(co[i])
                    if loc is None:
                        continue
                    depth = -(co[i] - loc).dot(nrm)
                    if depth > d:
                        v = mb.verts[i]
                        d, fr, who = depth, int(f), "%s en (%.2f, %.2f, %.2f)" % (mb.tags[body[pi]], v[0], v[1], v[2])
                res[k] = (d, fr, who)
        txt = ", ".join("%s %.1f mm (f%d %s)" % (k, d * 1000, fr, who) for k, (d, fr, who) in res.items())
        lines.append("%s: %s" % (act.name.replace("Guardafaro_", ""), txt))
        worst = max([worst] + [d for d, _, _ in res.values()])
    arm.animation_data.action = None
    return lines, worst
