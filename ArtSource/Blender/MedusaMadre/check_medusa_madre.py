# Faro a la Deriva - Medusa Madre: comprobaciones sobre el .blend (mide, no cambia nada).
#
# Uso (despues de build_medusa_madre.py; menos de un minuto):
#   "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background
#       ArtSource/Blender/MedusaMadre/MedusaMadre.blend --python ArtSource/Blender/MedusaMadre/check_medusa_madre.py
#
# 1. Cubierta: con la Medusa a 13,5 m del faro (como en el juego), altura minima de la malla LOD0 deformada sobre
#    la cubierta (disco de 6,5 m de radio a 1,2 m; solo lo que queda por encima de -1 m) en cada clip, fotograma a fotograma. En Attack se separa la
#    ventana del golpe (1,0-2,4 s), la unica en la que los tentaculos pueden tocarla. Tambien la distancia minima a la
#    torre (radio 2,6 m).
# 2. Nucleo: fraccion de rayos que llegan al nucleo (disco de 0,8 m de radio alrededor de WeakPoint) desde 6 puntos
#    de vista de la cubierta (ojos a 2,8 m), con la malla LOD0 en Idle, Move y la fase 2 (Idle con la corona).
#    La geometria del nucleo (peso en Core) no cuenta como obstaculo.

import math
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

FPS = 30
DECK_Y = 1.2
DECK_R = 6.5
TOWER_R = 2.6
UNDER_Y = -1.0           # mas abajo: agua bajo el faro, no cuenta
FARO = (0.0, 13.5)            # (x, z) en Unity
WEAK = (0.0, 5.2, 0.0)
EYES = [(-3.0, 2.8, 8.0), (0.0, 2.8, 8.0), (3.0, 2.8, 8.0), (-3.0, 2.8, 12.0), (0.0, 2.8, 12.0), (3.0, 2.8, 12.0)]


def U(x, y, z):
    return Vector((x, z, y))


def set_action(arm, name):
    act = bpy.data.actions[name]
    arm.animation_data.action = act
    if hasattr(arm.animation_data, "action_slot") and len(act.slots) > 0:
        arm.animation_data.action_slot = act.slots[0]
    return int(round(act.frame_range[1]))


def deformed(obj):
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    co = [obj.matrix_world @ v.co for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons]
    ev.to_mesh_clear()
    return co, polys


def dominant_groups(obj):
    names = {g.index: g.name for g in obj.vertex_groups}
    dom = []
    for v in obj.data.vertices:
        best, bw = "-", 0.0
        for g in v.groups:
            if g.weight > bw:
                best, bw = names[g.group], g.weight
        dom.append(best)
    return dom


def deck_check(arm, obj, dom):
    print("[check] Cubierta (medusa a 13,5 m; minimo de y - 1,2 sobre el disco; torre: distancia al eje)")
    worst_out = (1e9, "", 0, "")
    for act in [a.name for a in bpy.data.actions if a.name.startswith("MedusaMadre_") and "Fase" not in a.name]:
        n = set_action(arm, act)
        best = {"fuera": (1e9, 0, ""), "golpe": (1e9, 0, "")}
        tower = (1e9, 0, "")
        for f in range(0, n + 1):
            bpy.context.scene.frame_set(f)
            co, _ = deformed(obj)
            t = f / FPS
            win = "golpe" if (act == "MedusaMadre_Attack" and 1.0 <= t <= 2.4) else "fuera"
            for i, c in enumerate(co):
                x, y, z = c.x, c.z, c.y
                d = math.hypot(x - FARO[0], z - FARO[1])
                # por debajo de -1 m es agua bajo el faro (los tentaculos finos pasan por debajo al hundirse)
                if d <= DECK_R and y > UNDER_Y and y - DECK_Y < best[win][0]:
                    best[win] = (y - DECK_Y, f, dom[i])
                if d < tower[0] and y < 14.0:
                    tower = (d, f, dom[i])
        for win, (h, f, g) in best.items():
            if h < 1e8:
                print("[check]   %-24s %-5s min %.2f m (t=%.2f s, %s)" % (act, win, h, f / FPS, g))
                if win == "fuera" and h < worst_out[0]:
                    worst_out = (h, act, f, g)
        print("[check]   %-24s torre: min %.2f m del eje (t=%.2f s, %s)" % (act, tower[0], tower[1] / FPS, tower[2]))
    if worst_out[0] < 1e8:
        print("[check] PEOR fuera del golpe: %.2f m (%s t=%.2f s, %s)" % (worst_out[0], worst_out[1], worst_out[2] / FPS, worst_out[3]))
    else:
        print("[check] fuera del golpe: nada sobre el disco de la cubierta")


