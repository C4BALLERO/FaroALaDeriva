---
tipo: personaje
categoria: jugador
zona: todas
estado: en-unity
modelo: tripo
tris: 4199
tris_lod1: 1800
fecha: 2026-11-04
actualizado: 2026-12-06
tags: [personaje, jugador, guardafaro, tripo, rubber-hose]
---

# Guardafaro

> Los jugadores: los últimos cuidadores del faro a la deriva. Un solo modelo con 4 variantes de color de abrigo y sombrero, todos con la misma jugabilidad (ver [[GDD]], "Personajes" y "Jugador").

> [!info] Modelo de Tripo (desde el 2026-11-29)
> El guardafaro es el **náufrago generado por el usuario en Tripo** ([[Modelos de Tripo para personajes y ecos]]): calavera bajo un sombrero de ala ancha, abrigo largo rojo y raído, cinturón, cantimplora, cuerda y una mochila de cuero con petate. Sustituye al modelo propio de Blender ([[Modelos propios en Blender]]) **sin romper el contrato**: mismos prefabs (mismos GUID), mismos parámetros y estados del Animator, `Hand_R_Socket` para herramientas y armas, `CharacterAnimationEvents` y el Alma. Cómo se rehace: **Origen del modelo**.

![[guardafaro-tripo.png]]

Los 4 guardafaros de día (de izquierda a derecha, jugadores 1 a 4), de frente arriba y de espaldas abajo. Captura de Unity con `GuardafaroTripoVerify.Capture`, anterior al estilo Rubber Hose.

## Estilo Rubber Hose

> [!info] RH-06 (2026-12-06)
> El guardafaro pasa al estilo de dibujo animado de [[Dirección Rubber Hose]] **sobre el mismo modelo de Tripo**. Las referencias son [[Chispa Gris]] y [[Trepador]]. Mismo contrato: mismos prefabs (mismos GUID), Animator, clips, parámetros, `Hand_R_Socket` y tinte por jugador.

![[rh-guardafaro-dia.png]]

De día, los 4 colores con herramienta en la mano (hacha, pico, remo-garrote y espada de faro). Arriba el cuerpo entero y abajo un primer plano: el contorno rodea la silueta y las piezas que se solapan (sombrero, cuello, brazos, mochila) y no tapa la calavera.

![[rh-guardafaro-noche.png]]

De noche: quieto, andando, anticipación del golpe (aplastado) e impacto (estirado). El contorno de tinta separa la figura del fondo azul.

**Qué cambia**

- **Contorno de tinta `#211923`.** Es una pasada nueva del shader "Guardafaro Tinte", `InkOutline`: un casco invertido (Cull Front) con el mismo grosor en pantalla que los ecos.
  - `_OutlineWidth` 0,006 (fracción de media pantalla, unos 3 px a 1080p) hasta `_OutlineMaxWidth` 0,09 en clip: a lo lejos adelgaza.
  - Se activa con la opción `_Outline` (keyword `_GUARDAFARO_OUTLINE`). Sin ella, la pasada no dibuja nada.
  - Recibe la niebla de la escena, como el cuerpo.
- **Normales suaves para el casco.** El modelo tiene unas 70 aristas duras (LOD0: 70, LOD1: 74) y muchas costuras de UV: extruyendo por la normal de la malla, el casco se abriría ahí.
  - Al importar `GuardafaroTripo.fbx`, `GuardafaroOutlineNormals` (`Assets/_Game/Scripts/Player/Editor/`, un AssetPostprocessor) escribe en **UV3** la normal media de todas las copias de cada vértice, ponderada por el ángulo.
  - Va en el espacio tangente del propio vértice. La GPU deforma la normal y la tangente con el skinning, pero no las UV: así el contorno sigue a la animación.
  - `GuardafaroTripoVerify` comprueba que las copias de un vértice tienen la misma normal suave (máximo 0,02°).
