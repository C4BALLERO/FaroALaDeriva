# Revision visual del Guardafaro de Tripo (Workbench, sin luces de escena). Abre GuardafaroTripo.blend:
#   blender --background --factory-startup ArtSource/Blender/Guardafaro_Tripo/GuardafaroTripo.blend --python gt_review.py -- --out=<png> [--mode=colors|mask|lod1|hand|sheet] [--clip=Idle] [--t=0.5] [--clips=A,B] [--n=6]
# colors: 4 variantes con el tinte del shader de Unity (simulado en numpy); mask: mascara R/G; lod1: LOD1 de frente;
# hand: primer plano de la mano derecha con un cilindro del mango (radio 2,8 cm) en el socket; sheet: hoja de poses.
import json
import math
import os
import sys
import bpy
import numpy as np
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True   # sin __pycache__ en el repositorio
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gt_util as U

args = dict(a[2:].split("=", 1) for a in sys.argv[sys.argv.index("--") + 1:] if a.startswith("--") and "=" in a) if "--" in sys.argv else {}
OUT = args["out"]; MODE = args.get("mode", "colors")
sc = bpy.context.scene
arm = bpy.data.objects["Model"]
lod0 = bpy.data.objects["Guardafaro_LOD0"]; lod1 = bpy.data.objects["Guardafaro_LOD1"]
meta = json.load(open(U.JSON_OUT, encoding="utf-8"))
COLORS = [("#C0392B", "#7A2219"), ("#4FAE5A", "#2E6B37"), ("#8E6AD6", "#5A3E96"), ("#EDE6D6", "#8A7F70")]


def lin(hexs):
    c = [int(hexs[i:i + 2], 16) / 255.0 for i in (1, 3, 5)]
    return np.array([x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c], dtype=np.float32)


def srgb(a):
    return np.where(a <= 0.0031308, a * 12.92, 1.055 * np.power(np.clip(a, 0, None), 1 / 2.4) - 0.055)


def load(path):
    im = bpy.data.images.load(path, check_existing=True)
    w, h = im.size
    a = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(a)
    return im, a.reshape(h, w, 4)


def set_image(obj, img):
    m = bpy.data.materials.new("rv"); m.use_nodes = True
    t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    m.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    obj.data.materials.clear(); obj.data.materials.append(m)


def tinted(coat_hex, hat_hex):
    _, al = load(U.ALBEDO_OUT)
    _, mk = load(U.MASK_OUT)
    h, w = al.shape[:2]
    ys = np.arange(h) * mk.shape[0] // h; xs = np.arange(w) * mk.shape[1] // w
    mk = mk[ys][:, xs]
    rgb = np.where(al[..., :3] <= 0.04045, al[..., :3] / 12.92, ((al[..., :3] + 0.055) / 1.055) ** 2.4)
    lum = (rgb * np.array([0.2126, 0.7152, 0.0722])).sum(-1, keepdims=True)
    coat = np.clip(lin(coat_hex) * lum / meta["tint"]["coat"], 0, 1)
    hat = np.clip(lin(hat_hex) * lum / meta["tint"]["hat"], 0, 1)
    r = rgb * (1 - mk[..., 0:1]) + coat * mk[..., 0:1]
    r = r * (1 - mk[..., 1:2]) + hat * mk[..., 1:2]
    out = np.concatenate([srgb(r), np.ones((h, w, 1))], -1).astype(np.float32)
    im = bpy.data.images.new("tint_" + coat_hex, w, h)
    im.pixels.foreach_set(out.ravel())
    return im


def pose(clip, t):
    act = bpy.data.actions["Guardafaro_" + clip]
    arm.animation_data.action = act
    if len(act.slots): arm.animation_data.action_slot = act.slots[0]
    sc.frame_set(int(round(t * U.FPS)))


sc.render.engine = 'BLENDER_WORKBENCH'
sc.display.shading.light = 'STUDIO'
sc.display.shading.color_type = 'TEXTURE'
sc.world = bpy.data.worlds.new("w"); sc.world.color = (0.2, 0.22, 0.26)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = 'ORTHO'
tmp = OUT + ".tmp.png"


