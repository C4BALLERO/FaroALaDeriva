---
tipo: personaje
categoria: jefe
zona: 1
estado: en-unity
modelo: tripo
estilo: rubber-hose
fecha: 2026-11-20
actualizado: 2026-12-06
tags: [personaje, jefe, eco, medusa-madre, tripo, rubber-hose]
---

# Medusa Madre

> Primer jefe del juego: una medusa gigante hecha de niebla que emerge junto al faro en la **noche 5 de la Zona 1, Aguas Tranquilas** (ver [[GDD]], "Zonas"). Golpea la cubierta con dos látigos, suelta [[Chispa Gris|Chispas]] desde debajo de la campana y, a mitad de combate, se enfurece: su corona de púas crece y late, y su luz pasa de violeta a magenta.

> [!info] Modelo de Tripo con estilo Rubber Hose (2026-12-06)
> El modelo es la medusa rosa con espinas que el usuario generó, rigó y animó en Tripo ([[Modelos de Tripo para personajes y ecos]]): su esqueleto de 94 huesos (topología *aquatic*) y su `preset:aquatic:march` son la base. Los clips del juego se hicieron en Blender sobre ese mismo rig. Lleva el estilo de [[Dirección Rubber Hose]] (RH-06): contorno de tinta, sombra dura de un corte, cuerpo de niebla traslúcido, ojos ovalados con pupila en cuña, látigos en arco de manguera y anticipación y recuperación en todos los clips.
>
> Sustituye al modelo propio de Blender (2026-11-24/27) sin romper el contrato: mismos prefabs y GUID, mismo Animator con los mismos parámetros, estados y capas, mismas duraciones e instantes (golpe a 1,0 s, sobre la cubierta hasta 2,4 s; suelta a 1,0 s), mismos materiales y puntos para la IA. El modelo anterior está en **Modelo anterior**.

![[rh-medusa-madre-dia.png]]

## Silueta

**Cúpula + arcos + cortina** ([[style]] §3.2 y §3.3). Se reconoce a cualquier distancia por cuatro rasgos:

- **Campana en cúpula** de 7,8 m de diámetro, con gajos marcados por surcos (las rayas de la textura de Tripo, pasadas al color de vértice) y una **corona de púas** en la cima.
- **Cuernos** curvos que salen del borde de la campana hacia fuera y abajo, como garfios.
- **Seis látigos** gruesos que salen del borde y se alzan en arcos de manguera por encima de la cúpula. Dos de ellos (los de delante) son los de ataque.
- **Cortina de hebras** finas que cuelgan del borde hasta el agua y siguen por debajo (hasta −3,3 m).

Delante, sobre el borde, lleva **dos ojos ovalados** grandes (0,62 m de radio, a 6,35 m de altura) con anillo de tinta y pupila en cuña: es lo más claro del cuerpo después del núcleo. El **núcleo** (manubrio y racimo) brilla bajo la campana y se ve a través de ella porque el cuerpo es traslúcido.

En la **fase 2** la corona se alarga (escala 1,06–1,18 frente a 0,86) y late rápido, el núcleo crece y late, y todo pasa a magenta. Se distingue de la fase 1 también en grises.

Es el único ser con forma de cúpula y el más grande del juego (escala de [[style]] §3.4: 14–15 m).

## Tamaño

- **Escala:** el FBX de Tripo mide 1 de alto; se escala ×13,5. Campana de 7,8 m de diámetro entre 4,3 m (borde) y unos 9,2 m (cúpula); la corona llega a 11,05 m en reposo.
- **Altura:** fijada para que el centro del manubrio quede en `WeakPoint` (5,2 m). Lo más bajo en reposo: −2,45 m (hebras); en los clips, hasta −3,3 m (−7,3 m al hundirse en `Die`).
- **Látigos:** A1 7,2 m · A2 9,9 m (ataque, izquierda) · A3 7,4 m (ataque, derecha) · A4 8,3 m · A5 8,5 m · A6 6,7 m.
- **Pivote a nivel del mar** (y = 0), 1 unidad = 1 m, Y arriba, mira hacia **+Z** (hacia el faro).
- **Triángulos:** **12.999** (LOD0) y **5.199** (LOD1), ojos incluidos. El original de Tripo tiene 18.942. Límites de los jefes en [[style]] §2.1: 15.000 y 6.000. LOD Group: tamaño 14 m, LOD0 hasta el 15 % de la pantalla (unos 80 m), LOD1 hasta el 1 %.
- **Huesos:** **118** = los 94 de Tripo + 24 añadidos. Con peso: **74** en el LOD0 (límite 75) y 73 en el LOD1; como mucho 4 por vértice.