- **Sombra dura de un corte.** Opción `_Toon` (keyword `_GUARDAFARO_TOON`), en la pasada principal y para todas las luces (también la linterna):
  - Corte en N·L = 0,1 (`_ToonCut`). La parte en sombra recibe el 35 % de la luz principal (`_ToonShade`) y la iluminada el 75 % (`_ToonLit`).
  - Sin el coseno de Lambert, con el 100 % el abrigo se saturaba de día: el 6,7 % de los píxeles quemados, frente al 1,2 % de antes. Con el 75 % queda en el 1,1 %.
  - La sombra proyectada también se corta en seco.
  - El corte usa la normal de la malla con un 25 % del mapa normal (`_ToonDetail`): las formas grandes mandan y los pliegues se notan un poco.
- **El tinte por jugador, el mapa normal (`_NORMALMAP`) y las texturas no cambian.** Los 4 materiales `GuardafaroTripo_P*` tienen las dos opciones activas.
- **Anticipación y recuperación del golpe.** Componente `AttackSquashStretch` (`Assets/_Game/Scripts/Player/`) en la raíz del prefab base, junto al Animator. Las variantes lo heredan.
  - Lee el estado `Attack` de la capa UpperBody y escala `Model` desde los pies, con el volumen constante.
  - Aplasta un 6 % en la anticipación, con la herramienta arriba (32 % del clip; la mano llega a lo más alto al 34 %).
  - Estira un 6 % en el impacto (45 %), rebota un poco (62 %) y vuelve a 1 al 85 %.
  - El clip **no cambia**: dura 0,5 s y el evento `AttackImpact` sigue a 0,225 s. Tampoco cambian `PlayerAnimator`, las colisiones ni la red: es solo visual, local y en `LateUpdate`. Probado en Play.

**Qué no se ha hecho**

- **Ojos ovalados con pupila en cuña y guantes de tres dedos:** no encajan con este modelo. Es una calavera con las cuencas vacías, y las manos son de hueso, con el puño derecho horneado en la malla para agarrar las herramientas. Para añadirlos habría que cambiar la malla y la textura, y rehacer la máscara de tinte, el horneado y el Avatar. Eso arriesga el Humanoid, los clips y `Hand_R_Socket`.
- **Extremidades en arco:** no se han retocado (opcional).
- **Retexturizar en Tripo** hacia un color más plano: no se ha usado. La máscara de tinte sale de detectar el rojo del abrigo en la textura de Tripo, y el mapa normal se hornea desde el original. Una textura nueva obliga a rehacer las dos cosas en Blender y a validar otra vez la máscara de los 4 colores. El look plano ya lo dan la sombra dura y el contorno.
- **Alma:** `Guardafaro_Alma.mat` sigue en Simple Lit transparente, sin contorno. El casco es opaco y se vería como una silueta negra dentro del fantasma.

## Silueta

Vertical, de proporciones humanas. Se reconoce de lejos por:

- **Sombrero de ala ancha** con cinta de cuero: su rasgo único ([[style]] §3.3).
- **Abrigo largo** hasta media pierna, con el bajo deshilachado.
- **Mochila grande** a la espalda con el petate enrollado encima: sobresale por detrás y por encima de los hombros, y no la lleva ningún otro personaje.

No debe confundirse con el [[Capitán de Niebla]] (tricornio anguloso, el doble de alto, sin piernas, bordes deshilachados): el guardafaro tiene piernas y botas visibles y un sombrero redondo.

**Prueba de silueta** (§3.1): **no se ha repetido** con este modelo. La de la ficha anterior era del placeholder.

## Tamaño

- Altura: **1,92 m** con el sombrero (malla de 0,00 a 1,92 m, medido en Unity). Cadera a 0,98 m.
- Ancho en reposo: ±0,66 m (brazos en A); al andar, unos 0,8 m.
- Pivote a los pies, 1 unidad = 1 m, Y arriba, mira hacia +Z.

## Paleta

