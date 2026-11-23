---
tipo: diseño
fecha: 2026-11-23
tarea: F3-14
estado: vigente
tags: [jefe, eco, medusa-madre, ia, red, datos, combate, oleadas]
---

# Jefe Medusa Madre

Primer jefe del juego (tarea F3-14): la [[Medusa Madre]] emerge junto al faro en la **noche 5 de la Zona 1** y pelea en dos fases. Reglas del [[GDD]]: los ecos son niebla que odia la luz (×2 dentro del haz); los jefes sueltan Perlas de Bruma. El balance final es de F5-11: estos valores son una propuesta para 2–4 jugadores.

![[medusa-fase1.png]]

## Resumen

| | |
| --- | --- |
| Aparece | Noche 5, a los **150 s**, por el hueco de jefe de `Oleada_Z1_N5` (ver [[Oleadas nocturnas]]). Rumbo al azar, a **13,5 m** del centro del faro |
| Vida | **1.200** con 1–2 jugadores; **+35 %** por cada jugador más (3: 1.620; 4: 2.040) |
| Fases | Fase 1 hasta el **50 %**; cambio de fase de **2,6 s**; fase 2 hasta morir |
| Debilidad | La luz: el haz y la linterna sobre el **núcleo** (punto débil) |
| Inmune | Al aturdido (la linterna no la frena) y al empuje de las armas |
| Botín | A **cada jugador**: 3 de Aceite de Luz y 1 Perla de Bruma, si la derrotan |
| Muerte | Se disuelve en 3,2 s (`Die`) |

## Cómo pelea

### Aparición

- El director de oleadas la crea como un eco más a los 150 s ([[Oleadas nocturnas]]): cuenta para el límite de 40 ecos activos y, si el límite está lleno, espera su turno.
- Sale **10 m bajo el agua** y sube en **4 s** (curva suave). Mientras sube no ataca ni recibe daño.
- Aviso en la HUD de todos: "La Medusa Madre emerge de la Bruma". Aparece la barra de vida del jefe arriba en el centro.
- Vive **en el espacio del faro**: su rumbo alrededor del faro es local (gira y deriva con él), su altura sigue al mar y siempre mira al centro del faro. A 13,5 m, el borde de la campana (4,2 m de radio) queda a unos 2,8 m de la borda.

### Entre ataques: deriva

Entre un ataque y el siguiente deriva alrededor del faro. Si hay guardafaros en la cubierta, elige uno al azar y se coloca para que **un tentáculo le caiga encima** (23° a un lado de su rumbo). Sin nadie en la cubierta, deriva un ángulo al azar.

| | Fase 1 | Fase 2 |
| --- | --- | --- |
| Pausa entre ataques | 3,5–4,5 s | 1,6–2,4 s |
| Velocidad de deriva | 1,2 m/s | 1,8 m/s |
| Giro entre ataques | 15–35° | 20–45° |

### Ataque 1: golpe de tentáculos (fases 1 y 2)

- **Aviso:** animación `Attack` (levanta los dos tentáculos por encima de la campana) y **marcas en la cubierta** desde el primer instante: dos franjas de discos violetas (magenta en la fase 2) que crecen hasta el impacto.
- **Impacto a 1,0 s** del inicio. Zonas: dos cápsulas fijas, una por tentáculo, desde `SlamTarget_L` / `SlamTarget_R` (a unos 5,2 m del centro del faro) **2 m hacia el centro**, de **1,1 m de radio** (+0,3 m del cuerpo del jugador).
- **Daño:** 25 a cada guardafaros dentro (30 en la fase 2), una vez por golpe aunque esté en las dos zonas. **1 de integridad** al faro por cada tentáculo (2 por golpe).
- **Ventana de castigo:** los tentáculos quedan sobre la cubierta **1,4 s** después del impacto. En ese tiempo las armas pueden golpearlos (zona de 1,4 m de radio en el centro de cada cápsula, a la altura del pecho). Es la única forma de dañarla con armas. Las marcas laten mientras dura.
- Dura 2,4 s en total (no se mueve mientras los tentáculos siguen en la cubierta).
- **Golpe doble (fase 2):** con un 50 % de probabilidad encadena un segundo golpe tras una deriva rápida de unos 46° (a 2,5 veces su velocidad).