## Paleta

Colores de [[style]] §1.5. Sin amarillo (es la luz del faro), sin cian (es el núcleo de los ecos comunes) y sin rojo anaranjado (es la lava de la Zona 3). El rosa del original de Tripo se queda solo en la luz: el cuerpo es niebla oscura.

| Uso | Fase 1 | Fase 2 |
| --- | --- | --- |
| Cuerpo | `#161C28` | `#1C1626` (un punto de violeta) |
| Borde / disolución | `#3A4A63` | `#4A3A63` |
| Núcleo, ojos, rayas y fresnel | `#C77DFF` violeta bioluminiscente, HDR **1,9** | `#FF5FA2` magenta, HDR **2,0** |
| Tinta (contorno y ojos) | `#211923` | `#211923` |
| Destello de golpe | `#C9D6DC` | `#C9D6DC` |

Las dos intensidades están dentro del escalón 3 de la jerarquía de brillo (1,6–2,0, [[style]] §1.9).

## Materiales

Los dos usan el shader compartido `FaroALaDeriva/Eco Niebla` (`Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader`), **sin cambios en el shader**. Mismos assets y GUID que antes:

- `Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre.mat`: fase 1. Es el material que lleva el prefab (los dos LOD lo comparten).
- `Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat`: fase 2. Lo pone `MedusaMadreVisual` con `EnemyVisual.SetBaseMaterial`.

Keywords (las dos fases): `_ECO_TRANSLUCENT` (cola 3000, interior 0,8, borde 0,95), `_ECO_OUTLINE`, `_ECO_TOON` y `_ECO_EYE`. Sin `_ECO_NORMALMAP` (ver **Modelo de Tripo**).

| Parámetro | Fase 1 | Fase 2 | Para qué |
| --- | --- | --- | --- |
| `_CoreColor` / `_CoreIntensity` | `#C77DFF` / 1,9 | `#FF5FA2` / 2,0 | Núcleo, ojos, rayas y fresnel (`_RimColor` igual) |
| `_BodyColor` / `_EdgeColor` | `#161C28` / `#3A4A63` | `#1C1626` / `#4A3A63` | Cuerpo y borde |
| `_Opacity` / `_EdgeOpacity` | 0,8 / 0,95 | 0,8 / 0,95 | Niebla traslúcida: el núcleo se ve a través de la campana |
| `_FresnelStrength` / `_FresnelPower` | 0,45 / 2,0 | 0,50 / 2,0 | Borde que recorta la cúpula contra el cielo |
| `_FrayAmount` | 0,35 | 0,45 | Deshilachado |
| `_NoiseScale` / `_NoiseSpeed` | 3 / 0,5 | 3 / 1,0 | En la fase 2 la niebla hierve |
| `_WobbleAmount` | 0,04 m | 0,06 m | Bamboleo de vértices |
| `_OutlineColor` / `_OutlineWidth` / `_OutlineMaxWidth` | `#211923` / 0,006 / 0,09 | igual | Contorno de tinta (Rubber Hose) |
| `_ToonCut` / `_ToonShade` | 0,1 / 0,35 | igual | Sombra dura de un corte |
| `_PupilSize` | (0,36; 0,5; −0,06) | igual | Ojos de dibujo con pupila en cuña |
| `_HitFlash` / `_Stunned` / `_Dissolve` | 0 | 0 | **Animables** por la IA en una instancia temporal |

