---
tipo: personaje
categoria: eco
zona: 1
estado: en-unity
modelo: tripo
estilo: rubber-hose
fecha: 2026-12-04
tags: [personaje, eco, enemigo, trepador, tripo, rubber-hose]
---

# Trepador

> Eco de patas finas que repta hasta el faro, **escala sus paredes y daña la estructura** (integridad). Aparece desde la Zona 1 (ver [[GDD]], "Enemigos (ecos)").

> [!info] Modelo de Tripo con estilo Rubber Hose (2026-12-04)
> El modelo es la araña que el usuario generó, rigó y animó en Tripo ([[Modelos de Tripo para personajes y ecos]]): su esqueleto de 34 huesos (preset octópodo) y su walk son la base. Los clips del juego se hicieron en Blender sobre ese mismo rig. Lleva el estilo de [[Dirección Rubber Hose]] (RH-06): contorno de tinta, sombra dura de un corte, ojos ovalados con pupila en cuña, patas en arco y anticipación y recuperación en todos los clips. Sustituye al placeholder de piezas generadas por código sin romper el contrato: mismos prefabs y GUID, mismos parámetros del Animator, mismo `CoreAnchor`, mismos componentes de red.

## Silueta

Araña baja y ancha. Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Ocho patas largas en arco**, mucho más anchas que el cuerpo (1,38 m de punta a punta, frente a 0,4 m de cuerpo). Vista desde arriba es una estrella; de perfil, una fila de arcos altos.
- **Cuerpo en dos partes:** cefalotórax delante y un abdomen redondo y alto detrás. Es lo único macizo de la silueta.
- **Dos ojos ovalados** cian, juntos en la frente, con pupila de tinta. Son su núcleo y el único punto de luz.

El **contorno de tinta** recorta las patas finas de día y de noche: sin él, se perderían en el fondo.

No debe confundirse con:

- La [[Chispa Gris]]: la Chispa es un perro compacto de cuatro patas y un ojo rojo; el Trepador es una araña ancha de ocho patas y dos ojos cian.
- Un [[Guardafaro]]: el Trepador es horizontal y le llega a la cadera.

**Prueba de silueta** ([[style]] §3.1): la tira de abajo es la del placeholder (2026-11-06), de seis patas y garras. La araña es más ancha y algo más baja, y la "X" de patas se lee igual o mejor. Falta repetir la tira con el modelo nuevo (ver **Pendiente**).

![[ecos-silueta.png]]

## Tamaño

