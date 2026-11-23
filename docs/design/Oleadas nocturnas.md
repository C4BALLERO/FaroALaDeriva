---
tipo: diseño
fecha: 2026-11-18
tarea: F3-06
estado: vigente
tags: [ecos, oleadas, noche, ia, red, datos, faro]
---

# Oleadas nocturnas

Spawner de las oleadas de la noche por datos (tarea F3-06). Reglas del [[GDD]]:

- Noche de 5 minutos: **defender**. "Cada noche cuenta una historia: noches cortas e intensas, con un desafío distinto cada vez".
- Zona 1 = noches 1–5, con [[Chispa Gris]] y [[Trepador]]. Jefe (Medusa Madre) en la noche 5.
- Chispa Gris: "pequeño, rápido, ataca en grupos al jugador". Trepador: "escala el faro y daña la estructura".
- Límite duro: **40 enemigos activos** a la vez.

Ciclo en [[Ciclo día y noche]], haz en [[Haz de luz]], integridad y combustible en [[Estado del faro]], botín en [[Aceite de Luz de las Chispas]]. Estado de la tarea en [[PROGRESS]].

![[oleada-noche.png]]

*Noche 3 en red (anfitrión): cuatro Chispas Grises de la oleada rodean al guardafaro sobre la cubierta y le atacan por turnos (vida 68/100); el otro guardafaro ya cayó como Alma. La lámpara está encendida y el haz gira (aquí apunta hacia atrás).*

## Cómo funciona

`NightWaveDirector` (`Assets/_Game/Scripts/Enemies/Waves/`) es un `NetworkBehaviour` en el objeto de escena `EnemyDirector` de `Mar.unity`. **Solo el anfitrión** programa y crea ecos, en `FixedUpdateNetwork`:

1. **Empieza la noche.** Cuando `DayNightCycle` pasa a Noche (un `PhaseSerial` nuevo con fase Noche; también si se repite la noche con `HostSetPhase`), toma la `WaveData` de esa noche (`WaveSchedule.GetForNight`) y la convierte en una cola de ecos ordenada por hora.
2. **Tanda a tanda.** La hora de cada eco va en segundos de ciclo desde el inicio de la noche (`PhaseSecondsElapsed`): sigue la velocidad de prueba (`CycleDebug.SetSpeed`) sin cambiar los datos. Cuando llega su hora, el eco sale con `EnemyDirector.HostSpawnAtSea` (`Runner.Spawn` con pool, `NetworkPoolable`). Como mucho 3 `Runner.Spawn` por tick.
3. **Dónde sale.** En la superficie del mar, a 26 m del centro del faro (`defaultSpawnDistance`), mirando al faro. Si una isla queda entre ese punto y el faro, prueba rumbos a ±8°, ±16°… hasta ±48°. Si ninguno está libre, sale a 13 m (dentro del radio sin islas, `lighthouseClearRadius` = 14).
4. **Límite de 40.** Antes de cada `Runner.Spawn` mira `EnemyRegistry.Count` (cuentan también las Chispas de las islas y los ecos que están muriendo). Con el límite lleno, **los ecos esperan su turno** en la cola y salen en cuanto hay hueco; lo que no haya salido al amanecer se descarta. Con `waitWhenFull` apagado se descartarían en el acto.
5. **Amanecer.** Lo pendiente se descarta y los ecos de la oleada que siguen vivos **se disuelven**: `Kill` con `DamageKind.Environment` (sin atacante: **sin botín**), 2 por tick. Se ven morir igual que en combate (clip `Die` y `_Dissolve`). Los ecos de las islas y los de depuración no se tocan.
6. **Noche siguiente.** La oleada nueva toma la `WaveData` de su número.

Los clientes reciben los ecos como objetos de red normales (también quien entra tarde). El director solo les manda los **avisos de la HUD** por RPC fiable y cuatro contadores `[Networked]` para depuración (`WaveNight`, `WaveSpawned`, `WavePending`, `WaveAlive`).

**Avisos de la HUD** (`UiTexts`, sección "oleadas nocturnas"):

| Cuándo | Texto |
| --- | --- |
| Empieza la oleada | La historia de la noche (`WaveData.intro`), p. ej. "La Bruma tantea el faro". Sin texto: "La Bruma se acerca" |
| Sale el primer eco de una tanda con `announce` | "Ecos por el lado este" (lado del rumbo: norte = +Z, este = +X) |
| Tanda alrededor del faro | "Ecos por todos los lados" |
| Amanece con ecos de la oleada vivos | "La Bruma se retira con el alba" |