**Color de vértice** (lineal): R = brillo (rayas de la campana hasta 0,42, sacadas de la luminancia de la textura de Tripo; núcleo 0,9; racimo 0,75; ojos 1). G = deshilachado (parte baja de la campana, hebras y puntas de látigos y cuernos). UV0 solo sirve para los ojos (esfera unidad); el resto lleva (0,6; 0) y no dibuja tinta.

Sin luces propias: el violeta lo dan el material y el bloom.

## Prefab

`Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab` (mismo GUID; la raíz y su Animator son los mismos objetos, que referencia el prefab de red). Jerarquía:

```
MedusaMadre_Visual                 (Animator, sin Avatar ni root motion)
└─ Model                           (armature del FBX + LOD Group)
   ├─ MedusaMadre_LOD0 / _LOD1     (SkinnedMeshRenderer, raíz Root)
   ├─ SlamTarget_L / _R            (marcas fijas: donde golpean los látigos de ataque)
   └─ Root                         (flota, se inclina, se hunde al morir; gira sobre el núcleo)
      ├─ Bell                      (inclinación propia sobre BeamTarget)
      │  ├─ BeamTarget
      │  ├─ Spikes                 (corona: la escala la pone la capa Fase2)
      │  └─ tripo_Root             (esqueleto de Tripo: sube en cada contracción)
      │     ├─ Bell_Rim_0..7       (añadidos: el borde entra y se recoge en cada latido)
      │     ├─ bone_1..6, 10..17, 18..23, 32..36, 64..71   (látigos A1–A5 de Tripo)
      │     │     bone_16/Hitbox_TentacleL, bone_23/Hitbox_TentacleR
      │     ├─ mt_A6_0..4          (añadido: el látigo A6, que Tripo dejó sin cadena)
      │     ├─ cadenas de la cortina de Tripo (C1–C4) y Tentacle_00, Tentacle_01 (añadidas en los huecos)
      │     └─ resto de huesos de Tripo
      └─ Core                      (núcleo: la capa Fase2 lo hace latir)
         ├─ WeakPoint
         └─ SummonOrigin
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `LODGroup`, `SkinnedMeshRenderer`, `Transform`.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado ([[style]] §2.3). Los renderers no proyectan ni reciben sombras. Sus límites cubren todas las poses (de (−10; −8,5; −10) a (10; 16; 13) m en el espacio de la raíz).

### Puntos hijos para @ia

Posiciones en reposo, en metros, en el espacio del prefab (pivote a nivel del mar, +Z hacia el faro). La IA usa los valores copiados en `MedusaMadreData` (no cambian).

| Punto | Ruta | Posición | Para qué |
| --- | --- | --- | --- |
| `BeamTarget` | `Model/Root/Bell/BeamTarget` | (0; 7,5; 0) | Centro de la campana: a dónde apuntan el haz, la linterna y el arpón; ancla de la barra de vida |
| `WeakPoint` | `Model/Root/Core/WeakPoint` | (0; 5,2; 0) | Centro del núcleo: **punto débil** |
| `SummonOrigin` | `Model/Root/Core/SummonOrigin` | (0; 3,8; 1,2) | Origen de las [[Chispa Gris\|Chispas]] invocadas y de los proyectiles |
| `Hitbox_TentacleL` / `_R` | `…/bone_10/…/bone_16/Hitbox_TentacleL` y `…/bone_18/…/bone_23/Hitbox_TentacleR` | (−1,84; 10,36; 2,98) y (2,05; 10,24; 3,03) en reposo (látigos alzados) | Centro del tramo del látigo que queda sobre la cubierta. **Sigue la animación**: VFX, sonido y depuración, no lógica. **Ruta nueva**: la cadena `TentacleL/R` del modelo anterior ya no existe; el nombre sí se conserva |
| `SlamTarget_L` / `_R` | `Model/SlamTarget_{L,R}` | (±2,05; 1,2; 8,76) | **Fijos.** Donde la articulación de cada látigo de ataque toca la cubierta en el impacto (1,0 s) y se queda hasta 2,4 s. Medido en Unity: 0,00 m a 1,0 s y como mucho 0,04 m hasta 2,4 s |

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/MedusaMadre/Animations/MedusaMadre.controller` (el mismo asset: solo cambiaron los clips de cada estado). `EnemyVisual` escribe sus parámetros de siempre.

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad horizontal en m/s (deriva) |
| `IsGrounded` | bool (por defecto `true`) | Parámetro estándar; sin uso |
| `Attack` | trigger | Golpe con los dos látigos de ataque |
| `Summon` | trigger | Invocar Chispas o lanzar un proyectil |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdida (mientras sea `true`) |
| `PhaseChange` | trigger | Animación de enfurecerse (una vez, al pasar a la fase 2) |
| `Phase2` | bool | Aspecto de la fase 2 (corona larga y núcleo que late rápido). Se queda en `true` |
| `Die` | trigger | Muere. No hay salida de Die |

