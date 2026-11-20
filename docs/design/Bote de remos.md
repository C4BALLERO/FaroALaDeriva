---
tipo: diseño
fecha: 2026-11-20
tarea: F3-10
estado: vigente
tags: [bote, mar, islas, red, jugador, interaccion, datos]
---

# Bote de remos

Bote para 1–2 jugadores (tarea F3-10). Reglas del [[GDD]]:

- "Botes de remos (1–2 jugadores) para ir a islas cercanas durante el día".
- Ciclo: "Salir en bote a las islas".
- La Madera sirve para "construcción básica, botes".

Mar y flotación en [[Mar]] y [[Estado del faro]]. Interacción con E como en [[Crafteo]]. Islas en [[Islas procedurales]]. Estado de la tarea en [[PROGRESS]].

Esta tarea **no** hace el timón ni la navegación del faro (F4), islas nuevas (F3-11) ni el guardado.

![[bote-remos.png]]

*Los dos guardafaros en el bote, atado junto a la cara +X del faro (MPPM: anfitrión rojo y clon verde).*

![[bote-dos-jugadores.png]]

*Cruzando hacia una isla con dos jugadores. El remero (rojo) rema en el anfitrión y el pasajero (clon) va sentado.*

## Cómo se juega

- **Subir:** acércate al bote (en el agua nadando o desde la cubierta, junto al borde) y pulsa **E**.
  - El primero que sube es el **remero**. El segundo es el **pasajero**. Como mucho, 2.
  - Con el bote lleno no aparece el aviso.
  - Un Alma no puede subir.
- **Remar** (solo el remero): **W/S** avanza y retrocede, **A/D** gira. Es un control de "tanque", no depende de la cámara.
- **Bajar:** **E** otra vez. Sentado, E siempre es "Bajar del bote", aunque haya una mesa o un cofre más cerca.
  - Si hay tierra o cubierta cerca, bajas ahí, de pie.
  - Si no, quedas **nadando** junto al costado (gasta estamina, como siempre).
  - Si baja el remero y queda el pasajero, el **pasajero pasa a remar**.
- **Morir sentado:** el host levanta al Alma del asiento (donde caiga: cubierta, tierra o agua).

**Controles**

| Acción | Teclado | Quién |
| --- | --- | --- |
| Subir / bajar | E | Cualquiera junto al bote |
| Avanzar / retroceder | W / S | Remero |
| Girar | A / D | Remero |
| Botar un bote nuevo | E en el amarre de la cubierta | Cualquiera con 10 Madera |

## Conseguir un bote

- **Bote inicial:** al empezar la partida el host bota un bote **atado al faro**, junto a la cara +X del casco. Lejos de la puerta (−Z) y de la rampa (135°).
- **Reponerlo (decisión):** **no** es una receta de la mesa. El bote no es un item de inventario y la mesa solo da items.
  - Se repone en el **amarre** de la cubierta (punto `Amarre_Bote_Cubierta`, junto al borde +X) con **E**.
  - Cuesta **10 Madera** (`BoatConfig.buildCost`).
  - Solo aparece el aviso "[E] Botar un bote nuevo (10 Madera)" si **no hay ningún bote** a menos de 6 m del amarre.
  - **Máximo 2 botes** en el mar. Al botar uno de más, se pierde el **más lejano sin nadie dentro** ("la corriente se llevó el más lejano").
  - Si todos los botes llevan a alguien, no se puede botar ("Todos los botes están en uso").

## De noche y los ecos (decisiones)

- **De noche:** el bote se puede usar igual. No hay reglas especiales en F3-10. La Bruma y las oleadas siguen sus reglas ([[Derrota]], [[Oleadas nocturnas]]).
- **Ecos:** **no atacan el bote** en F3-10. El bote no es `IDamageable`.
  - Gancho para más adelante: `RowBoat.IsOccupied`, `OccupantCount`, `All` y la lista de botes. Una IA puede buscarlos y añadir `IDamageable` al bote.
  - Los jugadores sentados sí siguen siendo jugadores: un eco puede atacarlos si llega a ellos.

