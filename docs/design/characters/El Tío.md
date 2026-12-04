---
tipo: personaje
categoria: aliado
zona: 2
estado: en-unity
modelo: procedural-blender
fecha: 2026-12-04
tags: [personaje, aliado, tio, mina, F4-06]
---

# El Tío

> Espíritu de la mina, dueño del mineral, sentado en su altar en la isla de la mina de la Zona 2. Es **neutral**: si los jugadores le dejan una ofrenda, les da una bendición para una noche; si lo ignoran, no pasa nada; si le roban, la noche siguiente es más dura (ver [[GDD]], "Personajes" y "La mina del Tío").

## Respeto

El Tío es una figura viva de la cultura minera boliviana. En las bocaminas, los mineros le dejan hojas de coca, cigarrillos y alcohol y le piden protección y buena veta. Aquí se trata con ese respeto:

- **No es un monstruo, ni un eco, ni un enemigo.** Nunca usa el material de niebla ni la paleta de la Bruma. No ataca ni persigue.
- Se presenta **sereno e imponente**, como las figuras de barro de las minas: sentado, macizo y quieto. Nada de rasgos grotescos, sangre ni gestos de burla.
- Su "enfado" es un gesto contenido de desaprobación (se inclina y aprieta los puños), no un ataque.
- Lleva un **aguayo** (tejido andino) y **serpentinas** de la ch'alla (la ofrenda festiva). El amarillo tradicional del aguayo se cambia por naranja `#C8643C` para respetar la regla de que el amarillo es solo de la luz del faro ([[style]] §1.6).

## Silueta

Una **masa sentada, cuadrada y estable** ([[style]] §3.2 y §3.3). Se reconoce por:

- **Dos cuernos curvos con anillos** que enmarcan una cabeza grande.
- **Postura sentada** con las manos de tres dedos apoyadas en las rodillas, lista para recibir la ofrenda.
- **Ojos grandes de mineral** naranja brillante (`#E0603A`) con pupilas en cuña, la **boca abierta** con dientes (donde se dejan las ofrendas), barba corta y orejas en punta.
- El **aguayo a franjas** sobre los hombros, anudado delante, y las serpentinas de colores colgando del pecho.

No debe confundirse con ningún eco: es sólido, cálido, de tierra roja y está quieto. Su luz son las velas del altar.

## Tamaño

- **1,62 m** desde el asiento hasta la punta de los cuernos (≈ 2,4 m si estuviera de pie). Los pies llegan **0,49 m por debajo del asiento**. Ancho: 1,2 m (hombros y aguayo). Fondo: 1,08 m (las rodillas asoman 0,69 m por delante).
- **Pivote en el asiento** (bajo la cadera), 1 unidad = 1 m, Y arriba, mira hacia +Z. Va como hijo directo de `Ancla_Tio` (posición y rotación locales a cero).
- **Triángulos:** LOD0 **2.848**, LOD1 **1.092** (límite de [[style]] §2.1: 5.000 / 2.000). **19 huesos** (límite 45). 1 material (límite 2).

## Paleta

Acentos de la mina del Tío ([[style]] §1.6). Sin amarillo.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo (tierra roja del mineral) | `#8E3B2E` (sombra `#6A2A22`) |
| Cuernos | `#C9A27A` (hueso cálido) |
| Ojos de mineral (emisivos) | `#E0603A` (HDR 1,05, [[style]] §1.9) |
| Aguayo y serpentinas | `#B83A6B`, `#2E7D6B`, `#C8643C`, `#E8E2D0` |

Otros colores de la paleta: boca `#2A1512`, barba `#3B2A22`, dientes `#E8DCC4`, botas `#4A3328`, pupilas `#1A0E0C`.

## Materiales

- `Tio_Mineral.mat` (`Assets/_Game/Art/Characters/ElTio/Materials/`): URP **Simple Lit**, opaco, suavidad 0,15 y especular tenue. Sombreado plano (facetas visibles, como tallado en mineral).
- **Textura de paleta** `Tio_Paleta.png` (4 × 4 celdas, 64 px, filtro point, sin mipmaps) y **emisión** `Tio_Emision.png` (solo la celda de los ojos), en `Assets/_Game/Art/Characters/ElTio/Textures/`. Cada pieza de la malla tiene sus UV en el centro de una celda.
- Proyecta y recibe sombras (no es niebla).

## Prefab

`Assets/_Game/Prefabs/Characters/ElTio_Visual.prefab` (en Characters: no es un enemigo). Es una **variante del FBX** `Assets/_Game/Art/Characters/ElTio/ElTio.fbx` (se actualiza al reexportar).

```
ElTio_Visual               (Animator, LOD Group)
├─ ElTio_LOD0              (SkinnedMeshRenderer, 2.848 tris)
├─ ElTio_LOD1              (SkinnedMeshRenderer, 1.092 tris)
└─ Model
   └─ Root
      └─ Hips
         ├─ Thigh_L → Shin_L → Foot_L
         ├─ Thigh_R → Shin_R → Foot_R
         └─ Spine → Chest
            ├─ Neck → Head → Jaw
            ├─ Arm_L → Forearm_L → Hand_L
            └─ Arm_R → Forearm_R → Hand_R   (la mano que recibe la ofrenda)
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. LOD Group: LOD0 hasta 12 % de pantalla, LOD1 hasta 1 %; tamaño 1,6 m.

### Colocación en el altar

En `Isla_Z2_MinaTio`, el altar `Altar_Tio` tiene el componente `TioAltarSite` con `Ancla_Tio` (sentado en el banco, +Z hacia la boca de la mina), `PuntoOfrenda`, `Luz_Velas` (`#FF8A3D`, 7 m, 2,2) y el placeholder de primitivas `Tio_Placeholder`.