**Capa base: estados** (las transiciones no cambian)

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `MedusaMadre_Idle` (4 s, bucle) | `Speed < 0,1` | Move, Attack, Summon, Hit, Stunned, PhaseChange, Die |
| Move | Blend tree 1D por `Speed`: `MedusaMadre_Move` a 0,5 m/s (timeScale 0,5) y a 3 m/s (timeScale 1,4) | `Speed > 0,0999` | Idle y los mismos que Idle |
| Attack | `MedusaMadre_Attack` (3,0 s; **impacto a 1,0 s**, sobre la cubierta hasta **2,4 s**) | trigger `Attack` desde Idle o Move | Idle, Move o Stunned al 90 %; Hit, Stunned, PhaseChange o Die en cualquier momento |
| Summon | `MedusaMadre_Summon` (2,0 s; **suelta a 1,0 s**) | trigger `Summon` desde Idle o Move | Igual que Attack |
| Hit | `MedusaMadre_Hit` (0,6 s) | trigger `Hit` | Idle, Move o Stunned al 90 %; PhaseChange o Die |
| Stunned | `MedusaMadre_Stunned` (2,4 s, bucle) | `Stunned = true` | Idle con `Stunned = false`; Hit, PhaseChange o Die |
| PhaseChange | `MedusaMadre_PhaseChange` (2,6 s) | trigger `PhaseChange` | Idle, Move o Stunned al 90 %; Die |
| Die | `MedusaMadre_Die` (3,2 s) | trigger `Die` | Ninguna |
| Emerge | `MedusaMadre_Emerge` (4,0 s) | Solo con `Animator.Play("Emerge")` | Idle al 95 %; Die |

**Capa "Fase2"** (override, peso 1). Solo anima la escala de `Spikes` y de `Core` (máscara `MedusaMadre_Fase.mask`); la capa base no los toca (máscara `MedusaMadre_Base.mask`). Las dos máscaras son los mismos assets, rehechos con los huesos nuevos (122 rutas).

| Estado | Clip | Cuándo |
| --- | --- | --- |
| Fase1 (por defecto) | `MedusaMadre_Fase1` (4 s, bucle): corona corta (0,85–0,87); núcleo que late despacio (1–1,06) | `Phase2 = false` |
| Fase2 | `MedusaMadre_Fase2` (1,6 s, bucle): corona larga que late (1,06–1,18); núcleo grande que late rápido (1,1–1,22) | `Phase2 = true` |

> [!note] La corona ya no desaparece en la fase 1
> La medusa de Tripo lleva la corona de púas en su forma. En la fase 1 está recogida (×0,86) y en la fase 2 crece un 25–35 % y late, con el cambio a magenta. Antes, la corona tenía escala 0 en la fase 1.

**Lista**