## Parámetros (`Data/Boat/BoatConfig.asset`)

| Parámetro | Valor | Nota |
| --- | --- | --- |
| Velocidad máxima | 4 m/s | Nadando se va a 2 m/s |
| Marcha atrás | 1,6 m/s | |
| Aceleración / frenado del agua | 2 / 1 m/s² | De 0 a 4 m/s en 2 s; sin remar para en 4 s |
| Frenado lateral | 4 m/s² | No resbala de lado |
| Giro | 60 °/s a toda velocidad, 36 °/s parado | Aceleración del giro 180 °/s² |
| Flotación | Medias muestras 1,4 m (eslora) y 0,6 m (manga), subida ×1, inclinación ×0,8, máx. 10° | Misma altura de gameplay que el faro |
| Casco (choque) | Cápsula horizontal: radio 0,7 m, media eslora 1,7 m, eje a +0,2 m | Choca con el faro, las islas y otros botes |
| Capacidad | 2 (remero + pasajero) | |
| Alcance para subir | 3 m desde el pecho (+0,75 m de margen en el host) | |
| Bajar a tierra | Anillos a 1,4 / 2,2 / 3 / 4 / 5 m, 8 direcciones; suelo ≥ 0,1 m sobre el mar y normal.y ≥ 0,6 | Si no, al agua a 1,5 m del costado |
| Coste de un bote nuevo | 10 Madera | Máx. 2 botes; amarre libre a 6 m |

Cruce de prueba: del faro a una isla a ~30 m en **~11 s**.

## Red

- **Autoridad:** el host. El estado `[Networked]` del bote va en el plano:
  - `Planar` (x, z), `Yaw` (sin envolver), `PlanarVelocity`, `YawRate`;
  - `Oars` (input del remero, para animación y audio);
  - `RowerId`, `PassengerId` (los `PlayerBoatPassenger`);
  - `BumpCount` (golpes, para audio).
- **Remar con predicción:** al subir el remero, el host le da la **autoridad de input del bote** (`AssignInputAuthority`). El bote lee su input con `GetInput` y el cliente del remero lo **predice**: rema sin retraso. El host corrige. Al bajar, la autoridad vuelve a nadie.
- **Altura e inclinación:** no viajan por red. Son una función pura del plano y del tick: `SeaFloat.Evaluate` con `SeaWaves.Height` (la misma altura de gameplay que el faro).
  - `SeaFloat` es nuevo y lo comparten el faro (`LighthouseFloat`) y el bote. Mismas cuentas que antes para el faro.
- **Orden en un tick:**
  1. `BeforeTick`: el casco va a la pose del tick con el estado del tick anterior (y `Physics.SyncTransforms`).
  2. Los ocupantes se sientan en esa pose. No depende del orden de los `FixedUpdateNetwork`.
  3. `FixedUpdateNetwork` del bote: rema y choca.
- **Choque simple:** cápsula horizontal a la altura del agua. `OverlapCapsule` + `ComputePenetration`, solo en el plano, hasta 3 pasadas. Se quita la velocidad contra el obstáculo. Los jugadores no frenan el bote.
- **Dibujo:** `Render` interpola el plano con `NetworkBehaviourBufferInterpolator`. La altura del mar se toma en el mismo instante (ticks del buffer + alfa). Cliente del remero en tiempo local; los demás, en tiempo remoto.

### Cómo viaja el jugador

- `PlayerBoatPassenger` (en `Player.prefab`) guarda `[Networked] BoatId` y `Seat`. Solo los cambia el host.
- Implementa `IPlayerSeat`: mientras está sentado, `PlayerMovement` no camina ni nada.
  - En cada tick se coloca en el asiento (`Asiento_Remero` / `Asiento_Pasajero`), quieto y apoyado.
  - Recupera estamina como en tierra.
  - Sale de la plataforma del faro (`PlayerPlatformRider.Carry(false)`).
