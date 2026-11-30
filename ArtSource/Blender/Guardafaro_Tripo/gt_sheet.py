# Hoja de poses para revisar clips (Workbench). Uso:
# blender --background --factory-startup --python gt_sheet.py -- --fbx=<ruta> --out=<png> [--actions=a,b] [--n=6] [--view=side|front] [--size=220]
import bpy, sys, os, math, mathutils
import numpy as np
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = args.get("fbx", os.path.join(HERE, "..", "..", "Tripo", "Guardafaro", "tripo_convert_9650e948-6af2-4f95-9ab8-f1de859da819.fbx"))
OUT = args["out"]; N = int(args.get("n", "6")); S = int(args.get("size", "220")); VIEW = args.get("view", "side")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.abspath(SRC))
sc = bpy.context.scene
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
acts = [a for a in bpy.data.actions]
if "actions" in args:
    want = args["actions"].split(","); acts = [a for a in acts if any(w == a.name.split("|")[-1].replace(".001", "") or w == a.name for w in want)]
sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.25, 0.27, 0.3)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
sc.render.resolution_x = sc.render.resolution_y = S
# altura del personaje en reposo
H = max((arm.matrix_world @ b.tail_local).z for b in arm.data.bones) * 1.15
rows = []
tmp = OUT + ".tmp.png"
for act in acts:
    if not arm.animation_data: arm.animation_data_create()
    arm.animation_data.action = act
    if hasattr(arm.animation_data, "action_slot") and act.slots: arm.animation_data.action_slot = act.slots[0]
    f0, f1 = act.frame_range
    row = []
    for i in range(N):
        f = f0 + (f1 - f0) * i / max(1, N - 1)
        sc.frame_set(int(round(f)))
        hips = arm.matrix_world @ arm.pose.bones[0].head
        c = mathutils.Vector((hips.x, hips.y, H * 0.45))
        if VIEW == "side": d = mathutils.Vector((-1, 0, 0)); rot = (math.radians(90), 0, math.radians(-90))
        else: d = mathutils.Vector((0, -1, 0)); rot = (math.radians(90), 0, 0)
        cam.location = c + d * 5; cam.rotation_euler = rot; cam.data.ortho_scale = H * 1.3
        sc.render.filepath = tmp; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(tmp); a = np.array(im.pixels[:]).reshape(S, S, 4).copy(); bpy.data.images.remove(im)
        row.append(a)
    rows.append(np.concatenate(row, axis=1))
    print("ACT", act.name, "frames", tuple(act.frame_range))
big = np.concatenate(rows[::-1], axis=0)
out = bpy.data.images.new("o", big.shape[1], big.shape[0]); out.pixels = big.ravel(); out.filepath_raw = OUT; out.file_format = 'PNG'; out.save()
os.remove(tmp)
print("WROTE", OUT, "fps", sc.render.fps, sc.render.fps_base)