- [x] Idle: flota y late una vez cada 4 s (la campana se estrecha y sube, y luego se ensancha y baja: **squash/stretch**, 24 cm de latido en `tripo_Root`); la cortina ondula con retardo por tramo y los látigos responden al latido con retraso.
- [x] Moverse (`Speed`): dos latidos por ciclo, deriva apenas inclinada (3°). La cortina usa la onda del `preset:aquatic:march` de Tripo (su curva de vaivén, normalizada) con retardo por cadena y por tramo; los látigos quedan atrás.
- [x] Atacar (`Attack`): **anticipación** (0–0,55 s: recoge los dos látigos de ataque sobre la campana y hacia atrás, la campana se encoge y se echa atrás); a 0,8 s los látigos están alzados por encima de la cúpula (aviso); **latigazo** a 1,0 s: la campana se lanza adelante y se aplasta, y cada látigo cae en arco sobre su `SlamTarget`; se queda tumbado sobre la cubierta hacia el faro, retorciéndose, hasta 2,4 s; **recuperación**: se despega (2,5 s), se arquea hacia atrás como una manguera (2,6 s), se recoge (2,72 s) y rebota (2,86 s) hasta Idle (3,0 s).
- [x] Invocar o lanzar (`Summon`): se encoge y se echa atrás con los látigos recogidos (0,7 s), escupe hacia delante con la cortina abierta (1,0 s) y rebota.
- [x] Recibir golpe (`Hit`): sacudida atrás con los látigos sacudidos; vuelve pasándose un poco.
- [x] Aturdida (`Stunned`): se hunde 0,8 m, se tambalea y los látigos cuelgan flojos y se balancean.
- [x] Cambio a fase 2 (`PhaseChange` + `Phase2`): se encoge y sube (0,8 s), se abre de golpe con la cortina en abanico (1,2 s), se asienta y recoge los látigos.
- [x] Morir (`Die`): se infla, se desploma ladeada y se hunde 4,5 m; los látigos quedan arriba. La disolución la hace el material.
- [x] Emerger (`Emerge`, 4 s): sube cerrada con los látigos recogidos y se abre al final (3,3 s). No mueve la raíz (la sube `MedusaMadreBehaviour`).
- [ ] Barrido lateral con un látigo (segundo ataque): sin hacer (no está en el alcance).

Son tomas del FBX a 30 fps (rig Generic **sin Avatar**; rutas `Model/Root/...`), sin eventos de animación. La toma `MedusaMadre_ARest` del FBX se ignora.

**Nada atraviesa la cubierta ni la torre** (medido en Unity por `MedusaMadreTripoVerify` con el LOD0 deformado cada 0,1 s, y en Blender por `mt_check.py`): fuera de la ventana del golpe ningún vértice baja a menos de 1 m sobre la cubierta. La torre queda a 4,2 m o más en todos los clips salvo `Attack`, donde la punta del látigo derecho, tumbada hacia el centro, se queda a 0,6 m de la pared (no la toca).

## Estilo Rubber Hose

Tarea RH-06 (parte 3) de [[Dirección Rubber Hose]], como [[Chispa Gris]], [[Trepador]], [[Bebedor de Luz]] y [[Ahogado]].

- **Contorno, sombra dura, niebla traslúcida y ojos de dibujo:** ver **Materiales**. Los ojos son ovalados (más altos que anchos), con anillo de tinta y pupila en cuña, y se leen de noche y en grises.
- **Látigos en arco de manguera:** los pesos de Tripo de cada látigo se limpian, se completan por distancia y se suavizan en arco a lo largo de la cadena (6 pasadas), así que se doblan en curva. En el golpe se **estiran** como mangueras: el izquierdo un 6 % y el derecho, más corto, un 48 %, para llegar a su `SlamTarget` y dejar 2,4–2,9 m de látigo sobre la cubierta (la cápsula del golpe mide 2 m).
- **Campana con squash/stretch** en Idle y Move (también en Hit, Summon, PhaseChange y Die): el borde (8 huesos `Bell_Rim`) entra y baja mientras `tripo_Root` sube.
- **Cortina con retardo por tramo** en todos los clips: la onda baja por cada cadena y cada cadena va desfasada según su ángulo.
- **Anticipación y recuperación** en todos los clips de acción (ver **Animaciones**).

