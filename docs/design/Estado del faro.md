---
tipo: diseño
fecha: 2026-11-18
tarea: F2-13
estado: vigente
tags: [faro, combustible, integridad, red, ciclo, datos, lampara]
---

# Estado del faro

Estado en red del faro: **combustible** e **integridad** (tarea F2-13). Reglas del [[GDD]] §4 "El Faro":

- **Combustible:** el faro gasta Aceite de Luz cada noche. Si llega a 0, la luz se apaga.
- **Integridad:** los enemigos atacan la estructura. Si llega a 0, se pierde la noche.
- "La luz es vida": el combustible es el recurso central y la condición de derrota.

Esta tarea hace el estado, el consumo nocturno, la API y los eventos. No hace:

- cargar aceite en la lámpara (F2-14);
- el haz (F3-01);
- las consecuencias de llegar a 0 (F3-09);
- el Trepador (F3-05);
- el indicador de la HUD (F6-01).

Ciclo en [[Ciclo día y noche]], items en [[Items]], HUD en [[Interfaz]]. Estado de la tarea en [[PROGRESS]].

![[estado-faro.png]]

## Valores

Asset: `Assets/_Game/Data/Lighthouse/LighthouseConfig.asset` (`LighthouseConfig`).

| Dato | Valor | Notas |
| --- | --- | --- |
| Combustible máximo | 100 | `fuelMax` |
| Combustible inicial | 100 | `fuelInitial` (partida nueva) |
| Consumo por noche | 50 | `fuelPerNight`, zona 1, noche normal |
| 1 Aceite de Luz | 5 de combustible | `fuelPerOilUnit` (item id 5) |
| Combustible bajo | 25 % (25) | `lowFuelFraction` |
| Multiplicador por zona | ×1 / ×1,2 / ×1,4 | `zoneFuelMultiplier` (zonas 1, 2, 3) |
| Noche de jefe | ×1,25 | `bossNightFuelMultiplier` (se suma al de la zona) |
| Integridad máxima | 100 | `integrityMax` |
| Integridad inicial | 100 | `integrityInitial` |

**Equivalencia con el Aceite de Luz:**

- Una noche de la zona 1 gasta **50 = 10 unidades** de Aceite de Luz.
- El depósito lleno son **20 unidades** y aguanta **2 noches** sin recargar.
- Zona 2: 60 por noche (12 unidades). Zona 3: 70 (14 unidades).
- Noche de jefe de la zona 1: 62,5 (12,5 unidades).

**Consumo continuo durante la Noche.** El combustible baja poco a poco y se ve bajar.

- Solo gasta en la fase Noche y con la luz encendida. De día, al amanecer y al atardecer no gasta.
- Por tick gasta: `consumo de la noche / nightSeconds × velocidad del ciclo × DeltaTime`.
- Una noche completa gasta lo mismo a cualquier velocidad de prueba (×1, ×20).
- Si cambia la duración de la noche (`DayNightConfig.nightSeconds`), el gasto por noche no cambia.

## Estado de red

`LighthouseState` (`Assets/_Game/Scripts/Lighthouse/`) es un `NetworkBehaviour` en `Faro_Placeholder`, dentro de su `NetworkObject` de escena. Es el mismo patrón que el cofre: quien entra tarde recibe el estado con el resto del faro.

| `[Networked]` | Tipo | Qué es |
| --- | --- | --- |
| `Fuel` | float | Combustible, de 0 al máximo |
| `Integrity` | float | Integridad, de 0 al máximo |
| `Lit` | NetworkBool | Luz encendida. Pasa a false al llegar a 0 de combustible y a true al recargar |
| `Initialized` | int (privado) | El host lo pone a 1 al empezar la partida |

- **Autoridad:** solo el host escribe. El consumo va en `FixedUpdateNetwork`, por ticks. El cliente también simula el faro (por `LighthouseFloat`), pero `LighthouseState` no hace nada fuera del host.
- **Partida nueva:** en `Spawned`, el host pone los valores iniciales de la config.
- Lo añade el builder `ArtSource/Gameplay/Lighthouse/LighthouseStateBuilder.cs`. Es idempotente y solo añade `LighthouseState` y `LighthouseDebugReadout` al faro; no toca la mesa ni el cofre. `LighthouseBuilder` rehace el faro: después de él, volver a ejecutar `CraftingBuilder`, `StorageBuilder` y este.

