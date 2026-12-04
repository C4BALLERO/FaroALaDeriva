---
tipo: personaje
categoria: eco
zona: 1
estado: en-unity
modelo: tripo
estilo: rubber-hose
fecha: 2026-12-04
tags: [personaje, eco, enemigo, chispa-gris, tripo, rubber-hose]
---

# Chispa Gris

> El eco más pequeño y común de la Bruma: un **perro fantasma cíclope**, translúcido y oscuro, con un solo ojo rojo que brilla. Corre en jauría y ataca **en grupos** a los guardafaros. Aparece desde la Zona 1 (ver [[GDD]], "Enemigos (ecos)").

> [!info] Modelo de Tripo con estilo Rubber Hose (2026-12-04)
> El modelo es el perro fantasma cíclope que el usuario generó en Tripo ([[Modelos de Tripo para personajes y ecos]]), con rig cuadrúpedo y clips propios hechos en Blender. Desde el 2026-12-04 lleva el estilo de [[Dirección Rubber Hose]] (RH-06): contorno de tinta, sombra dura de un corte, ojo ovalado con pupila en cuña, patas en arco y ataque con anticipación y recuperación. Sustituye al placeholder de bola con púas sin romper el contrato: mismos prefabs y GUID, mismos parámetros del Animator, mismo `CoreAnchor`, mismos componentes de red.

## Silueta

Perro bajo y compacto de cabeza grande. Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Cuatro patas y cabeza grande**: un cuadrúpedo pequeño, horizontal, con orejas caídas y cola corta y alta.
- **Un solo ojo rojo** en mitad de la cara, que brilla (núcleo). A más de 30 m la niebla se come el cuerpo y queda el ojo.
- **Siempre en jauría**: la lectura de grupo (varios perros que trotan juntos) es parte de su silueta.

El **contorno de tinta** recorta la silueta de día y de noche.

No debe confundirse con:

- El [[Trepador]]: el Trepador es largo, delgado y en "X", con patas finas de araña; la Chispa es un perro compacto.
- La [[Gaviota de Bruma]] posada: la Chispa no tiene alas.
- Un [[Guardafaro]]: mide un tercio de su altura y es horizontal, no vertical.