- Alto: **0,73 m** (lomo del abdomen). Ancho: **1,38 m** con las patas abiertas. Largo: **1,32 m** de las patas delanteras a las traseras (0,66 m a cada lado del pivote).
- Pivote a los pies (suelo en y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z.
- **Para trepar**, la IA gira la raíz para que su +Y coincida con la normal de la pared del faro y su +Z apunte hacia donde sube. El pivote queda sobre la superficie de la pared.
- **Triángulos:** LOD0 **1.488** (1.328 del cuerpo + 160 de los ojos) y LOD1 **588** (516 + 72). Objetivo de RH-06 para los ecos: unos 1.500 / 600 (el límite de [[style]] §2.1 para ecos medianos es 3.000 / 1.200). La araña de Tripo trae 20.205.
- **Huesos:** **40**: los 34 del rig de Tripo, que se conservan, y 6 de dos patas a las que el auto-rig no les dio cadena. Pasa del objetivo de 30 de [[style]] §2.1 (ver **Pendiente**). 38 de los 40 deforman.

## Paleta

Colores de [[style]] §1.5 y de [[Dirección Rubber Hose]]. Sin amarillo: es exclusivo de la luz del faro.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo (translúcido) | `#161C28` (casi negro azulado) |
| Borde / disolución | `#3A4A63` |
| Ojos (núcleo, intensidad HDR 1,8) y borde fresnel | `#8FF0F5` (cian espectral) |
| Contorno y pupilas (tinta Rubber Hose) | `#211923` (berenjena casi negra) |
| Destello de golpe | `#C9D6DC` |

## Materiales

- **Un solo material**, `Eco_Trepador.mat` (mismo GUID que el del placeholder), del shader compartido de los ecos `FaroALaDeriva/Eco Niebla` (`Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader`, sin cambios). El shader está descrito en la ficha de [[Chispa Gris]] (sección "Materiales").
- **Opciones activas:** las cinco del estilo, como la Chispa:
  - `_ECO_TRANSLUCENT`: fantasma translúcido, cola 3000, interior al 80 % y borde al 95 %. Solo se ve la cara más cercana; los ojos son opacos.
  - `_ECO_NORMALMAP`: `TrepadorTripo_Normal.png`, 512 BC5, horneado de la araña de Tripo. Solo en LOD0.
  - `_ECO_OUTLINE`: contorno de tinta de grosor constante en pantalla.
  - `_ECO_TOON`: sombra dura de un corte.
  - `_ECO_EYE`: anillo de tinta y pupila ovalada con una cuña, pintados sobre cada ojo. Los ojos son esferas propias con UV de esfera unidad, ovaladas (0,85 × 1,2) y de 4,5 cm de radio, para que se lean de noche.
- **Color de vértice como máscara**: R = núcleo (los dos ojos), G = deshilachado extra (puntas de las patas y de los colmillos), B = usar el mapa normal (LOD0).
- **No proyecta ni recibe sombras.** Compatible con el SRP Batcher.

**Parámetros del material**

| Parámetro | Valor en el Trepador | Para qué |
| --- | --- | --- |
| `_BodyColor` / `_EdgeColor` | `#161C28` / `#3A4A63` | Cuerpo y borde |
| `_LightResponse` | **0,5** | Cuánto lo tiñe la luz (para que se lea la sombra dura) |
| `_CoreColor` / `_CoreIntensity` | `#8FF0F5` / 1,8 | Ojos |
| `_RimColor` | `#8FF0F5` | Borde fresnel |
| `_FresnelStrength` / `_FresnelPower` | **0,35** / **2,2** | Borde que recorta la silueta |
| `_FrayAmount` / `_NoiseScale` | **0,3** / **9** | Deshilachado de bordes y grano del ruido |
| `_WobbleAmount` | **0,006** m | Bamboleo pequeño: las patas son finas |
| `_Translucent`, `_Opacity`, `_EdgeOpacity` | **1**, **0,8**, **0,95** | Fantasma translúcido |
| `_UseNormalMap`, `_BumpMap` | **1**, `TrepadorTripo_Normal` | Mapa normal |
| `_Outline`, `_OutlineColor` | **1**, **`#211923`** | Contorno de tinta |
| `_OutlineWidth` / `_OutlineMaxWidth` | 0,006 / 0,09 | Grosor en pantalla / máximo en clip |
| `_Toon`, `_ToonCut`, `_ToonShade` | **1**, 0,1, 0,35 | Sombra dura |
| `_Eye`, `_PupilSize` | **1**, (0,36; 0,5; -0,06) | Pupilas en cuña |
| `_HitFlash`, `_Stunned`, `_Dissolve` | 0 | **Animables** por `EnemyVisual` con una instancia temporal (no cambia) |

En **negrita** los valores que cambian respecto a la plantilla `Eco_Niebla_Base.mat`.

## Prefab

`Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab` (mismo GUID; mismos fileID de la raíz, su `Animator` y `Model`, a los que apunta `Trepador.prefab`). Jerarquía:

```
Trepador_Visual              (Animator, sin Avatar ni root motion)
└─ Model                     (LODGroup: LOD0 hasta ~15 m, LOD1 hasta ~80 m)
   ├─ tripo_Root             (cefalotórax, raíz del esqueleto de Tripo)
   │  ├─ CoreAnchor          (entre los dos ojos: (0; 0,333; 0,265) m desde la raíz)
   │  ├─ colmillos           tripo_1_Left_Limb_0 > _1, bone_3, tripo_1_Right_Limb_0
   │  ├─ patas de Tripo      6 cadenas (bone_7…bone_33, tripo_0_Left_Limb_1…5, tripo_Spine_0)
   │  └─ tripo_0_Left_Limb_0 (abdomen)
   │     ├─ tr_L3_Femur > tr_L3_Tibia > tr_L3_Tarsus   (añadida)
   │     └─ tr_R4_Femur > tr_R4_Tibia > tr_R4_Tarsus   (añadida)
   ├─ Trepador_LOD0          (SkinnedMeshRenderer, 1.488 tris)
   └─ Trepador_LOD1          (SkinnedMeshRenderer, 588 tris)
```

| Pata | Cadena |
| --- | --- |
| Delantera izquierda (L1) | `bone_10` … `bone_14` |
| Segunda izquierda (L2) | `bone_7` … `bone_9` |
| Tercera izquierda (L3) | `tr_L3_*` (añadida) |
| Trasera izquierda (L4) | `tripo_0_Left_Limb_1` … `_5` |
| Delantera derecha (R1) | `bone_21` … `bone_25` |
| Segunda derecha (R2) | `bone_26` … `bone_29` |
| Tercera derecha (R3) | `tripo_Spine_0`, `bone_31` … `bone_33` |
| Trasera derecha (R4) | `tr_R4_*` (añadida) |

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `SkinnedMeshRenderer`, `LODGroup` y `Transform`. `Trepador.prefab` lo anida como hijo `Visual` y `EnemyVisual` escribe los parámetros del Animator.
- `Animator`: Generic sin Avatar (los clips animan los huesos por ruta), Culling Mode "Cull Update Transforms", `Apply Root Motion` desactivado ([[style]] §2.3).
- `CoreAnchor` (el mismo objeto del placeholder) cuelga ahora de `tripo_Root`, entre los ojos: sigue a la cabeza en todos los clips. Ningún script lo busca por ruta.
- Renderers sin sombras, 4 huesos por vértice, `updateWhenOffscreen` desactivado.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Trepador/Animations/TrepadorTripo.controller` (nuevo). Los clips vienen de `TrepadorTripo.fbx` (rig Generic, 30 fps). Sin eventos de animación: la lógica no depende de ellos.

**Parámetros** (los mismos del placeholder)

| Parámetro | Tipo | Quién lo escribe |
| --- | --- | --- |
| `Speed` | float | `EnemyVisual`: velocidad real en m/s sobre la superficie (suelo, agua o pared) |
| `IsGrounded` | bool (por defecto `true`) | Estándar; sin uso por ahora |
| `Attack` | trigger | `EnemyVisual`, cuando sube `EnemyBrain.AttackCount` |
| `Hit` | trigger | `EnemyVisual`, cuando sube `EnemyBrain.HitCount` |
| `Stunned` | bool | `EnemyVisual`, con el estado `Stunned` |
| `Die` | trigger | `EnemyVisual`, con el estado `Dead`. No hay salida de Die |

**Estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `Trepador_Idle` (1,6 s, bucle): respira, mueve el abdomen y da golpecitos de impaciencia con las patas delanteras | `Speed < 0,1` | Move, Attack, Hit, Stunned, Die |
| Move | `Trepador_Move` (0,867 s, bucle): el walk de Tripo, a velocidad proporcional a `Speed` (ver abajo) | `Speed > 0,0999` | Idle, Attack, Hit, Stunned, Die |
| Attack | `Trepador_Attack` (0,6 s): golpe con las patas delanteras | trigger `Attack` desde Idle o Move | Idle, Move o Stunned al 90 %; Hit, Stunned o Die en cualquier momento |
| Hit | `Trepador_Hit` (0,35 s): se encoge hacia atrás y vuelve con rebote | trigger `Hit` desde cualquier estado vivo | Idle, Move o Stunned al 90 %; Die |
| Stunned | `Trepador_Stunned` (1,2 s, bucle): mareado, el cuerpo bajo y ladeado da vueltas; las patas tiemblan y se levantan por turnos | `Stunned = true` | Idle o Move con `Stunned = false`; Hit o Die |
| Die | `Trepador_Die` (1 s): se aplasta, da un saltito, cae y recoge las patas como una araña muerta; la disolución la hace el material | trigger `Die` | Ninguna |

Prioridad en cada estado: Die > Hit > Stunned > Attack > locomoción. Aturdido, `EnemyVisual` anula el trigger `Attack`.

**Andar sin patinar**

- **Base: el walk de Tripo** (`preset:octopod:walk`, 21 fotogramas a 24 fps). Se usan su balanceo de la raíz, el giro del abdomen y el de los colmillos. El auto-rig de Tripo solo mueve una pata en ese walk, así que las ocho patas se animan sobre el mismo rig con IK de dos segmentos en Blender.
- **Paso tetrápodo alterno:** L1, R2, L3 y R4 contra R1, L2, R3 y L4, con un pequeño desfase en ola de delante a atrás. Apoyo al 50 %, zancada de 0,40 m, ciclo de 26 fotogramas.
- **Pies clavados:** mientras una pata apoya, su punta se mueve hacia atrás en línea recta a la velocidad propia del clip, **0,923 m/s** (0,40 m / 0,433 s). Con las claves horneadas, el deslizamiento medido en Blender es de 0,001 mm por fotograma.
- **En Unity:** el estado Move usa `speed` = 1 / 0,923 multiplicado por el parámetro `Speed` (m/s reales). La reproducción va siempre exactamente a la velocidad del cuerpo: a 1,5 m/s (patrulla y trepar) el ciclo dura 0,53 s y a 2,5 m/s (persecución) 0,32 s. No hay blend tree: uno con un solo clip a varios timeScales promedia mal y patina entre umbrales.
- **Comprobado en `TrepadorTripoVerify`:** simula el Animator y mide la velocidad de las puntas apoyadas respecto al suelo. Error mediano 0,024 m/s a 1,5 m/s (1,6 %) y 0,036 m/s a 2,5 m/s (1,4 %); los picos son el despegue y el apoyo de cada pata.

**Lista**

- [x] Idle
- [x] Moverse (`Speed`): walk de Tripo, ocho patas alternas, sin patinar de 0,1 a 3 m/s o más
- [x] Atacar (`Attack`): golpe con anticipación, impacto a los 0,32 s y recuperación con rebote
- [x] Recibir golpe (`Hit`)
- [x] Aturdido (`Stunned`)
- [x] Morir (`Die`): queda sobre el suelo (punto más bajo −4 mm)
- [ ] Transición suelo → pared (subir el borde de la cubierta). Por ahora la IA gira la raíz en unos 0,2–0,35 s mientras sigue el Move.
- [ ] Nadar: no hay parámetro para ello. Mientras nada, el Trepador usa el Move con `Speed` = velocidad de nado.

## Estilo Rubber Hose

Tarea RH-06 de [[Dirección Rubber Hose]], como la [[Chispa Gris]].

- **Contorno, sombra dura y ojos de dibujo:** ver **Materiales**.
- **Patas en arco:** los pesos de cada pata se suavizan solo entre sus propios huesos (cuatro pasadas). Las rodillas se doblan en curva y no en pico.
- **Anticipación y recuperación en todos los clips:**
  - **Attack (0,6 s):** echa el cuerpo atrás y alza las dos patas delanteras (0–0,18 s); golpea hacia delante con todo el cuerpo (**impacto a los 0,32 s**, igual que `attackImpactTime`); recupera con un rebote (0,42–0,6 s). Medido en Unity: el núcleo retrocede 7,5 cm, avanza 12,6 cm en el golpe (máximo a 0,33 s) y la pata delantera sube 29 cm.
  - **Hit (0,35 s):** se encoge y retrocede; vuelve pasándose un poco.
  - **Move:** el cuerpo da un doble rebote por ciclo y las patas que avanzan se curvan.
  - **Idle, Stunned y Die:** cada movimiento grande empieza con un gesto contrario (agacharse antes del salto de Die, por ejemplo) y acaba con un pequeño rebote.

De día, junto a un [[Guardafaro]]: un Trepador en reposo, uno andando, uno en la anticipación del ataque y uno aturdido.

![[rh-trepador-dia.png]]

De noche, con la niebla de escena ([[style]] §1.11), a 4, 9, 15 y 22 m. Abajo, la misma imagen en grises ([[style]] §1.10): los ojos son los puntos más claros y el contorno recorta las patas.

![[rh-trepador-noche.png]]

El Move de perfil: seis momentos del ciclo (0; 0,14; 0,29; 0,43; 0,58 y 0,72 s). Se ve cómo alternan los dos grupos de cuatro patas.

![[rh-trepador-andar.png]]

El ataque de perfil en 0; 0,10; 0,18; 0,26; 0,32 (impacto); 0,42; 0,52 y 0,6 s.

![[rh-trepador-ataque.png]]

## Notas para @ia (F3-03 y F3-05)

Valores orientativos de la parte visual. La lógica decide; la animación solo acompaña. Nada de esto cambia con el modelo nuevo.

- **Colisión:** la cápsula horizontal de `Trepador.prefab` (radio 0,2 m, largo 1,2 m) cubre el cuerpo; las patas no necesitan colisión.
- **Velocidad:** el Move no patina a ninguna velocidad, así que `climbSpeed`, `swimSpeed` y las de patrulla y persecución se pueden cambiar sin tocar la animación.
- **`Speed`:** escribe la velocidad real sobre la superficie en m/s en cada tick, también en la pared.
- **Ataque al faro:** en el clip, el golpe llega a los **0,32 s**, como `attackImpactTime`. No hay eventos de animación.
- **Al morir:** trigger `Die` y `_Dissolve` de 0 a 1 en **1,0 s** (lo que dura el clip). El clip ya no da la vuelta al Trepador ni lo despega: lo aplasta, le hace dar un saltito y le recoge las patas sobre su superficie. En la pared se ve como una araña que se encoge contra la piedra mientras se disuelve.
- **Material:** se anima como antes (`_HitFlash`, `_Stunned`, `_Dissolve` en una instancia temporal de `EnemyMaterialPool`). El contorno se disuelve con el cuerpo.

## Origen del modelo

- **Original:** `ArtSource/Tripo/Trepador_Arana_RH/Trepador_Arana_Tripo_Walk.fbx`. Es la araña rigada en Tripo Studio (modelo importado `01a242bc-8138-7e34-978f-27a94461fc7b`, rigado `01a242bc-e09e-7e23-89eb-bc3bc97e0169`): 20.205 tris, 34 huesos (preset octópodo) y la acción `Armature|preset:octopod:walk`. No se modifica.
- **Adaptación en Blender (reproducible):** `ArtSource/Blender/Trepador_Tripo/build_trepador_tripo.py` y sus módulos `tr_util.py`, `tr_mesh.py`, `tr_rig.py` y `tr_anim.py`.
  - Muestrea el walk de Tripo, escala la araña ×1,45 y la centra.
  - Hace simétrica la mitad derecha: en el original, la segunda pata izquierda está rota en un hilo.
  - Separa cefalotórax, abdomen, colmillos y las ocho patas, y busca el punto de apoyo de cada una.
  - Cierra la malla por vóxeles y la reduce a cada LOD. Hornea el mapa normal.
  - Conserva el esqueleto de Tripo, le añade las dos cadenas que faltaban y transfiere y limpia sus pesos después de reducir.
  - Pone los ojos propios y genera los 6 clips sobre el rig de Tripo.
  - Escribe `TrepadorTripo.fbx`, `Textures/TrepadorTripo_Normal.png`, `trepador_tripo.json` y `TrepadorTripo.blend` (este último guarda también el walk original de Tripo como referencia).

  ```
  "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P ArtSource/Blender/Trepador_Tripo/build_trepador_tripo.py
  ```

  Ayudas de revisión en la misma carpeta: `tr_inspect.py`, `tr_views.py` y `tr_sheet.py` (hoja de fotogramas de los clips).
- **En Unity** (scripts fuera de `Assets/`, se ejecutan contra el Editor abierto; la cabecera de cada uno trae el comando):
  - `ArtSource/Characters/Trepador/TrepadorTripoSetup.cs`: importador del FBX y de la normal, material, controller y prefab visual (mismos GUID y fileID). Idempotente.
  - `ArtSource/Characters/Trepador/TrepadorTripoVerify.cs`: comprueba GUID, shader, material, clips, controller, prefab, triángulos, huesos, caras hacia fuera (volumen con signo positivo) y el prefab de red. Simula el Animator: pies en el suelo, Move sin patinar a 1,5 y 2,5 m/s, anticipación e impacto del ataque, transiciones y Die sin atravesar el suelo.
  - `ArtSource/Characters/Trepador/TrepadorTripoCapture.cs`: rehace las cuatro capturas de **Estilo Rubber Hose**.
- El placeholder (`TrepadorBuilder.cs`, `Meshes/`, `Trepador.controller` y sus clips) queda sin uso. No borrarlo sin avisar: `EcosVerify` y `EcosCapture` aún lo citan.

## Pendiente

- Repetir la prueba de silueta a 20 m ([[style]] §3.1) con la araña.
- 40 huesos frente al objetivo de 30 de [[style]] §2.1. Para bajar, habría que quitar huesos del rig de Tripo, que la tarea pide conservar.

## Comportamiento (resumen)

Aparece de noche desde la Zona 1. Nada hasta el faro, escala su pared exterior y daña la integridad (la estructura). Ignora a los jugadores. Si queda aturdido en la pared, se suelta y cae al agua. Ver [[GDD]] y [[Estado del faro]].

## Comportamiento en juego (F3-05)

Programado en la tarea F3-05. Usa la IA base de los ecos (`EnemyBrain`: vida, golpes, aturdido, muerte, botín, `Runner.Despawn`) con un comportamiento propio, `TrepadorBehaviour`, que mueve al eco él solo: no usa la NavMesh de las islas. Toda la lógica corre en el anfitrión.

![[trepador-pared.png]]

*Un Trepador asoma por encima del borde norte de la cubierta mientras golpea el faro.*

### Datos (`Trepador_Data`)

Asset: `Assets/_Game/Data/Enemies/Trepador_Data.asset` (`EnemyData`). Los crea `EnemyBuilder` solo la primera vez: se ajustan en el Inspector.

| Dato | Valor | Nota |
| --- | --- | --- |
| `maxHealth` | 55 | 5 golpes de remo-garrote (12), 3 de arpón (18) |
| `swimSpeed` | 2 m/s | Nadando hacia el faro |
| `climbSpeed` | 1,5 m/s | Trepando (ficha: lento a propósito) |
| `swimDepth` | 0,3 m | Los pies van bajo la superficie del mar |
| `grabDistance` / `grabDuration` | 0,5 m / 0,35 s | Deja de nadar a 0,5 m de la pared y se agarra girando 90° |
| `wallAttackHeight` | 1,8 m | Altura del pivote sobre el nivel medio del mar (espacio del faro). La cubierta está a 1,2 m y el borde llega a 2,2 m: asoma la cabeza y las garras |
| `attackDamage` | 2 | Integridad por golpe (`DamageKind.Enemy`) |
| `attackCooldown` | 1,5 s | Un golpe cada 1,5 s, sin variación (`attackCooldownJitter` 0) |
| `attackImpactTime` / `attackDuration` | 0,32 s / 0,6 s | El impacto llega cuando las garras golpean en el clip |
| `hitStaggerDuration` | 0,25 s | Al recibir un golpe deja de subir un momento (no se suelta) |
| `stunDuration` | 2,5 s | Aturdido por defecto |
| `fallOnStun` / `fallOutwardSpeed` | Sí / 1,5 m/s | Aturdido en la pared: se suelta y cae |
| `deathDuration` | 1 s | Lo que dura el clip `Die` y la disolución |
| `hurtboxRadius` / `bodyCenterHeight` | 0,4 m / 0,3 m | Para el alcance y la altura de las armas |
| `wallSpacingDegrees` | 12° | Separación mínima entre dos Trepadores alrededor del faro |
| `climbNoticeCooldown` | 15 s | Mínimo entre dos avisos del mismo Trepador |
| `lootItem` / `lootAmount` | Aceite de Luz / 2–3 | Más que la [[Chispa Gris]] (1–2): es más peligroso |
| `detectionRadius` | 0 | No busca jugadores |

**Daño a la estructura:** 2 cada 1,5 s = 1,33 de integridad por segundo y Trepador.

- **Un Trepador sin molestar baja el faro de 100 a 0 en 73,5 s** desde su primer golpe (50 golpes; medido sin conexión: golpes cada 96 ticks exactos, 26 golpes en 37,5 s). Desde que aparece a 24 m hay que sumar unos 10 s (nadar 8,5 s, agarrarse y trepar 1,6 s, primer golpe 0,6 s): unos **84 s**.
- Dos Trepadores a la vez: unos 37 s. La noche dura 300 s.

### Fases

`TrepadorBehaviour.Phase` (solo el anfitrión). `EnemyBrain.State` es lo que ven los clientes:

| Fase | Qué hace | `EnemyBrain.State` |
| --- | --- | --- |
| `Swim` | Nada en línea recta hacia su punto de la pared, siguiendo las olas (`SeaWaves`). Elige el punto al empezar | `Chase` (aturdido: `Stunned`, flota) |
| `Grab` | Se agarra: en 0,35 s pasa de horizontal a pegado a la pared (+Y de la raíz = normal de la pared, +Z = hacia arriba). **Aviso en la HUD** | `Chase` |
| `Climb` | Sube por la pared a 1,5 m/s hasta `wallAttackHeight` | `Chase` |
| `Attack` | Golpea la estructura cada 1,5 s hasta morir | `Attack` |
| `Fall` | Aturdido en la pared: se suelta, cae al agua y vuelve a nadar a su mismo punto | `Stunned` |

**Dónde trepa.** Al empezar a nadar lanza un rayo desde fuera hacia el centro del faro, bajo la cubierta (`wallProbeHeight` 0,5 m), por el rumbo por el que llega. Solo valen paredes casi verticales del propio faro. También comprueba a medio cuerpo a cada lado (0,75 m): las patas no deben quedar sobre la rampa ni a caballo de una esquina. Si no vale, prueba 6°, 12°… a cada lado (hasta 36°). Si no encuentra pared, usa un octógono de 6,5 m. Llegando por la cara de la rampa (135°) acaba en la cara este (105°).

**Cómo sigue al faro.** En la pared vive en el espacio local del faro (punto de la pared y altura). En cada tick se recoloca con la pose del faro en ese tick (`LighthouseFloat.EvaluatePoseAtTick`), la misma en todas las instancias. Así sigue el balanceo sin física ni NavMesh: en la prueba, su posición local quedó fija mientras el faro subía y bajaba (ver Pruebas).

### Red

- **Anfitrión:** mueve la raíz en `FixedUpdateNetwork`. `NetworkTransform` la envía a los clientes.
- **Pegado al faro:** `EnemyBrain.PlatformId` (el faro) y la pose local `PlatformLocalPosition` y `PlatformLocalRotation` son `[Networked]`. La pose local solo cambia mientras trepa (también en los 2 últimos metros a nado, para que el agarre empiece interpolado).
- **Visual (`EnemyVisual`):** en todas las instancias, el hijo `Visual` se coloca con la pose local interpolada sobre el faro tal como se dibuja (`LocalRenderTime`). El faro y el eco se dibujan en instantes distintos en un cliente (como los jugadores en la cubierta, ver `PlayerPlatformRider`); así el Trepador no se despega ni tiembla. Al agarrarse entra con un fundido de 0,15 s; al soltarse vuelve a la raíz.
- **`Speed` del Animator:** la velocidad real sobre el faro (también vertical, en la pared). Si el controller tuviera un bool `Climbing`, se escribe (ahora no lo tiene: la pared se ve por el giro de la raíz).
- **Aviso:** el anfitrión envía un RPC fiable al empezar a trepar (`EnemyBrain.RaiseEvent`). En cada instancia salta `TrepadorBehaviour.OnClimbStarted(eco, lado)` y la HUD muestra "Un Trepador sube por el lado norte" (textos en `UiTexts`: `climberFormat`, `sideNorth`…). El lado es el rumbo desde el centro del faro: norte = +Z, este = +X. Quien entra después no ve avisos antiguos.

### Cómo se le combate

- **Remo y arpón desde la cubierta:** con el jugador junto al borde, mirando hacia fuera, el Trepador queda a unos 0,8 m en horizontal y su centro a 0,3 m por debajo del pecho del jugador (tolerancia 1,4 m): se le golpea sin asomarse. Es el "bajarlo de la pared" de la ficha. Probado: 5 golpes de remo (55 → 43 → 31 → 19 → 7 → muerto).
- Un golpe lo frena 0,25 s, pero **no lo suelta** de la pared: si cayera con cada golpe, desde la cubierta no se le podría rematar.
- **Haz del faro:** sí le afecta, en el agua y en la pared. El cono es 2D desde el eje de la linterna, con `minRange` 0: el Trepador está a 6,5 m del eje, dentro del alcance. Con el haz quieto apuntándole, murió en 3,05 s (16 pulsos). Girando, el haz le pasa por encima 0,67 s por vuelta. Dentro del haz, el remo hace ×2. Muerto por el haz **no** da aceite (como la Chispa).
- **Aturdido** (haz con `stunOnHit`, linterna futura): se suelta, cae al agua (unos 0,7 s, 1 m hacia fuera), flota mientras dura el aturdido y vuelve a nadar y a trepar por el mismo punto. Probado con `StunNearest`.
- **No ataca a los jugadores** ni los busca: un jugador nadando a su lado no le distrae. Decisión: su amenaza es el faro, y así no compite con la Chispa.
- Muere pegado a la pared: el clip `Die` lo encoge y le recoge las patas, y se disuelve en 1 s sin dejar de seguir al faro.

![[trepador-combate.png]]

*El anfitrión golpea con el remo-garrote a un Trepador asomado al borde (aviso "-12 a un eco").*

### Botín

Con `EnemyLoot`, igual que la [[Chispa Gris]]: quien da el golpe final recibe **2–3 Aceite de Luz** en el inventario. Probado sin conexión (+3) y en red, con el golpe final del clon (+2 al jugador 2).

### Aparición en las oleadas (F3-06)

La aparición provisional de F3-05 (1–2 Trepadores por noche desde `IslandEnemySpawnConfig`) **se quitó**. Ahora los Trepadores salen de las oleadas por datos: ver [[Oleadas nocturnas]].

- Cada noche tiene su asset `WaveData` con las tandas, la hora, el lado y cuántos Trepadores salen (Zona 1: 1, 2, 3, 4 y 2 en las noches 1 a 5).
- Aparecen en el agua a 26 m del faro, por un rumbo con agua libre hasta él (sin una isla en medio), y desde ahí hacen lo mismo que en F3-05.
- Respetan el límite de 40 ecos activos: si está lleno, esperan su turno hasta el amanecer.
- **Al amanecer** los Trepadores de la oleada que sigan vivos se disuelven con su muerte visual, sin botín.
- `IslandEnemySpawnConfig` conserva solo `climberPrefab` y `climberSpawnDistance` para `EnemyDebug.SpawnTrepador` (depuración). Los Trepadores de depuración no son de la oleada y no se disuelven al amanecer.

### Depuración (`EnemyDebug`)

| Orden | Quién | Qué hace |
| --- | --- | --- |
| `SpawnTrepador(rumbo, distancia)` | Anfitrión | Trepador en el mar en ese rumbo (0 = norte). Distancia ≤ 0: la de la config |
| `SpawnTrepador("este", 12)` | Anfitrión | Por lado: norte, sur, este, oeste (o N, S, E, O) |
| `Climbers()` | Cualquiera | Fase, altura, punto de la pared, pose local, vida, integridad y daño medido |
| `ResetStructureStats()` | Anfitrión | Pone a cero el daño medido |
| `WallJitter(true)` / `WallJitter()` | Cualquiera | Empieza a medir / devuelve cuánto se mueve el visual en el espacio del faro mientras ataca |
| `SendToClones("Climbers")` | Editor MPPM | Lo ejecuta el clon: `List`, `Climbers`, `WallJitterStart`, `WallJitter`, `SpawnTrepador` (se rechaza) y `Leave` |

### Pruebas (2026-11-18)

**Sin conexión** (`StartOfflineTest`, ×1):

- **Nado y agarre:** a 12 m al norte, nada 5 m en 2,48 s (2 m/s), se agarra y trepa hasta la altura de ataque en 1,58 s, y da el primer golpe 0,6 s después.
- **Pegado al faro que se balancea:** posición local fija en (0; 1,50; 6,50) mientras en el mundo subía y bajaba entre 1,38 y 1,54 m. En el anfitrión, el visual se movió 0,3–0,7 cm en el espacio del faro (`WallJitter`, unos 4.900 frames).
- **Daño a la estructura:** un golpe de 2 cada 96 ticks exactos (1,5 s). 26 golpes en 37,5 s; sin molestarle, 50 golpes de 100 a 0. Con cuatro Trepadores, la integridad baja a 0 y el faro deja de aceptar daño (la derrota es F3-09).
- **Lados:** norte, este y sur dan "Un Trepador sube por el lado norte / este / sur" en la HUD (comprobado leyendo los avisos justo al saltar el evento). A 225° (suroeste) el aviso dice "sur".
- **Rampa:** llegando por 135° (la cara de la rampa) trepa por 105°, en la cara este, con todo el cuerpo sobre pared lisa.
- **Remo:** el jugador junto al borde norte lo mata en 5 golpes (55 → 7 → muerto) y recibe +3 Aceite de Luz (`[Enemy][Botín] … +3 Aceite de Luz`).
- **Aturdido:** con `StunNearest` se suelta, cae al agua 1,1 m hacia fuera y, pasado el aturdido, vuelve a su punto.
- **Haz:** apuntado y quieto sobre un Trepador en la pared, lo mata en 3,05 s (16 pulsos). Sin botín.
- **Noche:** al pasar a Noche, "2 Trepador(es) en camino"; el primero sale a los 8 s, a 24 m.
- **Límite de 40:** con 19 Chispas en las islas se crean 19 Trepadores más y los 6 siguientes se rechazan con aviso. Con 40 ecos (20 Trepadores pegados al faro) el editor va a unos 103 FPS de media, frente a 131 con solo las 19 Chispas. Era el editor con el clon de MPPM abierto: no es una medida de build.
- Las Chispas de las islas siguen patrullando igual.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon):

- **Misma posición y vida:** anfitrión y clon ven el mismo Trepador en (−0,07; 1,83; 6,50), con 55 de vida e integridad 84.
- **Sin tirones en el clon:** la primera versión movía el visual de los clientes con `MovePointAtTime`, como los jugadores. Daba 7–11 cm de rango vertical en el clon. Con la pose local `[Networked]` interpolada sobre el faro dibujado: **0,00 cm** en el anfitrión y en el clon, y el mismo punto local en los dos, p. ej. (6,500; 1,800; −1,741).
- **Aviso:** el clon recibe `[Trepador][Client] … sube por el lado North / East` con el lado correcto. El anfitrión ve "Un Trepador sube por el lado norte | … este" y luego "… oeste".
- **Remo desde el clon:** el jugador 2, en el borde norte, lo mata en 5 golpes y recibe +2 Aceite de Luz.
- **Entrar tarde:** el clon sale (`SendToClones("Leave")`) y vuelve a entrar (jugador 3) con tres Trepadores atacando. Los ve pegados al faro (`plataforma=faro`, `Attack`, misma posición) y su visual se mueve 0,00 cm.

**No probado:**

- Con 3–4 jugadores a la vez, en build y con latencia real.
- El arpón contra el Trepador (usa el mismo código que el remo).
- El rendimiento en una build y en un PC de gama baja.
- Varios Trepadores muy juntos llegando a la vez a la misma cara (el reparto por ángulo está programado, pero solo se probó con 4 a la vez).

### Archivos

- **Scripts** (`Assets/_Game/Scripts/Enemies/`): `TrepadorBehaviour` (nuevo). Cambios en `EnemyBehaviour` (`OwnsMovement`, `Simulate`, `OnBrainSpawned`, `OnStunned`, `OnBrainEvent`), `EnemyBrain` (`PlatformId`, pose local, `SetActivity`, `CountAttack`, `RaiseEvent`), `EnemyVisual` (pose sobre la plataforma, `Speed` sobre ella), `EnemyData` (sección "Escalada"), `EnemyDirector` e `IslandEnemySpawnConfig` (aparición provisional) y `EnemyDebug`.
- **HUD:** `GameHud.HandleClimbStarted` y los textos de `UiTexts`.
- **Prefab de red:** `Assets/_Game/Prefabs/Enemies/Trepador.prefab`. Lleva `NetworkObject`, `NetworkTransform`, `EnemyBrain`, `TrepadorBehaviour`, `EnemyVisual`, `NetworkPoolable` (pool) y una hurtbox de cápsula horizontal (trigger). `Trepador_Visual` va anidado como "Visual".
- **Builder:** `ArtSource/Gameplay/Enemies/EnemyBuilder.cs` (idempotente; crea también la Chispa y monta el `EnemyDirector` en Mar). Las oleadas: `WaveBuilder.cs` (F3-06).

## Capturas

Las capturas del modelo actual están en **Estilo Rubber Hose**. Las de abajo son del placeholder (2026-11-06) y se conservan como referencia.

De día (luz del sol `#FFE2B8`, ambiente `#9FC3C9`): un Trepador subiendo por una pared de prueba (orientado como lo hará la IA) y otro en el suelo, junto a un [[Guardafaro]] y tres [[Chispa Gris|Chispas]]:

![[ecos-chispa-trepador.png]]

De noche (luna `#8FA8CC`, ambiente `#2C3E5C`, niebla lineal `#33445C` de 15 a 90 m) con ecos a 5, 12, 20 y 30 m, vistos desde la cámara de tercera persona. El Trepador de la pared se recorta por el fresnel y los ojos:

![[ecos-noche.png]]

Prueba de grises ([[style]] §1.10): el guardafaro se ve más claro que los ecos, y los núcleos son los puntos más blancos.

![[ecos-noche-grises.png]]

La prueba de silueta a 20 m está en la sección **Silueta**.

## Relacionado

- Guía visual: [[style]] (§1.5 niebla y ecos, §1.10 legibilidad, §2 presupuesto y materiales, §3 siluetas)
- Decisión: [[Adelantar islas y enemigos]]
- Faro: [[Estado del faro]] (integridad) · [[Haz de luz]] · [[Combate]]
- Personajes: [[Chispa Gris]] · [[Guardafaro]]
- Estilo: [[Dirección Rubber Hose]] · Modelo: [[Modelos de Tripo para personajes y ecos]]
- Tareas: [[PROGRESS]]. F3-02 (esta ficha, el shader y el prefab), F3-03 (IA base `EnemyBrain`), F3-04 ([[Chispa Gris]]), F3-05 (comportamiento en juego, sección **Comportamiento en juego (F3-05)**), RH-06 (modelo de Tripo y estilo Rubber Hose)
