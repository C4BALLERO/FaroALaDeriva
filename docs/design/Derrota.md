---
tipo: diseño
fecha: 2026-11-19
tarea: F3-09
estado: vigente
tags: [faro, derrota, bruma, combustible, integridad, ciclo, oleadas, red, datos]
---

# Derrota

Qué pasa cuando el faro se queda sin combustible o sin integridad (tarea F3-09). Reglas del [[GDD]]:

- "La luz es vida": el combustible es el recurso y la condición de derrota.
- **Combustible a 0:** la luz se apaga y la Bruma inunda el faro. Los jugadores reciben daño continuo hasta reencenderlo.
- **Integridad a 0:** se pierde la noche y se vuelve al último amanecer.

Estado del faro en [[Estado del faro]], ciclo en [[Ciclo día y noche]], oleadas en [[Oleadas nocturnas]], muerte y Alma en [[Combate]] y [[Guardafaro]]. Estado de la tarea en [[PROGRESS]].

Esta tarea hace la lógica en red, avisos mínimos en la HUD y un tinte provisional. **No** hace la pantalla de derrota (@ui), el guardado en disco (F4-13) ni el efecto de niebla o sonido definitivo (@mundo, @audio).

## Combustible a 0: la Bruma

![[bruma-faro-apagado.png]]

- **Cuándo:** el faro está apagado (`!IsLit`) **y es de noche**. De día el sol mantiene lejos la Bruma.
  - El combustible solo se gasta de noche. Si se acaba, la Bruma sigue hasta el amanecer o hasta recargar.
  - Si nadie recarga, vuelve a inundar al empezar la noche siguiente.
- **A quién:** a cada jugador **vivo** cuyo centro está a menos de **12 m en horizontal** del centro del faro.
  - Cubre la cubierta (apotema 6,5 m), la torre a cualquier altura y el agua pegada al casco.
  - Quien nada más lejos no recibe daño. Los Almas tampoco.
- **Cuánto:** **4 de vida por segundo**, en golpes de 4 cada 1 s. Con 100 de vida se cae como Alma en **25 s**.
  - El primer golpe llega 1 s después de apagarse: hay tiempo para cargar la lámpara.
  - Los golpes cortan la regeneración de vida (5 s sin daño).
- **Cuándo para:** en la **misma llamada** en que se recarga (`OnHostRelit`, por ejemplo al cargar Aceite de Luz con E), o al amanecer.
- **Reaparecer en la Bruma:** un Alma reaparece en el faro a los 15 s con 2 s de invulnerabilidad. Si sigue apagado, vuelve a recibir daño. Es la presión para recargar.

**Avisos (HUD, todas las instancias):**

- "La Bruma inunda el faro" (rojo).
- "La Bruma se retira del faro" (verde).
- Siguen saliendo los de [[Estado del faro]]: "El faro se ha apagado" y "El faro vuelve a brillar".

**Efecto local:** tinte violeta grisáceo a pantalla completa (OnGUI) mientras el jugador local vivo está dentro de la Bruma. Aparece y se va en 1,2 s. Es provisional:

- @mundo y @audio pueden usar `BrumaFloodVisual.OnLocalInsideChanged(bool)` o `BrumaFlood.OnFloodChanged(bool)`.
- Cuando tengan su efecto propio, apagar el tinte con `DefeatConfig.showBrumaTint`.
- El tinte también oscurece un poco la HUD (se dibuja encima).

## Integridad a 0: repetir la noche

![[derrota-derrumbe.png]]

1. **Derrumbe.** La integridad llega a 0 (golpe de un Trepador, de otro eco o de depuración).
   - Aviso "El faro se derrumba" y "Se pierde la noche N…".
   - Los ecos de la oleada se disuelven **sin botín** y lo que faltaba por salir se descarta.
   - Los ecos de las islas no se tocan.
