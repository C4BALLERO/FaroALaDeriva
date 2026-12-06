# Faro a la Deriva - Medusa Madre (Tripo, RH-06): vistas de revision (Workbench, rapido) de una malla.
#   blender -b --factory-startup -P mt_views.py -- --out=<carpeta> [--src=<fbx|blend>] [--action=<nombre>] [--frame=<n>]
#                                                  [--rest=1] [--groups=1] [--tex=1] [--scale=1.3] [--cz=0.5] [--hide=LOD1]
# Sin --src usa el FBX de Tripo (MedusaMadre_RH). Cuatro PNG de 640 px: top, front, side, persp.
import bpy, sys, os, math
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
SRC = args.get("src") or os.path.abspath(os.path.join(HERE, "..", "..", "Tripo", "MedusaMadre_RH", "MedusaMadre_Tripo_March.fbx"))
OUT = args["out"]
os.makedirs(OUT, exist_ok=True)
if SRC.endswith(".blend"):
    bpy.ops.wm.open_mainfile(filepath=SRC)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
sc = bpy.context.scene
for o in sc.objects:
    if "hide" in args and o.name.endswith(args["hide"]):
        o.hide_render = True
arm = next((o for o in sc.objects if o.type == 'ARMATURE'), None)
if "rest" in args:
    for o in sc.objects:
        if o.animation_data: o.animation_data.action = None
        if o.type == 'ARMATURE':
            for pb in o.pose.bones:
                pb.matrix_basis.identity()
if "action" in args:
    act = bpy.data.actions[args["action"]]
    arm.animation_data_create(); arm.animation_data.action = act
    if len(act.slots): arm.animation_data.action_slot = act.slots[0]
fr = float(args.get("frame", 0))
sc.frame_set(int(fr), subframe=fr - int(fr))
ctype = 'SINGLE'
if "groups" in args:
    import random
    for o in sc.objects:
        if o.type != 'MESH' or not o.vertex_groups:
            continue
        me = o.data
        attr = me.color_attributes.new("Dom", 'BYTE_COLOR', 'POINT')
        random.seed(3)
        cols = [(random.random(), random.random(), random.random(), 1.0) for _ in o.vertex_groups]
        for v in me.vertices:
            g = max(v.groups, key=lambda g: g.weight).group if len(v.groups) else -1
            attr.data[v.index].color = cols[g] if g >= 0 else (1, 1, 1, 1)
        me.color_attributes.active_color = attr
    ctype = 'VERTEX'
elif "tex" in args:
    ctype = 'TEXTURE'
elif "vcol" in args:
    ctype = 'VERTEX'
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = ctype
sc.display.shading.show_cavity = False
res = int(args.get("res", 640))
sc.render.resolution_x = sc.render.resolution_y = res
sc.world = bpy.data.worlds.new("W") if sc.world is None else sc.world
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
s = float(args.get("scale", 1.3))
cam.data.ortho_scale = s
cz = float(args.get("cz", 0.5))
views = args.get("views", "top,front,side,persp,below").split(",")
P = {"top": ((0, 0, 50 * s), (0, 0, 0)), "front": ((0, -50 * s, cz), (90, 0, 0)), "side": ((50 * s, 0, cz), (90, 0, 90)),
     "persp": ((30 * s, -36 * s, cz + 22 * s), (65, 0, 40)), "below": ((0, -30 * s, cz - 30 * s), (135, 0, 0)),
     "back": ((0, 50 * s, cz), (90, 0, 180))}
cam.data.clip_end = 400 * s
for name in views:
    loc, rot = P[name]
    cam.location = loc
    cam.rotation_euler = tuple(math.radians(r) for r in rot)
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("VIEW", sc.render.filepath)
