---
tipo: personaje
categoria: jugador
zona: todas
estado: en-unity
modelo: blender
tris: 4384
fecha: 2026-11-04
actualizado: 2026-11-26
tags: [personaje, jugador, guardafaro]
---

# Guardafaro

> Los jugadores: los últimos cuidadores del faro a la deriva. Un solo modelo con 4 variantes de color de abrigo y sombrero, todos con la misma jugabilidad (ver [[GDD]], "Personajes" y "Jugador").

> [!info] Modelo propio en Blender
> Desde el 2026-11-26 el modelo, el rig y los clips salen de scripts de Blender ([[Modelos propios en Blender]]). Sustituye al placeholder por código sin cambiar los prefabs (mismos GUID), el Animator, sus parámetros, los materiales ni el `Hand_R_Socket` que usan las armas. Cómo se rehace: **Origen del modelo**.
>
> **Pasada de detalle (2026-11-26):** cara con mandíbula, arcos ciliares, nariz, orejas, pelo, patillas y barba corta; manos en mitón con pulgar; abrigo con aberturas, pliegues, solapas abombadas y reborde en el cuello; bufanda, morral con la llave del faro, sombrero con hendidura y hebilla, y botas con cordones y tacón. Pasa de 3.330 a 4.384 triángulos. El detalle, en **Modelo**.

![[guardafaro-blender.png]]

## Silueta

Vertical, de proporciones humanas y bordes limpios. Se reconoce de lejos por dos rasgos:

- **Abrigo largo en trapecio**: estrecho en los hombros y abierto hasta las rodillas, con abertura delantera que se abre hacia el bajo.
- **Sombrero de ala ancha y redonda**: es su rasgo único ([[style]] §3.3). El ala está exagerada un 25 % (0,76 m de diámetro) para que sobreviva a la distancia y al LOD1. El borde del ala sube un poco a los lados.

No debe confundirse con el [[Capitán de Niebla]], que también lleva sombrero y abrigo: el Capitán mide el doble, su tricornio es anguloso, no tiene piernas y sus bordes se deshilachan. El guardafaro siempre tiene piernas y botas visibles bajo el abrigo y un sombrero redondo.