## API

**Lectura (todas las instancias):**

| Miembro | Qué devuelve |
| --- | --- |
| `LighthouseState.Instance` | El estado del faro (null antes de `Spawned`) |
| `IsReady` | Listo para leer |
| `Fuel`, `FuelMax`, `Fuel01` | Combustible, máximo y fracción 0..1 |
| `Integrity`, `IntegrityMax`, `Integrity01` | Integridad, máxima y fracción 0..1 |
| `IsLit` | Luz encendida |
| `IsFuelLow` | Combustible ≤ umbral (incluye 0) |
| `IsCollapsed` | Integridad a 0 |
| `IsConsuming` | Gasta ahora (es de noche y está encendido) |
| `FuelPerNight` | Lo que gasta la noche actual, o la próxima si es de día (zona y jefe) |
| `FuelPerNightSecond` | Combustible por segundo de noche (segundos de ciclo) |
| `NightsOfFuelLeft` | Estimación: noches completas que aguanta |
| `FuelSecondsLeft` | Segundos de noche (de ciclo) que aguanta. Solo bajan si `IsConsuming` |
| `FuelPerOilUnit` | Combustible por unidad de Aceite de Luz (5) |
| `OilUnitsToFill` | Unidades de aceite que caben hasta llenar |

**Host** (en un cliente se rechazan con un aviso en consola y devuelven 0 o false):

| Método | Qué hace |
| --- | --- |
| `HostAddFuel(amount)` | Suma hasta el máximo. Devuelve lo aceptado. Si estaba apagado, enciende |
| `HostConsumeFuel(amount)` | Resta. Devuelve lo gastado. A 0 apaga |
| `HostSetFuel(value)` | Fija el combustible (depuración, cargar partida) |
| `HostDamageIntegrity(amount, DamageSource)` | Resta integridad. Devuelve el daño aplicado |
| `HostRepair(amount)` | Suma integridad hasta el máximo. Devuelve lo reparado. Sin coste ni interacción |
| `HostSetIntegrity(value)` | Fija la integridad (depuración, cargar partida) |
| `HostResetForNewGame()` | Vuelve a los valores iniciales |

**`IDamageable`.** El faro lo implementa, así los ecos (F3-05) pueden golpearlo como a un jugador.

- `ApplyDamage` llama a `HostDamageIntegrity`.
- Solo acepta `DamageKind.Enemy`, `Environment` y `Debug`.
- Rechaza `Melee` y cualquier golpe cuyo atacante tenga `PlayerHealth`: **el remo de los jugadores no daña el faro**.
- Además, `PlayerCombat` solo busca `EnemyBrain`, así que hoy un jugador no puede ni intentarlo.

## Eventos

**Locales** (todas las instancias, en `Render` con `ChangeDetector`; para UI, audio y efectos):

| Evento | Cuándo |
| --- | --- |
| `OnReady(state)` | Al hacer `Spawned` |
| `OnFuelChanged(old, new)` | Cambia el combustible. De noche llega casi cada frame |
| `OnIntegrityChanged(old, new)` | Cambia la integridad |
| `OnFuelLow(fuel)` | Una vez al cruzar el umbral hacia abajo. Se rearma al subir por encima. Quien entra tarde con el combustible ya bajo no lo recibe |
| `OnLitChanged(lit)` | Se apaga o se vuelve a encender |
| `OnFuelEmpty()` | La luz se apaga (combustible a 0) |
| `OnIntegrityZero()` | La integridad llega a 0 |

**Host**, en la llamada exacta que provoca el cambio (para la lógica de F3-09):

| Evento | Cuándo |
| --- | --- |
| `OnHostFuelEmpty()` | El combustible llega a 0 (en el tick del consumo o en `HostConsumeFuel`) |
| `OnHostRelit()` | Se recarga desde 0 |
| `OnHostIntegrityZero(DamageSource)` | La integridad llega a 0, con quien dio el último golpe |

**Avisos en la HUD** (mínimos, en `GameHud.Bind`/`Unbind`; textos en `UiTexts`, cabecera "Avisos: faro (F2-13)"):

- "Combustible bajo" (rojo).
- "El faro se ha apagado" (rojo).
- "El faro vuelve a brillar" (verde).
- "El faro se derrumba" (rojo).