2. **Pausa de 4 s** (segundos reales). El reloj del ciclo sigue corriendo.
3. **Vuelta atrás.** El ciclo vuelve al **Amanecer del mismo día** (`HostSetDay` + `HostSetPhase(Dawn)`). El día no sube: la noche que viene es la misma.
4. **Restauración**, en el primer tick del Amanecer:
   - El faro vuelve al combustible y la integridad de la **instantánea del amanecer**.
   - Los Almas reviven en su punto del faro con vida y estamina llenas.
   - Los vivos se quedan donde están, con vida y estamina llenas.
   - Aviso "Se repite la noche N desde el amanecer" (y el normal "Amanece · día N").
5. **La noche se repite:** al anochecer, el director de oleadas lanza la oleada de esa misma noche. Usa la misma semilla, así que salen las mismas tandas por los mismos lados.

![[derrota-amanecer.png]]

**Si el derrumbe ocurre de día** (solo por depuración): se vuelve al Amanecer de ese día.

**Si la pausa cruza un amanecer real:** se vuelve igualmente al día guardado en la instantánea. Durante el derrumbe no se toman instantáneas.

### Qué se restaura y qué no

| Se restaura | Se conserva (no vuelve atrás) |
| --- | --- |
| Día (Amanecer del día de la instantánea) | Inventarios de los jugadores |
| Combustible | Cofre compartido |
| Integridad | Islas y sus recursos (los ecos de isla reaparecen como en cualquier amanecer) |
| Almas → vivos en el faro | Posición de los jugadores vivos |
| Vida y estamina de todos | Aceite gastado y objetos fabricados durante la noche perdida |

Decisión: en F3-09 los inventarios y el cofre **se conservan**. La vuelta atrás completa, con inventarios y cofre, llega con el guardado al amanecer (F4-13).

## Instantánea del amanecer

`DawnSnapshot` (`Scripts/Save/DawnSnapshot.cs`): lo mínimo para repetir la noche. Vive **solo en la memoria del host**. No se escribe en disco.

| Campo | Qué es |
| --- | --- |
| `Valid` | Hay instantánea |
| `Day` | Día del amanecer (la fase es siempre Amanecer) |
| `Fuel` | Combustible |
| `Integrity` | Integridad (si fuera 0 se restaura al máximo) |
| `Tick` | Tick en que se tomó (registro) |

- La toma `NightRetry` al empezar **cada Amanecer**, y una vez al estar todo listo al empezar la partida (Amanecer del día 1).
- `DawnSnapshot.ApplyTo(LighthouseState)` usa `HostSetFuel` y `HostSetIntegrity`.
- **Para F4-13:** escuchar `NightRetry.OnHostDawnSnapshot(snapshot)` para guardar en disco en ese momento, o leer `NightRetry.Instance.LastDawnSnapshot`. Añadir a la estructura inventarios, cofre, pisos e islas. Al cargar, rellenar la instantánea del host para que una derrota posterior vuelva al amanecer cargado.

## Parámetros

Asset: `Assets/_Game/Data/Lighthouse/DefeatConfig.asset` (`DefeatConfig`).

| Dato | Valor | Campo |
| --- | --- | --- |
| Daño de la Bruma | 4 por segundo | `brumaDamagePerSecond` |
| Intervalo de golpe | 1 s (4 por golpe) | `brumaPulseSeconds` (mayor que la invulnerabilidad de 0,5 s) |
| Radio | 12 m en horizontal | `brumaRadius` |
| Solo de noche | sí | `brumaOnlyAtNight` |
| Tinte | RGBA (0,32; 0,30; 0,42; 0,35) | `brumaTint` |
| Fundido del tinte | 1,2 s | `brumaTintFadeSeconds` |
| Mostrar tinte | sí | `showBrumaTint` |
| Pausa antes de volver | 4 s reales | `collapsePauseSeconds` |
| Vivos con vida llena al repetir | sí | `restoreAliveOnRetry` |
| Registro en consola | sí | `logChanges` |

