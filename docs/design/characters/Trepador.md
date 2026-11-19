---
tipo: personaje
categoria: eco
zona: 1
estado: en-unity
modelo: placeholder
fecha: 2026-11-06
tags: [personaje, eco, enemigo, trepador]
---

# Trepador

> Eco largo y de patas finas que repta hasta el faro, **escala sus paredes y daña la estructura** (integridad). Aparece desde la Zona 1 (ver [[GDD]], "Enemigos (ecos)").

> [!warning] Modelo placeholder
> El modelo actual está hecho con mallas low-poly generadas por código (elipsoides, conos y tubos), porque aún no hay packs del Asset Store (F0-07) y el proyecto no hace modelado propio. Ver [[Adelantar islas y enemigos]]. Se conservan el prefab, el Animator, los parámetros y el material cuando llegue el modelo definitivo: solo se cambia el hijo `Model`.

## Silueta

Horizontal y en "X". Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Cuerpo largo y bajo** en tres partes (cabeza, tórax y abdomen), con púas dorsales y un aguijón detrás.
- **Seis patas finas y largas**, más anchas que el cuerpo: delante, a los lados y detrás, formando una "X" vista desde arriba.
- **Garras delanteras largas** que apuntan hacia delante: su rasgo único. Pegado a la pared del faro se lee de perfil, como un insecto aplastado contra la piedra.

Dos **ojos en fila** cian son su núcleo; es el único punto de luz.

No debe confundirse con:

- La [[Chispa Gris]]: la Chispa es redonda y compacta; el Trepador es largo y delgado.
- Un [[Guardafaro]]: el Trepador es horizontal y no llega a la rodilla del jugador.

