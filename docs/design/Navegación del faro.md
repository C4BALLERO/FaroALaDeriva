---
tipo: diseño
fecha: 2026-11-23
tarea: F4-02
estado: vigente
tags: [faro, navegacion, timon, islas, red, bote, oleadas, datos]
---

# Navegación del faro

El faro deja de estar quieto: desde el **piso 3 (Timón)** un jugador elige hacia qué isla va y el faro navega despacio hasta anclar junto a ella (tarea F4-02). Reglas del [[GDD]] §6: "El faro se mueve lento siguiendo una corriente. Desde el piso 3, los jugadores eligen hacia qué isla dirigirse"; piso 3 Timón: "Navegación entre islas y zonas con mapa". El piso está en [[Pisos del faro]], el estado del faro en [[Estado del faro]] y las islas en [[Islas procedurales]] e [[Islas fijas de la Zona 1]]. Estado de la tarea en [[PROGRESS]].

![[faro-piso3-timon.png]]

## Arquitectura: el faro se mueve por el mundo

Se eligió **(a) mover el faro por el mundo**, no un origen flotante.

- **Por qué:**
  - Casi todo ya calculaba la pose del faro **por tick** (`LighthouseFloat.EvaluatePoseAtTick`): jugadores sobre la cubierta (`PlayerPlatformRider`), puntos de aparición, amarre del bote, Trepador, ecos de cubierta, Medusa Madre, haz. Bastaba con que el punto de reposo (ancla) también fuera función del tick y todos lo siguen sin tocarlos.
  - Las islas (fijas y procedurales), los nodos de recurso, los cofres, la NavMesh de las islas y los ecos de isla son estáticos en coordenadas de mundo. Con el origen flotante habría que mover todo eso cada tick, y en red cada objeto con su propio `NetworkTransform`/estado.
  - Las distancias son cortas (unas decenas de metros por zona): no hay problemas de precisión de coma flotante.
  - El agua ya sigue a la cámara (`WaterFollowCamera`) y las olas son de mundo (`SeaWaves`, `_SeaTime`): el mar no se entera de que el faro se mueve.
- **Islas:** no cambia nada. Se generan una vez alrededor del sitio inicial del faro (el origen), con la misma semilla y los mismos hashes de F3-11. Solo viaja la semilla. El faro se mueve entre ellas. **No se generan islas nuevas** (es de F4-04).
- **Coste:** donde el código usaba `AnchorPosition` (el punto fijo) ahora usa el ancla del tick: `EnemyDirector.LighthouseCenter` (director de ecos y oleadas).

## Movimiento determinista

- `LighthouseNavigation` (`NetworkBehaviour` en `Faro_Placeholder`, dentro de su NetworkObject de escena) guarda el viaje: `VoyageFrom`, `VoyageTo` (plano XZ), `VoyageStartTick`.
- **Ancla(t) = f(t, tick de salida, origen, destino, config)**, con el perfil de `VoyageProfile`: acelera, navega a velocidad de crucero y frena hasta pararse justo en el destino (trapecio; triángulo si el viaje es corto). Es la nota de F1-06: "si el faro deriva, el ancla debe ser función del tick".
- `LighthouseFloat.EvaluatePose(t)` suma el oleaje (`SeaFloat`) a ese ancla. Host y clientes calculan la misma pose en cualquier tick, también al re-simular y al entrar tarde. No se envía la pose ni se interpola.
- **Sin rotación:** el faro no gira al navegar. La rampa al agua sigue mirando al SE (135°) y los rumbos locales (`LighthouseDeckLayout`, haz) no cambian.
- **Levar el ancla:** el viaje empieza `startDelaySeconds` (2 s) después de fijarlo. **Echar el ancla:** el frenado empieza `haltDelaySeconds` (0,5 s) después de pedirlo. Así los clientes reciben el cambio antes de que afecte a la pose y su predicción no se corrige.
- **Frenar sin saltos:** al echar el ancla, el viaje se acorta a `s(t) + v(t)²/2a`. Como la aceleración y el crucero no dependen de la distancia total, el faro empieza a frenar justo en ese instante (`VoyageProfile.StopDistance`).

