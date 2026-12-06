# Faro a la Deriva - Medusa Madre (Tripo, RH-06): hoja de revision de los clips (Workbench, rapido) desde
# MedusaMadreTripo.blend, con la cubierta del faro (disco a 1,2 m, radio 6,5) y la torre (radio 2,6) para ver el golpe.
#   blender -b --factory-startup -P mt_sheet.py -- --out=<png> [--clips=Idle,Attack] [--n=6] [--view=side|persp|front|top|deck]
#                                                  [--times=0.8,1.0,2.4] [--vcol=1] [--nofaro=1] [--size=300] [--scale=26]
# Una fila por clip; --times fija los segundos (si no, n fotogramas repartidos por la toma).
import bpy, sys, os, math
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "MedusaMadreTripo.blend"))
sc = bpy.context.scene
arm = next(o for o in sc.objects if o.type == 'ARMATURE')
clips = args.get("clips", "Idle,Move,Attack,PhaseChange,Fase2").split(",")
n = int(args.get("n", 6))
view = args.get("view", "side")
size = int(args.get("size", 300))
times = [float(x) for x in args["times"].split(",")] if "times" in args else None
for o in sc.objects:
    if o.type == 'MESH' and o.name.endswith("LOD1"):
        o.hide_render = True
# cubierta y torre (faro en Unity (0; 13,5) = Blender (0; -13,5))
bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=6.5, depth=0.2, location=(0, -13.5, 1.1))
deck = bpy.context.object
bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=2.6, depth=14.0, location=(0, -13.5, 8.2))
tower = bpy.context.object
if view in ("front", "deck") or "nofaro" in args:
    tower.hide_render = True                       # de frente (o desde la cubierta) la torre tapa la medusa
if "nofaro" in args:
    deck.hide_render = True
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'VERTEX' if "vcol" in args else 'OBJECT'
deck.color = (0.25, 0.3, 0.35, 1.0)
tower.color = (0.45, 0.45, 0.5, 1.0)
for o in sc.objects:
    if o.type == 'MESH' and o not in (deck, tower):
        o.color = (0.9, 0.7, 0.8, 1.0)
sc.display.shading.show_shadows = False
sc.render.resolution_x = sc.render.resolution_y = size
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'; cam.data.ortho_scale = float(args.get("scale", 26))
cam.data.clip_end = 300
poses = {"side": ((60, -6, 6), (90, 0, 90)), "front": ((0, -60, 6), (90, 0, 0)), "top": ((0, -6, 60), (0, 0, 0)),
         "persp": ((30, -40, 26), (62, 0, 37)), "deck": ((-4, -17, 3.5), (96, 0, -13)), "back": ((0, 60, 6), (90, 0, 180))}
loc, rot = poses[view]
cam.location = loc
cam.rotation_euler = tuple(math.radians(r) for r in rot)
if view == "deck":
    cam.data.type = 'PERSP'; cam.data.lens = 18
tmp = os.path.join(os.path.dirname(os.path.abspath(args["out"])), "_mt_sheet_tmp.png")
fps = sc.render.fps
rows = []
for c in clips:
    act = bpy.data.actions["MedusaMadre_" + c]
    arm.animation_data.action = act
    if len(act.slots): arm.animation_data.action_slot = act.slots[0]
    f1 = act.frame_range[1]
    fr = [t * fps for t in times] if times else [f1 * i / max(1, n - 1) for i in range(n)]
    row = []
    for f in fr:
        sc.frame_set(int(f), subframe=f - int(f))
        sc.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        img = bpy.data.images.load(tmp)
        a = np.array(img.pixels[:]).reshape(size, size, 4)[::-1, :, :3]
        bpy.data.images.remove(img)
        a[:, -1] = 0.0
        row.append(a)
    rows.append(np.concatenate(row, axis=1))
w = max(r.shape[1] for r in rows)
rows = [np.pad(r, ((0, 0), (0, w - r.shape[1]), (0, 0))) for r in rows]
sheet = np.concatenate(rows, axis=0)
H, W = sheet.shape[:2]
out = bpy.data.images.new("Sheet", W, H)
out.pixels[:] = np.concatenate([sheet[::-1], np.ones((H, W, 1))], axis=2).ravel()
out.filepath_raw = args["out"]; out.file_format = 'PNG'; out.save()
os.remove(tmp)
print("SHEET", args["out"], W, H)
