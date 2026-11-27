# Faro a la Deriva - Vela (Blender). Poses a huesos, acciones del FBX y la curva de la luz.
#
# Una pose es un dict:
#   "Hueso": (x, y, z)  euler de Unity en grados, local (reposo = 0), o un Quaternion de Unity
#   "off": {"Hueso": (x, y, z)}     desplazamiento local en metros
#   "scale": {"Hueso": (x, y, z)}  en los ejes locales del hueso (ojos y boca: x a lo ancho, y por la piel hacia
#                                   arriba, z la normal; ver vl_rig.ORIENT)
#   "light": intensidad de la luz puntual (Model/Root/Light). No va en el FBX (un FBX no anima luces de Unity):
#            se guarda en vela_luz.json y VelaBlenderSetup.cs la anade a los clips de Unity.
# "Wing": (x, y, z) del ala derecha; la izquierda es su espejo (x, -y, -z). Igual con "Wing_Tip", "Eye", "Antenna" y
# "Antenna_Tip" (sin espejo en la posicion de los ojos: "off" los da por lado).

import json
import os
import bpy
from mathutils import Quaternion
from vl_util import U, Uq, euler
import vl_rig as R

FPS = 60
MIRRORED = ("Wing", "Wing_Tip", "Antenna", "Antenna_Tip", "Eye")


def _side_name(base, t):
    return base.replace("_Tip", "_%s_Tip" % t) if base.endswith("_Tip") else base + "_" + t


class Poser:
    def __init__(self, arm):
        self.arm = arm
        self.order = [n for n, _, _ in R.BONES]

    def expand(self, pose):
        p = dict(pose)
        for base in MIRRORED:
            v = p.pop(base, None)
            if v is None:
                continue
            p.setdefault(_side_name(base, "R"), v)
            p.setdefault(_side_name(base, "L"), (v[0], -v[1], -v[2]))
        sc = dict(p.get("scale", {}))
        if "Eye" in sc:
            v = sc.pop("Eye")
            sc.setdefault("Eye_L", v)
            sc.setdefault("Eye_R", v)
        p["scale"] = sc
        return p

    def solve(self, pose):
        """dict hueso -> (q local Unity, offset local Unity, escala)."""
        pose = self.expand(pose)
        out = {}
        offs, sc = pose.get("off", {}), pose.get("scale", {})
        for n in self.order:
            v = pose.get(n, (0.0, 0.0, 0.0))
            q = v if isinstance(v, Quaternion) else euler(*v)
            out[n] = (q, tuple(offs.get(n, (0.0, 0.0, 0.0))), tuple(sc.get(n, (1.0, 1.0, 1.0))))
        return out


def _fcurves(action, arm):
    slot = action.slots.new(id_type='OBJECT', name=arm.name)
    layer = action.layers.new("Layer")
    strip = layer.strips.new(type='KEYFRAME')
    return strip.channelbag(slot, ensure=True).fcurves


def bake_actions(arm, poser, light_path):
    import vl_clips
    lin = bpy.types.Keyframe.bl_rna.properties['interpolation'].enum_items['LINEAR'].value
    if arm.animation_data is None:
        arm.animation_data_create()
    made, light = [], {}
    # Giro de reposo de cada hueso (identidad salvo ojos y boca): la pose de Unity se pasa a su espacio local
    rest = {b.name: b.matrix_local.to_3x3().to_quaternion() for b in arm.data.bones}
    for (name, length, fn, is_loop) in vl_clips.CLIPS:
        action = bpy.data.actions.new("Vela_" + name)
        action.use_fake_user = True
        fcs = _fcurves(action, arm)
        n = int(round(length * FPS))
        series, prev, lights = {}, {}, []
        for f in range(n + 1):
            # Hasta t = L incluido: los clips son periodicos y las motas cierran el bucle girando un tercio de
            # vuelta (120 grados = igual que 0), sin volver atras en el ultimo fotograma
            t = f / FPS
            pose = fn(t)
            lights.append(round(float(pose.get("light", 1.2)), 3))
            for bname, (q, off, sc) in poser.solve(pose).items():
                r0 = rest[bname]
                bq = r0.inverted() @ Uq(q) @ r0
                off = r0.inverted() @ U(off)
                pq = prev.get(bname)
                if pq is not None and pq.dot(bq) < 0.0:
                    bq = -bq
                prev[bname] = bq
                ser = series.setdefault(bname, ([], [], []))
                ser[0].append((f, tuple(bq)))
                ser[1].append((f, tuple(off)))
                ser[2].append((f, tuple(sc)))
        for bname, (qs, ls, ss) in series.items():
            for path, data, count in (("rotation_quaternion", qs, 4), ("location", ls, 3), ("scale", ss, 3)):
                for idx in range(count):
                    fc = fcs.new('pose.bones["%s"].%s' % (bname, path), index=idx, group_name=bname)
                    fc.keyframe_points.add(len(data))
                    co = []
                    for (f, v) in data:
                        co += [float(f), float(v[idx])]
                    fc.keyframe_points.foreach_set("co", co)
                    fc.keyframe_points.foreach_set("interpolation", [lin] * len(data))
                    fc.update()
        action.use_frame_range = True
        action.frame_start = 0
        action.frame_end = n
        action.use_cyclic = is_loop
        made.append((action.name, n))
        light[action.name] = {"length": length, "loop": is_loop, "fps": FPS, "values": lights}
    # Un clip por linea (JSON valido, legible en un diff)
    head = ('{"comment": "Intensidad de Model/Root/Light por fotograma (60 fps). La genera build_vela.py; '
            'la lee VelaBlenderSetup.cs.",')
    body = ",\n".join("  %s: %s" % (json.dumps(k), json.dumps(v)) for k, v in light.items())
    with open(light_path, "w", encoding="utf-8") as fh:
        fh.write(head + '\n "clips": {\n' + body + "\n }\n}\n")
    return made