### Velocidad

| Dato | Valor | Notas |
| --- | --- | --- |
| Crucero | **1,5 m/s** | 40 m en ~33 s, 60 m en ~46 s (con la aceleración) |
| Aceleración y frenado | 0,25 m/s² | 6 s y 4,5 m hasta el crucero |
| Levar el ancla | 2 s | Retraso entre el rumbo y la salida |
| Echar el ancla | 0,5 s | Retraso antes de empezar a frenar |

Con la semilla de las pruebas, los viajes reales son de 6 a 30 m (10–25 s): las islas de la Zona 1 se generaron a nado del faro. Datos en `Assets/_Game/Data/Lighthouse/LighthouseNavigationConfig.asset`.

### Dónde ancla

- **Distancia:** centro del faro a centro de la isla = orilla más lejana + playa sumergida del generador (5,8 m) + `hullClearRadius` (**9 m**) + `anchorMargin` (1 m).
  - 9 m = cubierta (7 m de radio) + 2 m de balanceo. El casco (1,8 m de calado) queda sobre agua de más de 2,6 m.
  - La punta de la rampa (11,6 m, lado SE) puede rozar la arena bajo el agua si la rampa mira a la isla. Solo se ve bajo el agua.
  - Por cálculo, desde la cubierta hay unos 10–18 m de nado hasta la orilla (máximo de nado: 30 m). **No se probó** bajar a nado ni en bote tras anclar, ni el contacto del casco con el fondo.
  - El generador usa 14 m (`lighthouseClearRadius`) para colocar las islas al empezar. Con 14 m, en la semilla de la primera prueba, 1 de 7 islas era inalcanzable desde el origen y 24 de 36 parejas tenían paso (33 de 36 con 11,6 m; todas con 9 m). El valor 9 se eligió con esa única semilla: en la segunda también salió un `Blocked`. Falta medirlo con muchas semillas.
- **Lado:** el más directo desde donde está el faro. Si ese punto queda dentro de la zona libre de otra isla, o el camino recto pasa por ella, prueba otros lados cada 15° hasta ±120°. Si no hay ninguno, responde **Blocked** y el faro no se mueve.
- **Ya está allí:** si el punto de anclaje está a menos de 1,5 m, responde **AlreadyThere**.

### Sin destino

**Se queda quieto (anclado). No hay deriva.** Una corriente que lo moviera sin que nadie lo pida alejaría el faro de la isla donde están los jugadores, alargaría el nado y podría llevarlo contra una isla. La "corriente" del GDD es el propio viaje lento hacia la isla elegida.

![[faro-navegando.png]]

## Timón y controles

- **Piso 3, Timón:** se construye con E en la obra de la galería del piso 2 (**30 Piedra + 20 Madera + 15 Fibra**, ver [[Pisos del faro]]). Trae la cubierta alta, la escalera y la rueda del timón a 90° (lado +X).
- **E en la rueda:** toma el timón si está libre (`LighthouseHelm`, `IInteractable`). Si otro lo lleva, el aviso dice "Timón ocupado" y el host responde `HelmBusy`. E otra vez lo suelta.
- **Con el timón** (`PlayerHelmsman` en el jugador, `IPlayerSeat` + `IInteractionLock`): el jugador no camina, va de pie en el punto del timonel y se mueve con el faro.

| Tecla | Acción |
| --- | --- |
| A / D | Isla anterior / siguiente, en el sentido del reloj vista desde el faro |
| W o Espacio | Fijar rumbo a la isla elegida (zarpar) |
| S | Echar el ancla |
| E | Soltar el timón |