def shot(center, yaw_deg, size, res=(500, 700), pitch=0.0):
    r = math.radians(yaw_deg)
    d = Vector((math.sin(r), -math.cos(r), math.tan(math.radians(pitch))))
    cam.location = center + d.normalized() * 6
    cam.rotation_euler = (math.radians(90 - pitch), 0, r)
    cam.data.ortho_scale = size
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.filepath = tmp
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(tmp); a = np.empty(res[0] * res[1] * 4, dtype=np.float32); im.pixels.foreach_get(a)
    bpy.data.images.remove(im)
    return a.reshape(res[1], res[0], 4)


def save(rows):
    big = np.concatenate(rows[::-1], axis=0)
    o = bpy.data.images.new("o", big.shape[1], big.shape[0]); o.pixels.foreach_set(big.ravel())
    o.filepath_raw = OUT; o.file_format = 'PNG'; o.save()
    os.remove(tmp)
    print("WROTE", OUT)


C = Vector((0, 0, 0.96))
if MODE == "colors":
    pose(args.get("clip", "Idle"), float(args.get("t", "0.5")))
    lod1.hide_render = True
    row1, row2 = [], []
    for i, (c, h) in enumerate(COLORS):
        set_image(lod0, tinted(c, h))
        row1.append(shot(C, 20, 2.2, (420, 600)))
        row2.append(shot(C, 200, 2.2, (420, 600)))
    save([np.concatenate(row1, 1), np.concatenate(row2, 1)])
elif MODE == "mask":
    lod1.hide_render = True
    im, _ = load(U.MASK_OUT); im.colorspace_settings.name = 'Non-Color'
    set_image(lod0, im)
    pose("Idle", 0.5)
    save([np.concatenate([shot(C, a, 2.2, (420, 600)) for a in (0, 90, 180, 270)], 1)])
elif MODE == "lod1":
    lod0.hide_render = True
    im, _ = load(U.ALBEDO_OUT); set_image(lod1, im)
    pose("Idle", 0.5)
    save([np.concatenate([shot(C, a, 2.2, (420, 600)) for a in (0, 90, 180)], 1)])
elif MODE == "sheet":
    lod1.hide_render = True
    im, _ = load(U.ALBEDO_OUT); set_image(lod0, im)
    clips = args.get("clips", "Idle,Walk,Run,Attack").split(","); n = int(args.get("n", "6"))
    view = float(args.get("yaw", "90"))
    rows = []
    for c in clips:
        L = bpy.data.actions["Guardafaro_" + c].frame_range[1] / U.FPS
        row = []
        for i in range(n):
            pose(c, L * i / max(1, n - 1) if c != "Attack" else L * i / n)
            row.append(shot(Vector((0, 0, 1.0)), view, 2.6, (260, 300)))
        rows.append(np.concatenate(row, 1))
    save(rows)
elif MODE == "hand":
    lod1.hide_render = True
    im, _ = load(U.ALBEDO_OUT); set_image(lod0, im)
    pose(args.get("clip", "Idle"), float(args.get("t", "0.5")))
    bpy.context.view_layer.update()
    # socket: posicion/ejes en Unity (espacio de Model) -> Blender: (-x, -z, y)
    s = meta["socket"]
    def b(v): return Vector((-v[0], -v[2], v[1]))
    hand = arm.pose.bones["Right_Hand"]
    rest = arm.matrix_world @ arm.data.bones["Right_Hand"].matrix_local
    posed = arm.matrix_world @ hand.matrix
    M = posed @ rest.inverted()
    p = M @ b(s["position"]); fwd = (M.to_3x3() @ b(s["forward"])).normalized()
    bpy.ops.mesh.primitive_cylinder_add(radius=0.028, depth=0.6, location=p)
    cyl = bpy.context.object
    cyl.rotation_euler = fwd.to_track_quat('Z', 'Y').to_euler()
    cyl.location = p + fwd * 0.2
    print("socket world", tuple(round(v, 3) for v in p), "fwd", tuple(round(v, 3) for v in fwd))
    save([np.concatenate([shot(p, a, 0.35, (400, 400)) for a in (0, 70, 140, 270)], 1)])
