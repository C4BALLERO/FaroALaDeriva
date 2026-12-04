# Faro a la Deriva - Chispa Gris (perro de Tripo): inspeccion del FBX original (solo lectura).
#   blender --background --factory-startup --python cg_inspect.py -- --out=<png>
# Imprime objetos, limites, triangulos, textura y los grupos de caras rojas (ojo, boca...) y guarda una hoja con
# 4 vistas (frente, lado, arriba, 3/4) con Workbench y la textura.
import bpy, sys, os, math, mathutils
import numpy as np
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "..", "..", "Tripo", "ChispaGris_Perro", "tripo_convert_1c9b2aa9-a495-4e49-b877-69071e250387.fbx")
args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
OUT = args.get("out")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.abspath(SRC))
mesh = None
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, "parent", o.parent.name if o.parent else None, "loc", tuple(round(v, 3) for v in o.location),
          "rot", tuple(round(v, 3) for v in o.rotation_euler), "scale", tuple(round(v, 3) for v in o.scale))
    if o.type == 'MESH':
        mesh = o
        me = o.data
        me.calc_loop_triangles()
        print("  tris", len(me.loop_triangles), "verts", len(me.vertices), "uvs", [u.name for u in me.uv_layers], "mats", [m.name for m in me.materials])
        ws = np.array([tuple(o.matrix_world @ v.co) for v in me.vertices])
        print("  bounds world", ws.min(axis=0).round(3), ws.max(axis=0).round(3))
        for m in me.materials:
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image:
                    print("  tex", n.image.name, n.image.size[:])
                    img = n.image
print("fps", bpy.context.scene.render.fps)

# caras rojas (muestreo de la textura en el centro UV de cada triangulo)
me = mesh.data
W, H = img.size
px = np.empty(W * H * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
uv = np.empty(len(me.loops) * 2, dtype=np.float32); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2)
mw = mesh.matrix_world
reds = []
for t in me.loop_triangles:
    c = uv[list(t.loops)].mean(axis=0)
    x = int(np.clip((c[0] % 1) * W, 0, W - 1)); y = int(np.clip((c[1] % 1) * H, 0, H - 1))
    r, g, b = px[y, x, :3]
    if r > 0.5 and g < 0.25 and b < 0.3:
        reds.append(tuple(mw @ t.center))
reds = np.array(reds)
print("caras rojas", len(reds))
if len(reds):
    # agrupamiento simple por distancia
    left = list(range(len(reds))); groups = []
    while left:
        seed = [left.pop(0)]; grp = list(seed)
        while seed:
            i = seed.pop()
            near = [j for j in left if np.linalg.norm(reds[j] - reds[i]) < 0.03]
            for j in near: left.remove(j)
            seed += near; grp += near
        groups.append(grp)
    groups.sort(key=len, reverse=True)
    for g in groups[:12]:
        p = reds[g]
        print("  grupo rojo %3d caras centro %s min %s max %s" % (len(g), p.mean(axis=0).round(3), p.min(axis=0).round(3), p.max(axis=0).round(3)))

if OUT:
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'; sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = 'TEXTURE'
    sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.1, 0.1, 0.12)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'
    S = 420
    sc.render.resolution_x = sc.render.resolution_y = S
    mn = ws.min(axis=0); mx = ws.max(axis=0); c = mathutils.Vector(((mn + mx) / 2).tolist()); ext = float((mx - mn).max())
    views = [((0, -1, 0), (90, 0, 0)), ((1, 0, 0), (90, 0, 90)), ((0, 0, 1), (0, 0, 0)), ((0, 1, 0), (90, 0, 180)), ((-1, 0, 0), (90, 0, -90)), ((0.7, -0.7, 0.35), None)]
    tiles = []; tmp = OUT + ".tmp.png"
    for d, rot in views:
        d = mathutils.Vector(d).normalized()
        cam.location = c + d * 5
        if rot: cam.rotation_euler = tuple(math.radians(v) for v in rot)
        else: cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        cam.data.ortho_scale = ext * 1.15
        sc.render.filepath = tmp; bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(tmp); a = np.array(im.pixels[:]).reshape(S, S, 4).copy(); bpy.data.images.remove(im)
        tiles.append(a)
    big = np.concatenate([np.concatenate(tiles[3:], axis=1), np.concatenate(tiles[:3], axis=1)], axis=0)
    out = bpy.data.images.new("o", big.shape[1], big.shape[0]); out.pixels = big.ravel(); out.filepath_raw = OUT; out.file_format = 'PNG'; out.save()
    os.remove(tmp)
    print("WROTE", OUT)