**Prueba de silueta** (§3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, 1080p, FOV vertical 60°. Medido en Unity: el personaje mide **90 px** de alto. De izquierda a derecha: quieto de frente, quieto de perfil, corriendo de perfil y cayendo de frente. El ala del sombrero, el trapecio del abrigo y las piernas se leen en las cuatro (recorte de la imagen de 1920×1080):

![[guardafaro-silueta.png]]

## Tamaño

- Altura: **1,8 m** hasta la coronilla; **1,92 m** con el sombrero puesto (medido en la malla: 0,00 a 1,92 m).
- Ancho: 0,8 m en el bajo del abrigo; ala del sombrero de 0,76 m.
- Pivote a los pies, 1 unidad = 1 m, Y arriba, mira hacia +Z.

## Paleta

Colores de [[style]] §1.7. Los abrigos van de más oscuro a más claro (L 0,14 · 0,21 · 0,33 · 0,79) para distinguirse también con daltonismo y bajo la luz azul de la noche.

| Jugador | Abrigo | Sombrero | Prefab |
| --- | --- | --- | --- |
| 1. Rojo bermellón | `#C0392B` | `#7A2219` | `Guardafaro_Visual_P1_Rojo` |
| 2. Verde hoja | `#4FAE5A` | `#2E6B37` | `Guardafaro_Visual_P2_Verde` |
| 3. Violeta | `#8E6AD6` | `#5A3E96` | `Guardafaro_Visual_P3_Violeta` |
| 4. Hueso | `#EDE6D6` | `#8A7F70` | `Guardafaro_Visual_P4_Hueso` |

Comunes a los cuatro:

| Uso | Color (hex) |
| --- | --- |
| Pantalón, suelas, tacones y ojos | `#3B3F47` |
| Botas, cinturón, cinta del sombrero, tapa y correa del morral, lengüeta de las botas y boca | `#4A3528` |
| Hebillas, botones, insignia y llave de latón | `#8F7650` |
| Piel | `#C68E6A` |
| Pelo, cejas, patillas y barba | `#3A2A21` (nuevo) |
| Cuero claro: cuerpo del morral y cordones de las botas | `#7A5236` (nuevo) |
| Lana cruda: bufanda | `#CDBB9A` (nuevo) |
| Piel en sombra: concha de las orejas | `#A8714F` (nuevo) |
| Brillo / núcleo | Ninguno. Solo su linterna, cuando la use (color del faro, `#FFD34D`) |

Las cuatro celdas nuevas son comunes a las cuatro variantes: cada una sigue cambiando solo abrigo y sombrero. Ninguna cae en la banda amarilla del faro ([[style]] §1.4); lo comprueba `GuardafaroBlenderVerify`.

El cuello alto, las solapas, los puños vueltos, las tapas de los bolsillos, la trabilla trasera y el forro del faldón usan la celda del **sombrero**: son el tono oscuro del mismo color, así que cada variante sigue cambiando solo dos celdas.

Ningún guardafaro usa amarillo, cian, azul oscuro ni gris oscuro: son colores del faro y de la Bruma.

## Modelo

Malla low-poly de una pieza, con sombreado plano y un solo material. Se modela en coordenadas de Unity con scripts de Python (ver **Origen del modelo**).

| Pieza | Detalle | Tris LOD0 | Tris LOD1 |
| --- | --- | --- | --- |
| Abrigo | Torso; faldón en trapecio de doble capa, partido en dos mitades con abertura delantera y **abertura trasera** (costura arriba, abierta por debajo de 0,74 m) y **pliegues** detrás hacia el bajo; cinturón con hebilla, pasador y punta; **cuello alto con reborde enrollado**, que se abre hacia arriba; **solapas abombadas**; tapeta en relieve; doble botonadura de 6 **botones octogonales en relieve**; 2 bolsillos con **tapa en punta y botón**; trabilla trasera con 2 botones | 1.290 | 504 |
| Cabeza | Cuello; cabeza con **mandíbula cuadrada** y barbilla; **arcos ciliares**, cejas caídas hacia fuera, ojos, **nariz** con puente y aletas, **orejas con concha** más oscura, **pelo** bajo el sombrero con mechones en la nuca, **patillas**, **barba corta** de oreja a oreja (deja libre la boca) y media sonrisa | 612 | 206 |
| Sombrero | Ala de 0,76 m ondulada (baja un poco por delante) con **reborde enrollado**; cinta de cuero con **hebilla lateral** e insignia de farol; **copa con hendidura** arriba y **pellizcos** delante | 742 | 330 |
| Brazos (×2) | Manga; puño vuelto con **botón**; **mano en mitón**: dorso, **pulgar** separado y **dos bloques de dedos** (índice-corazón y anular-meñique) cerrados alrededor del agarre de `Hand_R_Socket` | 362 c/u | 149 c/u |
| Piernas (×2) | Pantalón; bota alta con vuelta, **suela con canto**, **tacón**, **lengüeta y 3 cordones** | 408 c/u | 156 c/u |
| Bufanda | Vuelta al cuello dentro del cuello alto (baja por delante para pasar bajo la barbilla), nudo y dos puntas sobre el pecho | 112 | 60 |
| Morral | Sobre el faldón, detrás a la izquierda: cuerpo, tapa, hebilla, correa hasta el cinturón y **llave del faro** en una anilla | 88 | 24 |
| **Total** | | **4.384** | **1.734** |

- **Presupuesto** ([[style]] §2.1): 4.384 triángulos en LOD0 (límite 5.000; por encima del objetivo de 3.500, a propósito, para esta pasada de detalle) y 1.734 en LOD1 (límite 2.000; el 40 % del LOD0). Medido en Unity: 7.856 y 3.106 vértices por las normales por cara.
- **LOD Group** en `Model`: LOD0 hasta el 6 % de la altura de pantalla (unos 28 m con FOV 60°, calculado) y LOD1 hasta el 0,2 %.
  - El LOD1 conserva el ala del sombrero, el trapecio del abrigo, las piernas, las botas, la bufanda (anillo, nudo y una punta), el morral (cuerpo y tapa) y una barba simple.
  - Pierde botones, solapas, cejas, orejas con concha, bolsillos, cordones, tacón, reborde del ala, hebilla del sombrero, la llave y la abertura trasera.
- **Altura y silueta:** las medidas no cambian (malla de 0,00 a 1,92 m y ±0,40 m de ancho, medido en Unity). La prueba de silueta a 20 m (90 px) es de antes de esta pasada y **no se ha repetido**. El contorno exterior es el mismo: el morral no sobresale del trapecio del abrigo.

### Pesos de las piezas nuevas

Cada pieza nueva copia los pesos de lo que tiene debajo, para moverse con ello:

- **Bufanda:** abajo, `Torso`; arriba se acerca a los pesos del cuello (`Torso` y `Head`). El nudo y las puntas van con `Torso`.
- **Morral y llave:** rígidos con `Coat_BL` (faldón trasero izquierdo). Cuando el faldón se levanta al correr o se pliega sobre el banco al sentarse, el morral se levanta con él. La correa es un solo tramo: abajo va con el morral y arriba con el cinturón (`Hips` y `Torso`), por fuera de la bisagra del faldón.
- **Faldón:** ahora cada mitad sigue a su pierna (antes las dos mitades se mezclaban en el centro). Así se abren la abertura delantera y la trasera al andar.
- **Barba, pelo, orejas, cejas y nariz:** `Head`. **Mano:** `Hand_*`. **Cordones, lengüeta y tacón:** como la bota (`Shin_*` y `Foot_*`).

**Prueba de cruces** (bufanda y morral contra el cuerpo):

- **En Blender**, `gf_check.py` (lo llama `build_guardafaro.py`): 10 poses por clip en los 12 clips.
  - Medido: como mucho 4,9 mm dentro (morral en Row) y 4,7 mm (bufanda en Swim). Tolerancia: 5 mm.
  - Cuenta como cuerpo el abrigo sin forro, la cabeza, los brazos y las piernas.
- **En Unity**, `GuardafaroBlenderVerify` hornea el LOD0 en 10 momentos de Idle, Walk, Run, Jump, Fall, Attack, Swim, SwimIdle, Row, RowIdle, Sit y Helm.
  - Medido: como mucho 4,6 mm (bufanda en Swim) y 0 mm el morral. Límite: 10 mm.
  - Aquí cuenta como cuerpo el abrigo, el pantalón y la piel (no el cuello alto ni las solapas). Del morral mira el cuerpo, no la correa.

![[guardafaro-detalle.png]]

Primer plano (render de Blender): de frente, de perfil y de espaldas.

## Materiales

- **Un material por variante** (4 en total), shader `Universal Render Pipeline/Simple Lit`, compatible con el SRP Batcher, sin `MaterialPropertyBlock` y sin GPU Instancing. Son los mismos materiales y texturas que tenía el placeholder: no se ha cambiado ninguno.
- Cada material usa una **textura de paleta** de 64×64 px (cuadrícula 4×4 de celdas de 16 px, filtro Point, sin mipmaps, compresión High Quality con BC7 forzado en Standalone, como pide [[style]] §2.3). Las celdas son: abrigo, sombrero, pantalón, cuero, latón, piel, pelo, cuero claro, lana y piel en sombra (0 a 9); las 6 libres (10 a 15) son magenta para detectar UV mal colocadas. Todas las UV de la malla caen en el centro de una de las 10 celdas usadas (lo comprueba `GuardafaroBlenderVerify`).
- Las 4 paletas solo cambian las celdas de abrigo y sombrero. Recolorear una variante es editar su PNG. Las celdas comunes (2 a 9) las escribe `ArtSource/Blender/Guardafaro/paleta_guardafaro.py` (Python con Pillow) en las cuatro.
- Sin emisión y sombreado plano (normales por cara, importadas del FBX).
- **Especular apagado:** `_SpecularHighlights = 1`. En Simple Lit es el enum `SpecularSource`, donde 0 activa el especular y 1 lo apaga. Los materiales no tienen ningún keyword activo.
- Archivos: `Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P*.mat` y `Textures/Guardafaro_Paleta_P*.png`.
- **Alma:** `PlayerSoulVisual` cambia en tiempo de ejecución el material de cada renderer por una copia de `Guardafaro_Alma.mat` (transparente, cola 3000). Funciona igual con los `SkinnedMeshRenderer` del modelo nuevo (probado en Play, también después de la pasada de detalle). Al ser transparente se ven las capas interiores (forro del faldón, cuello, la vuelta de la bufanda), igual que pasaba con el placeholder.

## Prefabs

| Prefab | Qué es |
| --- | --- |
| `Assets/_Game/Prefabs/Characters/Guardafaro_Visual.prefab` | Base. Raíz `Guardafaro_Visual` con el `Animator` y `CharacterAnimationEvents` (receptor de eventos de animación, solo visual); hijo `Model` con el esqueleto, `Guardafaro_LOD0` y `Guardafaro_LOD1` (`SkinnedMeshRenderer`) y el `LOD Group`. Material del jugador 1. |
| `Guardafaro_Visual_P1_Rojo` … `P4_Hueso` | Prefab variants de la base. Solo cambian el material de los 2 renderers, con un override explícito en las cuatro (también en P1, aunque use el mismo material que la base). El Animator se hereda sin overrides. |

Los GUID de los 5 prefabs no cambian: `PlayerConfig.visualVariants` y `Player.prefab` siguen apuntando a ellos.

Jerarquía (las rutas importan: los clips animan estos nombres). Los objetos que ya tenía el placeholder conservan el nombre, el pivote y el fileID; ahora son huesos y ya no llevan mallas:

```
Guardafaro_Visual            (Animator, sin root motion; CharacterAnimationEvents)
└─ Model                     (LOD Group)
   ├─ Guardafaro_LOD0        (SkinnedMeshRenderer, 4.384 tris)
   ├─ Guardafaro_LOD1        (SkinnedMeshRenderer, 1.734 tris)
   └─ Hips                   (cadera, y = 0,92 m)
      ├─ Torso               (pecho; pivote en la cadera)
      │  ├─ Head             (y = 1,50 m)
      │  │  └─ Hat           (y = 1,71 m)
      │  ├─ Arm_L ─ Forearm_L ─ Hand_L
      │  └─ Arm_R ─ Forearm_R ─ Hand_R
      │                         └─ Hand_R_Socket (anclaje de herramientas y armas)
      ├─ Leg_L ─ Shin_L ─ Foot_L
      ├─ Leg_R ─ Shin_R ─ Foot_R
      └─ Coat_FL, Coat_FR, Coat_BL, Coat_BR  (faldón del abrigo)
```

- Solo es visual: sin `NetworkObject`, colliders ni cámara. Su único script es `CharacterAnimationEvents`. El jugador en red instancia una variante dentro de su prefab y escribe los parámetros del Animator.
- `Animator`: Culling Mode "Cull Update Transforms", `Apply Root Motion` desactivado, sin Avatar (rig Generic). La lógica de movimiento no debe depender de la animación ([[style]] §2.3).

## Rig

**Generic, 20 huesos**, sin Avatar. Todos los huesos tienen rotación identidad en reposo, como las piezas del placeholder: los ángulos de los clips son los euler locales de Unity.

| Huesos | Para qué |
| --- | --- |
| `Hips`, `Torso`, `Head`, `Hat` | Los mismos pivotes que el placeholder |
| `Arm_*`, `Forearm_*`, `Hand_*` | Hombro (0,29; 1,40), codo (1,08) y muñeca (0,80). Los clips de remar y timón colocan las manos con IK de dos huesos al generarse |
| `Leg_*`, `Shin_*`, `Foot_*` | Cadera (±0,12; 0,92), rodilla (0,48) y tobillo (0,10). Los pies se orientan para que la suela quede plana en el suelo |
| `Coat_FL`, `Coat_FR`, `Coat_BL`, `Coat_BR` | Faldón. Si el clip no los anima a mano, siguen a las piernas para que el abrigo no atraviese las rodillas al caminar, correr o saltar |

- Pesos con mezcla suave en cintura, codos, rodillas, tobillos y faldón. Casi todos los vértices usan 1 o 2 huesos; en el faldón se mezclan los 4 huesos `Coat_*` con `Hips` y Unity se queda con los 4 de más peso (`SkinQuality.Bone4`).
- Opción descartada: rig Humanoid con clips de Mixamo. Habría exigido 45 huesos, retargeting y un Avatar, y cambiar las rutas que ya usan la máscara UpperBody y el socket de las armas. El rig Generic propio mantiene todo eso y es más barato.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro.controller`. Los clips vienen del FBX (`Guardafaro.fbx`, 60 fps, una toma por clip).

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad horizontal en m/s |
| `IsGrounded` | bool (por defecto `true`) | Está tocando el suelo |
| `Jump` | trigger | Inicio del salto |
| `IsSwimming` | bool | En el agua. Lo escribe `PlayerAnimator` desde `PlayerMovement.IsSwimming` (`[Networked]`) |
| `Attack` | trigger | Un golpe (capa UpperBody). Lo dispara `PlayerAnimator.PlayAttack()` |
| `AttackSpeed` | float (por defecto 1) | Multiplicador de velocidad del clip Attack (armas más rápidas o lentas) |
| `Hit`, `Die` | trigger | Parámetros estándar del proyecto; aún sin estados |
| `Stunned` | bool | Parámetro estándar del proyecto; aún sin estado |
| `SeatPose` | int (por defecto 0) | **Nuevo, sin código que lo use todavía.** 0 de pie, 1 remero, 2 pasajero del bote, 3 al timón |
| `Rowing` | float 0–1 (por defecto 0) | **Nuevo, sin código que lo use todavía.** Fuerza de la palada del remero |

**Estados (Base Layer)**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `Guardafaro_Idle` (2 s, bucle) | `Speed < 0,1` | Locomotion, Jump, Fall |
| Locomotion | Blend tree 1D por `Speed`: `Guardafaro_Walk` en 4 m/s (timeScale 2), `Guardafaro_Run` en 7 m/s (timeScale 1,4), las velocidades de `PlayerConfig` | `Speed > 0,0999` | Idle, Jump, Fall |
| Jump | `Guardafaro_Jump` (0,35 s) | trigger `Jump` desde Idle o Locomotion | Fall al 90 % del clip |
| Fall | `Guardafaro_Fall` (0,6 s, bucle) | después de Jump, o `IsGrounded = false` (caer de un borde) | Idle o Locomotion cuando `IsGrounded = true`, según `Speed` |
| Swim | Blend tree 1D por `Speed`: `Guardafaro_SwimIdle` en 0 m/s y `Guardafaro_Swim` en 2 m/s (timeScale 1) | `IsSwimming = true` desde Idle, Locomotion, Jump o Fall (0,3 s) | Idle o Locomotion cuando `IsSwimming = false`, según `Speed` (0,3 s) |
| Row | Blend tree 1D por `Rowing`: `Guardafaro_RowIdle` en 0 y `Guardafaro_Row` en 1 | Any State con `SeatPose = 1` (0,25 s) | Swim si `SeatPose = 0` e `IsSwimming`; si no, Idle (0,25 s) |
| Sit | `Guardafaro_Sit` (3 s, bucle) | Any State con `SeatPose = 2` (0,25 s) | Igual que Row |
| Helm | `Guardafaro_Helm` (2,4 s, bucle) | Any State con `SeatPose = 3` (0,25 s) | Igual que Row |

**Capa UpperBody** (índice 1, Override, peso 1). Usa la máscara `Guardafaro_UpperBody.mask`: 10 de las 23 rutas activas, que son `Torso` y todo lo que cuelga de él (cabeza, sombrero, brazos, antebrazos, manos y socket). La cadera, las piernas y el faldón quedan fuera.

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Empty (por defecto) | Ninguno: deja pasar la Base Layer | — | Attack con el trigger `Attack` (0,05 s) |
| Attack | `Guardafaro_Attack` (0,5 s, sin bucle; velocidad × `AttackSpeed`) | trigger `Attack` | Attack otra vez si llega otro trigger (reinicia el golpe); Empty al 85 % del clip (0,1 s) |

Las condiciones de `Speed` son `Less 0,1` para ir a Idle y `Greater 0,0999` para ir a Locomotion. Así, con `Speed` exactamente en 0,1 siempre hay una salida, también desde Fall. Todos los estados usan Write Defaults.

**Lista**

- [x] Idle: respiración (pecho, hombros, codos y faldón), cabeza que mira a los lados y peso repartido en las dos piernas.
- [x] Caminar (`Speed`, 0,9 s por ciclo a 2 m/s): zancada con rodillas y tobillos, balanceo de brazos y codos, giro de cadera y pecho; el faldón sigue a las piernas y ondea un poco.
- [x] Correr (`Speed`, 0,55 s por ciclo a 5 m/s): cuerpo inclinado, brazos doblados a 90°, fase de vuelo; el faldón se abre hacia atrás.
- [x] Saltar (`Jump`): se agacha, despega con los brazos arriba y recoge las piernas.
- [x] Caer (`IsGrounded`): brazos abiertos con aleteo, piernas recogidas y faldón abierto por el aire.
- [x] Atacar (`Attack`): golpe de arriba abajo con la mano derecha, en la capa UpperBody (se puede golpear caminando). Lo usan la recolección (F2-06), las herramientas (F2-07) y el combate (F3-07).
- [x] Nadar (`IsSwimming`): crol con la cabeza fuera y flotar en vertical. El Alma usa los mismos clips, más despacio.
- [x] Remar sentado, pasajero sentado y timón: clips y estados preparados (`SeatPose`, `Rowing`), **sin código que los active** (ver **Notas para @red**).
- [ ] Recibir golpe (`Hit`).
- [ ] Aturdido (`Stunned`).
- [ ] Morir (`Die`): caer como "Alma" ([[GDD]], "Jugador"). Hoy el Alma es solo un cambio de material.
- [ ] Trepar escaleras ([[GDD]], "Jugador").
- [ ] Recolectar con animación propia (talar, picar) e interactuar. Por ahora la recolección usa el golpe `Attack`.

Medido en la simulación de `GuardafaroBlenderVerify` (Animator real, pasos de 0,02 s): la suela más baja queda entre 0,000 y 0,002 m en Idle y entre −0,002 y 0,003 m al caminar; al correr baja a −0,003 m y sube hasta 0,146 m en la fase de vuelo.

### Nadar

![[guardafaro-nadar.png]]

- **Swim** (`Guardafaro_Swim`, 1,1 s en bucle, animado para 2 m/s): crol estilo socorrista, con la cabeza fuera.
  - El cuerpo va inclinado 52–55° (rotación de `Hips`) y retrasado 0,2 m.
  - Los brazos dan vueltas completas y alternas, con el codo que se dobla al recobrar. Van abiertos hacia fuera para no atravesar el sombrero.
  - El tronco rota ±12° hacia el brazo que tira y la cabeza lo compensa para seguir mirando al frente. Patada de 6 tiempos.
- **SwimIdle** (`Guardafaro_SwimIdle`, 2,2 s en bucle): flota casi vertical (12–15°). Las manos reman a los lados bajo la superficie, las piernas pedalean y el faldón flota un poco abierto.
- **Altura respecto al agua:** al flotar, `PlayerMovement` deja los pies `swimFloatDepth` = 1,3 m bajo la superficie. Por eso los clips suben la cadera: 1,11–1,14 m en Swim y 0,92–0,96 m en SwimIdle.
  - Medido: hombros entre 1,39 y 1,45 m (de 9 a 15 cm fuera del agua) y coronilla a 1,77–1,79 m como mínimo.
  - Si se cambia `swimFloatDepth`, hay que ajustar la cadera de los dos clips en `gf_clips.py`.
- Al salir del agua, `IsSwimming` pasa a `false` y en 0,3 s vuelve a Idle o Locomotion. La rotación de `Hips` vuelve a 0 por Write Defaults.

### Golpe

![[guardafaro-golpe.png]]

- **Attack** (`Guardafaro_Attack`, 0,5 s): golpe de arriba abajo con la mano derecha. La izquierda se abre para equilibrar.
  - Anticipación (0–0,16 s): el brazo sube por la derecha y el codo se dobla, la herramienta queda detrás de la cabeza. El torso se echa 12° atrás y gira 24° a la derecha. Medido: la mano sube hasta 1,90 m.
  - **Impacto en 0,225 s (45 % del clip):** el brazo cae al frente y la herramienta queda horizontal a la altura de la cintura (medido: +Z del socket con y = −0,03). El torso va 20° adelante y gira 15° a la izquierda.
  - Seguimiento hasta 0,30 s y vuelta a la pose de reposo a los 0,5 s.
- **Evento** `AttackImpact` en 0,225 s: lo pone el importador del FBX (`GuardafaroBlenderSetup`), lo recibe `CharacterAnimationEvents` en la raíz del prefab y `PlayerAnimator` lo reenvía como `OnAttackImpact`.
  - Es **solo visual y local**: para sonido, partículas o sacudida de cámara.
  - El daño no debe depender de este evento, porque el Animator usa Cull Update Transforms.
- **Constantes en código:** `PlayerAnimator.AttackClipLength` (0,5), `AttackImpactNormalizedTime` (0,45) y `AttackImpactSeconds` (0,225). No cambian con el modelo nuevo.
- Va en la capa UpperBody, así que las piernas siguen caminando, corriendo o nadando.

### Anclaje de la mano

- `Hand_R_Socket` ahora es hijo de `Hand_R` (antes de `Arm_R`): `Model/Hips/Torso/Arm_R/Forearm_R/Hand_R/Hand_R_Socket`. En reposo está en el mismo punto y con la misma orientación que en el placeholder: (0,29; 0,74; 0,01) respecto a `Model`, el centro del puño, con rotación (30°, 0, 0). `PlayerWeaponVisual` lo busca por nombre, así que no hay que cambiar nada.
- Convención: la herramienta o el arma se cuelga como hijo del socket con posición y rotación locales a cero (`holdPosition` y `holdEuler` en cero en todos los `EquippableData`).
  - Su origen es el punto de agarre y su +Z apunta hacia la punta.
  - Con la mano colgando, el arma apunta adelante y un poco hacia abajo; en el impacto queda horizontal.
- Probado en Play: remo-garrote, arpón, espada de faro, linterna, hacha, pico y red quedan dentro del puño cerrado, con el agarre en (0,37–0,39; 0,75–0,76; 0,04–0,06) respecto al modelo en Idle.
- Con la mano en mitón (pasada de detalle) el socket no cambia. Probado otra vez en Play solo con el remo-garrote: agarre en (0,369; 0,749; 0,058). Los dedos rodean un mango de unos 2,8 cm de radio (el de las armas actuales).
- Placeholders de armas y herramientas: ver [[Nodos de recursos#Herramientas (F2-07)]] y `ArtSource/Weapons/WeaponsVisualBuilder.cs`. Comparten el material `Assets/_Game/Art/Weapons/Materials/Armas.mat`.

### Código (lado del jugador en red)

- `PlayerAnimator` trabaja en `Render`, en todas las instancias:
  - Escribe `Speed`, `IsGrounded` e `IsSwimming` desde `PlayerMovement`.
  - Se suscribe a `PlayerGatherer.OnSwing` y a `PlayerCombat.OnAttack` y llama a `PlayAttack()`.
- `PlayerAnimator.PlayAttack(float speedMultiplier = 1)` es público. Hay que llamarlo en todas las instancias, cuando sube un contador `[Networked]`.
- `PlayerAnimator.OnAttackImpact` es el evento local del impacto.

## Notas para @red

**Asientos y timón (preparado, sin programar).** Para que el guardafaro reme, vaya sentado o lleve el timón, `PlayerAnimator.Render` debería escribir, en todas las instancias:

```csharp
// 0 de pie, 1 remero, 2 pasajero, 3 timón
int seat = passenger.IsSeated ? (passenger.Seat == BoatSeat.Rower ? 1 : 2) : (helmsman.AtHelm ? 3 : 0);
animator.SetInteger("SeatPose", seat);
// Solo el remero: fuerza de la palada desde el input de remos ([Networked] RowBoat.Oars)
animator.SetFloat("Rowing", seat == 1 && boat != null ? Mathf.Clamp01(boat.Oars.magnitude) : 0f, 0.15f, Time.deltaTime);
```

- Las poses suponen que la raíz del jugador está en el punto del asiento (`Asiento_*` del bote) con el banco 0,24 m por encima: la cadera queda a 0,355 m sobre la raíz y las manos del remero a 0,56 m a cada lado y a 0,545 m de altura. No se ha comprobado con el bote real: puede hacer falta ajustar esas medidas en `gf_clips.py` (`SEAT_Y`, función `row`).
- El timón supone una rueda de 0,45 m de radio, 0,65 m delante de la raíz (`PuntoTimonel`) y a 1,15 m de altura: las manos la agarran a los lados con un pequeño vaivén. Tampoco se ha comprobado con el timón del piso 3.
- El clip Row dura 1,1 s y no se sincroniza con los remos de `RowBoatVisual`, que llevan su propia fase por remo según el input. Si se nota el desfase, se puede ajustar la velocidad del estado o llamar a `animator.Play("Row", 0, fase)`.
- Al soltar (`SeatPose = 0`) vuelve a Swim si está en el agua y, si no, a Idle (que sigue a Locomotion o Fall en el mismo frame).
- El golpe (capa UpperBody) sigue funcionando sentado, aunque no está pensado para esa pose.

**Avisos que siguen valiendo (F1-03):**

- **Trigger `Jump`:** actívalo solo cuando el jugador está en el suelo, o llama a `ResetTrigger("Jump")` al aterrizar (`PlayerAnimator` ya lo hace).
- **Umbrales de `Speed`:** mantén el margen `Less 0,1` / `Greater 0,0999` si los cambias.
- **Velocidades de caminar y correr:** el blend tree pone Walk en 4 m/s y Run en 7 m/s, iguales que `PlayerConfig`. Si cambian, hay que ajustar los umbrales del blend tree para que los pies no patinen.
- La lógica no debe depender de la animación: `Cull Update Transforms` y sin root motion.

## Comportamiento (resumen)

Movimiento en tercera persona: caminar, correr, saltar, nadar y trepar escaleras. Vida 100 y estamina 100. Al morir cae como "Alma" y reaparece en el faro a los 15 s. Ver [[GDD]].

## Origen del modelo

Modelo propio hecho con scripts de Blender 5.3 ([[Modelos propios en Blender]]). No usa nada de `Art/ThirdParty/`.

**Cómo se regenera** (desde la raíz del repositorio)

1. Modelo, rig y clips (menos de 10 s):
   `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/Guardafaro/build_guardafaro.py`
   Escribe `ArtSource/Blender/Guardafaro/Guardafaro.blend` (0,9 MB) y `Assets/_Game/Art/Characters/Guardafaro/Guardafaro.fbx` (2,7 MB), los dos en Git LFS. Opciones después de `--`: `--no-fbx`, `--no-blend`, `--fbx=<ruta>`, `--blend=<ruta>`, `--no-check`. Al final escribe la **prueba de cruces** de la bufanda y el morral (líneas `cruces`; ver **Pesos de las piezas nuevas**).
   Si cambian las celdas comunes de la paleta: `python ArtSource/Blender/Guardafaro/paleta_guardafaro.py` (Python con Pillow).
2. Unity: `ArtSource/Characters/Guardafaro/GuardafaroBlenderSetup.cs` (importador, máscara, clips del controller, estados de asiento, prefab base y variantes; se puede repetir):
   `unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Guardafaro/GuardafaroBlenderSetup.cs" --entry "GuardafaroBlenderSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300`
   Obligatorio si cambia un hueso o la duración de un clip.
3. Comprobación: `GuardafaroBlenderVerify.cs`, en la misma carpeta (misma forma de ejecutarlo, entrada `GuardafaroBlenderVerify.Run`). Revisa parámetros, estados, clips, rutas, evento, prefabs, materiales, triángulos, UV, pivotes y socket, y simula el Animator. Debe terminar en `ERRORES: 0`.
4. Render de la ficha: `render_guardafaro.py` sobre el `.blend`:
   `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup ArtSource/Blender/Guardafaro/Guardafaro.blend --python ArtSource/Blender/Guardafaro/render_guardafaro.py`
   Sin opciones escribe `docs/adjuntos/guardafaro-blender.png`. Con `-- --sheet=Walk:0,Walk:0.2,...` hace una hoja de poses para revisar clips.

| Script | Qué tiene |
| --- | --- |
| `build_guardafaro.py` | Punto de entrada: construye, guarda el `.blend` y exporta el FBX (eje +Y arriba, +Z adelante, 1 u = 1 m) |
| `gf_rig.py` | Medidas y esqueleto |
| `gf_parts.py` | Piezas básicas (anillos, bandas, tapas, cajas, botones, tubos, placas) y las 10 celdas de la paleta |
| `gf_shape.py` | Formas y pesos compartidos: torso, faldón, cabeza, cuello |
| `gf_coat.py` | Abrigo: torso, faldón con aberturas y pliegues, cinturón, cuello, solapas, botones, bolsillos, trabilla |
| `gf_head.py` | Cuello, cabeza, cara, pelo, patillas y barba |
| `gf_hat.py` | Sombrero |
| `gf_limbs.py` | Brazos con la mano en mitón, piernas y botas |
| `gf_accessories.py` | Bufanda y morral con la llave |
| `gf_geometry.py` | Junta las piezas en LOD0 y LOD1, con UV y pesos |
| `gf_check.py` | Prueba de cruces de la bufanda y el morral en los 12 clips |
| `paleta_guardafaro.py` | Celdas comunes de las 4 paletas (Python con Pillow, fuera de Blender) |
| `gf_anim.py` | Poses (FK, IK de brazos, faldón que sigue a las piernas, pies en el suelo) y horneado de las acciones |
| `gf_clips.py` | Los 12 clips |
| `gf_util.py` | Conversión de ejes (se modela en coordenadas de Unity) y curvas |
| `render_guardafaro.py` | Render de la ficha con las paletas reales. Con `-- --detail` hace el primer plano `guardafaro-detalle.png` |

**Placeholder retirado.** `GuardafaroBuilder.cs` responde `SKIP` si existe el FBX; para rehacerlo a propósito hay que poner `GuardafaroBuilder.ForcePlaceholder = true` (pisa el prefab, el controller y la máscara). Sus mallas (`Meshes/*.asset`) y clips (`Animations/*.anim`) siguen en el proyecto, sin uso. `GuardafaroVerify.cs` y `GuardafaroCapture.cs` son del placeholder y ya no valen para el modelo nuevo.

## Capturas

En juego (partida sin conexión, después de la pasada de detalle), en la cubierta del faro y en orden de jugador 1 a 4. Se ven los colores reales de [[style]] §1.7 y el hueso queda blanco cálido. La luz es la de la hora del ciclo al capturar, con el sol bajo:

![[guardafaro-unity.png]]

De noche, en poses de quieto, caminar, correr y golpe. Los cuatro abrigos se siguen distinguiendo por color y por valor. Esta captura, la de silueta y las de **Nadar** y **Golpe** son del modelo de antes de la pasada de detalle; no se han rehecho:

![[guardafaro-noche.png]]

El render de Blender está al principio de la ficha y la prueba de silueta, en **Silueta**.

## Relacionado

- Guía visual: [[style]] (§1.7 paleta, §2 presupuesto, §3 siluetas)
- Decisiones: [[Modelos propios en Blender]] · [[Adelantar F1 sin Fusion]]
- Personajes: [[Vela]] · [[Capitán de Niebla]] · [[Medusa Madre]]
- Tareas: [[PROGRESS]] (F1-02; nado y golpe adelantados, ver [[Adelantar combate y animación de nado]])
