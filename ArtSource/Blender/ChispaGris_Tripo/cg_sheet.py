# Faro a la Deriva - Chispa Gris: hoja de poses para revisar los clips (Workbench, color de vertice: ojo en rojo,
# deshilachado en verde). Lee ChispaGrisTripo.blend (lo guarda build_chispa_tripo.py). Uso:
#   blender --background --factory-startup --python cg_sheet.py -- --out=<png> [--actions=Idle,Walk] [--n=6]
#        [--view=side|front|top|persp] [--size=200] [--lod=0|1] [--grid]
# Con --grid dibuja el suelo (y = 0) y una regla cada 0,1 m para ver si los pies resbalan o se hunden.
import bpy, sys, os, math, mathutils
import numpy as np
sys.dont_write_bytecode = True
args = dict(a[2:].split("=", 1) if "=" in a else (a[2:], "1") for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--")) if "--" in sys.argv else {}
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = args["out"]; N = int(args.get("n", "6")); S = int(args.get("size", "200")); VIEW = args.get("view", "side")
bpy.ops.wm.open_mainfile(filepath=os.path.join(HERE, "ChispaGrisTripo.blend"))
sc = bpy.context.scene
arm = bpy.data.objects["Model"]
lod = args.get("lod", "0")
for o in bpy.data.objects:
    if o.type == 'MESH':
        o.hide_render = not o.name.endswith("LOD" + lod)
acts = [a for a in bpy.data.actions if a.name.startswith("ChispaGris_") and not a.name.endswith("ARest")]
if "actions" in args:
    want = args["actions"].split(",")
    acts = [a for w in want for a in acts if a.name == "ChispaGris_" + w]
sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'VERTEX'
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.32, 0.34, 0.38)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
sc.render.resolution_x = sc.render.resolution_y = S
if "grid" in args:
    me = bpy.data.meshes.new("grid")
    verts, faces = [], []
    for i in range(-10, 11):
        x0 = i * 0.1
        k = len(verts)
        verts += [(x0 - 0.004, -1.2, -0.003), (x0 + 0.004, -1.2, -0.003), (x0 + 0.004, 1.2, -0.003), (x0 - 0.004, 1.2, -0.003)]
        faces.append((k, k + 1, k + 2, k + 3))
        k = len(verts)
        verts += [(-1.2, x0 - 0.004, -0.003), (1.2, x0 - 0.004, -0.003), (1.2, x0 + 0.004, -0.003), (-1.2, x0 + 0.004, -0.003)]
        faces.append((k, k + 1, k + 2, k + 3))
    me.from_pydata(verts, [], faces)
    g = bpy.data.objects.new("grid", me); sc.collection.objects.link(g)
rows = []
tmp = OUT + ".tmp.png"
for act in acts:
    arm.animation_data.action = act
    if act.slots: arm.animation_data.action_slot = act.slots[0]
    f0, f1 = act.frame_range
    row = []
    for i in range(N):
        f = f0 + (f1 - f0) * i / max(1, N - 1)
        sc.frame_set(int(round(f)))
        c = mathutils.Vector((0, 0, 0.3))
        views = {"side": ((1, 0, 0), (90, 0, 90)), "front": ((0, -1, 0), (90, 0, 0)), "top": ((0, 0, 1), (0, 0, 0)),
                 "persp": ((0.75, -0.6, 0.35), None)}
        d, rot = views[VIEW]
        d = mathutils.Vector(d).normalized()
        cam.location = c + d * 4
        cam.rotation_euler = tuple(math.radians(v) for v in rot) if rot else (-d).to_track_quat('-Z', 'Y').to_euler()
        cam.data.ortho_scale = 1.0
        sc.render.filepath = tmp; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(tmp); a = np.array(im.pixels[:]).reshape(S, S, 4).copy(); bpy.data.images.remove(im)
        row.append(a)
    rows.append(np.concatenate(row, axis=1))
    print("ACT", act.name, "frames", tuple(act.frame_range))
big = np.concatenate(rows[::-1], axis=0)
out = bpy.data.images.new("o", big.shape[1], big.shape[0]); out.pixels = big.ravel(); out.filepath_raw = OUT; out.file_format = 'PNG'; out.save()
os.remove(tmp)
print("WROTE", OUT)