Los Trepadores siguen avisando por su cuenta al empezar a trepar ("Un Trepador sube por el lado norte"). El aviso "Noche N" del ciclo (F2-11) no cambia.

## Formato de `WaveData`

Un asset por noche en `Assets/_Game/Data/Enemies/Waves/` (`Oleada_Z1_N1.asset` … `Oleada_Z1_N5.asset`):

| Campo | Qué es |
| --- | --- |
| `zone`, `night` | Zona y número de noche de la campaña. Se busca por `night` |
| `intro` | Aviso de la HUD al empezar: la historia de la noche |
| `batches` | Lista de tandas (abajo) |
| `boss` | Hueco del jefe: `enabled`, `prefab`, `time`, `side`, `distance`. El director lo crea como un eco más a su hora; su lógica va en su prefab (ver [[Jefe Medusa Madre]]) |
| `modifier` | Modificador de la noche para los humores: `countMultiplier`, `timeScale` (multiplica la hora de las tandas), `tag`. Hoy todo a 1 |

**Tanda (`WaveBatch`):**

| Campo | Qué es |
| --- | --- |
| `label` | Nombre para leer el asset y los logs |
| `time` | Segundos desde que empieza la noche (segundos de ciclo) |
| `side` | `Random`, `North`, `East`, `South`, `West`, `AllAround` (repartidos alrededor) u `OppositeOfPrevious` (contrario a la tanda anterior, ±20°) |
| `spreadDegrees` | Abanico en el que se reparten los ecos de la tanda (30°) |
| `distance` | Distancia de aparición; 0 = la de `WaveSchedule` (26 m) |
| `memberInterval` | Segundos entre un eco y el siguiente de la tanda (0,5 s) |
| `announce` | Aviso en la HUD al salir el primero |
| `groups` | Lista de `prefab` (prefab de red del eco) + `count` |

El lado al azar usa un aleatorio del anfitrión con la semilla de las islas y el número de noche: la misma partida repite las mismas tandas.

**`WaveSchedule.asset`** (el calendario, lo referencia `NightWaveDirector`):

| Campo | Valor | Qué es |
| --- | --- | --- |
| `nights` | N1–N5 | Oleadas definidas |
| `loopDefinedNights` | sí | Una noche sin asset propio repite las definidas en bucle (la 6 usa la 1, la 7 la 2…) |
| `growthPerNight` / `maxGrowthMultiplier` | 0,1 / ×3 | Más allá de la última definida, la cantidad sube un 10 % por noche, hasta ×3 |
| `defaultSpawnDistance` / `fallbackSpawnDistance` | 26 m / 13 m | Distancia de aparición y la de reserva |
| `islandClearance` | 1,25 × radio + 0,5 m | Margen alrededor de una isla para dar el camino por libre |
| `maxSpawnsPerTick` | 3 | Reparte los picos de `Runner.Spawn` |
| `waitWhenFull` | sí | Con el límite lleno, esperan (no se descartan) |
| `dissolveAtDawn` / `dissolvePerTick` | sí / 2 | Al amanecer se disuelven, 2 por tick |
| `repopulateIslandsAtDawn` | **no** | Ver "Aceite por noche" |

## Noches 1–5 de la Zona 1

Propuesta de F3-06 (el balance final es F5-11). Horas en segundos desde el inicio de la noche (300 s). La noche 5 deja aire para el jefe.

| Noche | Historia (`intro`) | Tandas | Chispas | Trepadores |
| --- | --- | --- | --- | --- |
| 1 | La Bruma tantea el faro | 15 s: 3 Chispas (al azar) · 75 s: 3 Chispas (lado contrario) · 135 s: 1 Trepador | 6 | 1 |
| 2 | Los ecos vuelven, y son más | 15 s: 4 Ch · 70 s: 1 Tr · 110 s: 4 Ch (contrario) · 170 s: 1 Tr | 8 | 2 |
| 3 | La Bruma rodea el faro | 15 s: 4 Ch · 55 s: 1 Tr (contrario) · 95 s: 4 Ch (todos los lados) · 145 s: 3 Ch + 1 Tr · 195 s: 1 Tr (contrario) | 11 | 3 |
| 4 | Una marea de ecos sube del mar | 15 s: 5 Ch · 45 s: 2 Tr (todos los lados) · 85 s: 5 Ch (contrario) · 135 s: 4 Ch + 1 Tr · 185 s: 1 Tr (contrario) | 14 | 4 |
| 5 | Algo grande se mueve bajo la Bruma | 15 s: 4 Ch · 60 s: 4 Ch + 1 Tr (contrario) · 105 s: 1 Tr · **150 s: [[Jefe Medusa Madre|Medusa Madre]]** (a 13,5 m) | 8 | 2 |