**Lectura de depuración:** `LighthouseDebugReadout`, una caja OnGUI justo debajo del reloj del ciclo, con el texto `[debug] Combustible 74/100 · Integridad 100/100`. Si está apagado, añade "· apagado". Se apaga con `LighthouseConfig.showDebugReadout`. `HudBuilder` no toca este flag.

## Qué usará cada tarea

- **F2-14 (cargar aceite, hecho):** ver [[#Cargar la lámpara (F2-14)]].
- **F3-01 (haz, hecho):** ver [[Haz de luz]]. El haz gira y daña solo de noche y con `IsLit`; con `IsFuelLow` se ve más tenue.
- **F3-05 (Trepador, hecho):** el [[Trepador]] trepa por el casco y golpea la estructura con `HostDamageIntegrity(2, DamageKind.Enemy)` cada 1,5 s; uno solo, sin molestarle, la baja de 100 a 0 en unos 74 s. Ver [[Trepador#Comportamiento en juego (F3-05)]]. El Bebedor de Luz (GDD) usará `HostConsumeFuel`.
- **F3-09 (derrota, hecho):** ver [[Derrota]].
  - `OnHostFuelEmpty`: la Bruma inunda el faro y daña a los jugadores cercanos mientras `!IsLit` (solo de noche). Para con `OnHostRelit`.
  - `OnHostIntegrityZero`: se pierde la noche, pausa de 4 s y `DayNightCycle.HostSetPhase(Dawn)` del mismo día.
  - Al repetir, `HostSetFuel` y `HostSetIntegrity` con la instantánea del amanecer.
- **F6-01 (@ui, indicador):** barras con `Fuel01` (color `#FFD34D`) e `Integrity01` (`#C9D6DC`). Se pueden mostrar también `NightsOfFuelLeft` o `FuelSecondsLeft`. Usar `OnFuelChanged`/`OnIntegrityChanged`, o leer en `Update`. Cuando exista, apagar `showDebugReadout`.
- **@audio:** `OnFuelLow` (alarma), `OnLitChanged`/`OnFuelEmpty` (apagón), `OnIntegrityChanged` con `new < old` (golpe a la estructura) y `OnIntegrityZero` (derrumbe).
- **F4-13 (guardado):** guardar `Fuel` e `Integrity`. Al cargar, usar `HostSetFuel` y `HostSetIntegrity`. `Lit` sale solo del combustible.
- **Reparar al atardecer:** `HostRepair(amount)` ya existe. El coste y la interacción son de una tarea futura.
- **F3-12 (pisos, hecho):** los pisos van en un componente aparte del mismo NetworkObject, `LighthouseFloors` (`[Networked] Floors`), no en `LighthouseState`. Ver [[Pisos del faro]]. La [[Derrota]] no quita pisos; `DawnSnapshot` guarda `Floors` para F4-13.
- **F4-02 (timón y navegación, hecho):** el faro navega entre islas desde el piso 3. El punto de reposo ya no es fijo: `LighthouseFloat.AnchorAt(t)` lo toma del viaje de `LighthouseNavigation` (función del tick) y `CurrentAnchor` da el del tick actual. `AnchorPosition` solo aporta la altura y el rumbo. `DawnSnapshot` guarda también `LighthousePosition`. Ver [[Navegación del faro]].

**De dónde sale hoy el Aceite de Luz:** de las **Chispas Grises**. Al matar una con un arma, quien da el golpe final recibe **1–2 unidades** directamente en el inventario (ver [[Chispa Gris]], sección Botín). Decisión: [[Aceite de Luz de las Chispas]]. Las medusas luminosas y los cristales del GDD llegarán con sus zonas. Para pruebas sigue valiendo meterlo a mano (`InventoryDebug.Give(5, n)` o `StorageDebug.Fill(5, n)`).

**Suministro con los valores actuales** (revisar en F5-11):

- Hay 4–6 islas, 1 grupo por isla y 2–4 Chispas por grupo: **8–24 Chispas por partida** (unas 15 de media; en la prueba del 2026-11-18 salieron 22 en 6 islas).
- Cada una da 1–2 (media 1,5): **12–48 unidades por partida**, unas 22 de media.
- **No reaparecen** (`IslandEnemySpawnConfig.respawnEnabled = false`) y la semilla de las islas no cambia entre días: ese aceite sale **una sola vez por partida**.
- Una noche de la zona 1 gasta 10 unidades y el depósito empieza lleno (2 noches). Con lo de las islas se cubren unas 2 noches más de media (entre 1 y 5): **el aceite se acaba hacia la noche 4**.
- Propuesta para F3-06/F5-11: que las islas recuperen sus Chispas cada amanecer (o activar `respawnEnabled` con `respawnDelay` ≈ un día, 480–900 s). Con 15 Chispas al día salen unas 22 unidades por ciclo frente a las 10 que gasta la noche. Cuando lleguen las oleadas (F3-06), las Chispas de noche también darán aceite y habrá que bajar `lootAmount` o el número de Chispas de las islas.

## Cargar la lámpara (F2-14)

La **lámpara de aceite** es el punto de carga del faro: con **E** pasa el Aceite de Luz del inventario al combustible. Ni el haz (F3-01) ni la luz de escena: solo la carga y un indicador mínimo.

![[lampara-aceite.png]]

**Ubicación.** Pegada a la base de la torre, en la cara de **45°** (entre P3 a 0° y P4 a 90°), mirando hacia fuera.

- No tapa nada: la mesa está en 225°, el cofre en 315°, la rampa en 135° y la puerta en 180°. Los puntos de aparición más cercanos quedan a ~3 m.
- Hijo de `Faro_Placeholder/Piso1_Base`: se balancea con el faro, y su RPC y su contador entran en el `NetworkObject` de escena del faro (como el cofre).
- Prefab: `Assets/_Game/Prefabs/Lighthouse/LamparaAceite.prefab`. Depósito de hierro con aros de latón sobre un zócalo de piedra (0,9 × 0,6 m, 1,1 m sólido), boca de carga arriba, mirilla delante, linterna pequeña con la llama y un tubo que sube por la pared hacia la lámpara de arriba. `PuntoInteraccion` delante, a 0,9 m de alto. Un `BoxCollider` en la raíz.
- Materiales en `Assets/_Game/Art/Lighthouse/Placeholder/`: `M_Lampara_Cristal`, `M_Lampara_Aceite` y `M_Lampara_Llama` (nuevos) y `M_Mesa_Hierro`, `M_Cofre_Laton` y `M_Faro_Piedra` (reutilizados).
- Lo coloca `ArtSource/Gameplay/Lighthouse/LampBuilder.cs`. Es idempotente: borra la lámpara anterior y la vuelve a poner, sin tocar nada más. `LighthouseBuilder` rehace el faro: después de él, volver a ejecutar `CraftingBuilder`, `StorageBuilder`, `LighthouseStateBuilder` y este.

**Controles.** Acércate a la lámpara: aparece **"[E] Cargar Aceite de Luz (N)"**, con N = el Aceite de Luz que llevas. Con el depósito lleno dice "Depósito lleno · Aceite de Luz (N)". Una pulsación de E carga **de una vez todo lo que cabe**. No hay "mantener E".

**Reglas (las decide el host).** La pulsación viaja en el input de red. `PlayerInteractor` llama a `OilLamp.InteractHost` en el host en ese mismo tick. El host comprueba, en este orden:

1. Que el jugador no es Alma (`PlayerLife.CanAct`).
2. Que está al alcance: 2,2 m desde el pecho al punto de interacción, más 0,75 m de margen en el host (latencia y balanceo del faro).
3. Que lleva Aceite de Luz.
4. Que cabe algo (`LighthouseState.OilUnitsToFill` > 0).

Si todo va bien, carga **n = mín(aceite del jugador, `OilUnitsToFill`)** unidades en el mismo tick: `PlayerInventory.TryRemove(5, n)` y `HostAddFuel(n × 5)`. Si el faro aceptara menos unidades enteras de las quitadas (no debería), las sobrantes vuelven al inventario.

- **La última unidad puede sobrar en parte** (decisión de F2-13): con 97,3 de combustible cabe 1 unidad, se gasta entera y el depósito queda en 100. Con 99,995 (restos del consumo) ya cuenta como lleno.
- Si el faro estaba apagado (combustible 0), cargar lo vuelve a encender (`OnHostRelit`, `OnLitChanged(true)`).
- **Dos jugadores en el mismo tick:** el host los aplica uno detrás de otro. El segundo ve el combustible ya subido: nunca se pasa del máximo ni se pierde aceite.
- Sin aceite, con el depósito lleno, lejos o como Alma: no cambia nada y avisa. Lejos o como Alma, además, la pulsación ni siquiera encuentra la lámpara.

**Avisos** (solo en la pantalla del que carga; textos en `UiTexts`, ver [[Interfaz]]):

| Resultado | Aviso |
| --- | --- |
| `Loaded` | "+20 combustible (4 Aceite de Luz)" (verde) |
| `NoOil` | "No tienes Aceite de Luz" |
| `Full` | "El depósito está lleno" |
| `TooFar` | "Estás demasiado lejos de la lámpara" |
| `Soul` | "Un Alma no puede cargar la lámpara" |

"El faro vuelve a brillar" lo ven todos: ya lo daba `LighthouseState.OnLitChanged` (F2-13).

**Indicador visual** (local, en `Render`; sin luz de escena):

- La **mirilla** del depósito muestra el nivel de aceite: su escala vertical sigue `Fuel01` (color del Aceite de Luz `#FFC93C`, emisivo).
- La **llama** de la linterna brilla mientras `IsLit`, más fuerte cuanto más combustible (emisión 0,8–2,8, con un parpadeo suave). Con el faro apagado, la llama desaparece.
- La llama usa una copia propia de su material (hay una sola lámpara), sin `MaterialPropertyBlock` (style.md 2.3).

**Código** (`Assets/_Game/Scripts/Lighthouse/`):

| Archivo | Qué es |
| --- | --- |
| `OilLamp.cs` | `NetworkBehaviour` + `IInteractable`. Carga en el host (`HostLoad`), RPC dirigida con el resultado al que cargó, eventos e indicador |
| `OilLampConfig.cs` | Datos: item que se carga, alcance, margen del host, textos del aviso [E], colores e intensidades del indicador, registro |
| `LampLoadResult.cs` | `LampLoadResult` (resultado) y `LampLoadNotice` (aviso: unidades, combustible añadido y final) |
| `OilLampDebug.cs` | Órdenes de depuración |

Asset de datos: `Assets/_Game/Data/Lighthouse/OilLampConfig.asset`. El combustible por unidad sigue siendo `LighthouseConfig.fuelPerOilUnit` (5): un solo dato para todo el faro.

| Dato | Valor |
| --- | --- |
| `oilItem` | Aceite de Luz (id 5) |
| `interactRange` | 2,2 m |
| `hostRangeTolerance` | 0,75 m |
| `promptFormat` / `promptFullFormat` | "Cargar Aceite de Luz ({0})" / "Depósito lleno · Aceite de Luz ({0})" |
| `oilColor`, `emissionFull`, `emissionLow` | `#FFC93C`, 2,8, 0,8 |
| `flickerAmount`, `flickerSpeed`, `visualLerpSpeed` | 0,12, 7, 1,5 |
| `logLoads` | Sí: el host escribe `[Lámpara][Host] …` con cada carga o rechazo |

**Eventos:**

| Evento | Dónde | Para qué |
| --- | --- | --- |
| `OilLamp.OnLocalLoadResult(LampLoadNotice)` | Solo en la instancia del que cargó (RPC dirigida del host) | Aviso de la HUD; sonido local de "verter" o de "no se puede" |
| `OilLamp.OnOilLoaded(lámpara, unidades)` | Todas las instancias, en `Render` (`ChangeDetector` sobre un contador `[Networked]`) | Sonido y efecto del vertido que oyen todos |

**Depuración:** `FaroALaDeriva.Lighthouse.OilLampDebug`, para `script eval`:

| Orden | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Lámpara, faro, aceite del jugador local, distancia, aviso [E] y último aviso |
| `Last()` | Cualquiera | Último aviso recibido por el jugador local |
| `PressInteract()` | Jugador local | Una pulsación de E por el input de red real |
| `Prepare(aceite, combustible, jugador)` | Host | Deja al jugador con ese aceite exacto y el faro con ese combustible |
| `GoToLamp(jugador, distancia)` | Host | Pone al jugador delante de la lámpara, mirándola |
| `LoadAsPlayer(jugador)` | Host | Carga como si ese jugador pulsara E (sin mirar el frente; el resto de reglas, igual) |
| `Race()` | Host | Todos los jugadores cargan en la misma llamada (mismo tick) |
| `SendToClones("PressInteract")` | Editor MPPM | Lo ejecuta cada clon (`Dump`, `Last`, `PressInteract`, `LoadAsPlayer`, `Race`, `Prepare`, `GoToLamp`). En el clon, las órdenes de host se rechazan |

`jugador` = `PlayerRef.PlayerId`; -1 = el jugador local.

**Pruebas (2026-11-18).**

Sin conexión (`StartOfflineTest`), con la E por el input de red:

- 7 de aceite y combustible 80 (cabe 4): carga 4 en un solo tick, quedan 3 en el inventario, combustible 100, aviso "+20 combustible (4 Aceite de Luz)". El aviso [E] pasa de "Cargar Aceite de Luz (7)" a "Depósito lleno · Aceite de Luz (3)".
- Depósito lleno: aviso "El depósito está lleno", inventario igual.
- Sin aceite: aviso "No tienes Aceite de Luz", combustible igual.
- 3 de aceite con 50: carga las 3, combustible 65.
- Faro apagado (0) con 2 de aceite: carga 2, combustible 10 y la llama vuelve a verse. Eventos `OnHostRelit` y `OnLitChanged(True)`. Avisos "+10 combustible (2 Aceite de Luz)" y "El faro vuelve a brillar".
- `OilUnitsToFill` (arreglado en F2-13): 80 → 4. 97,3 con 5 de aceite → carga 1, combustible 100. 99,995 → lleno, no carga.
- Lejos: la E no encuentra la lámpara; `LoadAsPlayer` da `TooFar` y no cambia nada.
- Alma: la E no encuentra la lámpara; `LoadAsPlayer` da `Soul`.

En red (MPPM, escenario DosJugadores, anfitrión + clon):

- El clon con 7 de aceite y combustible 80 pulsa E: carga 4. En el host y en el clon: combustible 100 y 3 de aceite en el inventario del clon. El aviso solo sale en el clon.
- Clon con el depósito lleno, sin aceite, lejos y como Alma: mismo resultado que sin conexión, sin cambios.
- Clon con el faro apagado: carga 2 y lo enciende. "El faro vuelve a brillar" sale en los dos; "+10 combustible…" solo en el clon.
- Carrera (`Race`) con los dos al lado, 7 de aceite cada uno y combustible 60 (cabe 8): en el mismo tick el host carga 7 y el clon 1. Combustible 100, 8 unidades gastadas, al clon le quedan 6. Repetida con el depósito lleno: nada cambia.
- **Flujo completo:** el clon fue a una isla y mató 2 Chispas Grises con el remo (+4 Aceite de Luz). Cayó como Alma (no pudo cargar), reapareció en el faro con el aceite, pulsó E y cargó las 4: combustible de 50 a 70 en las dos instancias. La vuelta a nado se cambió por un teletransporte (`GoToLamp`).

**No probado:** pulsaciones reales de dos jugadores en el mismo tick (sí la lógica, con `Race`), mando, build, y entrar tarde (la lámpara solo guarda su contador de cargas; el combustible ya se probó en F2-13).

**Notas para otras tareas:**

- **F3-01 (haz):** la luz y el haz van arriba, en la lámpara de verdad; el tubo de este depósito sube hacia ella. Usar `IsLit` / `OnLitChanged` y `Fuel01`. La llama pequeña de este depósito es solo un indicador; se puede dejar o quitar.
- **F2-15 (prueba de hito):** el ciclo ya se puede jugar entero: islas → Chispas → Aceite de Luz → E en la lámpara. Con `Prepare` y `GoToLamp` se monta cualquier caso.
- **F3-09 (derrota):** cargar desde 0 dispara `OnHostRelit`, que es donde se detiene el daño de la Bruma.
- **@audio:** `OnLocalLoadResult` (vertido o "no se puede", en el que carga) y `OnOilLoaded` (vertido que oyen todos, en la posición de la lámpara). El reencendido ya tiene `OnLitChanged`.
- **@personajes:** el prefab es placeholder (primitivas). El modelo final debe conservar el hijo `PuntoInteraccion`, un pivote para el nivel de la mirilla (escala Y, pivote abajo) y un renderer para la llama, y asignarlos con `OilLamp.EditorSetup` o en el Inspector. El depósito sale azulado (`M_Mesa_Hierro`); le iría un hierro más oscuro.

## Depuración

`FaroALaDeriva.Lighthouse.LighthouseDebug`, para `script eval`:

| Orden | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Estado, derivados, fase, la noche en curso y la última noche medida |
| `Events()` / `ResetEvents()` | Cualquiera | Contador y registro de eventos (tick y frame). `OnFuelChanged` solo se cuenta |
| `AddFuel(n)` / `AddOil(n)` | Host | Suma combustible, o n unidades de aceite (sin gastar items) |
| `Consume(n)` / `SetFuel(n)` | Host | Resta o fija el combustible |
| `Damage(n)` / `DamageMelee(n)` | Host | Daño `Debug`, o daño `Melee` (debe rechazarse) |
| `Repair(n)` / `SetIntegrity(n)` | Host | Repara o fija la integridad |
| `ResetState()` | Host | Valores de partida nueva |
| `SendToClones("Dump")` | Editor MPPM | Lo ejecuta cada clon. En el clon, las órdenes de host se rechazan |

El host escribe en consola `[Faro][Host] …` con cada recarga, daño o apagado, y un resumen al final de cada noche. Se apaga con `logChanges`.

## Pruebas (2026-11-18)

**Sin conexión** (`StartOfflineTest`, ciclo a ×20):

- **De día no gasta:** combustible 100 durante todo el día.
- **Noche 1:** 960 ticks, gastado 50,001 (10 Aceite de Luz), de 100 a 50. A mitad de la noche, 666 ticks y 34,689 gastados (0,0521 por tick, lo esperado: 50 / 960).
- **Noche 2:** 960 ticks, gastado 49,998, de 50 a 0.
  - Un solo `OnFuelLow(25)`.
  - En el último tick de la noche, una vez cada uno: `OnHostFuelEmpty`, `OnLitChanged(False)` y `OnFuelEmpty`.
  - El depósito lleno aguanta exactamente 2 noches.
- **×1:** 852 ticks de noche gastan 2,218 (0,1667 por segundo).
- **Recargar:**
  - `AddOil(3)` acepta 15 y vuelve a encender (`OnHostRelit` y `OnLitChanged(True)`).
  - `AddFuel(200)` acepta 85 (tope 100).
  - `AddFuel(5)` lleno acepta 0.
- **Integridad:**
  - `Damage(30)`: 70.
  - `DamageMelee(10)`: rechazado, aplica 0.
  - `Damage(100)`: aplica 70, un `OnHostIntegrityZero(Debug)` y un `OnIntegrityZero`.
  - `Damage(5)` a 0: aplica 0.
  - `Repair(500)`: repara 100 (tope).
- **HUD:** salen "El faro vuelve a brillar", "El faro se derrumba" y "Combustible bajo".

**En red** (MPPM, escenario DosJugadores, host + clon, ×20):

- **Mismos valores:**
  - A mitad de la noche: host 75,62 en el tick 3035, clon 75,52 en el tick 3041. Es la diferencia de leer unos ticks después.
  - Tras cada cambio del host (aceite, daño, reparación), el clon da los mismos valores: 100/100 y 30/100.
- **Noche 2 en el clon:** un `OnFuelLow` y un `OnLitChanged(False)` / `OnFuelEmpty`, unos 4 ticks después que el host. No recibe eventos de host.
- **El clon no puede cambiarlo:** `AddFuel`, `SetFuel`, `Damage`, `Repair`, `SetIntegrity`, `Consume`, `AddOil` y `ResetState` enviados al clon se rechazan con "solo el host cambia el faro". El estado del host no cambia.
- **Entrar tarde:**
  1. El clon sale de la partida.
  2. El host pone combustible 20, integridad 45 y Noche (×1).
  3. El clon vuelve a entrar.
  4. El clon ve 15,38 / 45 y que gasta (host 15,39). **No** recibe `OnFuelLow` aunque el combustible está bajo.

**No probado:**

- Una build.
- Más de 2 jugadores.
- Las zonas 2 y 3 ni la noche de jefe (multiplicadores calculados, no medidos).
- Daño de un eco real: probado en F3-05 con el [[Trepador]].
