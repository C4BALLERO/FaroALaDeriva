---
tipo: diseño
fecha: 2026-11-17
tarea: F2-11
estado: vigente
tags: [ciclo, dia, noche, red, datos, depuracion]
---

# Ciclo día y noche

Reloj del ciclo en red (tarea F2-11). Regla del [[GDD]] ("Ciclo de juego"): ciclos de unos 15 minutos con 4 fases, **Amanecer → Día → Atardecer → Noche**. La campaña tiene 15 noches en 3 zonas, y una sesión de 1 hora son 4 noches. Esta tarea hace solo el reloj, sus datos, su API y sus eventos. La luz y la niebla por fase son F2-12; el combustible es F2-13; las oleadas son F3-06; la derrota es F3-09. Estado de la tarea en [[PROGRESS]]. Avisos en pantalla en [[Interfaz]].

![[ciclo-dia-noche.png]]

*Partida sin conexión, atardecer de la noche 2: reloj de depuración arriba al centro y aviso "Anochece: vuelve al faro" abajo a la derecha.*

## Duraciones

Asset `Assets/_Game/Data/Cycle/DayNightConfig.asset` (`DayNightConfig`). Con 64 ticks/s (`dt` = 0,015625 s), las duraciones a ×1 en ticks son exactas.

| Fase | Segundos | Ticks a ×1 | Para qué (GDD) |
| --- | --- | --- | --- |
| Amanecer (`Dawn`) | 60 | 3840 | Recompensas de la noche, construir pisos, mejorar |
| Día (`Day`) | 480 | 30720 | Salir a las islas, recolectar, explorar |
| Atardecer (`Dusk`) | 60 | 3840 | Volver al faro, cargar aceite, trampas, reparar |
| Noche (`Night`) | 300 | 19200 | Defender la luz; jefe cada 5 noches |
| **Ciclo** | **900** | **57600** | 15 min |

Otros campos de la config:

- `startPhase`: fase con la que empieza una partida nueva.
- `nightsPerZone` (5) y `zoneCount` (3): solo son datos de zona y de jefe. No hay lógica de zonas.
- `nightWarningSeconds` (30): cuándo se avisa de que llega la noche.
- `speedMultiplier` (1): velocidad del ciclo al empezar una partida. Solo para pruebas.
- `showDebugClock` (encendido): muestra u oculta el reloj de depuración.

## Fase inicial

**Una partida nueva empieza en el Amanecer del día 1.** La noche 1 es la primera noche.

- Así cada ciclo empieza y termina igual: del Amanecer a la Noche. En F3-09, "repetir la noche desde el amanecer" vuelve al principio de un ciclo normal.
- El primer amanecer no tiene recompensas de noche. Es un minuto para situarse antes de las 8 min de día.
- Con este inicio, la noche 1 termina en el minuto 15 y la noche 4 en el minuto 60. Cumple la regla de "1 hora = 4 noches".
- Se puede cambiar con `DayNightConfig.startPhase`, por ejemplo a `Day`.

`DayNumber` sube al pasar de la Noche al Amanecer. La noche N es la del día N: durante el día 3 viene la noche 3.

## Estado de red

Hay un solo objeto de red de escena en `Mar.unity`: el objeto raíz **`CicloDiaNoche`**. Tiene `NetworkObject`, `DayNightCycle` y `DayNightDebugClock`, y lo coloca `ArtSource/Gameplay/Cycle/CycleBuilder.cs`. Lo ve también quien entra tarde.

| `[Networked]` | Tipo | Qué es |
| --- | --- | --- |
| `Phase` | `DayNightPhase` (byte) | Fase actual |
| `DayNumber` | int | Día actual (1, 2...). Noche actual o próxima = `DayNumber` |
| `PhaseStartTick` / `PhaseEndTick` | int | Ticks de inicio y fin de la fase |
| `PhaseSerial` | int | Sube con cada inicio de fase, también si se repite la misma fase. 0 = sin preparar. Dispara los eventos locales |
| `Speed` | float | Multiplicador de pruebas. Solo cambia la duración en ticks |