El color sale de la textura de Tripo (horneada a 2048 px). Solo el **abrigo** y el **sombrero** cambian por jugador, con los colores de [[style]] §1.7:

| Jugador | Abrigo | Sombrero | Prefab | Material |
| --- | --- | --- | --- | --- |
| 1. Rojo bermellón | `#C0392B` | `#7A2219` | `Guardafaro_Visual_P1_Rojo` | `GuardafaroTripo_P1_Rojo` |
| 2. Verde hoja | `#4FAE5A` | `#2E6B37` | `Guardafaro_Visual_P2_Verde` | `GuardafaroTripo_P2_Verde` |
| 3. Violeta | `#8E6AD6` | `#5A3E96` | `Guardafaro_Visual_P3_Violeta` | `GuardafaroTripo_P3_Violeta` |
| 4. Hueso | `#EDE6D6` | `#8A7F70` | `Guardafaro_Visual_P4_Hueso` | `GuardafaroTripo_P4_Hueso` |

Comunes a los cuatro (de la textura, sin tinte): calavera y manos de hueso, pantalón gris oscuro, botas, cinturón, mochila y cantimplora de cuero, bufanda de lana cruda, botones y hebillas. Brillo propio: ninguno (solo su linterna, con el color del faro `#FFD34D`). Ningún color de abrigo cae en la banda amarilla del faro ([[style]] §1.4): lo comprueba `GuardafaroTripoVerify`.

> [!warning] El hueso se ve muy blanco
> Con luz de cielo azul el abrigo hueso queda casi blanco y frío (ver la captura de día). Sigue distinguiéndose de los otros tres por valor, como pide [[style]] §1.7.

## Modelo

Malla de Tripo reducida con Blender (decimado "collapse"), una pieza y un material.

| | Tris | Vértices (Unity) | Notas |
| --- | --- | --- | --- |
| Original de Tripo | 21.290 | — | `ArtSource/Tripo/Guardafaro/` (no se toca) |
| **LOD0** | **4.199** | 6.036 | UV nuevas (smart project) y texturas horneadas desde el original |
| **LOD1** | **1.800** | 3.108 | Decimado del LOD0 con sus mismas UV y texturas |

- **Presupuesto** ([[style]] §2.1): el LOD0 cumple el límite de 5.000, pero **supera el objetivo de 3.500** (4.199): la mochila, la cuerda, la cantimplora y las hebillas pierden forma por debajo de unos 4.000. El LOD1 (1.800) cumple el límite de 2.000. Con 4 jugadores son 16.800 tris de cerca y 7.200 de lejos.
- **LOD Group** en `Model`: LOD0 hasta el 6 % de la altura de pantalla (unos 28 m con FOV 60°) y LOD1 hasta el 0,2 %, como antes.
- **Manos:** la derecha está **cerrada en puño** (agarre de herramientas y armas) y la izquierda medio cerrada; la pose se horneó en la malla porque el rig ya no lleva dedos.

## Materiales

- **Shader propio `FaroALaDeriva/Guardafaro Tinte`** (`Assets/_Game/Art/Characters/Guardafaro/Shaders/GuardafaroTint.shader` + `GuardafaroTintInput.hlsl`). Es una copia del Simple Lit de URP 17.5 (mismos pases: sombras, profundidad, normales, GBuffer, meta) que solo cambia el color base:
  - Dentro de la máscara, el color es `color de la variante × luminancia de la textura / luminancia media`. El canal R es el abrigo y el G el sombrero.
  - Así se conserva el detalle de la textura (desgaste, costuras, manchas, sombra horneada de los pliegues) y solo cambia el tono.
  - Fuera de la máscara, la textura queda tal cual.
  - Las luminancias medias del abrigo (0,0593) y del sombrero (0,0549) las mide Blender y van en el material (`_CoatRef`, `_HatRef`).
