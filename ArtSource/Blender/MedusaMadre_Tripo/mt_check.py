# Faro a la Deriva - Medusa Madre (Tripo, RH-06): medidas de los clips desde MedusaMadreTripo.blend (LOD0 deformado).
#   blender -b --factory-startup -P mt_check.py -- [--clips=Attack,Idle] [--step=2]
# Por clip: vertices dentro de la torre (radio 2,6) y sobre la cubierta (radio 6,5, por debajo de 2,2 m) fuera de la
# ventana del golpe; en Attack, distancia de la articulacion del golpe a SlamTarget entre 1,0 y 2,4 s; alturas.
import bpy, sys, os, json
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
meta = json.load(open(os.path.join(HERE, "medusa_madre_tripo.json"), encoding="utf-8"))
bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "MedusaMadreTripo.blend"))
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
lod0 = next(o for o in sc.objects if o.type == 'MESH' and o.name.endswith("LOD0"))
fps = sc.render.fps
FARO = np.array([0.0, -13.5])          # Blender xy del centro del faro
DECK_Z, DECK_R, TOWER_R = 1.2, 6.5, 2.6
step = int(args.get("step", 2))
names = args.get("clips", ",".join(meta["clips"].keys()) if isinstance(meta["clips"], dict) else
                 ",".join(c["name"] if isinstance(c, dict) else c for c in meta["clips"])).split(",")


def unity_to_blender(u):
    return np.array([-u[0], -u[2], u[1]])


def world_verts():
    dg = bpy.context.evaluated_depsgraph_get()
    ev = lod0.evaluated_get(dg)
    me = ev.to_mesh()
    co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co)
    ev.to_mesh_clear()
    co = co.reshape(-1, 3)
    M = np.array(lod0.matrix_world)
    return co @ M[:3, :3].T + M[:3, 3]


slam = meta["slam"]
for c in names:
    c = c.replace("MedusaMadre_", "")
    act = bpy.data.actions.get("MedusaMadre_" + c)
    if act is None:
        continue
    arm.animation_data.action = act
    if len(act.slots): arm.animation_data.action_slot = act.slots[0]
    f1 = int(act.frame_range[1])
    worst_t = (99.0, 0); worst_d = (99.0, 0, 0); zmin = 99.0; zmax = -99.0; slam_err = 0.0; deck_hits = []
    for f in range(0, f1 + 1, step):
        sc.frame_set(f)
        t = f / fps
        v = world_verts()
        r = np.linalg.norm(v[:, :2] - FARO, axis=1)
        zmin = min(zmin, v[:, 2].min()); zmax = max(zmax, v[:, 2].max())
        tw = (r - TOWER_R).min()
        if tw < worst_t[0]:
            worst_t = (tw, t)
        in_win = c == "Attack" and 0.95 <= t <= 2.45
        on = (r < DECK_R) & (v[:, 2] < DECK_Z + 1.0)
        if on.any() and not in_win:
            deck_hits.append((round(t, 2), int(on.sum()), round(float(v[on, 2].min()), 2)))
        if c == "Attack" and 1.0 <= t <= 2.4:
            for side, d in slam.items():
                pb = arm.pose.bones[d["bone"]] if d["bone"] in arm.pose.bones else None
                if pb is None:
                    continue
                p = np.array(arm.matrix_world @ pb.head)
                tgt = unity_to_blender([-2.05 if side == "L" else 2.05, 1.2, 8.76])
                slam_err = max(slam_err, float(np.linalg.norm(p - tgt)))
    print("CHECK %-12s torre min %.2f m (t %.2f)  z %.2f..%.2f  cubierta fuera de ventana: %s%s" % (
        c, worst_t[0], worst_t[1], zmin, zmax, deck_hits[:6] if deck_hits else "no",
        ("  golpe: error max %.2f m" % slam_err) if c == "Attack" else ""))
