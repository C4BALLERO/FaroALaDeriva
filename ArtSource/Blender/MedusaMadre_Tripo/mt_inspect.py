# Faro a la Deriva - Medusa Madre (Tripo, RH-06): inspeccion del FBX rigado en Tripo (solo lectura, salida corta).
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P ArtSource/Blender/MedusaMadre_Tripo/mt_inspect.py
# Imprime objetos, limites, triangulos, huesos (cabeza/cola/padre, profundidad), caja de los vertices dominados por
# cada hueso y la accion de Tripo (amplitud por hueso).
import bpy, sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.abspath(os.path.join(HERE, "..", "..", "Tripo", "MedusaMadre_RH", "MedusaMadre_Tripo_March.fbx"))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
mesh = arm = None
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, "parent", o.parent.name if o.parent else None, "loc", tuple(round(v, 3) for v in o.location),
          "rot", tuple(round(math.degrees(v), 1) for v in o.rotation_euler), "scale", tuple(round(v, 4) for v in o.scale))
    if o.type == 'MESH':
        mesh = o
    if o.type == 'ARMATURE':
        arm = o
me = mesh.data
me.calc_loop_triangles()
co = np.empty(len(me.vertices) * 3, dtype=np.float64); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
M = np.array(mesh.matrix_world)
ws = co @ M[:3, :3].T + M[:3, 3]
print("tris", len(me.loop_triangles), "verts", len(me.vertices), "uvs", [u.name for u in me.uv_layers], "mats", [m.name for m in me.materials],
      "imgs", [(i.name, tuple(i.size)) for i in bpy.data.images])
print("bounds world", ws.min(axis=0).round(3), ws.max(axis=0).round(3))
mw = arm.matrix_world
n = len(me.vertices)
dom = np.full(n, -1); best = np.zeros(n); cnt = np.zeros(n, dtype=int)
for v in me.vertices:
    cnt[v.index] = len(v.groups)
    for g in v.groups:
        if g.weight > best[v.index]:
            best[v.index] = g.weight; dom[v.index] = g.group
gidx = {g.name: g.index for g in mesh.vertex_groups}
def depth(b):
    d = 0
    while b.parent:
        d += 1; b = b.parent
    return d
for b in arm.data.bones:
    h = mw @ b.head_local; t = mw @ b.tail_local
    gi = gidx.get(b.name, -2)
    s = ws[dom == gi]
    wb = ("n %4d %s..%s" % (len(s), s.min(axis=0).round(2), s.max(axis=0).round(2))) if len(s) else "n 0"
    print("B %-16s d%d par %-14s ch%d h %s t %s %s" % (b.name, depth(b), b.parent.name if b.parent else "-", len(b.children),
          np.round(np.array(h), 2), np.round(np.array(t), 2), wb))
print("sin peso", int((dom < 0).sum()), "max influencias", int(cnt.max()))
sc = bpy.context.scene
print("fps", sc.render.fps, sc.render.fps_base)
for a in bpy.data.actions:
    print("ACTION", a.name, tuple(a.frame_range))
if arm.animation_data and arm.animation_data.action:
    act = arm.animation_data.action
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    rots = {pb.name: [] for pb in arm.pose.bones}
    locs = {pb.name: [] for pb in arm.pose.bones}
    scl = {pb.name: [] for pb in arm.pose.bones}
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        for pb in arm.pose.bones:
            rots[pb.name].append(pb.matrix_basis.to_quaternion())
            locs[pb.name].append(pb.matrix_basis.to_translation())
            scl[pb.name].append(pb.matrix_basis.to_scale())
    for k in rots:
        q0 = rots[k][0]
        amp = max(math.degrees(q0.rotation_difference(q).angle) for q in rots[k])
        l = np.array([tuple(v) for v in locs[k]]); s = np.array([tuple(v) for v in scl[k]])
        if amp > 0.5 or np.ptp(l, axis=0).max() > 1e-4 or np.ptp(s, axis=0).max() > 1e-3:
            print("ANIM %-16s rot %.1f deg loc ptp %s scale ptp %s" % (k, amp, np.ptp(l, axis=0).round(4), np.ptp(s, axis=0).round(3)))