De día, desde la cubierta, detrás de dos [[Guardafaro|guardafaros]] (fase 1, Idle):

![[rh-medusa-madre-dia.png]]

De noche, con la niebla de escena ([[style]] §1.11), a unos 21 m desde el lado del faro. Abajo, la misma imagen en grises ([[style]] §1.10): los ojos y el núcleo son lo más claro y el contorno recorta los látigos y los cuernos.

![[rh-medusa-madre-noche.png]]

El ataque de perfil (el faro a la izquierda) en 0; 0,25; 0,55; 0,8 (aviso); 0,9; 1,0 (impacto); 1,7; 2,4; 2,6 y 2,86 s:

![[rh-medusa-madre-ataque.png]]

La fase 2 (`Eco_MedusaMadre_Fase2` y clip `Fase2`), de día y de noche:

![[rh-medusa-madre-fase2.png]]

## Notas para @ia (F3-14)

Nada de esto cambia con el modelo nuevo: mismos puntos, tiempos y parámetros.

- **Dónde ponerla:** raíz sobre el nivel del mar, mirando al faro con su +Z, a **13,5 m** del centro del faro (`standDistance`). Los `SlamTarget` caen a unos 5,2 m del centro del faro, sobre la cubierta.
- **Ataque de tentáculos:** aviso durante 0,8 s (látigos alzados), **impacto a 1,0 s**, látigos sobre la cubierta hasta **2,4 s**. Daño con temporizador propio en `FixedUpdateNetwork()`, en las cápsulas de `SlamTarget_{L,R}` (2 m hacia el faro).
- **Invocar o lanzar:** suelta a **1,0 s** desde `SummonOrigin`.
- **Fase 2:** `PhaseChange`, `Phase2 = true` y `Eco_MedusaMadre_Fase2.mat` en los dos LOD (`MedusaMadreVisual` ya lo hace).
- **Al morir:** `_Dissolve` de 0 a 1 en **3,2 s**; el clip la hunde 4,5 m.
- **Nada de eventos de animación ni root motion para la lógica.**
- **Pendiente de la IA (sin cambios):** llamar a `Emerge` al aparecer.

## Modelo de Tripo

- **Original:** `ArtSource/Tripo/MedusaMadre_RH/MedusaMadre_Tripo_March.fbx`. Es la medusa rosa con espinas importada en Tripo Studio (modelo importado `01a242bc-8652-7ea1-909c-b25564307bdd`) y rigada allí (modelo rigado `01a242bd-27ae-7ead-8db1-843ddc40b760`): 18.942 tris, 9.865 vértices, textura embebida, **94 huesos** (`tripo::Root` y `bone_N`, topología *aquatic*) y la acción `Armature|preset:aquatic:march` (fotogramas 1–30 a 24 fps). No se modifica.
- **Rig de Tripo como base:** se conservan los 94 huesos y su reposo (`tripo::Root` pasa a llamarse `tripo_Root`: Unity trata `::` como espacio de nombres). Se le añaden 24 huesos:
  - `Root`, `Bell`, `Spikes` y `Core`, con los nombres y rutas del modelo anterior (los usan las máscaras, la capa Fase2 y los puntos).
  - `Bell_Rim_0..7`: anillo del borde para el latido.
  - `mt_A6_0..4`: el látigo A6, que el auto-rig dejó sin cadena.
  - `mt_A3_Tip`: la punta del látigo A3 (la cadena de Tripo acaba 0,8 m antes que la malla).
  - `Tentacle_00` y `Tentacle_01` (3 huesos cada uno): cadenas de la cortina en los dos huecos de más de 80° que dejan las cuatro de Tripo.
