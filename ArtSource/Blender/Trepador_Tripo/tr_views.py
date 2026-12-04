# Faro a la Deriva - Trepador: vistas ortograficas (planta, frente, perfil) de una malla, para revisar.
#   blender -b --factory-startup -P tr_views.py -- --out=<carpeta> [--src=<fbx>] [--action=<nombre>] [--frame=<n>] [--rest=1]
# Sin --src usa el FBX original de Tripo. Render Workbench (rapido), 3 PNG de 768 px.
import bpy, sys, os, math
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
SRC = args.get("src") or os.path.abspath(os.path.join(HERE, "..", "..", "Tripo", "Trepador_Arana_RH", "Trepador_Arana_Tripo_Walk.fbx"))
OUT = args["out"]
os.makedirs(OUT, exist_ok=True)
if SRC.endswith(".blend"):
    bpy.ops.wm.open_mainfile(filepath=SRC)
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
sc = bpy.context.scene
if "rest" in args:
    for o in sc.objects:
        if o.animation_data: o.animation_data.action = None
        if o.type == 'ARMATURE':
            for pb in o.pose.bones:
                pb.matrix_basis.identity()
if "action" in args:
    arm = next(o for o in sc.objects if o.type == 'ARMATURE')
    act = bpy.data.actions[args["action"]]
    arm.animation_data_create(); arm.animation_data.action = act
    if len(act.slots): arm.animation_data.action_slot = act.slots[0]
sc.frame_set(int(args.get("frame", 0)))
if "groups" in args:
    # color por hueso dominante (revisar pesos)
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
    sc.display.shading.color_type = 'VERTEX'
sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'VERTEX' if "groups" in args else 'SINGLE'
sc.display.shading.show_cavity = False
sc.render.resolution_x = sc.render.resolution_y = 768
sc.render.film_transparent = False
sc.world = bpy.data.worlds.new("W") if sc.world is None else sc.world
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = 'ORTHO'
cam.data.ortho_scale = float(args.get("scale", 1.3))
cz = float(args.get("cz", 0.25))
for name, loc, rot in (("top", (0, 0, 5), (0, 0, 0)), ("front", (0, -5, cz), (90, 0, 0)), ("side", (5, 0, cz), (90, 0, 90))):
    cam.location = loc
    cam.rotation_euler = tuple(math.radians(r) for r in rot)
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
    print("VIEW", sc.render.filepath)