- Implementa `IInteractionLock`: `PlayerInteractor` manda E siempre a su bote.
- **Sin tirones:** en `LateUpdate` (después del `Render` de Fusion y antes de la cámara), la raíz del jugador se pega al asiento **tal como se dibuja el bote en esa instancia**. Vale para el propio jugador, los compañeros y la cámara.
  - La simulación no se ve afectada: `NetworkCharacterController` restaura la raíz desde el estado de red antes de cada tick.
  - En el cliente del pasajero, el bote no se predice. Su posición simulada va un poco por detrás (hasta ~0,3 m en marcha), pero no se ve.
- **Bajar:** el host busca sitio con `BoatExitFinder`:
  - Rayos hacia abajo en anillos alrededor del asiento.
  - La cápsula del jugador debe caber: paredes, torre, barrera invisible del faro y otros jugadores.
  - `PlayerMovement.PlaceAfterSeat` lo deja de pie (y apoyado: el tick siguiente hereda el faro) o nadando a la profundidad de flotación.

### Eventos para UI y audio

| Evento | Dónde | Cuándo |
| --- | --- | --- |
| `RowBoat.OnOccupantsChanged`, `RowBoat.OnAnyOccupantsChanged` | Todas las instancias | Sube o baja alguien |
| `RowBoat.OnBump` | Todas | Golpe a ≥ 1,2 m/s contra faro, isla u otro bote |
| `PlayerBoatPassenger.OnSeatChanged(bote, asiento)` | Todas | Un jugador se sienta, cambia de asiento o baja |
| `BoatDock.OnLocalBuildResult(aviso)` | Solo quien intentó botar | Resultado: `Built`, `NoMaterials`, `Blocked`, `AllInUse`, `TooFar`, `Soul`, `NotReady` |

También: `RowBoat.Oars`, `ForwardSpeed`, `IsOccupied`, `PlayerBoatPassenger.Local/IsSeated/Seat`.

**Avisos en la HUD** (`UiTexts`, sección "Avisos: bote de remos (F3-10)"): resultado de botar un bote. El aviso [E] sale del bote ("Subir al bote (remar)", "Subir al bote", "Bajar del bote") y del amarre. Esos textos están en `BoatConfig`, como el nombre de la mesa en `CraftingStation`.

## Placeholder visual

- Prefab `Prefabs/Boat/BoteRemos.prefab`, hecho de primitivas con colores de [[style]] §1.1:
  - casco de Madera `#8A5A3B`;
  - bancos de madera oscura `#6B4630`;
  - borda naranja de acento `#E8743B`.
- Remos con pivote en la chumacera. `RowBoatVisual` los balancea al remar (solo local).
- La cápsula del casco va en la capa **Ignore Raycast**, como la barrera del faro: la cámara no choca con ella y los rayos de "suelo" no la cuentan.
- Puntos `Asiento_Remero` (z −0,45) y `Asiento_Pasajero` (z +0,85), a la altura del fondo y mirando a proa. Son los **pies** del jugador.
- Ahora el guardafaros va **de pie** en reposo dentro del bote (idle): las piernas quedan tapadas por la borda.

## Archivos

- Scripts `Assets/_Game/Scripts/Boat/`:
  - `RowBoat`, `PlayerBoatPassenger`, `BoatExitFinder`, `BoatDock`;
  - `BoatConfig`, `BoatBuildResult`, `RowBoatVisual`, `BoatDebug`.
- Interfaces nuevas: `Player/IPlayerSeat.cs`, `Interaction/IInteractionLock.cs`.
- Flotación compartida: `World/SeaFloat.cs`.
- Cambios:
  - `PlayerMovement`: asiento, `PlaceAfterSeat`, `SwimFloatDepth`;
  - `PlayerInteractor`: bloqueo;
  - `LighthouseFloat`: usa `SeaFloat`;
  - `PlayerInputProvider`: `DebugSetMove`, solo pruebas;
  - `UiTexts`, `HudMessages`, `GameHud`: avisos de botar.