### Ataque 2: invocar Chispas (fases 1 y 2)

- Animación `Summon`; suelta a **1,0 s**: **3 Chispas** en la fase 1 y **4** en la fase 2 (`ChispaGris_Noche`), al agua delante del núcleo, bajo la campana.
- Nadan a la cubierta y la asaltan como las de la oleada ([[Chispa Gris]], `DeckRaiderBehaviour`).
- Cada 20 s como mucho (24 s en la fase 2). Como mucho **6 invocadas vivas** a la vez, y nunca por encima del límite de 40.
- Cuentan como ecos de la oleada: se disuelven al amanecer o si se repite la noche. Si la Medusa muere, **sus Chispas se deshacen con ella** (sin botín).

### Ataque 3: lluvia de niebla (solo fase 2)

- Animación `Summon`; los proyectiles salen de `SummonOrigin` a **1,0 s** y caen **1,4 s después** (impacto a 2,4 s del inicio).
- **6 proyectiles**: uno donde está cada guardafaros de la cubierta al empezar (tienen 2,4 s para apartarse) y el resto en puntos al azar de la cubierta (3,3–5,4 m del centro, ±80° alrededor de su rumbo).
- Marcas en la cubierta desde el inicio. Cada proyectil daña **15** en **1,4 m** de radio (una vez por jugador). No daña al faro.
- Cada 11 s como mucho y solo si hay alguien en la cubierta.

### Cambio de fase

Al bajar del **50 %**: `PhaseChange` (2,6 s), corona de púas (`Phase2 = true`) y material `Eco_MedusaMadre_Fase2` (magenta). Corta el ataque en curso y, mientras cambia, no ataca ni recibe daño. Aviso: "La Medusa Madre se enfurece". La primera lluvia llega unos 4 s después.

![[medusa-fase2.png]]

## Daño y debilidades

| Fuente | Cómo le hace daño |
| --- | --- |
| **Haz del faro** | Su pulso normal (10/s) mientras el haz barre su raíz. Además, si el haz toca el núcleo, el núcleo arde (abajo): **×2 de luz** mientras el haz la cruza |
| **Linterna** | No hace daño ni la aturde por sí misma, pero **ilumina el núcleo**: el núcleo arde |
| **Armas** (remo, arpón, espada) | Solo sobre los **tentáculos caídos** en la ventana de castigo. ×2 si el tentáculo está en la luz (haz o linterna), como con cualquier eco |
| Núcleo iluminado | **10 de daño/s** mientras alguna luz toca el núcleo (pulsos de 0,2 s). Se cuenta una vez aunque haya varias luces |

**Punto débil (`WeakPoint`, el núcleo).** Está bajo la campana, a 5,2 m sobre el mar y a unos 7 m de la borda: **ningún arma llega**. Se acierta **con luz**:

- Con la **linterna**: desde la borda del lado de la Medusa, apuntando a ella. El alcance de la linterna es 7 m y cuenta el borde del núcleo (1,3 m de radio): el borde del núcleo queda a unos 6,5 m del borde transitable de la cubierta. La altura cabe en la tolerancia de la linterna (3 m).
- Con el **haz del faro**: cuando la barre.
- Mientras arde, el núcleo late (brillo extra del material) y `BossPhases.WeakPointLit` está a `true` en todas las instancias.

**Aturdido:** inmune (`EnemyData.stunDurationScale = 0`). Es la respuesta al pendiente de F3-08 "resistencia/inmunidad al aturdido para jefes": la linterna ya no la frena; su papel contra el jefe es encender el núcleo. El campo sirve también para resistencias parciales (0,5 = la mitad de aturdido).

**Reacción a golpes:** solo los golpes de 10 o más (armas) animan `Hit` y el destello (`EnemyData.hitReactMinDamage`). Los pulsos pequeños del haz y del núcleo no la sacuden.