- **Pesos de Tripo transferidos:** en los látigos, el 74 % del peso sale de los pesos de Tripo (limpios: sin huesos a más de 1 m), completados por distancia y suavizados en arco. La campana se reparte entre `tripo_Root` y los dos `Bell_Rim` más cercanos; la corona entre el borde y `Spikes`; núcleo y racimo en `Core`; las hebras entre las dos cadenas de la cortina más cercanas por ángulo.
- **Clip de Tripo para Move:** el `preset:aquatic:march` solo gira una cadena de la cortina (`tripo::Spine_0`, 36° de vaivén). Su curva, normalizada, es la brazada de toda la cortina en Move. Los demás clips son nuevos, sobre el mismo rig. El march original se guarda en `MedusaMadreTripo.blend` como referencia.
- **Reducción:** cada parte se reduce por separado (campana con cuernos y látigos a 6.700 tris, núcleo a 900, hebras con el resto; el LOD1 a 2.500 / 330 / resto, con la mitad de las hebras). **Sin mapa normal:** la reducción es suave (de 18.942 a 13.000) y el detalle de la textura de Tripo son rayas de color, que van al color de vértice R.
- **Ojos propios:** dos esferas ovaladas (0,82 × 1,22) de 0,62 m en el frente de la campana, con su UV de ojo para `_ECO_EYE` (2 × 252 tris en el LOD0 y 2 × 80 en el LOD1).

### Cómo se regenera (desde la raíz del repositorio)

1. Blender (unos 25 s): `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --factory-startup -P ArtSource/Blender/MedusaMadre_Tripo/build_medusa_madre_tripo.py`
   Escribe `Assets/_Game/Art/Characters/MedusaMadre/MedusaMadreTripo.fbx` (9 MB), `ArtSource/Blender/MedusaMadre_Tripo/medusa_madre_tripo.json` y `MedusaMadreTripo.blend` (9 MB; los dos binarios en Git LFS).
2. Unity: `ArtSource/Characters/MedusaMadre/MedusaMadreTripoSetup.cs` (importador, máscaras, materiales, clips del controller y prefab; idempotente).
3. Comprobación: `MedusaMadreTripoVerify.cs` (misma carpeta; termina en "ERRORES: 0"). Comprueba GUID y fileID, shader, los dos materiales, clips y duraciones, máscaras, controller, prefab, puntos, tris, huesos, caras hacia fuera (volumen con signo positivo), límites, el prefab de red y simula el Animator y el golpe.
4. Capturas: `MedusaMadreTripoCapture.cs` (las cuatro de **Estilo Rubber Hose**).

| Script (`ArtSource/Blender/MedusaMadre_Tripo/`) | Qué tiene |
| --- | --- |
| `build_medusa_madre_tripo.py` | El proceso completo |
| `mt_util.py` | Rutas, medidas del contrato, presupuesto y ejes |
| `mt_mesh.py` | Partes de la malla (campana, cuernos, látigos, núcleo, racimo, hebras), LOD, color de vértice y ojos |
| `mt_rig.py` | Huesos añadidos y pesos |
| `mt_anim.py` | Los 11 clips (pose por hueso y horneado) |
| `mt_check.py` | Medidas sobre el `.blend`: torre, cubierta y golpe en cada clip |
| `mt_sheet.py` | Hoja de fotogramas de los clips con la cubierta y la torre |
| `mt_views.py`, `mt_inspect.py` | Vistas e inspección del FBX de Tripo (la detección de la animación de `mt_inspect.py` no funciona con las acciones por ranuras de Blender 5) |

## Modelo anterior

Modelo propio de Blender (2026-11-24, pasada de detalle el 2026-11-27; [[Modelos propios en Blender]]): campana lobulada con nervios, núcleo con pétalos, brazos orales, 16 tentáculos finos y dos tentáculos de ataque con maza, 70 huesos, 14.055 / 5.031 tris. Sus scripts siguen en `ArtSource/Blender/MedusaMadre/` y `ArtSource/Characters/MedusaMadre/` (`MedusaMadreBlenderSetup.cs`, `MedusaMadreVerify.cs`, `MedusaMadreCapture.cs`) y su FBX en `Assets/_Game/Art/Characters/MedusaMadre/MedusaMadre.fbx`, sin uso. **No ejecutes `MedusaMadreBlenderSetup.cs`**: volvería a poner el modelo anterior en el prefab. El placeholder por código (`MedusaMadreBuilder.cs`, `Meshes/`, `Animations/*.anim`) también sigue sin uso.