Textos en `UiTexts` (cabecera "Avisos: derrota (F3-09)"): `brumaFlood`, `brumaRetreat`, `nightLostFormat`, `nightRetryFormat`.

## Red

Todo en el NetworkObject de escena del faro (`Faro_Placeholder`, en `Mar.unity`), junto a `LighthouseState`. Solo el host decide.

**`BrumaFlood`** (`NetworkBehaviour`):

- `[Networked] Flooding`, `PulseCount`.
- El host lo recalcula cada tick en `FixedUpdateNetwork` y además escucha `OnHostFuelEmpty` y `OnHostRelit` para reaccionar en la misma llamada.
- Daña con `PlayerHealth.ApplyDamage` y `DamageKind.Bruma`. El atacante es el faro.
- Evento local `OnFloodChanged(bool)` en `Render` con `ChangeDetector`.

**`NightRetry`** (`NetworkBehaviour`):

- `[Networked] Stage` (`None`, `Collapsing`, `Rewinding`), `CollapseTimer`, `RetryDay`, `RetryCount`.
- Escucha `OnHostIntegrityZero`. Por seguridad, también empieza el derrumbe si ve la integridad a 0 sin evento.
- Corta la oleada con `NightWaveDirector.HostClearWave()` en su propio `FixedUpdateNetwork`, no dentro del evento (que llega desde la simulación de un eco).
- Avisos por RPC fiable a todas las instancias: `OnCollapseStarted(noche, pausa)` y `OnNightRetried(día)`.
- Evento del host `OnHostDawnSnapshot(DawnSnapshot)`.

**`BrumaFloodVisual`** (`MonoBehaviour`, local): tinte, `OnLocalInsideChanged(bool)` y reparto de las órdenes MPPM de `DefeatDebug`.

**Otros cambios:**

- `PlayerLife.HostRevive(motivo)`: reaparece ya, sin esperar la cuenta atrás del Alma.
- `DamageKind.Bruma` nuevo (al final del enum). El faro no acepta este tipo de daño.
- `GameHud`: avisos de la Bruma, del derrumbe y de la repetición.

**Cuidado para tareas futuras:** al repetir, `HostSetPhase(Dawn)` desde la noche también lanza `DayNightCycle.OnHostPhaseChanged(Night, Dawn)`, aunque el día no sube. Quien dé recompensas o cuente noches superadas con ese evento debe ignorarlo si `NightRetry.Instance.IsBusy`.

## Depuración

`FaroALaDeriva.Lighthouse.DefeatDebug.<Orden>` desde `script eval`:

| Orden | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Ciclo, faro, Bruma, etapa del derrumbe, instantánea (host), jugador local y avisos de la HUD |
| `Events()` / `ResetEvents()` | Cualquiera | Eventos locales recibidos |
| `EmptyFuel()` | Host | Combustible a 0 |
| `Collapse()` | Host | Integridad a 0 como golpe de un eco |
| `Snapshot()` | Host | Instantánea del amanecer |
| `SendToClones("Dump")` | Editor MPPM | Lo ejecuta el clon: `Dump`, `Events`, `ResetEvents`, `EmptyFuel`, `Collapse`, `Snapshot` (las de host se rechazan) |

Constructor: `ArtSource/Gameplay/Lighthouse/DefeatBuilder.cs` (idempotente). Crea el asset y añade los tres componentes a `Faro_Placeholder`.

Orden si se rehace el faro: `LighthouseBuilder` → `CraftingBuilder` → `StorageBuilder` → `LighthouseStateBuilder` → `LampBuilder` → `BeamBuilder` → **`DefeatBuilder`**.

## Pruebas (2026-11-19)

Escenario MPPM `DosJugadores` con un solo `PlayModeScenarioManager.Start()`: primero sin conexión (`StartOfflineTest`) y después, en la misma sesión de Play, `LeaveGame` + `CreateGame` con el clon unido solo.