Cada tanda sale en unos segundos (0,5 s entre eco y eco) y avisa en la HUD. La oleada más grande (noche 4) son 18 ecos; con las Chispas de las islas (8–24 por partida) el total cabe en el límite de 40 casi siempre, y si no, esperan.

## Chispas de la oleada en el faro

Las Chispas de día de las islas no cambian (prefab `ChispaGris`, `SwarmAttackBehaviour`, NavMesh de la isla). Las de la oleada usan el prefab `ChispaGris_Noche` (mismos datos `ChispaGris_Data`, comportamiento `DeckRaiderBehaviour`). Ficha: [[Chispa Gris]].

1. **Nadan** hasta el casco a 3,5 m/s por la cara por la que llegan. Evitan la rampa (135° ± 14°: la rampa sale 5 m del casco) y se separan 5° de las que nadan a la vez.
2. **Saltan** a la cubierta por encima del borde (0,75 s, cima a 3 m locales; el borde llega a 2,2 m) y aterrizan 0,4 m dentro del límite.
3. **Atacan** al guardafaro vivo más cercano que esté de pie sobre la cubierta, en enjambre como en las islas: anillo de 0,9 m, 2 a la vez como mucho, 0,4 s entre dos ataques, 8 de daño por golpe. Cambian de objetivo solo si otro está 1,5 m más cerca.
4. **Sin nadie en la cubierta** (todos nadando, en la rampa o en una isla) pasean despacio por ella y esperan. **A quien nada lo ignoran**: siguen hacia el faro. Decisión: el faro es lo que defienden los jugadores; perseguir nadadores por el mar sería otra IA.

**Sin NavMesh sobre el faro.** La cubierta se mueve con el faro, así que la Chispa vive en el espacio local del faro, como el [[Trepador]] en la pared: posición 2D, rumbo y velocidad locales. Obstáculos como círculos (`Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset`):

| Obstáculo | Rumbo | Distancia | Radio |
| --- | --- | --- | --- |
| Torre (octógono de apotema 2,6) | — | 0 | 2,82 m |
| Lámpara | 45° | 2,92 m | 0,55 m |
| Mesa de trabajo | 225° | 5,4 m | 1 m |
| Cofre | 315° | 5,55 m | 0,65 m |

Más el cuerpo de la Chispa (0,3 m) y 0,1 m de margen. El límite es el octógono de la barrera (apotema 5,75 m para el centro de la Chispa). Si un obstáculo corta el camino, va por su tangente y mantiene el lado elegido mientras lo rodea. Si cambia la cubierta (LighthouseBuilder, mesa, cofre, lámpara, pisos futuros), hay que actualizar este asset.

**Red.** Igual que el Trepador: `EnemyBrain.PlatformId` (el faro) y la pose local `[Networked]` (`PlatformLocalPosition`, `PlatformLocalRotation`). En cada tick el anfitrión coloca la raíz con la pose del faro de ese tick (`LighthouseFloat.EvaluatePoseAtTick`) y `NetworkTransform` la envía. `EnemyVisual` dibuja el hijo `Visual` con la pose local interpolada sobre el faro tal como se ve en cada instancia: sin tirones aunque el faro se balancee. En el salto y en los 2 últimos metros a nado también publica la pose local, para que el paso al faro no salte.

**Combate.** El remo y el arpón las encuentran como a cualquier eco (`EnemyRegistry`). El empuje del golpe (`EnemyBrain.Knockback`) se aplica en el espacio del faro y nunca la saca de la cubierta (`EnemyBrain.TakeKnockback`). El haz las daña sobre la cubierta (cono 2D desde el eje de la linterna, `minRange` 0) y dentro del haz el remo hace ×2.

## Aceite por noche