![[medusa-madre-blender.png]]

## Comportamiento (resumen)

Jefe de la noche 5 de la Zona 1. Aparece junto al faro, golpea la cubierta con sus látigos de ataque y suelta Chispas. A mitad de combate pasa a una segunda fase más agresiva. Es un eco: odia la luz y recibe ×2 dentro del haz. Al derrotarla suelta Perlas de Bruma ([[GDD]], "Recolección"). La lógica y las dos fases son de F3-14.

## Comportamiento en juego (F3-14)

Detalle completo, valores y pruebas en [[Jefe Medusa Madre]]. En corto:

- **Aparece** en la noche 5 a los 150 s, a **13,5 m** del centro del faro. Sube desde −10 m en 4 s; mientras sube no ataca ni recibe daño. Aviso "La Medusa Madre emerge de la Bruma" y barra de vida.
- **Vida:** 1.200 con 1–2 jugadores (+35 % por cada jugador más). **Fase 2 al 50 %**: `PhaseChange` (2,6 s, invulnerable), `Phase2 = true` y `Eco_MedusaMadre_Fase2.mat` en todos los renderers.
- **Golpe de tentáculos** (clip `Attack`, 3,0 s): marcas en la cubierta desde el inicio, impacto a 1,0 s en dos cápsulas desde `SlamTarget_{L,R}` 2 m hacia el centro (1,1 m de radio). 25 de daño (30 en la fase 2) y 1 de integridad por tentáculo. Los tentáculos quedan 1,4 s sobre la cubierta: es la única ventana para las armas. En la fase 2 puede encadenar un golpe doble.
- **Invocar** (clip `Summon`, suelta a 1,0 s): 3 Chispas (4 en la fase 2) desde delante de `SummonOrigin`.
- **Lluvia de niebla** (fase 2, clip `Summon`): 6 proyectiles desde `SummonOrigin` a puntos marcados de la cubierta, 15 de daño, caen 1,4 s después de soltarlos.
- **Debilidad:** la luz. El **núcleo** (`WeakPoint`) arde 10/s mientras lo toca la linterna o el haz. **Inmune al aturdido.**
- **Muerte:** `Die` y disolución en 3,2 s.
- **Red:** todo lo decide el host; fase, ataque en curso y marcas son estado de red (`BossPhases`).

## Capturas

Las del modelo de Tripo están en **Estilo Rubber Hose**. Prueba rápida en Play sin red (2026-12-06, escena temporal con solo el prefab visual): arranca en Idle/Fase1 con la corona a 0,86, el ataque entra y vuelve a Idle, y con `Phase2` + `PhaseChange` pasa a Fase2 con la corona a 1,16; sin errores en la consola.

Capturas del modelo anterior (Blender), como referencia:

![[medusa-madre-unity.png]]

![[medusa-madre.png]]

![[medusa-madre-fase2.png]]

## Relacionado

- Guía visual: [[style]] (§1.5 niebla y ecos, §1.9 jerarquía de brillo, §2 presupuesto y materiales, §3 siluetas) · [[Dirección Rubber Hose]]
- Decisiones: [[Modelos de Tripo para personajes y ecos]] · [[Modelos propios en Blender]] · [[Adelantar islas y enemigos]]
- Combate: [[Haz de luz]] · [[Combate]] · [[Estado del faro]] · [[Oleadas nocturnas]]
- Personajes: [[Chispa Gris]] (la invoca) · [[Trepador]] · [[Bebedor de Luz]] · [[Ahogado]] · [[Vela]] · [[Guardafaro]]
- Tareas: [[PROGRESS]]. F3-13 (ficha y prefab visual), F3-14 (IA del jefe: [[Jefe Medusa Madre]]), RH-06 (estilo Rubber Hose)
