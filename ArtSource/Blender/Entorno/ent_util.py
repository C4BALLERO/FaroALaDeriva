# Faro a la Deriva - Entorno realista (Blender). Rutas, registro y utilidades de malla compartidas.
#
# Convención de ejes: las medidas de los modelos se escriben en ejes de Unity (Y arriba). W() pasa un punto de Unity al
# mundo de Blender con la misma convención que el exportador FBX (axis_forward='-Z', axis_up='Y'):
#   Unity (x, y, z) -> Blender (-x, -z, y)    (la X se invierte al pasar a mano izquierda)

import math
import os

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
PH_MODELS = os.path.join(REPO, "ArtSource", "PolyHaven", "models")
PH_TEX = os.path.join(REPO, "ArtSource", "PolyHaven", "textures")
KIT_DIR = os.path.join(HERE, "kit")                       # mallas reducidas y normales horneadas (intermedio)
OUT_DIR = os.path.join(REPO, "Assets", "_Game", "Art", "Environment", "Realista")
OUT_MESH = os.path.join(OUT_DIR, "Meshes")
OUT_TEX = os.path.join(OUT_DIR, "Textures")


def log(msg):
    print("[Entorno] " + msg, flush=True)


def W(x, y, z):
    """Punto o tamaño de Unity -> mundo de Blender."""
    return Vector((-x, -z, y))


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0


def tris(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def bounds(objs):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            lo = Vector((min(lo.x, w.x), min(lo.y, w.y), min(lo.z, w.z)))
            hi = Vector((max(hi.x, w.x), max(hi.y, w.y), max(hi.z, w.z)))
    return lo, hi


def select_only(objs, active=None):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or objs[0]


def apply_transform(obj):
    select_only([obj])
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def import_gltf(model_id):
    """Importa el glTF de Poly Haven y devuelve sus objetos de malla con la transformación aplicada."""
    path = os.path.join(PH_MODELS, model_id, model_id + "_1k.gltf")
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == 'MESH']
    for o in meshes:
        o.parent = None
    for o in meshes:
        apply_transform(o)
    for o in new:
        if o.type != 'MESH':
            bpy.data.objects.remove(o, do_unlink=True)
    return sorted(meshes, key=lambda o: o.name)


def duplicate(obj, name):
    dup = obj.copy()
    dup.data = obj.data.copy()
    dup.name = name
    dup.data.name = name
    bpy.context.scene.collection.objects.link(dup)
    return dup


def clear_custom_normals(obj):
    select_only([obj])
    if obj.data.has_custom_normals:
        bpy.ops.mesh.customdata_custom_splitnormals_clear()


def triangulate(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(obj.data)
    bm.free()


def decimate_to(obj, target):
    """Reduce por colapso hasta unos 'target' triángulos (conserva UV) y triangula."""
    clear_custom_normals(obj)
    current = tris(obj)
    if current > target:
        mod = obj.modifiers.new("Decimate", 'DECIMATE')
        mod.decimate_type = 'COLLAPSE'
        mod.ratio = target / float(current)
        mod.use_collapse_triangulate = True
        select_only([obj])
        bpy.ops.object.modifier_apply(modifier=mod.name)
    triangulate(obj)
    return tris(obj)


def shade(obj, smooth=True, angle=None):
    """Sombreado suave (rocas, plantas) o por ángulo (madera, metal)."""
    select_only([obj])
    if angle is None:
        if smooth:
            bpy.ops.object.shade_smooth()
        else:
            bpy.ops.object.shade_flat()
    else:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))


def join(objs, name):
    select_only(objs, objs[0])
    bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name
    return obj


def ensure_dir(path):
    os.makedirs(path, exist_ok=True)


def mat_placeholder(name):
    """Material de Blender con el nombre del material de Unity (solo fija el orden de submallas en el FBX)."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return m


def transform_matrix(pos, euler_deg, scale):
    """Matriz de Blender a partir de posición/rotación/escala en ejes de Unity.
    Rotación: euler de Unity en grados (aplicada Z, X, Y como Unity) sobre la pieza en ejes de Unity."""
    rx, ry, rz = (math.radians(a) for a in euler_deg)
    # Rotación en ejes de Unity
    ru = (Matrix.Rotation(ry, 3, 'Y') @ Matrix.Rotation(rx, 3, 'X') @ Matrix.Rotation(rz, 3, 'Z'))
    su = Matrix.Diagonal(Vector(scale))
    mu = ru @ su
    # Cambio de base Unity -> Blender: B = C U C^-1 con C las columnas de W()
    c = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))
    mb = c @ mu @ c.inverted()
    m4 = mb.to_4x4()
    m4.translation = W(*pos)
    return m4