El botín es el de siempre ([[Aceite de Luz de las Chispas]]): Chispa 1–2 (media 1,5), Trepador 2–3 (media 2,5), **solo si la mata un jugador**. El haz y el amanecer no dan aceite. Una noche de la Zona 1 gasta 10 unidades (la del jefe 12,5). El depósito empieza lleno (20) y las islas dan unas 22 unidades una sola vez por partida ([[Estado del faro]]).

| Noche | Ecos | Aceite si todo lo mata un jugador | Al 60 % | Al 40 % | Gasta |
| --- | --- | --- | --- | --- | --- |
| 1 | 6 Ch + 1 Tr | 11,5 | 6,9 | 4,6 | 10 |
| 2 | 8 Ch + 2 Tr | 17 | 10,2 | 6,8 | 10 |
| 3 | 11 Ch + 3 Tr | 24 | 14,4 | 9,6 | 10 |
| 4 | 14 Ch + 4 Tr | 31 | 18,6 | 12,4 | 10 |
| 5 | 8 Ch + 2 Tr (+ jefe) | 17 | 10,2 | 6,8 | 12,5 |
| **Total** | | **100,5** | **60,3** | **40,2** | **52,5** |

- Con un 60 % de muertes a manos de jugadores, las oleadas pagan la luz desde la noche 2 y sobran unas 8 unidades en 5 noches, sin contar el depósito inicial (20) ni las islas (≈22).
- Con solo un 40 % (mucho haz), faltan 12 unidades en 5 noches, que cubren de sobra el depósito inicial y las islas.
- Ojo: de noche el haz (alcance 40 m) también mata Chispas de las islas cercanas, sin aceite. Las ≈22 unidades de las islas solo cuentan si se recogen de día antes de que el haz las barra.
- **Propuesta: no repoblar las islas al amanecer** (`repopulateIslandsAtDawn` apagado). El aceite ya no se acaba hacia la noche 4: las oleadas lo traen cada noche. Repoblar daría unas 22 unidades más por día y quitaría la tensión de "la luz es vida".
- Si en F5-11 el haz se lleva la mayoría de las muertes y el aceite no llega, las palancas son, por orden: encender `repopulateIslandsAtDawn` (ya programado: `EnemyDirector.HostRepopulateIslands`, repone el grupo de cada isla vacía), subir `lootAmount` o dar algo de aceite a las muertes por el haz.

## Huecos para tareas futuras

- **F3-14 (jefe Medusa Madre):** hecho. `Oleada_Z1_N5.boss` = `MedusaMadre.prefab` a los 150 s y 13,5 m. El director la crea como un eco más (cuenta para el límite, se disuelve al amanecer si sigue viva) y sus Chispas invocadas cuentan como de la oleada (`HostRegisterWaveEnemy`). Fases, ataques, avisos y botín: ver [[Jefe Medusa Madre]].
- **F5-06 (humores de la noche):** `WaveData.modifier` (`countMultiplier`, `timeScale`, `tag`). El sorteo y sus efectos son de F5-06; el formato ya los aplica.
- **F5-09 (Modo Vigilia):** noches infinitas con `loopDefinedNights` + `growthPerNight` (10 % por noche tras la última definida, hasta ×3). Con zonas 2–3 definidas hasta la 15, la 16 repetirá la 1 a ×1,1, la 17 la 2 a ×1,2… Si Vigilia necesita otra curva, se cambia en `WaveSchedule.GetForNight` sin tocar el formato.
- **F3-09 (derrota):** si la noche se repite (`HostSetPhase(Dawn)` y vuelta a Noche), la oleada sale de nuevo entera: el director detecta cada inicio de noche por `PhaseSerial`. Al pasar de Noche a otra fase, los ecos de la oleada se disuelven.
- **Zonas 2 y 3 (F4–F5):** un `WaveData` por noche (6–15) con los ecos nuevos (Bebedor, Ahogado, Gaviota) y añadirlo a `WaveSchedule.nights`. Hasta entonces, las noches 6+ repiten las de la Zona 1 creciendo.

## Depuración (`WaveDebug`)