- **Un material por variante** (4), todos con las mismas texturas. Son compatibles con el SRP Batcher: sin `MaterialPropertyBlock` ni instancias en tiempo de ejecución. Cada jugador ve su variante porque `PlayerVisual` instancia el prefab de su hueco (`PlayerIdentity.SlotIndex`, en red), como antes.
- **Texturas** (`Textures/GuardafaroTripo_*.png`):
  - Color: 2048, BC7, sRGB.
  - Normal: 1024, BC5. Horneado en tangente (MikkTSpace, OpenGL) del original de 21.290 tris al LOD0.
  - Máscara: 1024, BC7 lineal. R abrigo, G sombrero.
  - Todas con mipmaps y filtro bilineal.
- **Máscara de tinte.** La genera `gt_mesh.py`:
  1. Detecta el rojo del abrigo en la textura por tono, saturación y brillo.
  2. Decide por cara (la media de la cara y la mayoría de sus vecinas) y separa el sombrero del abrigo por la altura.
  3. Quita las islas de la mochila (el cuero es rojizo), las manchas de las botas y las caras sueltas.
  4. Hornea el resultado al LOD0. La mochila, el cuero, las botas, la piel, el pantalón y la bufanda no se tiñen.
- **Mate**, como el modelo anterior: sin especular ni emisión.
- **Máscara PBR (metal y suavidad): no se ha derivado.** La textura de Tripo solo trae color, y separar el latón y el cuero con fiabilidad pedía más trabajo. Queda el mapa normal.
- **Alma:** `PlayerSoulVisual` sigue igual. Copia `_BaseMap` (este shader lo tiene) en una instancia de `Guardafaro_Alma.mat`, transparente y sin sombra. Probado en Play.

![[guardafaro-tripo-alma.png]]

El Alma en la cubierta del faro (partida sin conexión).

## Prefabs

| Prefab | Qué es |
| --- | --- |
| `Assets/_Game/Prefabs/Characters/Guardafaro_Visual.prefab` | Base (mismo GUID). Raíz `Guardafaro_Visual` con el `Animator` (Avatar Humanoid y `GuardafaroTripo.controller`), `CharacterAnimationEvents` y `AttackSquashStretch` (Rubber Hose). Hijo `Model` con el esqueleto de Tripo, `Guardafaro_LOD0` y `Guardafaro_LOD1` (`SkinnedMeshRenderer`, `SkinQuality.Bone4`, raíz `Hips`; los mismos objetos de antes) y el `LOD Group`. |
| `Guardafaro_Visual_P1_Rojo` … `P4_Hueso` | Variantes (mismos GUID). Solo cambian el material de los 2 renderers. |

`PlayerConfig.visualVariants`, `Player.prefab` y `Mar.unity` no cambian.

```
Guardafaro_Visual            (Animator Humanoid, sin root motion, Cull Update Transforms; CharacterAnimationEvents, AttackSquashStretch)
└─ Model                     (LOD Group)
   ├─ Guardafaro_LOD0        (4.199 tris)
   ├─ Guardafaro_LOD1        (1.800 tris)
   └─ Hips
      ├─ Spine ─ Chest ─ UpperChest
      │                   ├─ Neck ─ Head
      │                   ├─ Left_Shoulder ─ Left_UpperArm ─ Left_LowerArm ─ Left_Hand
      │                   └─ Right_Shoulder ─ Right_UpperArm ─ Right_LowerArm ─ Right_Hand
      │                                                                          └─ Hand_R_Socket
      ├─ Left_UpperLeg ─ Left_LowerLeg ─ Left_Foot ─ Left_Toes
      └─ Right_UpperLeg ─ Right_LowerLeg ─ Right_Foot ─ Right_Toes
```

- Los huesos del modelo de Blender (`Torso`, `Arm_*`, `Hat`, `Coat_*`…) ya no existen. Ningún script los usaba; `Hand_R_Socket` se busca por nombre.
- Solo visual: sin `NetworkObject`, colliders ni cámara.