**Prueba de silueta** ([[style]] §3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, 1080p, FOV vertical 60°. La Chispa mide unos 29 px de alto frente a los ~85 px del guardafaro. De izquierda a derecha: guardafaro, Chispa de frente, Chispa corriendo de perfil y Chispa en el mordisco. Las cuatro patas, la cabeza grande y las orejas se leen en las tres poses.

![[chispa-perro-silueta.png]]

## Tamaño

- Alto: **0,61 m** (suelo a la oreja). Largo: **0,68 m** (hocico a la cola). Ancho: 0,29 m.
- Cabe en la esfera de colisión de 0,3–0,35 m de la Chispa (centro a 0,3 m), como el placeholder.
- Pivote a los pies (suelo en y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z.
- **Triángulos:** LOD0 **1.498** (1.398 del cuerpo + 100 del ojo) y LOD1 **598** (562 + 36). Límite de [[style]] §2.1 para ecos pequeños: 1.500 / 600. El modelo de Tripo trae 19.239.
- **Huesos:** 20 (límite 20).

## Paleta

Colores de [[style]] §1.5 y de [[Dirección Rubber Hose]]. Sin amarillo: es exclusivo de la luz del faro.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo (translúcido) | `#161C28` (casi negro azulado) |
| Borde / disolución | `#3A4A63` |
| Ojo (núcleo, intensidad HDR 1,8) | `#FF2E45` (rojo, pedido por el usuario) |
| Borde fresnel | `#8FF0F5` (cian espectral) |
| Contorno y pupila (tinta Rubber Hose) | `#211923` (berenjena casi negra) |
| Destello de golpe | `#C9D6DC` |

## Materiales

- **Un solo material**, `Eco_ChispaGris.mat` (mismo GUID que el del placeholder), del shader compartido de niebla de los ecos `FaroALaDeriva/Eco Niebla` (`Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader`).
- **Fantasma translúcido** (`_ECO_TRANSLUCENT`): cola Transparent (3000) con mezcla alfa. Una pasada previa de profundidad (`GhostDepth`) hace que solo se vea la cara más cercana: no se ven las patas por dentro del cuerpo. Interior al 75 % y borde al 95 %; el ojo es opaco.
- **Mapa normal** (`_ECO_NORMALMAP`): `ChispaGrisTripo_Normal.png`, 512 BC5, horneado del modelo de Tripo. Solo en LOD0 (color de vértice B = 1). Da el detalle del pelo y los pliegues al borde fresnel.
- **Rubber Hose (RH-06)**, tres opciones del shader compartido, pensadas para todos los ecos:
  - **Contorno de tinta** (`_ECO_OUTLINE`): casco invertido en la pasada `InkOutline`, de grosor constante en pantalla (unos 3 px a 1080p hasta 15 m; a lo lejos adelgaza), como `TintaEntorno.shader` del entorno. Se disuelve con el cuerpo al morir y recibe como mucho un 30 % de niebla, así que se ve de noche.
  - **Sombra dura de un corte** (`_ECO_TOON`): luz del sol cortada en N·L = 0,1, con la normal de la malla (sin el mapa normal) para que el corte sea limpio.
  - **Ojo de dibujo** (`_ECO_EYE`): anillo de tinta y pupila ovalada con una cuña recortada (ojo "de pastel") pintados sobre el núcleo. Por la cuña asoma el rojo del ojo, que sigue brillando.
- **Color de vértice como máscara**: R = núcleo (1 = el ojo), G = deshilachado extra (patas hacia el suelo, punta de la cola, orejas), B = usar el mapa normal.
- **Niebla de escena limitada** ([[style]] §1.10): como máximo un 60 % sobre el cuerpo y un 30 % sobre el ojo y el contorno.
- **No proyecta ni recibe sombras.** Compatible con el SRP Batcher y Forward+. Sin GPU Instancing.

**Parámetros del material**

| Parámetro | Valor en la Chispa | Para qué |
| --- | --- | --- |
| `_BodyColor` / `_EdgeColor` | `#161C28` / `#3A4A63` | Cuerpo y borde |
| `_LightResponse` | **0,5** | Cuánto lo tiñe la luz (algo más que otros ecos, para que se lea la sombra dura) |
| `_CoreColor` / `_CoreIntensity` | **`#FF2E45`** / 1,8 | Ojo |
| `_RimColor` | **`#8FF0F5`** | Borde fresnel (cian aunque el ojo sea rojo) |
| `_FresnelStrength` / `_FresnelPower` | **0,4** / **2,2** | Borde que recorta la silueta |
| `_FrayAmount` / `_NoiseScale` | **0,3** / **9** | Deshilachado de bordes y grano del ruido |
| `_WobbleAmount` | **0,008** m | Bamboleo pequeño (la malla lleva piel) |
| `_Translucent`, `_Opacity`, `_EdgeOpacity` | **1**, **0,75**, **0,95** | Fantasma translúcido |
| `_UseNormalMap`, `_BumpMap` | **1**, `ChispaGrisTripo_Normal` | Mapa normal |
| `_Outline`, `_OutlineColor` | **1**, **`#211923`** | Contorno de tinta |
| `_OutlineWidth` / `_OutlineMaxWidth` | 0,006 / 0,09 | Grosor en pantalla / máximo en clip |
| `_Toon`, `_ToonCut`, `_ToonShade` | **1**, 0,1, 0,35 | Sombra dura |
| `_Eye`, `_PupilSize` | **1**, (0,36; 0,5; -0,06) | Ojo de dibujo: radios de la pupila y altura de su centro |
| `_HitFlash`, `_Stunned`, `_Dissolve` | 0 | **Animables** por `EnemyVisual` con una instancia temporal (no cambia) |

En **negrita** los valores propios de la Chispa. Los demás ecos siguen con las opciones apagadas y se ven igual que antes (comprobado en Unity con Trepador, Bebedor de Luz, Ahogado, Capitán de Niebla y Medusa Madre).

> [!tip] Reutilizar en los demás ecos (RH-06)
> Para pasar otro eco a Rubber Hose basta con activar en su material `_Outline` (y `_OutlineColor` `#211923`) y `_Toon`. No hace falta otro shader. `_Eye` solo sirve en mallas cuyo núcleo trae UV0 de esfera unidad, como el ojo de la Chispa (`cg_mesh.make_eye`). En los ecos opacos el contorno necesita normales suaves: con aristas duras el casco se abre en ellas.

## Prefab

`Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab` (mismo GUID; mismos fileID de la raíz, su `Animator` y `Model`, a los que apuntan `ChispaGris.prefab`, `ChispaGris_Noche.prefab` y `ChispaGris_Data`). Jerarquía:

```
ChispaGris_Visual            (Animator, sin Avatar ni root motion)
└─ Model                     (LODGroup: LOD0 hasta ~15 m, LOD1 hasta ~40 m)
   ├─ Hips                   (raíz del esqueleto)
   │  ├─ Spine > Chest > Neck > Head > Jaw
   │  │                       Head > CoreAnchor (centro del ojo: (0,008; 0,493; 0,325) m)
   │  │  Chest > Front_{L,R}_Upper > _Lower > _Paw
   │  ├─ Tail1 > Tail2
   │  └─ Hind_{L,R}_Thigh > _Shin > _Foot
   ├─ ChispaGris_LOD0        (SkinnedMeshRenderer, 1.498 tris)
   └─ ChispaGris_LOD1        (SkinnedMeshRenderer, 598 tris)
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `SkinnedMeshRenderer`, `LODGroup` y `Transform`. Los prefabs de red lo anidan como hijo `Visual` y `EnemyVisual` escribe los parámetros del Animator.
- `Animator`: Generic sin Avatar (los clips animan los huesos por ruta), Culling Mode "Cull Update Transforms", `Apply Root Motion` desactivado ([[style]] §2.3).
- `CoreAnchor` (el mismo objeto del placeholder) cuelga ahora de `Head`, en el centro del ojo: sigue a la cabeza en todos los clips. Sirve para enganchar VFX y como punto al que apuntar.
- Renderers sin sombras, 4 huesos por vértice, `updateWhenOffscreen` desactivado.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/ChispaGris/Animations/ChispaGrisTripo.controller`. Los clips vienen de `ChispaGrisTripo.fbx` (rig Generic, 30 fps). Sin eventos de animación: la lógica no depende de ellos.

**Parámetros**

| Parámetro | Tipo | Quién lo escribe |
| --- | --- | --- |
| `Speed` | float | `EnemyVisual`: velocidad horizontal real en m/s |
| `IsGrounded` | bool (por defecto `true`) | Estándar; sin uso por ahora |
| `Attack` | trigger | `EnemyVisual`, cuando sube `EnemyBrain.AttackCount` |
| `Hit` | trigger | `EnemyVisual`, cuando sube `EnemyBrain.HitCount` |
| `Stunned` | bool | `EnemyVisual`, con el estado `Stunned` |
| `Die` | trigger | `EnemyVisual`, con el estado `Dead`. No hay salida de Die |
| `Swimming` | bool (por defecto `false`) | **Nuevo y opcional:** nadie lo escribe todavía (pendiente de @ia). Con `true`: nado y salto a la cubierta |

**Estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `ChispaGris_Idle` (2 s, bucle): flota a 2–5 cm del suelo, respira, mira a los lados y mueve la cola | `Speed < 0,1` | Move, Swim, Attack, Hit, Stunned, Die |
| Move | Blend tree 1D por `Speed`: `Walk` (trote) a 1, 2 y 3 m/s y `Run` (galope) a 3,8, 5,5 y 7 m/s, con timeScale = umbral / velocidad propia del clip (2 y 5,5 m/s): no patina | `Speed > 0,0999` | Idle, Swim, Attack, Hit, Stunned, Die |
| Swim | `ChispaGris_Swim` (0,6 s, bucle): remada de perro | `Swimming = true` | Jump (con `Attack`), Idle o Move, Hit, Stunned, Die |
| Jump | `ChispaGris_Jump` (0,73 s): salto a la cubierta, dura `deckLeapDuration` | trigger `Attack` nadando | Idle, Move, Swim o Stunned al 90 % |
| Attack | `ChispaGris_Attack` (0,5 s): mordisco | trigger `Attack` desde Idle o Move | Idle, Move, Swim o Stunned al 90 %; Hit, Stunned o Die en cualquier momento |
| Hit | `ChispaGris_Hit` (0,3 s) | trigger `Hit` desde cualquier estado vivo | Idle, Move, Swim o Stunned al 90 %; Die |
| Stunned | `ChispaGris_Stunned` (1 s, bucle): tambaleo con la cabeza sacudida y la cola caída | `Stunned = true` | Idle, Move o Swim con `Stunned = false`; Hit o Die |
| Die | `ChispaGris_Die` (0,8 s): se le doblan las patas y se hunde ladeado; la disolución la hace el material | trigger `Die` | Ninguna |

Prioridad en cada estado: Die > Hit > Stunned > Attack > locomoción. Aturdida, `EnemyVisual` anula el trigger `Attack`.

**Rubber Hose (RH-06)**

- **Mordisco con anticipación y recuperación:** se encoge y echa atrás con la cabeza gacha (0–0,17 s), se estira hacia delante y cierra la mandíbula en el impacto (**0,26 s**, `EnemyData.attackImpactTime`), y vuelve con un pequeño rebote (0,42 s). La duración (0,5 s), el impacto, las colisiones y la autoridad de red no cambian: solo se mueve la malla.
- **Golpe con rebote:** retrocede aplastada y vuelve pasándose un poco (0,3 s, sin cambiar).
- **Patas en arco:** los pesos de cada pata se suavizan solo entre sus propios huesos, así codos, rodillas y corvejones se doblan en curva en vez de en pico.

![[chispa-perro-ataque.png]]

De izquierda a derecha: el mordisco en 0; 0,10; 0,17; 0,22; 0,26 (impacto); 0,33; 0,42 y 0,5 s.

**Lista**

- [x] Idle (flotar)
- [x] Moverse (`Speed`): trote y galope sin patinar
- [x] Atacar (`Attack`): mordisco con anticipación y recuperación
- [x] Recibir golpe (`Hit`)
- [x] Aturdido (`Stunned`)
- [x] Morir (`Die`)
- [x] Nadar y saltar a la cubierta (`Swimming`): hechos, pero sin conectar (pendiente de @ia)
- [ ] Ladrido o aullido como habilidad: no hay un trigger para él en el código. Si @ia lo añade, se hace un clip `Bark` sobre el mismo rig

## Notas para @ia

La lógica decide; la animación solo acompaña. Lo que ya existe no cambia con el modelo nuevo.

- **Colisión:** esfera de 0,3 m de radio con el centro en y = 0,3 m (hurtbox 0,35 m). El perro cabe dentro.
- **Ataque:** el clip cierra la mandíbula a los **0,26 s**, igual que `attackImpactTime`. No hay eventos de animación.
- **`Swimming` (nuevo, opcional):** si `EnemyVisual` lo escribe (por ejemplo, `true` mientras `DeckRaiderBehaviour` nada hacia el faro), la Chispa nocturna nada con su clip y el `Attack` del salto a la cubierta usa `Jump` (0,73 s, como `deckLeapDuration`). Sin él, sigue como ahora: corre por el agua y el salto usa el mordisco.
- **Material:** se anima como antes (`_HitFlash`, `_Stunned`, `_Dissolve` en una instancia temporal de `EnemyMaterialPool`). El contorno se disuelve con el cuerpo.

## Origen del modelo

- **Original:** `ArtSource/Tripo/ChispaGris_Perro/` (FBX de Tripo sin rig, 19.239 tris, textura de color). No se modifica.
- **Adaptación en Blender (reproducible):** `ArtSource/Blender/ChispaGris_Tripo/build_chispa_tripo.py` y sus módulos `cg_*.py`. Endereza la columna (el perro de Tripo viene curvado), lo escala a 0,68, lo cierra por vóxeles y lo reduce a cada LOD, hornea el mapa normal, crea el esqueleto de 20 huesos con pesos limpios y patas en arco, pone un ojo propio ovalado (un 45 % mayor que el de Tripo, con UV para la pupila) y genera los 9 clips. Escribe `ChispaGrisTripo.fbx`, `Textures/ChispaGrisTripo_Normal.png`, `chispa_tripo.json` y `ChispaGrisTripo.blend`.

  ```
  "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/ChispaGris_Tripo/build_chispa_tripo.py
  ```

- **En Unity** (scripts fuera de `Assets/`, se ejecutan contra el Editor abierto; la cabecera de cada uno trae el comando):
  - `ArtSource/Characters/ChispaGris/ChispaGrisTripoSetup.cs`: importador del FBX y de la normal, material, controller (lo rehace en el mismo asset, conserva el GUID) y prefab visual (mismos GUID y fileID). Idempotente.
  - `ArtSource/Characters/ChispaGris/ChispaGrisTripoVerify.cs`: `Run` comprueba GUID, shader y el resto de materiales de ecos, material, clips y sus curvas, controller, prefab visual, triángulos, huesos, prefabs de red y simula el Animator (flotación, pies en el suelo, anticipación del mordisco). `Capture` rehace las capturas de esta ficha.
- El placeholder (`ChispaGrisBuilder.cs`, `Meshes/`, `ChispaGris.controller` y sus clips) queda sin uso. No borrarlo sin avisar: `EcosVerify`/`EcosCapture` aún lo citan.

## Botín

Al morir suelta **Aceite de Luz**, el combustible del faro. Decisión: [[Aceite de Luz de las Chispas]]. Consumo del faro y suministro por partida en [[Estado del faro]].

| Dato | Valor | Campo de `ChispaGris_Data.asset` |
| --- | --- | --- |
| Item | Aceite de Luz (id 5) | `lootItem` |
| Cantidad | 1–2 unidades (min y max incluidos) | `lootAmount` |

- **Quién lo recibe:** el jugador que da el **golpe final** con un arma. El aceite entra directamente en su inventario: todavía no hay objetos en el suelo.
- **Cantidad:** al azar entre min y max con el aleatorio propio del host de cada eco (no usa `UnityEngine.Random`). Media 1,5 unidades por Chispa.
- **Un solo botín por muerte.** La muerte solo ocurre una vez. Si dos jugadores golpean en el mismo tick, el segundo golpe ya no cuenta y no hay segundo botín.
- **Inventario lleno:** entra lo que cabe y el resto se pierde. El jugador ve "+1 Aceite de Luz (no caben 1)" o "Inventario lleno: se perdió 2 Aceite de Luz".
- **Sin jugador, sin botín:** las muertes de depuración (`KillAll`, `KillNearest`), del entorno o de otros ecos no dan aceite.
- **Aviso:** solo en la HUD de quien lo recibe ("+2 Aceite de Luz"). Si un golpe abate a varias Chispas, sale un solo aviso con el total.
- Lo que gasta una noche y cuánto aceite sale de las islas: ver [[Estado del faro]].

**Cómo funciona (para @ia y @audio)**

- `EnemyBrain.Die` → `GiveLoot` (solo host). La regla está en `EnemyLoot` (`Assets/_Game/Scripts/Enemies/EnemyLoot.cs`): `Receiver(source)` devuelve el `PlayerInventory` del atacante, o nada si no es un jugador. `RollAmount(data, r)` calcula la cantidad. Cualquier eco con `lootItem` usa la misma regla.
- El aviso va por un RPC dirigido al jugador (`[RpcTarget] PlayerRef`). En su instancia se lanza `EnemyLoot.OnLocalLootReceived`, que escucha `GameHud`.
- `[Networked] byte LootDropped` guarda las unidades soltadas. En todas las instancias, `EnemyVisual` lanza `EnemyLoot.OnEnemyLootDropped(posición, item, unidades)` al empezar la muerte, aunque el aceite se pierda por inventario lleno. Ese evento es el enganche del destello ámbar (`#FFC93C`) y del sonido de recoger aceite (pendiente de @audio). No se lanza para quien entra tarde a la partida.
- Depuración (host): `EnemyDebug.KillNearestAsPlayer()` mata el eco más cercano como si lo hubiera golpeado el jugador local. Con `KillNearestAsPlayer(2)`, como el jugador con PlayerId 2. `EnemyDebug.List()` muestra `botín=` de cada eco. `EnemyDebug.LogLoot` (activo por defecto) escribe cada entrega en consola: `[Enemy][Botín] ChispaGris_1030 abatido por [Player:1]: +2 Aceite de Luz`.

**Pruebas (2026-11-18)**

Sin conexión (`StartOfflineTest`):

- Muerte de depuración (`KillNearest`): no da aceite.
- Remo-garrote, Press ×3 contra dos Chispas colocadas: las dos mueren en el tercer golpe y dan +2 cada una (4 en total).
- `KillNearestAsPlayer`: +2 y +1 en el inventario.
- Inventario lleno: "Inventario lleno: se perdió 2 Aceite de Luz" y el inventario no cambia.
- Pila de aceite a 49: +1 y se pierde 1 ("+1 Aceite de Luz (no caben 1)"). Después, "se perdió 1".
- `OnEnemyLootDropped` se lanza una vez por muerte con la posición y las unidades.

En red (MPPM, escenario DosJugadores, anfitrión + clon):

- El clon mata una Chispa con el remo (3 golpes). Recibe el aceite: +1 la primera vez y +1 la segunda. Ve el aviso "+1 Aceite de Luz" en su HUD. El anfitrión no recibe nada ni ve ningún aviso.
- El anfitrión mata una Chispa: recibe el aceite y ve el aviso. El clon no ve ningún aviso.
- Los dos jugadores, a 1,3 m de la misma Chispa (vida 6), pulsan a la vez. El golpe del anfitrión llega primero (tick 6870) y se lleva +2. El del clon ya no la encuentra y golpea a otra. Hubo un solo botín.
- Clon con el inventario lleno: mata una Chispa con el remo y ve "Inventario lleno: se perdió 2 Aceite de Luz". Su inventario no cambia.
- Sin errores ni warnings en la consola del anfitrión ni en el log del clon.

## Comportamiento (resumen)

Aparece en las oleadas nocturnas desde la Zona 1. Corre a saltos en enjambre hacia el guardafaro más cercano y lo ataca en grupo. El haz y la linterna la aturden. Ver [[GDD]].

## Comportamiento nocturno en el faro (F3-06)

De día vive en las islas (prefab `ChispaGris`, `SwarmAttackBehaviour`, NavMesh de la isla): **no cambia**. De noche las oleadas ([[Oleadas nocturnas]]) usan otro prefab de red, `ChispaGris_Noche`, con los mismos datos (`ChispaGris_Data`) y el comportamiento `DeckRaiderBehaviour`:

1. **Nada** desde 26 m hasta el casco del faro a **3,5 m/s** (`swimSpeed`; las de isla no nadan), por la cara por la que llega. Evita la rampa (135° ± 14°) y se separa 5° de las que nadan a la vez.
2. **Salta** a la cubierta por encima del borde en 0,75 s (`deckLeapDuration`, cima a 3 m locales `deckLeapApex`; el borde llega a 2,2 m). El salto dispara el clip `Attack` (salto erizado), solo visual.
3. **En la cubierta** persigue al guardafaro más cercano que esté de pie sobre ella y le ataca en enjambre, como en las islas: anillo de 0,9 m, como mucho 2 atacando a la vez y 0,4 s entre dos ataques. Daño 8 por golpe, impacto a los 0,26 s, cadencia 1,3 + 0–0,5 s.
4. **Sin nadie en la cubierta** (jugadores nadando, en la rampa o en una isla) pasea despacio por ella y espera. A quien nada **lo ignora**.

**Cómo se mueve sin NavMesh.** La cubierta se mueve con el faro, así que vive en el espacio local del faro, como el [[Trepador]] en la pared: posición 2D sobre la cubierta, la torre, la lámpara, la mesa y el cofre como círculos (`LighthouseDeckLayout.asset`) y el octógono de la barrera como límite. Rodea los obstáculos por la tangente. En cada tick se recoloca con la pose del faro de ese tick.

**Red.** `EnemyBrain.PlatformId` (el faro) y la pose local `[Networked]`, igual que el Trepador: `EnemyVisual` la dibuja sobre el faro tal como se ve en cada instancia, sin tirones aunque el faro se balancee. Quien entra tarde la recibe ya colocada.

**Cómo se la combate.** Con el remo o el arpón desde la cubierta (el empuje del golpe la desplaza sobre la cubierta, sin sacarla). El haz del faro la daña (cono 2D desde el eje de la linterna, `minRange` 0) y dentro del haz el remo hace ×2. Botín igual que de día (1–2 Aceite de Luz, solo con el golpe final de un jugador).

**Al amanecer** las que sigan vivas se disuelven con su muerte visual y **sin botín**.


## Capturas

Poses de los 9 clips (de derecha a izquierda: Idle, Walk, Run, Swim, Jump, Attack, Hit, Stunned y Die):

![[chispa-perro-poses.png]]

Primer plano de día (arriba) y de noche (abajo): contorno de tinta, ojo ovalado con la pupila en cuña y el borde cian. A la derecha, la anticipación del mordisco.

![[chispa-perro-ojo.png]]

De día (sol `#FFE2B8`, ambiente `#9FC3C9`), en jauría junto a un [[Guardafaro]]:

![[chispa-perro-estudio.png]]

De noche (luna `#8FA8CC`, ambiente `#2C3E5C`, niebla lineal `#33445C` de 15 a 90 m) a 5, 12, 20 y 30 m. El ojo rojo y el borde cian se leen lejos; de cerca el contorno de tinta separa el cuerpo del fondo:

![[chispa-perro-noche-estudio.png]]

Prueba de grises ([[style]] §1.10): el guardafaro se ve más claro que los ecos, y los ojos son los puntos más claros de cada Chispa.

![[chispa-perro-noche-grises.png]]

La prueba de silueta a 20 m está en la sección **Silueta**. Capturas del placeholder anterior: [[ecos-chispa-trepador.png]], [[ecos-noche.png]].

## Pendiente

- **@ia:** escribir `Swimming` en `EnemyVisual` para la Chispa nocturna (ver Notas para @ia). Opcional.
- **@ia / diseño:** el usuario pidió un clip de ladrido o habilidad, pero el código no tiene un trigger para eso. Si se añade (por ejemplo, `Bark`), @personajes hace el clip.
- **@personajes (RH-06, resto de ecos):** activar `_Outline` y `_Toon` en los materiales de los demás ecos y jefes.
- [[style]] §3.3 aún describe la silueta del placeholder (bola con púas y cola en zigzag).

## Relacionado

- Guía visual: [[style]] (§1.5 niebla y ecos, §1.10 legibilidad, §2 presupuesto y materiales, §3 siluetas) · [[Dirección Rubber Hose]]
- Decisiones: [[Modelos de Tripo para personajes y ecos]] · [[Adelantar islas y enemigos]] · [[Aceite de Luz de las Chispas]]
- Personajes: [[Trepador]] · [[Guardafaro]] · [[Gaviota de Bruma]]
- Tareas: [[PROGRESS]]. F3-02 (ficha, shader y prefab), F3-03 (IA base `EnemyBrain`), F3-04 (enemigo Chispa Gris), F3-05 ([[Trepador]]), RH-06 (estilo Rubber Hose)