def core_check(arm, obj, dom, spikes_scale=None):
    co, polys = deformed(obj)
    keep = [p for p in polys if not all(dom[i] == "Core" for i in p)]
    bvh = BVHTree.FromPolygons(co, keep)
    total = hit = 0
    per = []
    for e in EYES:
        eye = U(*e)
        ok = cnt = 0
        for ri in range(5):
            r = 0.8 * ri / 4.0
            steps = 1 if ri == 0 else 8 * ri
            for k in range(steps):
                a = 2.0 * math.pi * k / steps
                # disco perpendicular a la vista
                tgt_u = Vector(WEAK)
                view = (Vector(e) - tgt_u).normalized()
                side = view.cross(Vector((0, 1, 0))).normalized()
                up = side.cross(view).normalized()
                p = tgt_u + side * (r * math.cos(a)) + up * (r * math.sin(a))
                tgt = U(p.x, p.y, p.z)
                d = tgt - eye
                loc, nrm, idx, dist = bvh.ray_cast(eye, d.normalized(), d.length)
                cnt += 1
                if loc is None:
                    ok += 1
        per.append("(%g;%g)%d%%" % (e[0], e[2], round(100.0 * ok / cnt)))
        total += cnt
        hit += ok
    return round(100.0 * hit / total), per


def main():
    arm = bpy.data.objects["Model"]
    obj = bpy.data.objects["MedusaMadre_LOD0"]
    dom = dominant_groups(obj)
    print("[check] LOD0 tris: %d | LOD1 tris: %d | huesos: %d" % (
        sum(len(p.vertices) - 2 for p in obj.data.polygons),
        sum(len(p.vertices) - 2 for p in bpy.data.objects["MedusaMadre_LOD1"].data.polygons), len(arm.data.bones)))
    for act, frame in (("MedusaMadre_Idle", 0), ("MedusaMadre_Idle", 60), ("MedusaMadre_Move", 15)):
        set_action(arm, act)
        bpy.context.scene.frame_set(frame)
        pct, per = core_check(arm, obj, dom)
        print("[check] Nucleo visible %s t=%.1f: %d%% | %s" % (act, frame / FPS, pct, " ".join(per)))
    # Fase 2: corona a escala 1,1 y nucleo a 1,16 (como la capa Fase2) sobre Idle
    set_action(arm, "MedusaMadre_Idle")
    bpy.context.scene.frame_set(0)
    pb = arm.pose.bones
    act = arm.animation_data.action
    arm.animation_data.action = None
    pb["Spikes"].scale = (1.1, 1.1, 1.1)
    pb["Core"].scale = (1.16, 1.16, 1.16)
    bpy.context.view_layer.update()
    pct, per = core_check(arm, obj, dom)
    print("[check] Nucleo visible fase 2 (reposo, corona 1,1, nucleo 1,16): %d%% | %s" % (pct, " ".join(per)))
    pb["Spikes"].scale = (1.0, 1.0, 1.0)
    pb["Core"].scale = (1.0, 1.0, 1.0)
    arm.animation_data.action = act
    deck_check(arm, obj, dom)
    print("[check] OK")


main()