- Las teclas viajan en el input de red (`PlayerInputData.Move` y botones). El host lee los flancos; nunca se lee el teclado en la lógica.
- **Aviso [E] del timonel:** "Soltar timón · Elegida: Arrecife (12 m, ~16 s) · A/D cambiar · W zarpar · S ancla · Anclado". Los demás ven "Tomar el timón · Rumbo a Arrecife (~9 s)".
- **Marcador en el mundo** (`CourseMarker`, `MarcadorRumbo` en la raíz de `Mar.unity`): columna de luz cálida de 40 m sobre la isla. Fina mientras el timonel elige, gruesa con el rumbo fijado. Lo ven todos.
- **La rueda gira** (`HelmWheelVisual`): un paso por isla elegida y vueltas lentas al navegar. Solo visual.
- **Respuestas del host** al timonel (RPC dirigida, `OnLocalNotice`): `CourseSet`, `Queued`, `Halted`, `AlreadyThere`, `Blocked`, `NotDaytime`, `HelmBusy`, `NotMoving`.
- **Cambiar de isla navegando:** el faro frena y después sale hacia la nueva (`Queued`, `PendingDestination`).

## Qué sigue al faro y qué no

| Qué | Cómo | Resultado |
| --- | --- | --- |
| Jugadores en cubierta, galería y piso 3 | `PlayerPlatformRider` hereda el movimiento del faro entre ticks (`MovePoint`), con traslación además de balanceo | Sin cambios de código. Probado: posición local constante a 1,5 m/s en host y clon |
| Timonel | `PlayerHelmsman` (asiento) en el punto del timonel, hijo del faro | Va con el faro |
| Proxies en un cliente | Corrección visual `RemoteRenderTime` → `LocalRenderTime` de la plataforma | Ya existía; incluye la traslación |
| Puntos de aparición, caída y Alma | `LighthouseSpawnPoints` con la pose por tick | Reaparecen en el faro donde esté |
| Haz, `Linterna_Haz`, lámpara, mesas, cofre | Hijos del faro | Siguen |
| `BrumaFlood` | Radio desde `transform.position` del faro | Sigue |
| `LighthouseDeckLayout` | Rumbos locales del faro | Sin cambios (el faro no gira) |
| Trepador, ecos de cubierta, Medusa Madre | Pose local `PlatformLocalPosition` sobre `EvaluatePoseAtTick` | Por código siguen (no se navega de noche). Probadas solo las Chispas de cubierta, con el faro anclado en otro sitio |
| Oleadas y ecos del mar | `EnemyDirector.LighthouseCenter` = ancla del tick actual | Lados y distancias relativos al faro movido. Probado: las Chispas salen a 23–25 m del faro y suben a la cubierta |
| Bote amarrado **vacío** | A menos de 4 m del amarre va atado: hereda el desplazamiento del amarre cada tick y vuelve despacio a su sitio (`RowBoat.FollowMooring`, `BoatConfig.mooringFollowRadius`). En los clientes se dibuja adelantado lo que el faro se movió entre el tiempo remoto y el local | Sigue al faro |
| Bote con gente o lejos del amarre | No se ata | Se queda donde está; el faro se va sin él |
| Mar, olas y cámara | `WaterFollowCamera` y olas de mundo; la cámara sigue al jugador | Sin cambios. La colisión de cámara usa los colliders en la pose del frame |
| Islas, nodos, cofres, ecos de isla | Estáticos en el mundo | No se mueven (correcto) |

## Noche

- **Solo se navega en el Amanecer y de Día** (`sailAtDawn`, `sailAtDay`). Al empezar el **Atardecer** el faro echa el ancla donde esté (`haltWhenNotAllowed`) y se borra el destino en cola. Las oleadas nunca llegan con el faro en marcha.
- De noche el timón responde `NotDaytime` y el estado dice "De noche no se navega".
- **Repetir la noche** ([[Derrota]], F3-09): el faro ya está anclado desde el atardecer, así que la noche se repite donde ancló. `DawnSnapshot` guarda `LighthousePosition` (dónde estaba al amanecer) para el guardado de F4-13, pero `ApplyTo` **no** mueve el faro: moverlo de golpe dejaría atrás a quien está encima. Para cargar partida: `LighthouseNavigation.HostPlaceAt` antes de que haya jugadores.

## Red