- Datos y arte:
  - `Data/Boat/BoatConfig.asset`;
  - `Art/Boat/Placeholder/M_Bote_*.mat`;
  - `Prefabs/Boat/BoteRemos.prefab` (en la tabla de prefabs de Fusion).
- Escena: `Mar.unity`, en `Faro_Placeholder`:
  - `BoatDock`;
  - hijos `Amarre_Bote` (7,55; 0; 0) y `Amarre_Bote_Cubierta` (5,5; 2,2; 0).
- Constructor: `ArtSource/Gameplay/Boat/BoatBuilder.cs` (idempotente). Hace el asset, los materiales y el prefab. Añade `PlayerBoatPassenger` a `Player.prefab` y el amarre al faro. Al final reconstruye la tabla de prefabs de Fusion.

**Orden de builders**

1. Si se rehace el faro: `LighthouseBuilder` → `CraftingBuilder` → `StorageBuilder` → `LighthouseStateBuilder` → `LampBuilder` → `BeamBuilder` → `DefeatBuilder` → **`BoatBuilder`**.
2. `PlayerBuilder` rehace `Player.prefab` entero. Después hay que volver a ejecutar **`BoatBuilder`**.

## Comandos de depuración

`FaroALaDeriva.Boat.BoatDebug` (Unity CLI `script eval`):

| Comando | Quién | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Botes, ocupantes, jugador local, amarre y piloto |
| `Press()` | Cualquiera | Pulsa E por el input de red real |
| `WalkToBoat()` / `WalkTo(x, z)` | Cualquiera | Piloto local: camina o nada hasta el bote o un punto |
| `RowTo(x, z)` / `RowToIsland(n)` / `RowHome()` | Remero | Piloto local: rema en línea recta (no esquiva el faro: usar puntos intermedios) |
| `Row(avance, giro)` / `Stop()` | Remero | Input fijo / soltar |
| `Islands()` | Cualquiera | Islas por distancia a la orilla |
| `SendToClones("Orden", a, b)` | Editor MPPM | Lo ejecuta el clon (todas las órdenes de arriba) |

El piloto solo cambia el input local (`PlayerInputProvider.DebugSetMove`). La red es la real.

## Pruebas (2026-11-19 y 2026-11-20)

Escenario MPPM `DosJugadores` con `PlayModeScenarioManager.Start()`: primero sin conexión (`StartOfflineTest`) y después, en la misma sesión de Play, `LeaveGame` + `CreateGame` con el clon unido solo.

**Sin conexión:**

- **Bote inicial:** al empezar, un bote en (7,55; 0) atado al faro, y el aviso "[E] Subir al bote (remar)" junto al borde.
- **Subir desde la cubierta:** E → remero, aviso "Bajar del bote".
- **Faro → isla:** del amarre a una isla a 37 m en 12,6 s.
  - Choca con la rampa del faro por el camino (golpe a 2,6 m/s, la rodea) y con la orilla de la isla (golpe a 2,4 m/s).
  - No atraviesa nada.
- **Bajar en la isla:** de pie en la playa, a 3,8 m del asiento.
  - Con los anillos de 1,4–3 m y 0,2 m sobre el mar no encontraba tierra (la orilla es muy llana): bajaba al agua. Por eso se añadieron 4 y 5 m y el margen bajó a 0,1 m.
- **Bajar en el agua:** queda nadando junto al costado y gasta estamina. Sin estamina vuelve al faro (regla de nado).
- **Subir desde el agua:** E nadando junto al bote → remero.
- **Isla → faro:** vuelta en 10,8 s. Bajar con E → **de pie en la cubierta** (5,25; 1,1; 1,46), dentro de la barrera. Se mueve con el faro.
- **Botar:** con 20 Madera y el bote lejos, aparece "[E] Botar un bote nuevo (10 Madera)".
  - E → segundo bote en el amarre, −10 Madera, "Bote nuevo atado al faro".
  - Tercero con 2 en el mar: se pierde el más lejano vacío y sale "la corriente se llevó el más lejano". 0 Madera.