## Rig

**Humanoid, 22 huesos, sin dedos.** El rig de Tripo traía 67 (dedos, ojos, `Neck_Twist_A` y puntas `*End`): se quitaron y sus pesos pasaron al hueso padre que queda. Unity mapea los 22 en el Avatar (`Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`, hombros, brazos, antebrazos, manos, muslos, piernas, pies y dedos de los pies), creado desde el propio FBX. Cumple el máximo de 45 de la guía.

- Reposo en A (brazos a unos 45°), tal como lo trae Tripo.
- Pesos: 4 influencias como máximo, normalizadas.

### Anclaje de la mano (`Hand_R_Socket`)

- Es el mismo objeto de antes, ahora hijo de `Right_Hand`, en el **centro del puño**: (0,001; 0,117; 0,015) respecto a la muñeca.
- Su +Z sigue el hueco del puño (del meñique al índice) y su +Y apunta a la muñeca. La convención no cambia: la herramienta se cuelga con posición y giro locales a cero, el origen en el agarre y +Z hacia la punta (`EquippableData`).
- En Idle la herramienta apunta adelante y un poco hacia arriba: +Z = (−0,24; 0,15; 0,96). En el modelo anterior apuntaba unos 30° hacia abajo.
- En el impacto del golpe queda horizontal: +Z = (−0,34; 0,02; 0,94), con la mano a 0,84 m.

![[guardafaro-tripo-herramientas.png]]