**Zonas de daño** (`MedusaMadreBehaviour.TryGetHurtSphere`): esfera de 4,2 m en `BeamTarget` (campana), de 1,3 m en `WeakPoint` (núcleo) y, en la ventana de castigo, una de 1,4 m por tentáculo. Las armas y la linterna usan la más cercana. Las esferas de campana y núcleo también están como triggers en el prefab (`Hurtbox_Bell`, `Hurtbox_Core`).

## Muerte y botín

- Muere al llegar a 0: `Die` y disolución en **3,2 s**; después `Runner.Despawn` (vuelve al pool).
- **Derrotada** (cualquier daño que no sea del entorno): aviso "¡La Medusa Madre se disuelve en la Bruma!" y botín a **todos los jugadores de la partida**, vivos o Almas: **3 de Aceite de Luz y 1 Perla de Bruma** cada uno (lo que no cabe en el inventario se pierde, con el aviso de botín de siempre). Se decidió para todos y no solo para quien la remata: es un jefe cooperativo y el golpe final suele ser del haz o del núcleo.
- **Al amanecer** con ella viva: se disuelve como el resto de la oleada, sin botín. Aviso "La Medusa Madre se hunde con el alba".
- **Si el faro cae** ([[Derrota]]): la oleada se vacía, ella se disuelve sin botín y, al repetir la noche 5, vuelve a salir a los 150 s.
- La pantalla de victoria es de @ui.

## Red

Todo lo decide el host en `FixedUpdateNetwork()`; los clientes solo leen estado de red y dibujan en local.

| Estado `[Networked]` | Dónde | Para qué |
| --- | --- | --- |
| `Health`, `HealthMax`, `State`, `HitCount`, `AttackCount` | `EnemyBrain` | Barra de vida, `Hit`, `Attack`, `Die` |
| Transform | `NetworkTransform` | Posición (emerger, deriva) |
| `Phase` | `BossPhases` | Fase 2: `Phase2` y material. Quien entra tarde pone el bool y el material sin la animación `PhaseChange` |
| `AttackKind`, `AttackSerial`, `AttackStartTick`, `AttackReleaseTick`, `AttackImpactTick`, `AttackEndTick` | `BossPhases` | Ataque en curso: `Summon`, eventos de impacto, proyectiles |
| `Markers` (8) y `MarkerCount` | `BossPhases` | Marcas de aviso (x, z en el espacio local del faro; y = radio) |
| `WeakPointLit`, `Defeated` | `BossPhases` | Brillo del núcleo; victoria o retirada |

Avisos de la HUD por RPC fiable (`BossPhases.OnBossNotice`): aparece, fase nueva, derrotada, se retira.

## Arquitectura

- **`EnemyBrain`** (IA base): vida, muerte, `Despawn`, pool. Ganchos nuevos en `EnemyBehaviour` para jefes: `MaxHealthScale`, `ModifyDamage`, `OnDied` (botín propio) y `TryGetHurtSphere`. `EnemyBrain.GetHurtSphere` lo usan `PlayerCombat` y `PlayerLightWeapon`.
- **`BossPhases`** (común a los jefes): fases por porcentaje de vida (`BossData`), ataque en curso y marcas en red, avisos y vida según jugadores.
- **`MedusaMadreBehaviour`** (comportamiento propio): emerger, deriva, ataques, núcleo, botín.
- **`MedusaMadreVisual`** (local): `Phase2`, `PhaseChange`, `Summon`, material de la fase 2, marcas y proyectiles (primitivas con el material de la Medusa: placeholder), brillo del núcleo y eventos para @audio.
- **`BossHud`** (local, placeholder de @ui): barra con OnGUI y avisos en `GameHud.Notices`.
- **`EnemyVisual`**: nuevo `SetBaseMaterial` (material base cambiable: los destellos, el aturdido y la muerte ya no la devuelven al material de la fase 1; al salir del pool vuelve al del prefab) y `SetExtraFlash`. La Chispa y el Trepador no cambian.

### Datos