- **Estado `[Networked]`** en `LighthouseNavigation` (solo lo escribe el host): `VoyageFrom`, `VoyageTo`, `VoyageStartTick`, `Destination`, `DestinationKind`, `Status` (`Idle`, `Sailing`, `Arrived`, `Halted`), `Halting`, `PendingDestination`, `Helmsman`, `SelectedDestination`, `CourseSerial`. En el jugador: `PlayerHelmsman.AtHelm`.
- **Los destinos no viajan:** cada instancia hace la lista desde `IslandField` (misma semilla = mismas islas). Solo viaja el índice.
- **El host valida:** timón libre, alcance (2,2 m + 0,75), que no es Alma, fase del día, camino y punto de anclaje libres. Fija el rumbo y lo comparte.
- **Entrada tardía:** quien entra recibe el viaje con el resto del faro y calcula la misma pose en su tick. Probado con el faro en marcha.
- **Eventos para UI y audio** (locales, en `Render`): `OnCourseChanged(estado, destino)`, `OnSelectionChanged(índice)`, `OnHelmsmanChanged(jugador)`, `OnDestinationsChanged`, `OnLocalNotice(aviso)` (solo al que dio la orden). Host: `OnHostArrived(destino, tipo)`. `PlayerHelmsman.OnHelmChanged(bool)`.
- **Datos para el mapa (F4-03):** `Destinations` (`NavDestination`: índice, nombre, id, fija o no, zona, centro, orilla, radio libre), `Destination`, `SelectedDestination`, `Status`, `EtaSeconds`, `Progress01`, `SpeedNow`, `CurrentPlanar`, `EstimateTrip(índice, out distancia, out segundos)`, `DescribeStatus()`.
- **Nombres:** las islas fijas usan el suyo ("Playa tropical", "Arrecife"). Las procedurales toman por orden los de `LighthouseNavigationConfig.proceduralNames` ("Islote de la Garza", "Cayo Sereno"...).

## Builders

- `FloorsBuilder` (`ArtSource/Gameplay/Lighthouse/`) hace también el piso 3, la obra del piso 3, `LighthouseNavigation`, `MarcadorRumbo`, `M_Marcador_Rumbo.mat` y `LighthouseNavigationConfig.asset` (lo conserva si existe). Además añade `PlayerHelmsman` a `Player.prefab` y reconstruye la tabla de prefabs de Fusion.
- Orden tras `LighthouseBuilder`: `... → DefeatBuilder → BoatBuilder → FloorsBuilder`. Tras `PlayerBuilder`: `BoatBuilder → FloorsBuilder`.

## Depuración