- **Autoridad:** solo el host avanza el reloj, en `FixedUpdateNetwork`. Cuando `Runner.Tick >= PhaseEndTick`, empieza la fase siguiente. No usa `Time.deltaTime`.
- **Clientes:** el objeto es un proxy sin simulación. Todas las instancias calculan el progreso con el mismo estado y su `Runner.Tick`. Fuera de la simulación (Render y Update) se suaviza con `LocalAlpha`.
- **Cambiar la velocidad** recalcula el tick de inicio y el de fin, pero mantiene el progreso de la fase.
- **Tiempos de la API:** van en **segundos de ciclo**: progreso × duración de la config. A ×1 son segundos reales. Con ×20, "quedan 30 s" sigue cayendo a mitad del atardecer.

## API (todas las instancias)

`FaroALaDeriva.DayNight.DayNightCycle`:

| Miembro | Qué devuelve |
| --- | --- |
| `Instance` | El ciclo de la escena (null fuera de partida) |
| `IsReady` | Hay estado válido |
| `Phase`, `IsNight` | Fase actual (`Dawn, Day, Dusk, Night`) |
| `DayNumber`, `NightNumber`, `NightsSurvived` | Día, noche actual o próxima (= día), noches superadas (día − 1) |
| `Zone`, `NightInZone`, `IsBossNight` | Zona de la noche (1–5 → 1, 6–10 → 2, 11–15 → 3, después se queda en 3), noche dentro de la zona, si es noche de jefe (5, 10, 15). Solo son datos |
| `PhaseProgress01`, `PhaseSecondsLeft`, `PhaseSecondsElapsed`, `PhaseDuration` | Progreso de la fase (0..1) y segundos de ciclo |
| `CycleProgress01` | 0..1 en el ciclo completo (0 = empieza el amanecer). Para el sol |
| `SecondsUntilNight` | Segundos de ciclo hasta la noche (0 de noche) |
| `PhaseTicksLeft`, `PhaseLengthTicks`, `Speed`, `Config` | Datos de ticks y de pruebas |

Órdenes del host (en un cliente devuelven `false`). Se aplican en el siguiente `FixedUpdateNetwork` del ciclo:

- `HostSkipPhase()`: termina la fase ya. Si salta de la noche al amanecer, sube el día.
- `HostSetPhase(phase)`: empieza esa fase desde cero y **no** cambia el día.
- `HostSetDay(n)`: cambia el número de día.
- `HostSetSpeed(x)`: cambia la velocidad.

## Eventos

Todos son `static` en `DayNightCycle`. Se vacían al entrar en Play.

**Locales.** Llegan a todas las instancias, en `Render` y con `ChangeDetector` sobre `PhaseSerial`. Son para visuales, UI y audio:

| Evento | Cuándo |
| --- | --- |
| `OnReady(cycle)` | En `Spawned`. Leer aquí el estado inicial, porque la fase inicial no lanza `OnPhaseChanged` |
| `OnPhaseChanged(old, new)` | Cada inicio de fase. `old == new` si el host repite la fase |
| `OnNewDay(día)` | Cuando empieza el amanecer |
| `OnNewNight(noche)` | Cuando empieza la noche |
| `OnNightApproaching(noche, segundos)` | Una vez por noche, cuando faltan `nightWarningSeconds` (30 s de ciclo, a mitad del atardecer). Quien entra tarde con el aviso ya pasado no lo recibe. Si el host vuelve a una fase anterior, el aviso se repite |

Si dos cambios llegan entre dos frames de render (por ejemplo, dos saltos seguidos), el cliente recibe un solo `OnPhaseChanged` del primer valor al último.

**Del host.** `OnHostPhaseChanged(old, new)` se lanza solo en el host, dentro de `FixedUpdateNetwork`, en el **tick exacto** en que empieza la fase nueva. Es para la lógica de juego. No se lanza por la fase inicial: la lógica del host lee `Phase` en su `Spawned`. Otros `FixedUpdateNetwork` del mismo tick pueden ejecutarse antes o después del ciclo. Para ordenar, comparar `Phase` o suscribirse al evento.