| Asset | Qué |
| --- | --- |
| `Data/Enemies/MedusaMadre_Data.asset` | `EnemyData`: vida base 1.200, inmune al aturdido, `hitReactMinDamage` 10, muerte 3,2 s |
| `Data/Enemies/MedusaMadre_Jefe.asset` | `BossData`: umbral 0,5, cambio de fase 2,6 s, +35 % por jugador sobre 2, botín y textos |
| `Data/Enemies/MedusaMadre_Ataques.asset` | `MedusaMadreData`: posición, tiempos, zonas, daños, tuning por fase y puntos del prefab |
| `Prefabs/Enemies/MedusaMadre.prefab` | Prefab de red (con `MedusaMadre_Visual` anidado como "Visual") |

### Constructor

`ArtSource/Gameplay/Enemies/BossBuilder.cs` (idempotente; no abre escenas). Orden: `EnemyBuilder` → `WaveBuilder` → **`BossBuilder`**. Después, **Tools > Fusion > Rebuild Prefab Table** fuera de Play (con MPPM, las dependencias se reenvían solas al entrar en Play). Copia en cada ejecución los puntos del prefab visual a `MedusaMadreData`; el tuning solo se escribe al crear los assets.

## Depuración (`BossDebug`)

```
FaroALaDeriva.Enemies.Bosses.BossDebug.Dump()             // jefe: vida, fase, ataque, marcas, material, Phase2
FaroALaDeriva.Enemies.Bosses.BossDebug.StartBossNight(5)  // host: día 5 y Noche
FaroALaDeriva.Enemies.Bosses.BossDebug.SkipToBoss()       // host: reloj de la oleada a 0,5 s del jefe
FaroALaDeriva.Enemies.Bosses.BossDebug.Spawn(0)           // host: la Medusa ya, en el rumbo 0°
FaroALaDeriva.Enemies.Bosses.BossDebug.SetHealth01(0.45f) // host: a la fase 2
FaroALaDeriva.Enemies.Bosses.BossDebug.KillAsPlayer()     // host: la remata un jugador (botín y victoria)
FaroALaDeriva.Enemies.Bosses.BossDebug.Stats()            // host: golpes, lluvias, invocadas, daño recibido
FaroALaDeriva.Enemies.Bosses.BossDebug.SendToClones("Dump") // MPPM: Dump, Capture:<archivo>...
```

## Pruebas

Fecha: 2026-11-23. Escenario MPPM `DosJugadores` con un solo `PlayModeScenarioManager.Start()`: primero sin conexión (`StartOfflineTest`) y después, en la misma sesión de Play, `LeaveGame` + `CreateGame` con el clon unido solo. Noche 5 con `BossDebug.StartBossNight(5)` + `SkipToBoss()`.

**Sin conexión:**

- **Aparición:** sale a los 150 s a 13,5 m (medido 13,48–13,50 m), a −10 m, y emerge en 4 s. Aviso "emerge" en la HUD y barra de vida.
- **Golpe:** marcas en la cubierta desde el inicio; impacto a 1,0 s. Un guardafaros dentro de la zona baja de 100 a 75. 1 de integridad por tentáculo (100 → 98).
- **Invocar:** 3 Chispas al agua bajo la campana; nadan y suben a la cubierta. Cuentan como ecos de la oleada (vivos de la oleada 11 → 14).
- **Núcleo:** el haz del faro lo enciende al barrerla (8 de daño en la primera pasada, además de su pulso normal).
- **Arma en un tentáculo caído:** con el remo, 1,15 s después del impacto: "1 eco(s), 24 de daño (1 en la luz, ×2)".
- **Fase 2:** con la vida al 45 % → `PhaseChange`, `Phase2 = true`, material `Eco_MedusaMadre_Fase2`. Tras dos golpes de 20 (destello), los renderers vuelven a `Eco_MedusaMadre_Fase2`, no al de la fase 1. Lluvias de niebla con proyectiles en vuelo y marcas; golpes más seguidos.
- **Derrota:** `KillAsPlayer` → aviso de victoria, +3 de Aceite de Luz y +1 Perla de Bruma al jugador; `Die` y `Despawn` a los 3,2 s.
- **Faro derrumbado con ella viva** (los Trepadores de la oleada lo tumbaron): se retira por el entorno ("se hunde con el alba"), sin botín. La noche se repite y, al volver a la noche 5, sale otra vez **desde el pool** con la vida llena, en la fase 1 y con el material de la fase 1.

