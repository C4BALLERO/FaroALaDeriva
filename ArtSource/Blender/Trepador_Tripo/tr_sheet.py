# Faro a la Deriva - Trepador: hoja de revision de los clips (Workbench, rapido) desde TrepadorTripo.blend.
#   blender -b --factory-startup -P tr_sheet.py -- --out=<png> [--clips=Move,Attack] [--n=6] [--view=side|persp|top|front]
# Una fila por clip, n fotogramas repartidos por la toma. Suelo en z = 0 (linea).
import bpy, sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "TrepadorTripo.blend"))
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
clips = args.get("clips", "Idle,Move,Attack,Hit,Stunned,Die").split(",")
n = int(args.get("n", 6))
view = args.get("view", "side")
size = int(args.get("size", 300))
for o in sc.objects:
    if o.type == 'MESH' and o.name.endswith("LOD1"):
        o.hide_render = True
plane = bpy.data.meshes.new("G")
plane.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
g = bpy.data.objects.new("Ground", plane); sc.collection.objects.link(g)
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'OBJECT'
g.color = (0.25, 0.3, 0.35, 1.0)
for o in sc.objects:
    if o.type == 'MESH' and o != g:
        o.color = (0.85, 0.8, 0.7, 1.0)
sc.display.shading.show_shadows = False
sc.render.resolution_x = sc.render.resolution_y = size
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = float(args.get("scale", 1.9))
poses = {"side": ((5, 0, 0.35), (90, 0, 90)), "persp": ((2.2, -2.6, 1.9), (60, 0, 40)), "top": ((0, 0, 5), (0, 0, 0)),
         "front": ((0, -5, 0.35), (90, 0, 0)), "low": ((2.6, -2.2, 0.5), (84, 0, 50))}
cam.location, rot = poses[view]
cam.rotation_euler = tuple(math.radians(r) for r in rot)
tmp = os.path.join(os.path.dirname(args["out"]), "_tr_sheet_tmp.png")
rows = []
for c in clips:
    act = bpy.data.actions["Trepador_" + c]
    arm.animation_data.action = act
    if len(act.slots): arm.animation_data.action_slot = act.slots[0]
    f1 = act.frame_range[1]
    row = []
    for i in range(n):
        f = f1 * i / max(1, n - 1)
        sc.frame_set(int(f), subframe=f - int(f))
        sc.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(tmp)
        a = np.array(img.pixels[:]).reshape(size, size, 4)[::-1, :, :3]
        bpy.data.images.remove(img)
        row.append(a)
    rows.append(np.concatenate(row, axis=1))
sheet = np.concatenate(rows, axis=0)
H, W = sheet.shape[:2]
out = bpy.data.images.new("Sheet", W, H)
px = np.concatenate([sheet[::-1], np.ones((H, W, 1))], axis=2).ravel()
out.pixels[:] = px
out.filepath_raw = args["out"]; out.file_format = 'PNG'; out.save()
os.remove(tmp)
print("SHEET", args["out"], W, H)