| Orden | Quién | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Ciclo, oleada, creados, pendientes, vivos, ecos activos por tipo y límite; en el anfitrión además reloj de la oleada, esperas por el límite, descartados, pico de activos y medidas de las Chispas de cubierta |
| `Log()` | Anfitrión | Hora (s de noche) y tick de cada eco creado en la oleada actual |
| `Deck()` | Cualquiera | Chispas de noche: estado, vida, plataforma, posición local en el faro y pose local de red; en el anfitrión también fase, punto de subida, objetivo |
| `StartNight(n)` | Anfitrión | Día n y fase Noche ya: lanza la oleada n |
| `SkipToNextBatch()` | Anfitrión | Adelanta el reloj de la oleada hasta la siguiente tanda |
| `ClearWave()` | Anfitrión | Descarta lo pendiente y disuelve la oleada (sin botín) |
| `ResetStats()` | Anfitrión | Pone a cero las medidas de las Chispas de cubierta |
| `SendToClones("Dump")` | Editor MPPM | Lo ejecuta el clon: `Dump`, `Deck`, `Log`, `StartNight`, `SkipToNextBatch`, `ClearWave` (las de anfitrión se rechazan) |

Todas se llaman con `FaroALaDeriva.Enemies.Waves.WaveDebug.<Orden>` desde `script eval`.

## Pruebas

Escenario MPPM `DosJugadores` con un solo `PlayModeScenarioManager.Start()`: primero sin conexión (`StartOfflineTest`) y después, en la misma sesión de Play, `LeaveGame` + `CreateGame` con el clon unido solo. Fecha: 2026-11-18.

**Sin conexión:**

- **Tiempos de la noche 1** (ciclo a ×5, horas en segundos de ciclo): las tres tandas salieron a **15,0 / 15,5 / 16,0 s**, **75,0 / 75,5 / 76,0 s** y **135,0 s** (Trepador), exactamente lo que dicen los datos. 6 Chispas + 1 Trepador. Avisos: "La Bruma tantea el faro", lado sur, lado norte (el contrario) y lado este.
- **Las Chispas llegan y suben:** salen a 26 m, nadan ~5,4 s, saltan y quedan en la cubierta (`plataforma=faro`, y local 1,20). Se reparten en el anillo alrededor del jugador (a 0,78–1,05 m de él) y le atacan: el jugador quieto pierde vida y cae como Alma. Con el jugador como Alma o nadando, pasean por la cubierta.
- **Daño:** 3 Chispas quitan 100 de vida en ~15 s a un jugador quieto (8 por golpe, 2 a la vez). Ver notas de balance.
- **Remo desde la cubierta** (daño de las Chispas bajado a 1 solo para esta prueba y restaurado a 8): 14 clics matan a las 4 Chispas de la tanda (golpes de 12 a 1–2 ecos a la vez) y el jugador recibe **+6 Aceite de Luz**.
- **Haz:** daña a las Chispas sobre la cubierta (p. ej. 30 → 24 en la primera pasada).
- **Trepador de la oleada:** "Un Trepador sube por el lado este" y golpea la integridad como en F3-05 (−2 cada 1,5 s).
- **Amanecer:** "fin de la oleada de la noche 1 (amanecer): 0 pendientes descartados, 1 se disuelven"; aviso "La Bruma se retira con el alba". Sin entradas de botín y el inventario no cambia.
- **Noche cargada (límite de 40):** noche 24 (bucle sobre la 4 a ×2,9 = 52 ecos) con `SkipToNextBatch`: **40/40 activos** (28 Chispas en la cubierta, 6 Trepadores, 6 de isla), 18 esperando turno, pico 40, nunca más de 40. `ClearWave` disuelve 33 sin dar aceite.
- **Rendimiento (editor, con el clon de MPPM abierto en el menú):** **91 FPS con 40 ecos** frente a 110 FPS con 6. No es una medida de build.

**En red** (anfitrión + clon):