**En red** (anfitrión + clon):

- El clon ve el aviso "emerge", el golpe con sus 6 marcas visibles, el mismo estado (`Attack`, vida 1.186/1.200) y la misma posición.
- **Fase 2 en el clon:** aviso "se enfurece", `Phase2 = true` y `Eco_MedusaMadre_Fase2` también después de un destello.
- **Lluvia en el clon:** 6 marcas y 6 proyectiles en vuelo, una marca bajo cada guardafaros (captura abajo).
- **Muerte en el clon:** estado `Dead`, `Defeated = true` y aviso de victoria. Botín en el host para **los dos jugadores** (+3 Aceite de Luz y +1 Perla de Bruma cada uno).
- Golpes del jefe a los dos guardafaros y a la integridad del faro decididos solo en el host.

![[medusa-fase2-clon.png]]

**Rendimiento** (Editor anfitrión con el clon en la misma máquina): con el límite lleno (40 ecos activos: 37 Chispas sobre la cubierta, 2 Trepadores y la Medusa) unos **20–31 fps**; los mismos 40 ecos sin la Medusa, unos 33–41 fps. Sin caídas graves; el coste extra es sobre todo de dibujo (12 renderers grandes y su Animator).

**Consola:** sin errores ni excepciones de los scripts del jefe en el anfitrión ni en el clon. El log del clon solo tiene los errores de hilo de MPPM (`SessionState.GetBool`), ajenos a esta tarea.

**No probado:**

- 3–4 jugadores (la vida escala por datos; no se ha medido la duración de la pelea).
- La linterna real sobre el núcleo (se probó el núcleo con el haz; la linterna entra por la misma consulta `LightBeamQuery`).
- Entrar tarde durante la pelea (fase y marcas están en red; los avisos por RPC no le llegan).
- Una pelea entera sin depuración (las pruebas bajaron la vida con `SetHealth01` y quitaron la oleada con un ayudante de prueba).

## Pendientes

- **@ui:** barra de vida del jefe definitiva (hoy `BossHud` con OnGUI) y pantalla de victoria. Datos: `BossPhases.Active`, `EnemyBrain.Health / MaxHealth`, `BossPhases.Phase`, `OnBossNotice` (`Defeated`).
- **@audio:** música del jefe y sonidos. Eventos locales: `BossPhases.OnBossNotice` (aparece, fase, victoria, retirada), `MedusaMadreVisual.OnAttackTelegraph`, `OnAttackImpact`, `OnWeakPointLitChanged`, `OnPhase2Started`. VFX definitivos de las marcas del golpe y de la lluvia (hoy primitivas con el material de la Medusa) y del núcleo ardiendo.
- **@personajes:** animación de emerger (hoy sube la raíz) y, si se quiere, un clip propio para la lluvia (hoy reutiliza `Summon`). Revisar que los tentáculos del clip `Attack` se queden sobre la cubierta durante la ventana de castigo (1,0–2,4 s; el clip dura 2,2 s).
- **F5-11 (balance):** ver riesgos abajo.

### Riesgos de balance

- **Integridad del faro:** 2 por golpe (unos 7–8 golpes por minuto en la fase 2) más los Trepadores de la oleada. Una pelea larga puede tumbar el faro.
- **Ventana de castigo corta** (1,4 s): con pocas armas o jugadores torpes, casi todo el daño vendrá de la luz. Si la pelea se alarga mucho, subir la ventana o bajar la vida.
- **Linterna sobre el núcleo:** 10/s sin límite aparte del aceite (8 s por unidad = 80 de daño por Aceite de Luz). Con varias linternas no se suma. Puede ser la estrategia dominante.
- **Vida por jugador:** +35 % por jugador puede quedarse corto con 4 jugadores bien armados.
- **Golpe doble y lluvia** juntos en la fase 2 pueden encadenar mucho daño (30 + 30 + 15).

## Relacionado

[[Medusa Madre]] · [[Oleadas nocturnas]] · [[Chispa Gris]] · [[Haz de luz]] · [[Combate]] · [[Estado del faro]] · [[Derrota]] · [[GDD]] · [[PROGRESS]]
