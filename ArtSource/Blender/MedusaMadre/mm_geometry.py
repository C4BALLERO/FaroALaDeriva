# Faro a la Deriva - Medusa Madre (Blender). Geometria low-poly parametrica (LOD0 y LOD1 con la misma forma).
#
# Cada pieza vive en su modulo: mm_bell (campana y lobulos), mm_veins (nervios), mm_core (nucleo, tallo, gonadas),
# mm_tentacles (brazos orales y tentaculos finos), mm_attack (tentaculos de ataque), mm_spikes (corona de la fase 2).
# Formas basicas y pesos: mm_shapes.
#
# Color de vertice (lo lee el shader FaroALaDeriva/Eco Niebla): R = nucleo (esfera del nucleo 1; petalos 0,8-0,55;
# gonadas 0,8; anillo del nucleo 0,7; filamentos 0,6-0,3; nervios 0,55; canal del borde 0,5; puntas de puas y
# garfios 0,5; tallo 0,45; venas secundarias 0,42-0,35; nodulos de los tentaculos 0,4; subumbrela 0,26-0,36;
# arranque de los brazos orales 0,3; placas de los tentaculos de ataque 0,18; maza 0,12), G = deshilachado
# (lobulos, parte baja de la campana, puntas de tentaculos y bordes de los brazos). Cada vertice lleva pesos (como
# mucho 3 huesos).

import mm_rig as R
import mm_bell
import mm_veins
import mm_core
import mm_tentacles
import mm_attack
import mm_spikes
from mm_util import MeshBuilder

LOD0 = dict(bell_seg=64, out_phis=[0, 5, 10, 15, 21, 28, 36, 45, 54, 63, 72, 80, 87, 93, 98, R.RIM_PHI],
            in_phis=[R.RIM_PHI, 94, 84, 72, 58, 40], lobe=(4, 3), lobe_waves=1.5,
            rib_seg=14, branch_seg=3, branch_levels=[(30.0, 14.0, 13.0, False), (50.0, 16.0, 15.0, True),
                                                     (70.0, 15.0, 16.0, False)],
            furrow_seg=7, ring_seg=48,
            core_sub=2, petal=(8, 5), ring=(28, 5), filaments=(10, 3, 5), stalk_sides=6, gonad=(10, 5),
            oral_seg=16, oral_cols=2, oral_fins=3,
            thin_sides=6, thin_seg=10, thin2_sides=3, thin2_seg=8, beads=[3, 5, 7],
            atk_sides=8, atk_seg=16, plates=12, tip_rings=10, barbs=14, claws=4,
            spike_sides=5, spike_full=True)
LOD1 = dict(bell_seg=32, out_phis=[0, 10, 21, 36, 54, 72, 87, R.RIM_PHI],
            in_phis=[R.RIM_PHI, 80, 50], lobe=(2, 2), lobe_waves=1.0,
            rib_seg=6, branch_seg=2, branch_levels=[(35.0, 18.0, 14.0, False), (60.0, 18.0, 16.0, False)],
            furrow_seg=0, ring_seg=24,
            core_sub=1, petal=(6, 4), ring=(16, 3), filaments=(5, 3, 3), stalk_sides=4, gonad=(6, 3),
            oral_seg=8, oral_cols=1, oral_fins=3,
            thin_sides=4, thin_seg=6, thin2_sides=3, thin2_seg=4, beads=[2, 3],
            atk_sides=6, atk_seg=8, plates=6, tip_rings=5, barbs=6, claws=3,
            spike_sides=4, spike_full=False)

PARTS = (("campana", mm_bell.build_bell), ("lobulos", mm_bell.build_lobes), ("nervios", mm_veins.build_veins),
         ("nucleo", mm_core.build_core), ("brazos", mm_tentacles.build_oral_arms),
         ("tentaculos", mm_tentacles.build_thin_tentacles), ("ataque", mm_attack.build_attack_tentacles),
         ("puas", mm_spikes.build_spikes))


def build_all(res):
    mb = MeshBuilder()
    parts = {}
    for name, fn in PARTS:
        before = mb.tris()
        fn(mb, res)
        parts[name] = mb.tris() - before
    return mb, parts


def make_mesh_object(bpy, mb, name, arm):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in mb.verts], [], mb.faces)
    me.update()
    # Normales suaves dentro de cada pieza (las piezas no comparten vertices), como el placeholder: el shader desplaza
    # cada vertice por su normal (_WobbleAmount) y con normales por cara se abren rendijas entre caras.
    me.shade_smooth()
    col = me.color_attributes.new("Color", 'FLOAT_COLOR', 'POINT')
    for i, (r, g) in enumerate(mb.colors):
        col.data[i].color = (r, g, 0.0, 1.0)
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    groups = {}
    for i, w in enumerate(mb.weights):
        total = sum(w.values())
        for bname, val in w.items():
            if bname not in groups:
                groups[bname] = obj.vertex_groups.new(name=bname)
            groups[bname].add([i], val / total, 'REPLACE')
    obj.parent = arm
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm
    return obj