**Prueba de silueta** ([[style]] §3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, 1080p, FOV vertical 60°. El Trepador mide unos 32 px de alto y unos 67 px de largo, frente a los ~85 px de alto del guardafaro. En la tira, de izquierda a derecha: guardafaro, Chispa de frente, Chispa de perfil, Trepador de frente, Trepador de perfil y Chispa en pleno salto. De frente se lee como una araña de patas abiertas; de perfil, como un cuerpo largo con patas y púas.

![[ecos-silueta.png]]

## Tamaño

- Alto: **0,68 m** (lomo con púas). Largo: **1,42 m** de la punta de las garras al aguijón (0,74 m hacia delante del pivote y 0,68 m hacia atrás). Ancho: **1,48 m** con las patas abiertas.
- Pivote a los pies (suelo en y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z.
- **Para trepar**, la IA gira la raíz para que su +Y coincida con la normal de la pared del faro y su +Z apunte hacia donde sube. El pivote queda sobre la superficie de la pared.
- **Triángulos:** 600 en 3 renderers (límite de [[style]] §2.1 para ecos medianos: 3.000 en LOD0, 1.200 en LOD1). El placeholder ya cabe en el presupuesto de LOD1, así que no lleva LOD Group; el modelo definitivo sí lo necesitará.

## Paleta

Colores de [[style]] §1.5. Sin amarillo: es exclusivo de la luz del faro.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo | `#161C28` (casi negro azulado, sin especular) |
| Borde / disolución | `#3A4A63` |
| Núcleo (ojos) y borde fresnel | `#8FF0F5` (cian espectral, intensidad HDR 1,8) |
| Destello de golpe | `#C9D6DC` |

## Materiales

- **Un solo material**, `Eco_Trepador.mat`, del shader compartido de niebla `FaroALaDeriva/Eco Niebla` (`Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader`). Los valores comunes vienen de la plantilla `Eco_Niebla_Base.mat`. El shader está descrito en la ficha de [[Chispa Gris]] (sección "Materiales"): opaco con alpha clip y dither, ruido animado, máscara de núcleo en color de vértice, niebla limitada, sin sombras, compatible con el SRP Batcher.
- **Color de vértice:** R = núcleo (solo los dos ojos), G = deshilachado (puntas de las púas, aguijón y garras).
- **Menos deshilachado que la Chispa** (`_FrayAmount` 0,4 en vez de 0,55) y menos bamboleo, para que las patas finas no desaparezcan con el dither.
- Archivo: `Assets/_Game/Art/Characters/Trepador/Materials/Eco_Trepador.mat`.

**Parámetros del material**

| Parámetro | Valor en el Trepador | Para qué |
| --- | --- | --- |
| `_BodyColor` | `#161C28` | Cuerpo |
| `_EdgeColor` | `#3A4A63` | Borde y hacia dónde se deshilacha |
| `_LightResponse` | 0,35 | Cuánto lo tiñe la luz de la escena |
| `_CoreColor` | `#8FF0F5` | Núcleo y fresnel |
| `_CoreIntensity` | **1,8** | Intensidad HDR del núcleo (1,6–2,0) |
| `_FresnelStrength` / `_FresnelPower` | **0,32** / 2,5 | Borde que recorta la silueta |
| `_FrayAmount` | **0,4** | Deshilachado de bordes |
| `_NoiseScale` / `_NoiseSpeed` | **6** / 0,8 | Grano y velocidad del ruido |
| `_WobbleAmount` | **0,01** m | Bamboleo de vértices |
| `_HitFlash` | 0 | **Animable.** Destello de golpe (0–1) |
| `_HitColor` | `#C9D6DC` | Color del destello |
| `_Stunned` | 0 | **Animable.** Aturdido (0–1): los ojos parpadean y el ruido se acelera |
| `_Dissolve` | 0 | **Animable.** Disolución al morir (0–1) |
| `_DissolveEdge` | 0,08 | Ancho del borde cian que avanza al disolverse |
| `_FogLimitBody` / `_FogLimitCore` | 0,6 / 0,3 | Mezcla máxima de niebla de escena |

En **negrita** los valores propios del Trepador; el resto son los de la plantilla.

## Prefab

`Assets/_Game/Prefabs/Enemies/Trepador_Visual.prefab`. Jerarquía (las rutas importan: los clips animan estos nombres):

```
Trepador_Visual            (Animator, sin root motion)
└─ Model
   └─ Root                 (se levanta al atacar, salta y se da la vuelta al morir)
      ├─ Body              (cabeza, tórax, abdomen, púas y ojos; pivote en (0; 0,40; 0,05) m)
      │  └─ CoreAnchor     (entre los ojos: (0; 0,42; 0,50) m desde el pivote)
      ├─ Legs_A            (trípode: delantera izquierda, central derecha, trasera izquierda)
      └─ Legs_B            (trípode: delantera derecha, central izquierda, trasera derecha)
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `MeshFilter`, `MeshRenderer`, `Transform`. El prefab de red de F3-05 lo anida y escribe los parámetros del Animator.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado ([[style]] §2.3).
- `CoreAnchor` marca los ojos: sirve para enganchar VFX y como punto al que apuntar.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Trepador/Animations/Trepador.controller`. Es el mismo esquema que el de la [[Chispa Gris]].

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad en m/s sobre la superficie (suelo o pared) |
| `IsGrounded` | bool (por defecto `true`) | Parámetro estándar; sin uso por ahora |
| `Attack` | trigger | Inicio de un ataque (a la pared o a un jugador) |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdido (mientras sea `true`) |
| `Die` | trigger | Muere. No hay salida de Die |

**Estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `Trepador_Idle` (1,6 s, bucle) | `Speed < 0,1` | Move, Attack, Hit, Stunned, Die |
| Move | Blend tree 1D por `Speed`: `Trepador_Move` a 0,5 m/s (timeScale 0,4) y a 3 m/s (timeScale 1,2) | `Speed > 0,0999` | Idle, Attack, Hit, Stunned, Die |
| Attack | `Trepador_Attack` (0,6 s) | trigger `Attack` desde Idle o Move | Idle, Move o Stunned al 90 % del clip; Hit, Stunned o Die en cualquier momento |
| Hit | `Trepador_Hit` (0,35 s) | trigger `Hit` desde cualquier estado vivo | Idle, Move o Stunned al 90 %; Die en cualquier momento |
| Stunned | `Trepador_Stunned` (1,2 s, bucle) | `Stunned = true` desde Idle, Move o Attack (y al terminar Attack o Hit) | Idle con `Stunned = false`; Hit o Die |
| Die | `Trepador_Die` (1 s) | trigger `Die` desde cualquier estado | Ninguna |

Prioridad en cada estado: Die > Hit > Stunned > Attack > locomoción. Aturdido, un `Attack` no hace nada (el trigger queda cargado: haz `ResetTrigger("Attack")`). Las condiciones `Less 0,1` y `Greater 0,0999` garantizan una salida también con `Speed` exactamente en 0,1. La simulación de `EcosVerify` recorre todas las transiciones y pasa.

**Lista**

- [x] Idle: respira pegado al suelo y la cabeza tantea a los lados.
- [x] Moverse (`Speed`): reptar en trípode alterno (0,6 s por ciclo a 2,5 m/s). Es el mismo clip para el suelo y para la pared: la IA solo gira la raíz.
- [x] Atacar (`Attack`): se levanta sobre las patas traseras y golpea con las garras.
- [x] Recibir golpe (`Hit`): retrocede encogido.
- [x] Aturdido (`Stunned`): el cuerpo baja y se balancea; las patas tienen espasmos.
- [x] Morir (`Die`): da un salto, cae panza arriba con las patas recogidas; la disolución la hace el material.
- [ ] Transición suelo → pared (subir el borde de la cubierta). Por ahora la IA puede girar la raíz en unos 0,2–0,3 s mientras el clip de Move sigue en marcha.

Son clips por transform sobre las piezas del placeholder. Con el modelo definitivo se sustituyen por clips del pack o del generador con los mismos estados y parámetros.

## Notas para @ia (F3-03 y F3-05)

Valores orientativos de la parte visual. La lógica decide; la animación solo acompaña.

- **Colisión:** cápsula **horizontal** (eje Z de la raíz), radio **0,2 m**, largo 1,2 m, centro en (0; 0,4; 0) m. Como hurtbox, radio 0,3 m para que las patas cercanas cuenten. Las patas no necesitan colisión. Para un NavMeshAgent en el suelo: radio 0,5 m y altura 0,7 m.
- **Velocidad:** unos **2,5 m/s** en el suelo (para eso está ajustado el clip) y unos **1,5 m/s** trepando. El blend tree cubre de 0,5 a 3 m/s. Es lento a propósito: da tiempo a los jugadores a bajarlo de la pared.
- **`Speed`:** escribe la velocidad real sobre la superficie en m/s en cada tick, también en la pared.
- **Trepar:** gira la raíz del prefab de red para que su +Y sea la normal de la pared del faro y su +Z apunte hacia arriba. El pivote queda sobre la superficie (no hace falta separación).
- **Ataque al faro:** pegado a la pared (a menos de 0,3 m de la superficie). En el clip, las garras golpean a los **0,32 s**: resta integridad en ese momento con un temporizador propio en `FixedUpdateNetwork()`. Cadencia de al menos 0,8 s (el clip dura 0,6 s).
- **Ataque a un jugador** (si lo bloquean en el suelo): unos **1,2 m** del centro del Trepador al centro del jugador; las garras llegan a 0,74 m por delante del pivote, más 0,15 m del impulso.
- **Nada de eventos de animación ni root motion para la lógica.** Con "Cull Update Transforms", un Trepador fuera de la cámara del Host deja de animarse en el Host ([[style]] §2.3).
- **Al recibir daño:** trigger `Hit` y `_HitFlash` de 1 a 0 en unos 0,15–0,2 s.
- **Aturdido (haz, linterna):** `Stunned = true` y `_Stunned` a 1; al terminar, los dos a 0. Si está en la pared, decide si se suelta y cae (la animación no lo hace).
- **Al morir:** trigger `Die` y `_Dissolve` de 0 a 1 en unos **1,0 s** (lo que dura el clip). Después, `Runner.Despawn`. El clip levanta la raíz 0,76 m sobre su +Y y la da la vuelta: en la pared, eso lo despega de la piedra, que se lee bien como "cae". Si se prefiere que caiga al suelo, la IA mueve la raíz con la gravedad mientras se disuelve.
- **Cómo animar el material:** nunca con `MaterialPropertyBlock` (rompe el SRP Batcher, ver [[style]] §2.3). Usa una instancia temporal del material (mejor de un pool), solo mientras dura el destello, el aturdido o la muerte, y luego devuelve el `sharedMaterial`. Los cambios son visuales y locales: se disparan por RPC o por un evento de estado en cada cliente.

## Origen del modelo

- **Ahora:** placeholder generado por código. Las mallas están guardadas como assets en `Assets/_Game/Art/Characters/Trepador/Meshes/`. No usa nada de `Art/ThirdParty/`.
- **Asset Store (F0-07):** cualquier insecto o araña low-poly de patas largas con rig genérico (mantis, zancudo, escolopendra corta). El color lo da el material de niebla, así que la textura del pack no importa.
- **O prompt para generador 3D con IA** (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized creature made of dark smoke, long low insect-like body in three segments (head, thorax, long abdomen), small dorsal spikes and a stinger at the back, six long thin legs spread wide in an X shape, two long front claws pointing forward like a mantis, two small round eyes in a row, about 0.7 m tall and 1.4 m long, single flat dark color

  Al adaptarlo ([[style]] §4.2): reducir a 3.000 tris o menos, quitar la textura, marcar los ojos en el canal R del color de vértice y las puntas en el canal G, y asignar `Eco_Trepador.mat`. El original va en `ArtSource/Characters/Trepador/` con su `prompt.txt`.

**Cambiar el placeholder por el modelo definitivo**

1. En `Trepador_Visual`, reemplazar el hijo `Model` por el modelo nuevo (con `CoreAnchor` entre los ojos).
2. Sustituir los clips del controller por los nuevos, con los mismos estados y parámetros.
3. Añadir un LOD Group (LOD1 de 1.200 tris o menos, que conserve las patas y las garras).
4. Repetir las capturas y la prueba de silueta.

**Scripts del placeholder**

Están en `ArtSource/Characters/`, fuera de `Assets/`, así que Unity no los compila. Se ejecutan contra el Editor abierto con `unity command "script run" --file <script> --entry <Clase>.Run`; la cabecera de cada archivo trae el comando completo.

- `Trepador/TrepadorBuilder.cs`: genera o actualiza en su sitio la plantilla `Eco_Niebla_Base.mat`, las mallas, el material, los clips, el controller y el prefab. Conserva los GUID y los fileID. Su sección "Común a los ecos" es copia idéntica de la de `ChispaGrisBuilder.cs`.
- `Ecos/EcosVerify.cs`: comprueba los dos ecos y simula sus Animator.
- `Ecos/EcosCapture.cs`: rehace las cuatro capturas en una escena temporal sin guardar.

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
- Muere pegado a la pared: el clip `Die` lo despega y lo da la vuelta, y se disuelve en 1 s sin dejar de seguir al faro.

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
- Tareas: [[PROGRESS]]. F3-02 (esta ficha, el shader y el prefab), F3-03 (IA base `EnemyBrain`), F3-04 ([[Chispa Gris]]), F3-05 (comportamiento en juego, sección **Comportamiento en juego (F3-05)**)