- **El clon no lanza oleadas:** `SendToClones("StartNight", 3)` y `("ClearWave")` → "rechazado: … solo en el host".
- **Ataque al jugador del clon:** el anfitrión se teletransporta al agua (nadando: las Chispas lo ignoran); las 3 Chispas de la noche 1 suben y atacan al jugador 2 en la cubierta (vida 100 → 76 → 12).
- **Remo desde el clon:** el jugador 2 mata 2 Chispas en la cubierta y recibe +2 y +1 Aceite de Luz (`[Enemy][Botín] … abatido por [Player:2]`).
- **Misma posición en las dos instancias:** `Deck()` en el anfitrión (tick 3735) y el clon (tick 3741) dan las mismas posiciones locales en el faro, p. ej. (−3,50; 1,20; −0,78), (−3,91; 1,20; 0,73) y (−5,01; 1,20; −0,31).
- **Sin tirones con el faro balanceándose:** posición del visual en el espacio del faro mientras atacan (`EnemyDebug.WallJitter`): **0,00 cm de rango vertical** en el anfitrión y en el clon (140–233 frames por Chispa). El rango horizontal (0,15–23 cm) es el movimiento real entre ataques.
- **Avisos en el clon:** `[Waves][Client] aviso Start / Batch lado=South / West / AllAround / End` con el mismo lado que en el anfitrión.
- **Entrar tarde:** el clon sale (`EnemyDebug.SendToClones("Leave")`) y vuelve a entrar (jugador 3) a mitad de la noche 3 con 4 Chispas en la cubierta: las ve en `plataforma=faro` en las mismas posiciones locales que el anfitrión, y su `Dump()` da la misma oleada (noche 3, creados 5, pendientes 9, vivos 5).
- **Ciclo completo a ×20:** noche 3 → amanecer (6 ecos disueltos, aviso en las dos instancias) → día → atardecer → **noche 4 lanza `Oleada_Z1_N4`** (18 ecos en 5 tandas) sin órdenes de depuración.
- **Chispas de las islas de día:** siguen en su isla con `SwarmAttackBehaviour`, en Idle/Patrol como antes.
- **Rendimiento en red:** **81 FPS** en el anfitrión con 40 ecos activos (28 Chispas de noche) y el clon conectado.
- Consola del anfitrión y log del clon: **0 errores y 0 warnings** de las oleadas.

**No probado:**

- Con 3–4 jugadores a la vez, en build y con latencia real.
- El arpón contra las Chispas de la cubierta (mismo código que el remo).
- El rendimiento en una build y en un PC de gama baja; los FPS del clon.
- Varias Chispas aterrizando sobre la mesa o el cofre (el punto de aterrizaje se saca de los círculos, pero solo se vio con los rumbos que salieron).
- El hueco del jefe con un prefab de verdad (F3-14).

**Notas de balance (para F5-11):**

- Las Chispas sobre la cubierta son muy letales para un jugador quieto: 2 atacando a la vez dan ~10 de daño por segundo. Con 3–4 jugadores y el remo se reparten, pero conviene probar en serio antes de tocarlo. Palancas: `groupMaxSimultaneousAttackers` (2), `attackCooldown` (1,3 s) o `attackDamage` (8) en `ChispaGris_Data` (afectan también a las de isla).
- El haz mata Chispas de la cubierta y de las islas cercanas (alcance 40 m): esas muertes no dan aceite. En la prueba, las Chispas de las islas bajaron de 16 a 6 durante una noche solo por el haz.

## Archivos

- **Scripts** (`Assets/_Game/Scripts/Enemies/`): `Waves/WaveData.cs`, `Waves/WaveSchedule.cs`, `Waves/NightWaveDirector.cs`, `Waves/WaveDebug.cs`, `DeckRaiderBehaviour.cs` y `LighthouseDeckLayout.cs` (nuevos). Cambios en `EnemyDirector` (sin la aparición provisional de Trepadores; `HostSpawnAtSea`, `HostRepopulateIslands`), `IslandEnemySpawnConfig` (sin los campos provisionales), `EnemyBrain` (`TakeKnockback`) y `EnemyData` (sección "Asalto a la cubierta").
- **HUD:** `GameHud.HandleWaveNotice` y textos en `UiTexts`.
- **Datos:** `Assets/_Game/Data/Enemies/Waves/` (`WaveSchedule`, `Oleada_Z1_N1`–`N5`), `Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset`. `ChispaGris_Data.swimSpeed` pasa de 2 a 3,5 m/s (las de isla no nadan).
- **Prefab de red:** `Assets/_Game/Prefabs/Enemies/ChispaGris_Noche.prefab` (como `ChispaGris` pero con `DeckRaiderBehaviour`).
- **Escena:** `NightWaveDirector` en el objeto `EnemyDirector` de `Mar.unity`.
- **Builder:** `ArtSource/Gameplay/Enemies/WaveBuilder.cs` (idempotente; después de `EnemyBuilder`). Tras crear un prefab de red nuevo hay que reconstruir la tabla de prefabs de Fusion (Tools > Fusion > Rebuild Prefab Table).

← [[PROGRESS]] · [[GDD]] · [[Ciclo día y noche]] · [[Chispa Gris]] · [[Trepador]] · [[Haz de luz]] · [[Estado del faro]] · [[Aceite de Luz de las Chispas]]