`FaroALaDeriva.Lighthouse.NavigationDebug.` para `script eval`:

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` / `Destinations()` / `Where()` | Cualquiera | Rumbo, timón y botes / islas con viaje y ETA / jugador local respecto al faro |
| `SetCourse(i)` / `Halt()` / `PlaceAt(x, z)` | Host | Rumbo sin timonel / ancla / colocar el faro |
| `GoToHelm(id)` / `GoToDeck(id, rumbo)` | Host | Jugador al timón / a la cubierta |
| `PressInteract()` / `HelmKey("A"\|"D"\|"W"\|"S")` | Dueño | E y teclas por el input de red real |
| `Climb3()` / `ClimbStatus()` | Dueño | Sube la escalera del piso 3 con el input de red |
| `SendToClones(orden, a)` | Editor MPPM | `Dump`, `Destinations`, `Where`, `PressInteract`, `HelmKey` (0–3 = A, D, W, S), `Climb3`, `ClimbStatus`, `Leave` |

## Pruebas (2026-11-23)

Escenario MPPM `DosJugadores` arrancado **dos veces** (con `stop_scenario` y una recompilación en medio), con el comando `editor.playmode start_scenario`. Sesión 1: sin conexión, con `hullClearRadius` aún en 14 m. Sesión 2: sin conexión y después `LeaveGame` + `CreateGame` con el clon unido solo. Tras parar la sesión 2 Unity quedó cerrado (causa sin investigar).

**Sin conexión:**

- Obra del piso 3 en la galería con E y 30/20/15: `Built`. Piso 3 visible, linterna a 10,7 m, tejado del piso 2 oculto.
- `Climb3` con input real: de la galería (5,15 m) a la cubierta del piso 3 (8,45 m) sin engancharse.
- E en la rueda: toma el timón. A/D recorren las islas en el sentido del reloj. W: `CourseSet`.
- Viaje: el jugador de pie en la cubierta mantiene su posición local (−4,20; 1,25; 0) todo el viaje a 1,5 m/s. El bote atado va en su amarre exacto.
- Cambio de isla navegando: `Queued`. Frena sin saltos (el viaje se acorta de 12,2 a 11,8 m) y sale hacia la nueva.
- Atardecer con rumbo fijado: `Halted` y "De noche no se navega". Un rumbo nuevo responde `NotDaytime`.
- Noche tras viajar: oleada normal. Las Chispas salen a 23–25 m del faro movido y suben a su cubierta.
- Con la primera semilla y 14 m de radio libre, Peñón Gris salía `Blocked`. Por eso `hullClearRadius` = 9 m.

**En red (anfitrión + clon):**

- El clon toma el timón con E y elige isla con A/D. El host ve la misma isla elegida y el mismo estado; el clon ve los mismos destinos.
- El clon zarpa con W. Los dos viajan de pie (el host en la cubierta; el clon en el timón y después en la cubierta del piso 3) con la posición local constante.
- El bote atado sigue al faro en el host (parado tras el viaje, coincide con el amarre). En el clon solo se leyó el estado de red en marcha, a unos 0,5 m del amarre predicho (compatible con el retraso de red a 1,5 m/s): **la posición dibujada no se midió**.
- **Entrada tardía:** el clon sale y vuelve a entrar con el faro navegando a 1,5 m/s. Recibe el mismo viaje (tick de salida, origen y destino), y aparece en la cubierta sobre el faro (`plataforma=faro`). El bote: ver el punto anterior.
- El clon echa el ancla con S mientras acelera: frena y queda `Halted`. Un destino tapado por otra isla responde `Blocked` y el aviso llega al clon.
- Noche con oleada normal tras viajar: 3 Chispas en la cubierta.
- Sin errores en el host ni en el clon. Solo los avisos conocidos de "input buffer was full" del clon al unirse.

## Pendientes

- **F4-03 (@ui):** hecho, ver [[Mapa del Timón]]: carta de navegación del timón, avisos de `OnLocalNotice` (`Blocked`, `NotDaytime`, `HelmBusy`...) y de `OnCourseChanged` para todos, y tira de viaje. Añade `LighthouseNavigation.HostSelectIndex` y `PlayerHelmsman.RequestSelect/RequestSetCourse/RequestHalt` (RPC al host).
- **F4-04 (@mundo):** hecho, ver [[Zonas]]. El borde de la zona es un destino más del timón (índice 900, `NavDestinationKind.ZoneEdge`) cuando se desbloquea la zona siguiente; `PlanZoneEdge` lleva al faro hacia el borde hasta donde dejan las islas y la zona cambia dentro de la Bruma ([[Paso de zona dentro de la Bruma]]). Durante el cruce no se cambia de rumbo (`Blocked`). `NavDestination.Zone` es ya la zona de la isla y las procedurales de cada zona toman los nombres de su `ZoneProfile`.
- **@audio:** cadena del ancla, crujidos al navegar y giro de la rueda (`OnCourseChanged`, `SpeedNow`).
- **@personajes:** modelo del timón, de la escalera y de la cubierta del piso 3 (hoy cubos y prismas).
- **F4-13:** guardar el viaje y cargar la posición con `HostPlaceAt`.
- **Rutas con rodeo:** el camino es una recta. Si otra isla tapa todos los lados (±120°), el destino sale `Blocked` y hay que ir antes a una isla intermedia.
- No probado: Trepador y Medusa Madre con el faro desplazado, cómo ve cada instancia al compañero durante el viaje (se midió solo el jugador propio), el marcador en el clon, un viaje de 40–60 m (los tiempos son calculados), 3–4 jugadores, teclado y ratón reales (solo `DebugSetMove` por el input de red), un nadador junto al faro mientras pasa, un eco de isla persiguiendo a alguien hasta el faro en marcha.

← [[PROGRESS]] · [[Estado del faro]] · [[Pisos del faro]] · [[GDD]]