**Pendiente:** poner `ElTio_Visual` como hijo de `Ancla_Tio` (local 0/0/0) y borrar `Tio_Placeholder`. No se hizo en F4-06 porque `Isla_Z2_MinaTio.prefab` tiene cambios sin guardar de otra tarea en curso, y porque `FixedIslandsZona2Builder` vuelve a crear el placeholder cada vez que se ejecuta. El cambio limpio es en el builder (@mundo) o en F4-12. Al colocarlo, comprobar que los pies apoyan en la tarima (si no, subir o bajar el modelo unos centímetros en Y local).

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/ElTio/Animations/ElTio.controller`. El Tío no camina ni combate, así que **no usa** el contrato de los ecos (`Speed`, `Attack`…): solo reposo y dos gestos.

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Bless` | trigger | Recibe una ofrenda y da la bendición |
| `Angry` | trigger | Le han robado (o le faltan al respeto) |

| Estado | Clip | Entra | Sale |
| --- | --- | --- | --- |
| Idle (por defecto) | `ElTio_Idle` (4,0 s, bucle) | — | Bless, Angry |
| Bless | `ElTio_Bless` (2,6 s) | `Bless` desde Idle | Idle al 95 %; Angry |
| Angry | `ElTio_Angry` (2,2 s) | `Angry` desde Idle o Bless | Idle al 95 % |

- [x] Idle: respira despacio, gira un poco la cabeza, la mandíbula se mueve apenas y los dedos tamborilean en las rodillas.
- [x] Bendición (`Bless`): se inclina un poco, adelanta la mano derecha hacia la ofrenda y asiente dos veces. **La mano llega a la ofrenda hacia 1,2 s**: buen momento para el VFX de la bendición (tonos tierra y cobre, nunca amarillo, [[style]] §5).
- [x] Enfado (`Angry`): se inclina con los cuernos por delante, abre la boca, aprieta los puños y el pecho tiembla (0,35–1,6 s).
- [ ] Mirar la ofrenda o a quien se acerca (giro de cabeza hacia un objetivo): si F4-12 lo quiere, se hace con un `LookAt` suave del hueso `Head` en `LateUpdate`, solo visual.

## Notas para @ia (F4-12)

- Dispara `Bless` al aceptar una ofrenda y `Angry` al detectar un robo, por RPC o por un cambio de estado en red, en cada cliente (es visual).
- El Animator puede dejarse con "Cull Update Transforms": fuera de cámara no hace falta animarlo.
- La interacción va en `Altar_Tio` (`IInteractable`), no en el prefab visual.

## Origen del modelo

- **Modelo procedural hecho con Blender por script**, sin Asset Store ni generador de IA. Reproducible con `ArtSource/Blender/ElTio/build_tio.py` (cabecera con el comando y las notas de diseño respetuoso) y el kit común `ArtSource/Blender/PersonajesZona2/z2kit.py`. El script también genera las dos texturas.
- En Unity: `ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs` (entrada `PersonajesZona2Setup.RunTio`), `PersonajesZona2Verify.cs` y `PersonajesZona2Capture.cs`.
- Ya sigue parte de la [[Dirección Rubber Hose]]: ojos grandes con pupilas en cuña y manos de tres dedos. Falta la tinta (contorno) de RH-06; si se pasa a `TintaEntorno`, mantener la paleta de tierra roja.
- **Si se quiere sustituir por un modelo de IA**, prompt (añadir al prompt base de [[style]] §4.2), y revisar el resultado con el mismo criterio de respeto:

  > low-poly stylized seated clay figure of the mine spirit of Bolivian miners, calm and dignified, sitting on a stone bench with hands resting on its knees, large head with two curved ringed horns, big round mineral eyes, open mouth, short goatee, pointed ears, a striped Andean woven shawl (aguayo) in magenta, green and orange over the shoulders, colorful paper streamers on the chest, red earth color, about 1.6 m tall seated, not scary, not a monster

## Comportamiento (resumen)

Vive en el altar de la mina de la isla `Isla_Z2_MinaTio`. Los jugadores pueden dejarle una ofrenda de recursos y él concede una bendición durante una noche: más daño, más estamina o menos consumo de aceite. Ignorarlo es neutral. Robarle hace más dura la noche siguiente. Ver [[GDD]] y [[Islas fijas de la Zona 2]]. La lógica es la tarea F4-12.

## Capturas

Día: a la izquierda en reposo junto a un guardafaros (1,8 m), sentado en un banco de 0,6 m; a la derecha, la bendición.

![[el-tio-dia.png]]

Noche, a la luz de las velas del altar (`#FF8A3D`): en reposo y enfadado.

![[el-tio-noche.png]]

## Relacionado

- Tareas: [[PROGRESS]] (F4-06 visual, F4-12 lógica)
- Guía visual: [[style]] §1.6, §2.1, §3.3 y §5
- Personajes: [[Vela]], [[Guardafaro]]