### Qué usar en cada tarea

- **F2-12 (luz y niebla, @mundo):** hecho, ver [[Luz y niebla]]. Usar `CycleProgress01` en `Update`/`Render` para el sol y el color, junto con `Phase` y `PhaseProgress01` para mezclar perfiles. `OnPhaseChanged` sirve para cambios bruscos, y `OnReady` o `Instance` para el estado inicial. No hace falta red: todo se calcula en local con el estado.
- **F2-13 (combustible):** en el host, `OnHostPhaseChanged`. Con `new == Night` empieza el consumo; también puede consumir por tick mientras `IsNight`. La fase inicial no es noche. Hecho: ver [[Estado del faro]] (consume cada tick mientras `IsNight`, con la velocidad `Speed`).
- **F3-06 (oleadas):** en el host, `OnHostPhaseChanged(_, Night)` arranca la oleada de la noche `NightNumber` (con jefe si `IsBossNight`). `OnHostPhaseChanged(Night, Dawn)` termina la oleada.
- **F3-09 (derrota):** en el host, `HostSetPhase(DayNightPhase.Dawn)` repite desde el amanecer **sin subir el día**. La noche que viene es la misma `NightNumber`. Las recompensas y la victoria de la noche usan `OnHostPhaseChanged(Night, Dawn)`, que sí sube el día. Hecho: ver [[Derrota]]. Ojo: al repetir, `HostSetPhase(Dawn)` desde la noche también lanza `OnHostPhaseChanged(Night, Dawn)` (sin subir el día); quien dé recompensas por noche superada debe ignorarlo si `NightRetry.Instance.IsBusy`.
- **F5-06 (humores de la noche):** en el host, elegir el humor en `OnHostPhaseChanged(_, Dusk)` o al empezar `Night`, con `NightNumber` y `Zone`. Guardarlo en su propio `[Networked]`.
- **F4-13 (guardado):** guardar `Phase`, `DayNumber` y el progreso. Hará falta un `HostLoad(phase, día, progreso)`, que todavía no existe.
- **@ui (F6-01, indicador real):** `Phase`, `NightNumber`, `PhaseSecondsLeft` y `SecondsUntilNight` en `Update`. Cuando exista, apagar el reloj de depuración (`showDebugClock`).
- **@audio:** usar `OnPhaseChanged`, `OnNewNight`, `OnNewDay` y `OnNightApproaching` para la música por fase y el aviso.

## Reloj de depuración y avisos

- **Reloj OnGUI** (`DayNightDebugClock`): caja pequeña arriba al centro, con el texto `[debug] Atardecer · Noche 2 · 0:59`. Muestra la fase, "Día N" (de amanecer a día) o "Noche N" (en atardecer y noche) y los mm:ss que faltan. Si la velocidad no es ×1, añade `· x20`. Se apaga con `DayNightConfig.showDebugClock`. `HudBuilder` no toca este flag.
- **Avisos en la HUD:** el único cambio en la HUD es mínimo. `GameHud` se suscribe a `OnPhaseChanged` y `OnNightApproaching` en `Bind` y se suelta en `Unbind`. Los avisos van por `Notices.Push`, con textos en `UiTexts` (cabecera "Avisos: ciclo día/noche"):
  - Amanecer: "Amanece · día N" (verde).
  - Día: "Es de día: sal a las islas".
  - Atardecer: "Anochece: vuelve al faro".
  - Noche: "Noche N" (rojo).
  - Aviso de noche: "La noche llega en 30 s" (rojo).
  - No se tocaron `Hud.uxml` ni `Hud.uss`.

## Depuración

`FaroALaDeriva.DayNight.CycleDebug`, para `script eval`:

| Orden | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Estado de red, ticks, progreso, zona y texto del reloj |
| `Events()` / `ResetEvents()` | Cualquiera | Contador y registro de eventos recibidos (tick y frame) |
| `SkipPhase()` | Host | Termina la fase ya |
| `SetPhase(3)` / `SetPhase("Night")` | Host | Empieza esa fase (0 Dawn, 1 Day, 2 Dusk, 3 Night) |
| `SetDay(5)` | Host | Cambia el día |
| `SetSpeed(20)` | Host | Velocidad ×20 (en memoria; 1 = normal) |
| `SendToClones("Dump")` | Editor MPPM | Lo ejecuta cada clon: `Dump`, `Events`, `ResetEvents`, `SkipPhase`, `SetPhase`, `SetDay`, `SetSpeed`. En el clon, las órdenes de host se rechazan |

Builder: `ArtSource/Gameplay/Cycle/CycleBuilder.cs`. Es idempotente y conserva el tuning de la config. Después de `MarBuilder`, hay que volver a ejecutarlo.

## Pruebas (2026-11-17)

**Sin conexión** (`StartOfflineTest`):

- La partida empieza en Amanecer, día 1, con 3840 ticks.
- **×20, un ciclo completo:** Día 1621 → 3157 (1536 ticks), Atardecer 3157 → 3349 (192), Noche 3349 → 4309 (960), Amanecer 4309 → 4501 (192). El día sube a 2.
  - `OnNightApproaching(1, 30,0 s)` llegó en el tick 3253, a mitad del atardecer. `OnNewNight(1)` y `OnNewDay(2)` llegaron una vez cada uno.
- **×1, atardecer medido:** 6061 → 9901 = **3840 ticks = 60,0 s**, con 63,4 s reales entre lecturas.
  - El aviso llegó en el tick 7981 (+1920 = 30 s).
  - La noche siguiente dura 19200 ticks (300 s).
- Al cambiar de ×1 a ×20 a mitad del amanecer, el progreso se conserva.

**En red** (MPPM, escenario DosJugadores, host + clon):

- **Misma fase y tiempo:** lecturas seguidas con hora del sistema. El host está a 478,605 s a las 17,359; el clon a 478,194 s a las 17,791. Diferencia de 0,02 s, unos 1,5 ticks. `PhaseStartTick` y `PhaseEndTick` son idénticos en los dos.
- **×20, ciclo completo:** host y clon reciben cada evento una vez.
  - Host: 4 `OnPhaseChanged`, 1 `OnNewNight`, 1 `OnNewDay`, 1 `OnNightApproaching` y 4 `OnHostPhaseChanged`.
  - Clon: lo mismo, con 0 `OnHostPhaseChanged`. Los cambios le llegan unos 4 ticks después.
- **`SkipPhase` y `SetPhase` desde el host:**
  - Día → Atardecer, Atardecer → Noche.
  - `SetDay(5)` con `SetPhase(Night)`: noche 5, `IsBossNight` = true.
  - El clon lo refleja en menos de 1 s, con el mismo `PhaseSerial` y unos 0,35 s de ciclo de diferencia por la hora de lectura.
- **El clon no puede cambiar el ciclo:** `SkipPhase`, `SetPhase(3)`, `SetSpeed(5)` y `SetDay(9)` enviados al clon se rechazan con "solo el host cambia el ciclo". El estado del host no cambia.
- **Entrar tarde:**
  1. El clon sale de la partida.
  2. El host pone día 7, ×3 y Atardecer.
  3. El clon vuelve a entrar.
  4. El clon ve Noche, día 7, zona 2 y ×3, con la misma serie (11) que el host y 1,7 ticks de diferencia. Recibe el aviso y `OnNewNight(7)`, pero no el cambio de fase que pasó mientras estaba fuera.

- **Entrar tarde con el aviso ya pasado** (×1):
  1. El clon sale de la partida.
  2. El host pone Atardecer.
  3. El clon vuelve a entrar cuando faltan unos 23 s para la noche.
  4. El clon **no** recibe `OnNightApproaching`, y recibe `OnPhaseChanged(Dusk → Night)` y `OnNewNight(1)` una vez cada uno.

**No probado:**

- 15 minutos seguidos a ×1. Solo se midió el atardecer; las otras fases se calcularon.
- Una build.
- Más de 2 jugadores.