Las 7 herramientas y armas en la mano (hacha, pico, red, remo-garrote, arpón, espada de faro y linterna). Arriba en reposo y abajo en el impacto del golpe.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Guardafaro/Animations/GuardafaroTripo.controller`. Es una copia del anterior (`Guardafaro.controller`, que queda sin uso) con los clips del FBX nuevo. Los clips son Humanoid, a 60 fps, con la raíz horneada en la pose (sin root motion).

**Parámetros** (los mismos 11, ninguno nuevo): `Speed`, `IsGrounded`, `Jump`, `IsSwimming`, `Attack`, `AttackSpeed`, `Hit`, `Die`, `Stunned`, `SeatPose` y `Rowing`, con los mismos tipos y valores por defecto.

**Estados y clips**

| Estado | Clip | De dónde sale |
| --- | --- | --- |
| Idle | `Guardafaro_Idle` (15,3 s, bucle) | Tripo `idle` |
| Locomotion | Blend tree por `Speed`: `Walk` a 1,17 m/s (×1,00), `Run` a 4 m/s (×0,94) y `Run` a 7 m/s (×1,64) | Tripo `walk` (1,17 m/s) y `run` (4,26 m/s), sin desplazamiento |
| Jump / Fall | `Guardafaro_Jump` (0,35 s) / `Guardafaro_Fall` (0,6 s, bucle) | Guardafaro de Blender (retarget) |
| Swim | Blend tree: `SwimIdle` a 0 y `Swim` a 2 m/s | Guardafaro de Blender (retarget) |
| Row, Sit, Helm | `RowIdle`/`Row` por `Rowing`, `Sit`, `Helm` (`SeatPose` 1, 2, 3) | Guardafaro de Blender (retarget) |
| **Die** (nuevo) | `Guardafaro_Die` (5,5 s): cae de bruces | Tripo `defeat_03`. Any State con el trigger `Die`; vuelve a Idle al terminar |
| UpperBody / Attack | `Guardafaro_Attack` (0,5 s, impacto al 45 %, evento `AttackImpact` a 0,225 s) | Guardafaro de Blender (retarget) |
| **UpperBody / Hit** (nuevo) | `Guardafaro_Hit` (1,7 s) | Tripo `hit_to_body_02`. Any State con el trigger `Hit`; vuelve a Empty al 85 % |

- **Capa UpperBody:** máscara Humanoid `GuardafaroTripo_UpperBody.mask` (tronco, cabeza, brazos y manos; fuera la raíz, las piernas y el IK de los pies). Se puede golpear andando o corriendo (probado).
- **Golpe:** el `chop` de Tripo (a dos manos) se probó y se descartó. En el impacto deja el mango vertical en la mano derecha y la herramienta apunta hacia arriba. Se usa el golpe del Guardafaro de Blender, pensado para `Hand_R_Socket`. Las constantes de `PlayerAnimator` (0,5 s, 45 %, 0,225 s) no cambian.
- **Retarget** de los clips del Guardafaro de Blender (en Blender, `gt_anim.py`):
  - Usa rotaciones en espacio mundo, con un marco de reposo por hueso: los brazos del modelo de Blender cuelgan rectos y los de Tripo están en A.
  - El `Torso` se reparte entre `Spine`, `Chest` y `UpperChest`.
  - La cadera se escala por la altura de la cadera.
  - La mano derecha se alinea para que el mango del puño coincida con el socket anterior.
- **Andar y correr:** el `walk` de Tripo es un paseo de 1,17 m/s. A 4 m/s (`walkSpeed` de `PlayerConfig`) el guardafaro trota con el clip de correr, y a 7 m/s esprinta. El Alma (1,5 m/s) anda.
- **Clips de Tripo sin usar** (fuera del FBX final): `box_01` (puñetazo), `chop` y `slash` (son iguales), `hit_to_head`, `jump_down`, `sit` (sentado en una silla), `surf` y `swim` (horizontal; el nado del juego necesita la cabeza fuera del agua).

**Medido en la simulación de `GuardafaroTripoVerify`** (Animator real, pasos de 0,02 s):

| Clip | Medida |
| --- | --- |
| Idle | El punto más bajo de la malla, entre −0,003 y −0,002 m |
| Andar | Entre −0,017 y −0,004 m |
| Correr a 4 m/s | Entre −0,010 y 0,038 m |
| Golpe | La mano sube a 1,90 m en la anticipación (1,80 m con el aplastado de `AttackSquashStretch`, al 34 % del clip); `Model` a ×0,94 de alto en la anticipación y ×1,06 en el impacto |
| SwimIdle | Hombros a 1,43–1,47 m y cabeza a 1,73 m como mínimo (agua a 1,3 m) |
| Swim | Hombros a 1,48–1,53 m y cabeza a 1,77 m |
| Row y Sit | Cadera a 0,38 m de la raíz |
| Helm | Manos a 1,31–1,38 m de altura y 0,46 m por delante |
| Die | Cabeza a 0,29 m |

Ningún estado queda en la pose de reposo (en A) ni en T.

**Lista**

- [x] Idle, andar, correr (Tripo).
- [x] Saltar y caer, nadar y flotar, remar, pasajero y timón (Guardafaro de Blender retargeteado).
- [x] Golpe en la capa UpperBody (recolección, herramientas y combate).
- [x] Recibir golpe (`Hit`) y morir (`Die`): estados listos, **sin código que dispare los triggers**.
- [ ] Aturdido (`Stunned`): sin estado.
- [ ] Trepar escaleras ([[GDD]], "Jugador").
- [ ] Recolectar con animación propia (talar, picar) e interactuar: la recolección usa el golpe `Attack`.

![[guardafaro-tripo-poses.png]]

De izquierda a derecha: flotar, nadar, remar, sentado, timón, Hit y Die (fuera del agua y sin bote, para ver la pose).

![[guardafaro-tripo-noche.png]]

De noche: quieto, andando, corriendo y golpeando. Los cuatro colores se siguen distinguiendo.

## Pruebas en Unity (2026-11-29)

Escenario MPPM `DosJugadores` con un solo `PlayModeScenarioManager.Start()`: primero sin conexión (`StartOfflineTest`) y después, en la misma sesión de Play, `LeaveGame` + `CreateGame` con el clon unido solo.

**Sin conexión** (`GameMode.Single`):

- Andar y correr: estado Locomotion con `Speed` 3,98.
- Recolectar: con el hacha en la palmera de la isla 0, golpe en UpperBody y +2 de madera.
- Golpear: con el remo-garrote, golpe al aire.
- Nadar: estado Swim, con el sombrero y la cabeza fuera del agua.
- Bote: al subir como remero el estado sigue en Idle, porque `SeatPose` aún no lo escribe el código. Escribiéndolo a mano, la pose Row queda sentada en el banco con las manos hacia los remos (captura abajo).
- Timón: con 3 pisos (`FloorsDebug.SetFloors(3)`), al tomarlo y con `SeatPose` = 3 a mano, las manos quedan a 1,35 m de altura y 0,47 m por delante de `PuntoTimonel`.
- Morir: daño de 1.000 → Alma (material de Alma en los dos LOD, sin sombra y sin el arma en la mano). El trigger `Die`, puesto a mano, reproduce la caída.
- Consola sin errores ni avisos.

**En red** (host y clon de MPPM):

- Cada jugador con su color en las dos instancias: en el host, P1 rojo (local) y P2 verde (remoto); en el clon, P2 verde (local) y P1 rojo (remoto).
- El clon ve andar y golpear al host, y el host ve lo mismo del clon.
- Consola del host sin errores. En el clon, un solo error: `FileNotFoundException` de `Packages/manifest.json`. Lo provocó la herramienta de pruebas al ejecutar scripts en el clon, no el juego.

![[guardafaro-tripo-juego.png]]

En la partida en red, vista del host: su guardafaro rojo con el remo-garrote y el del clon en verde, con su nombre.

## Notas para @red

- **Asientos y timón:** igual que con el modelo anterior, `PlayerAnimator` todavía no escribe `SeatPose` ni `Rowing`. Mientras no lo haga, el guardafaro va de pie en el bote y al timón. El código propuesto está en la ficha anterior (sigue valiendo):

  ```csharp
  // 0 de pie, 1 remero, 2 pasajero, 3 timón
  int seat = passenger.IsSeated ? (passenger.Seat == BoatSeat.Rower ? 1 : 2) : (helmsman.AtHelm ? 3 : 0);
  animator.SetInteger("SeatPose", seat);
  animator.SetFloat("Rowing", seat == 1 && boat != null ? Mathf.Clamp01(boat.Oars.magnitude) : 0f, 0.15f, Time.deltaTime);
  ```

- **Hit y Die:** hay estados para los dos triggers, pero ningún código los dispara.
  - `Hit` se puede disparar en todas las instancias cuando baja la vida (contador en red), como `PlayAttack`.
  - `Die` deja al guardafaro tumbado 5,5 s y vuelve a Idle. Hay que decidir si se dispara al pasar a Alma: el Alma se puede mover mientras tanto.
- **Umbrales de `Speed`:** las transiciones no cambian (`Less 0,1` / `Greater 0,0999`). Los umbrales del blend tree sí: andar a 1,17 m/s y correr a 4 y 7 m/s. Si cambian `walkSpeed` o `runSpeed`, hay que repetir `GuardafaroTripoSetup` (calcula los timeScale desde el json).
- Sigue valiendo lo de F1-03: resetear el trigger `Jump` al aterrizar, no depender de la animación (Cull Update Transforms) y no usar root motion.

## Comportamiento (resumen)

Movimiento en tercera persona: caminar, correr, saltar, nadar y trepar escaleras. Vida 100 y estamina 100. Al morir cae como "Alma" y reaparece en el faro a los 15 s. Ver [[GDD]].

## Origen del modelo

Modelo del usuario generado en Tripo (`ArtSource/Tripo/Guardafaro/`, ver `ArtSource/Tripo/LEEME.md`). Se adapta con scripts reproducibles y no se modifica el original.

**Cómo se regenera** (desde la raíz del repositorio):

1. **Blender** (unos 20 s):
   `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/Guardafaro_Tripo/build_guardafaro_tripo.py`
   - Escribe `Assets/_Game/Art/Characters/Guardafaro/GuardafaroTripo.fbx`, las 3 texturas `Textures/GuardafaroTripo_*.png`, `ArtSource/Blender/Guardafaro_Tripo/guardafaro_tripo.json` (socket, referencias del tinte, velocidades de los clips) y `GuardafaroTripo.blend`.
   - Opciones después de `--`: `--no-blend` y `--no-bake` (no rehace las texturas).
   - Lee los clips de `ArtSource/Blender/Guardafaro/Guardafaro.blend`.
2. **Unity:**
   `unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroTripoSetup.cs" --entry "GuardafaroTripoSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300`
   Configura las texturas y el importador (Avatar Humanoid), los materiales, la máscara, el controller, el prefab base y las variantes. Se puede repetir.
3. **Comprobación:** `GuardafaroTripoVerify.cs` (entrada `GuardafaroTripoVerify.Run`; debe terminar en `ERRORES: 0`). Las capturas de esta ficha salen de las entradas `GuardafaroTripoVerify.Capture` y `GuardafaroTripoVerify.CaptureRubberHose` (`rh-guardafaro-*`).
   - Solo el estilo Rubber Hose, sin tocar el importador ni el controller: entrada `GuardafaroTripoSetup.RunRubberHose`. Reimporta el FBX (normal suave en UV3), actualiza los materiales y pone `AttackSquashStretch` en el prefab base. `GuardafaroTripoSetup.Run` también lo hace.
4. **Revisión en Blender** (opcional): `gt_review.py` sobre el `.blend` (4 colores, máscara, LOD1, mano, hoja de poses) y `gt_sheet.py` / `gt_inspect.py` para mirar el FBX de Tripo.

| Script | Qué hace |
| --- | --- |
| `build_guardafaro_tripo.py` | Punto de entrada. Escala de 1,0 a 1,92 m, ejes de Unity, una toma de reposo para el Avatar y export |
| `gt_rig.py` | Puño derecho y mano izquierda, la pose como reposo, de 67 a 22 huesos y centro del puño (socket) |
| `gt_mesh.py` | Máscara de tinte (zonas por cara e islas), LOD0 y LOD1, UV y horneado en Cycles (color, máscara, normal) |
| `gt_anim.py` | Clips de Tripo (en el sitio y recortes) y retarget de los del Guardafaro de Blender |
| `gt_util.py` | Rutas, presupuesto y constantes |

**Modelos anteriores, obsoletos (no se han borrado):**

- **Guardafaro de Blender:** `ArtSource/Blender/Guardafaro/` y `Guardafaro.fbx`, con `Guardafaro.controller`, `Guardafaro_UpperBody.mask`, los materiales `Guardafaro_P*.mat` y las paletas. Solo se usa `Guardafaro.blend`, como fuente de los clips retargeteados.
  - `GuardafaroBlenderSetup.Run` responde `SKIP` mientras exista `GuardafaroTripo.fbx`. Con `ForceBlender = true` volvería al modelo de Blender.
  - `GuardafaroBlenderVerify.cs` ya no vale.
- **Placeholder:** `GuardafaroBuilder` (responde `SKIP`), `GuardafaroVerify` y `GuardafaroCapture`, con sus mallas y clips `.anim`.

## Relacionado

- Guía visual: [[style]] (§1.7 paleta, §2 presupuesto, §3 siluetas)
- Decisiones: [[Modelos de Tripo para personajes y ecos]] · [[Modelos propios en Blender]] · [[Adelantar F1 sin Fusion]]
- Personajes: [[Vela]] · [[Capitán de Niebla]] · [[Medusa Madre]] · [[Chispa Gris]] · [[Trepador]]
- Diseño: [[Bote de remos]] · [[Nodos de recursos]]
- Tareas: [[PROGRESS]]