**Sin conexión:**

- **Instantánea:** al empezar la partida, "amanecer del día 1: combustible 100, integridad 100". Con el combustible a 60 y la integridad a 80 y vuelta al Amanecer del día 2: "amanecer del día 2: combustible 60, integridad 80".
- **Bruma:** noche 2 con el combustible a 0. Inunda en el mismo tick (`OnHostFuelEmpty`), golpes de 4 cada 64 ticks. El jugador en la cubierta (a 4,2 m) baja de 100 a 76 en 6 golpes. Tinte y avisos en pantalla.
- **Radio:** un punto a 15 m queda fuera; uno a 11 m y 30 m de altura, dentro.
- **Recarga:** `HostAddFuel(5)` deja `Flooding = false` en la misma llamada. No hay más golpes y sale "La Bruma se retira del faro".
- **Muerte en la Bruma:** sin recargar, cae como Alma ("cae como Alma (Bruma (Faro_Placeholder))") a los ~25 s.
- **Derrumbe con el jugador como Alma:** avisos "Se pierde la noche 2…" y "El faro se derrumba". Etapa `Collapsing` y, a los 4 s (256 ticks), vuelta al Amanecer del día 2. Faro a 60/80, encendido. El Alma revive en el faro con 100 de vida. La Bruma se retira.
- **Derrumbe con la oleada viva:** noche 2 repetida con `Oleada_Z1_N2` (misma oleada). 4 Chispas en la cubierta y 6 pendientes. Al derrumbarse: 4 disueltas, 6 descartadas y **0 de Aceite de Luz** en el inventario (sin botín).

**En red** (anfitrión + clon):

- **Bruma en el clon:** "[Bruma][Client] inunda el faro" y "el jugador entra en la Bruma". El host golpea a **2 jugadores** por golpe. El jugador del clon baja a 80 y luego a 32.
- **El clon no manda:** `SendToClones("EmptyFuel")` y `("Collapse")` → "rechazado: solo el host cambia el faro".
- **El clon ve el retroceso:** `Collapsing` con 2,3 s restantes y avisos "Se pierde la noche 2… | El faro se derrumba" en su HUD. Después "Night -> Dawn (día 2)", "se repite la noche 2 desde el amanecer", faro a 60/80 y vida 100.
- **Alma del clon:** el jugador 2 muerto antes del derrumbe → "1 Almas reviven, 1 vivos con vida y estamina llenas". En las dos instancias, los dos jugadores vivos con 100.
- **Avisos en el anfitrión tras volver:** "Se repite la noche 2 desde el amanecer | Amanece · día 2".
- Consola del anfitrión: **0 errores y 0 warnings** de la derrota. El log del clon solo tiene errores de arranque del gestor de paquetes de MPPM, ajenos a esta tarea.

**No probado:**

- Un derrumbe causado por un Trepador real (el camino del evento es el mismo; se usó `Collapse()`, que golpea como un eco).
- 3–4 jugadores.
- Entrar tarde durante la pausa del derrumbe (el estado `Stage` está en red, pero los avisos por RPC no le llegan).
- La recarga real con E durante la Bruma (se usó `HostAddFuel`, que es lo que hace la lámpara).

## Pendiente para otras áreas

- **@ui:** pantalla de derrota completa. Puede usar `NightRetry.OnCollapseStarted`, `OnNightRetried`, `Stage` y `CollapseSecondsLeft`.
- **@mundo:** niebla o volumen de la Bruma alrededor del faro apagado, en lugar del tinte.
- **@audio:** sonido de la Bruma (`BrumaFlood.OnFloodChanged`, `BrumaFloodVisual.OnLocalInsideChanged`) y del derrumbe (`NightRetry.OnCollapseStarted`).
- **F4-13:** guardar la instantánea en disco y ampliarla (inventarios, cofre, pisos, islas).
- **F5-11 (balance):** revisar 4/s y 12 m.
