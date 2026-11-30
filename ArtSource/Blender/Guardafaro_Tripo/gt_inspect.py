# Inspeccion del FBX de Tripo (solo lectura): huesos, acciones, malla, textura.
import bpy, sys, os, mathutils
SRC = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Tripo", "Guardafaro", "tripo_convert_9650e948-6af2-4f95-9ab8-f1de859da819.fbx")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.abspath(SRC), automatic_bone_orientation=False)
for o in bpy.data.objects:
    print("OBJ", o.name, o.type, "parent", o.parent.name if o.parent else None, "loc", tuple(round(v,3) for v in o.location), "rot", tuple(round(v,3) for v in o.rotation_euler), "scale", tuple(round(v,3) for v in o.scale))
    if o.type == 'MESH':
        me = o.data
        me.calc_loop_triangles()
        print("  tris", len(me.loop_triangles), "verts", len(me.vertices), "uvs", [u.name for u in me.uv_layers], "mats", [m.name for m in me.materials], "vgroups", len(o.vertex_groups))
        ws = [o.matrix_world @ v.co for v in me.vertices]
        mn = mathutils.Vector((min(w.x for w in ws), min(w.y for w in ws), min(w.z for w in ws)))
        mx = mathutils.Vector((max(w.x for w in ws), max(w.y for w in ws), max(w.z for w in ws)))
        print("  bounds world", tuple(round(v,3) for v in mn), tuple(round(v,3) for v in mx))
        for m in me.materials:
            if m and m.node_tree:
                for n in m.node_tree.nodes:
                    if n.type == 'TEX_IMAGE' and n.image: print("  tex", n.image.name, n.image.size[:], n.image.filepath)
    if o.type == 'ARMATURE':
        for b in o.data.bones:
            h = o.matrix_world @ b.head_local; t = o.matrix_world @ b.tail_local
            print("  BONE", b.name, "parent", b.parent.name if b.parent else None, "head", tuple(round(v,3) for v in h), "tail", tuple(round(v,3) for v in t))
for a in bpy.data.actions:
    print("ACTION", a.name, "frames", tuple(a.frame_range), "fcurves", len(a.fcurves) if hasattr(a,'fcurves') else '?')
print("fps", bpy.context.scene.render.fps)