- **Alma sentada:** al caer como Alma en el bote, el host la levanta y la deja en la cubierta.

**En red** (anfitrión + clon):

- **Los dos en el mismo bote:** el anfitrión sube como remero y el clon como pasajero ("ocupantes 2/2"). El clon ve `remero=[Player:1] pasajero=[Player:2]`.
- **Cruce faro → isla con los dos:** el clon ve el bote en la misma trayectoria.
  - Al llegar: (−21,17; −11,25) en el anfitrión y el mismo plano en el clon.
- **Bajar los dos en la isla:** los dos de pie en tierra. Al bajar el remero, el pasajero pasa a remar y luego baja.
- **Volver a subir en la isla y regresar:** final en (7,99; −0,01) en el anfitrión y (8,00; −0,01) en el clon. Los dos bajan a la cubierta.
- **El clon rema:** el clon tiene la autoridad de input y predice el bote (`simulado=True` en el clon).
  - Rema 11 m de vuelta al faro y choca con el casco (golpe en las dos instancias).
  - Estado final idéntico en las dos: (8,21; 0,04), rumbo 266,5°.
- **Bajar dos a la vez junto al faro:** la primera prueba dejó a los dos en el mismo punto de la cubierta. Se corrigió: la comprobación de la cápsula ahora cuenta a los demás jugadores. Repetido: quedan a 0,8 m.
- **Consola:** 0 errores. Solo los avisos de Fusion "input buffer was full" del clon al unirse (ya anotados para F1-09).

**No probado:**

- Tirones medidos de forma objetiva en el clon (solo se compararon posiciones y la captura del anfitrión). En el anfitrión se ve sin tirones.
- 3–4 jugadores, entrar tarde con el bote en marcha y desconectarse sentado (el host libera el asiento por código, sin probar).
- Botar en red y de noche.
- Mando.

## Pendiente para otras áreas

- **@personajes:** modelo definitivo del bote. Pose o animación **sentado** y de **remar** para `Asiento_Remero` y `Asiento_Pasajero`.
  - Ahora es idle de pie.
  - Para remar se puede usar `RowBoat.Oars` y `PlayerBoatPassenger.Seat`.
  - Si los asientos suben al banco, mover los puntos.
- **@audio:** remos (`RowBoat.Oars`, `ForwardSpeed`), golpe (`OnBump`), subir y bajar (`OnSeatChanged`), botar (`BoatDock.OnLocalBuildResult`).
- **@ui:** aviso o icono de "vas de remero / pasajero" y la tecla para bajar.
  - El piloto de pruebas no esquiva el faro: si se hace un marcador de islas en el mapa, que indique rumbo.
- **@ia:** ecos contra botes (gancho `RowBoat.All`, `IsOccupied`). Decidir si las Chispas de isla persiguen a quien va sentado: hoy sí, porque no nada.
- **F4 (timón, deriva):** si el faro deriva, el bote atado no lo sigue (queda en su sitio).
  - El amarre ya calcula su pose con la pose del faro en el tick.
  - Habría que mover el bote atado sin ocupantes con el faro.
  - `IPlayerSeat` sirve para el timón.

## Riesgos

- `PlayerBoatPassenger` mueve la **raíz** del jugador en `LateUpdate` (solo visual). Si algo lee la posición del jugador entre `LateUpdate` y el tick siguiente, verá la pose dibujada y no la simulada. La cámara y la HUD lo agradecen.
- `Physics.SyncTransforms()` en cada `BeforeTick` de cada bote, también al resimular en el cliente del remero (máx. 2 botes). Vigilar en F1-09.
- `ComputePenetration` contra las mallas no convexas de las islas funciona, pero una isla con un saliente fino podría dejar pasar el bote a mucha velocidad (una sola muestra por tick a 4 m/s = 6 cm).
- `Player.prefab` lo rehace `PlayerBuilder`: hay que volver a pasar `BoatBuilder`.

← [[00 Inicio]] · [[GDD]] · [[Mar]] · [[Crafteo]]
