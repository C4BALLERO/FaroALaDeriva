# Modelos de Tripo (generados por el usuario)

Generados por el usuario en Tripo y entregados el 2026-11-29 (zips en Descargas). Ver la decisión
`docs/decisiones/Modelos de Tripo para personajes y ecos.md`. No se editan aquí: se adaptan en Blender
(scripts reproducibles) y el resultado va a `Assets/_Game/Art/Characters/`.

| Carpeta | Personaje | Rig de Tripo | Animaciones | Tris |
| --- | --- | --- | --- | --- |
| Guardafaro | Náufrago guardafaro (jugador) | Humanoide, 67 huesos | varias (box, chop, …) | 21.290 |
| MedusaMadre | Medusa rosa con espinas (jefe noche 5) | 115 huesos | ninguna | 18.942 |
| Trepador_Arana | Araña negra fantasma (Trepador) | 31 huesos (octópodo) | walk | 20.205 |
| ChispaGris_Perro | Perro fantasma cíclope (Chispa Gris) | sin rig | ninguna | 19.239 |
| Medusa_Morada_SinUso | Medusa morada venosa | 38 huesos | march | 20.810 |

## RH-06 (4 dic 2026): rig y animación hechos en Tripo Studio (MCP `tripo-studio`)

Las fuentes originales se importaron a la cuenta de Tripo sin esqueleto, se rigaron allí y se les aplicó el preset de movimiento de Tripo. Exportado en FBX (preset Blender, textura embebida).

| Carpeta | Personaje | Modelo importado | Modelo rigado | Topología | Clip de Tripo | Huesos | Tris |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Trepador_Arana_RH | Trepador | 01a242bc-8138-7e34-978f-27a94461fc7b | 01a242bc-e09e-7e23-89eb-bc3bc97e0169 | octopod | `preset:octopod:walk` (62 frames) | 34 | 20.205 |
| MedusaMadre_RH | Medusa Madre | 01a242bc-8652-7ea1-909c-b25564307bdd | 01a242bd-27ae-7ead-8db1-843ddc40b760 | aquatic | `preset:aquatic:march` (30 frames) | 94 | 18.942 |
| ElTio_RH | El Tío (versión Rubber Hose) | — (text_to_model `rh06-tio-t2m-1`, Smart Mesh Nexus v2) 01a242ee-9d9f-785d-88bc-ef9aaacd2304 | 01a242f1-16e4-7d3e-816b-0ffa017dfdfd | biped | `preset:biped:sit` (173), `idle` (369), `laugh_01` (135) | 78 | 6.481 |
| Vela_RH | Vela (versión Rubber Hose) | — (text_to_model `rh06-vela-t2m-2`, Smart Mesh Nexus v2) 01a242f1-9b7e-722a-a8a4-fa16e3b9e644 | 01a24b4c-facf-7bd4-85c9-59804545c160 | avian | ninguno (Tripo no tiene presets de ave) | 13 | 3.274 |

`ElTio_Tripo.glb` es la malla sin rig; `ElTio_Tripo_Sit_Idle_Laugh.fbx` lleva el rig y los tres clips. `Vela_Tripo_v2.glb` es la malla sin rig y `Vela_Tripo_Rig.glb` la rigada. Un primer intento de Vela (`rh06-vela-t2m-1`) salió sin alas y se descartó.
