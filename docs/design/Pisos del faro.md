---
tipo: diseño
fecha: 2026-11-20
tarea: F3-12, F4-02
estado: vigente
tags: [faro, pisos, taller, timon, crafteo, herramientas, armas, red, datos]
---

# Pisos del faro

El faro crece hacia arriba: cada piso cuesta recursos y desbloquea una función ([[GDD]] §4 "Pisos"). Esta nota cubre el **piso 2, Taller** (tarea F3-12) y el **piso 3, Timón** (F4-02, más abajo): se construye ya en la Zona 1 y trae la mesa del Taller con las herramientas y armas de metal, que quedan bloqueadas hasta la Zona 2 según la decisión [[Metal solo en la Zona 2]]. Estado de la tarea en [[PROGRESS]].

![[faro-piso2.png]]

## Piso 2: Taller

- **Coste:** **20 Piedra + 15 Madera + 10 Fibra**. Todo de la Zona 1: piedra de las rocas (con pico), madera de árboles y restos, fibra de plantas y algas ([[Nodos de recursos]], [[Islas fijas de la Zona 1]]). Piedra como base porque el GDD la reserva para los pisos del faro. Con un pico de madera, 20 de piedra son unas 4 rocas.
- **Quién paga:** solo quien pulsa E, de su inventario. El grupo junta el material en el [[Cofre compartido]] y uno lo saca.
- **Qué desbloquea:** la mesa del Taller (recetas de piso 2) y una galería alta. El haz sube al nuevo tejado.
- Los datos están en `Assets/_Game/Data/Lighthouse/LighthouseFloorsConfig.asset` (lista de pisos con nombre y coste, máx. 4 ingredientes). El piso 3 (Timón) se añadió en F4-02; el 4 llegará después.

## Forma (placeholder)

Todo es hijo de `Faro_Placeholder` y se balancea con él. Medidas en el espacio local del faro (pivote en el nivel medio del mar; rumbo 0° = +Z, 90° = +X).

| Pieza | Medidas | Notas |
| --- | --- | --- |
| Galería | Anillo octogonal de la apotema 2,9 a 4,5, suelo a 5,1 m | Sobre el tejado del piso 1 (mismo nivel). Hueco de 260° a 345° para la escalera |
| Escalera | Helicoidal, pegada a la torre (apotema 2,6 a 3,8), de 210° (cubierta, 1,2 m) a 345° (galería, 5,1 m) | Cuña maciza de piedra. Pendiente unos 30–32° en el borde interior + 3° de balanceo, por debajo del `slopeLimit` de 45° |
| Barandillas | 1 m, madera, con collider | Borde de la galería, borde exterior de la escalera, borde del hueco y salida de la escalera |
| Barrera invisible | 2 m, capa Ignore Raycast | Borde de la galería y salida de la escalera, como en la cubierta: los jugadores chocan, la cámara no |
| Columna | Apotema 1,6, de 5,1 a 8,1 m, con franja naranja | Soporta la linterna del haz |
| Tejado del piso 2 | Apotema 1,9, de 8,1 a 8,4 m | `AnclaLinterna` en lo alto (8,4 m) |
| Mesa del Taller | A 135°, a 3,4 m del eje, frente hacia la columna | Fondo a 0,3 m de la barrera, 1,4 m de paso hasta la columna |
| Obra (punto de construcción) | Montón de piedras y tablones a 204°, 3,3 m, en la cubierta | Al pie de la escalera. Desaparece al construir |

- La escalera evita la puerta (180° ± 14°), la lámpara (45°), la rampa del agua (135°), el amarre del bote (90°), la mesa de trabajo (225°, por fuera) y el cofre (315°, por fuera). Pasa junto al punto de aparición P2 (270°, a 4,2 m): su borde exterior está a 3,8 m.
- Bajo la galería quedan 2,16 m libres sobre la escalera donde empieza el hueco (la cápsula mide 1,8 m), y 3,6 m sobre la cubierta.
- Puntales de madera bajo la galería en las esquinas que no caen sobre la escalera (solo visual).

![[faro-piso2-escalera.png]]

## Piso 3: Timón (F4-02)

Se añadió en la tarea F4-02. La navegación (rumbo, viaje, qué sigue al faro, noche y red) está en [[Navegación del faro]].

![[faro-piso3-timon.png]]

- **Coste:** **30 Piedra + 20 Madera + 15 Fibra**. Todo de la Zona 1 y **sin Metal** ([[Metal solo en la Zona 2]]): se puede construir ya en la Zona 1. Es la mitad más caro que el piso 2 (unas 6 rocas con pico de madera).
- **Quién paga:** quien pulsa E en la obra del piso 3, en la galería del piso 2.
- **Qué desbloquea:** el timón (elegir hacia qué isla navega el faro) y una cubierta alta. El haz sube al nuevo tejado (**10,7 m**).
- Datos en `LighthouseFloorsConfig.asset` (piso 3 "Timón"). `FloorsBuilder` lo añade si falta y conserva el coste si ya existe.

| Pieza | Medidas | Notas |
| --- | --- | --- |
| Escalera | Helicoidal pegada a la columna del piso 2 (apotema 1,6 a 2,6), de 175° (galería, 5,1 m) a 345° (8,4 m) | Cuña maciza de piedra. Pendiente unos 34° en el borde interior + 3° de balanceo, por debajo de 45°. Barandilla por fuera en todo el tramo |
| Cubierta | Octógono de apotema 3,6, suelo a 8,4 m (0,3 m de grosor) | Hueco sobre la escalera de 222° a 345° (apotema 1,6 a 2,6): 2,1 m libres sobre la escalera donde empieza |
| Barandillas | 1 m, madera, con collider | Borde de la cubierta y borde del hueco (222°) |
| Barrera invisible | 2 m, capa Ignore Raycast | Borde de la cubierta |
| Columna y tejado | Columna de apotema 1,0 de 8,4 a 10,4 m con franja; tejado de apotema 1,3 hasta 10,7 m | `AnclaLinterna` a 10,7 m |
| Timón | Pedestal y rueda a 90°, a 2,95 m del eje; timonel de pie a 2,1 m, mirando a la rueda | `LighthouseHelm` + `HelmWheelVisual`. E toma o suelta el timón |
| Obra (punto de construcción) | En la galería a 163°, 3,55 m, junto al pie de la escalera | Hija de `Piso2_Taller`. E desde dentro (lado del eje) |
| Puntales | Bajo la cubierta a 22,5°, 67,5°, 112,5° y 157,5° | Solo visual |

- La escalera evita la mesa del Taller (135°) y la salida de la escalera del piso 2 (345°, apotema 2,6 a 3,8). Bajo la cubierta del piso 3 quedan 3 m libres sobre la galería.
- Con el piso 3, el **tejado y la franja del piso 2 se apagan** (`LighthouseFloorLevel.replaces`): estorbarían en lo alto de la escalera. La cubierta del piso 3 tapa la columna.
- Ecos: el piso 3 no cambia `LighthouseDeckLayout`. Los ecos de cubierta y los Trepadores no suben a la galería ni al piso 3.
- **Probado** sin red y en MPPM: construir con E, subir con `NavigationDebug.Climb3` (input de red real) de 5,15 a 8,45 m, tomar el timón y navegar. Ver [[Navegación del faro]].

## Red

- **Estado:** `LighthouseFloors` (`Assets/_Game/Scripts/Lighthouse/`), `NetworkBehaviour` en la raíz de `Faro_Placeholder`, dentro de su NetworkObject de escena (como `LighthouseState`). `[Networked] Floors` (1 = solo la Base). Va aparte de `LighthouseState` para que cada componente tenga una sola responsabilidad.
- **Construir (E):** `FloorBuildSite` (`IInteractable`, no es objeto de red) en la obra. El aviso muestra el coste con lo que lleva el jugador: "Construir piso 2: Taller (Piedra 12/20 · Madera 15/15 · Fibra 0/10)". La pulsación viaja en el input de red y `PlayerInteractor` llama a `InteractHost` en el host.
- **Validación en el host** (`LighthouseFloors.HostTryBuild`), en este orden: listo (`NotReady`), no es Alma (`Soul`), el piso no existe ya (`AlreadyBuilt`), existe el de debajo (`NotNext`), alcance 2,5 m + 0,75 m de margen medido en el host (`TooFar`), material (`NoMaterials`).
- **Todo o nada en el mismo tick:** copia las ranuras, quita cada ingrediente y, si algo falla, las restaura. Después `Floors = 2`.
- **Geometría:** cada piso es una raíz **apagada en la escena** (`Piso2_Taller`). Todas las instancias la encienden en cuanto `Floors` llega a su número (en `FixedUpdateNetwork` y en `Render`). La obra solo se ve mientras falta ese piso y existe el de debajo.
- **Quien entra tarde** recibe `Floors` con el resto del faro y `Spawned` enciende los pisos que ya existen, sin el aviso de "piso construido".
- **Avisos:** `OnLocalBuildResult(FloorBuildNotice)` solo al que intentó construir (RPC dirigida); `OnFloorsChanged(antes, ahora)` en todas las instancias (la HUD avisa a todos: "El faro crece: piso 2 Taller"); `OnHostFloorBuilt(piso, quién)` en el host.
- **Derrota:** repetir la noche no quita pisos (el material ya se gastó y los inventarios no se restauran). `DawnSnapshot` guarda `Floors` para el guardado (F4-13), pero `ApplyTo` no lo devuelve.
- `LighthouseFloors.CurrentFloors` (estático) da los pisos para el crafteo, la UI y los ecos.

## Haz de luz

- Con el piso 2, la linterna (`Linterna_Haz`, `LightBeam`) se mueve al `AnclaLinterna` del tejado del piso 2: de 5,1 a **8,4 m**. Su posición local es función de `Floors`, igual en todas las instancias.
- El rumbo sigue siendo determinista por tick y el daño es 2D desde el eje de la linterna: el origen en el plano no cambia (el balanceo de 3° lo mueve unos 0,15 m a esa altura) y el **alcance sigue en 40 m**. Ver [[Haz de luz]].
- **La lámpara de aceite se queda en la Base** (cara de 45° de la torre del piso 1).
- Si se ejecuta `BeamBuilder` (rehace `Linterna_Haz`), `LighthouseFloors` la vuelve a encontrar sola (primera `LightBeam` de los hijos).

## Taller

- `CraftingStationType.Workshop = 1` (no cambia `Workbench = 0`). Mesa `MesaDelTaller`: el prefab `MesaDeTrabajo` con su `CraftingStation` cambiada a Workshop, piso 2, "Mesa del Taller".
- Las recetas del Taller tienen mesa Workshop y `requiredFloor` 2. Mientras el piso no existe la mesa está apagada y no se puede usar.
- **Desbloqueo:** el piso sale del faro (`LighthouseFloors.Floors`). La zona es la mayor entre `CraftingConfig.unlockedZone` (1) y la zona del ciclo (`DayNightCycle.Zone`, 5 noches por zona) hasta que exista el paso de zona (F4). `CraftingConfig.unlockedFloor` solo se usa si no hay faro en la escena.
- **Trampas (F4-09):** irán en la mesa del Taller (mesa Workshop, piso 2, ids de receta 150–199). No se hicieron.

![[taller-mesa.png]]

## Recetas del Taller

Todas en la mesa del Taller, piso 2, **zona 2**: en la Zona 1 salen como bloqueadas ("Bloqueada: piso 2, zona 2") y el host responde `Locked`.

| Id | Resultado | Ingredientes | Categoría |
| --- | --- | --- | --- |
| 11 | Hacha de metal (110) | 4 Metal + 3 Madera + 2 Fibra | Herramienta |
| 12 | Pico de metal (111) | 4 Metal + 3 Madera + 2 Fibra | Herramienta |
| 13 | Red de metal (112) | 3 Metal + 2 Madera + 4 Fibra | Herramienta |
| 53 | Espada de faro (153) | 6 Metal + 2 Madera + 2 Fibra | Arma |

- Ids de receta de herramienta = 1 + (nivel − 1) × 10 + (tipo − 1), igual que los ids de item (100 + ...). Cristal: 21–23.
- **Cambiada: linterna (52)**, en la mesa de trabajo del piso 1: **4 Madera + 3 Fibra + 2 Aceite de Luz** (antes 3 Madera + 3 Metal). Ver [[Linterna]].
- Las crea `FloorsBuilder` (las añade a `RecipeDatabase` sin quitar las demás). Tablas completas en [[Crafteo]] e [[Items]].

### Espada de faro

`EspadaFaro_Weapon.asset`: 20 de daño, alcance 2,2 m, arco 80°, cadencia 0,65 s, clip ×1,1, empuje 2,5 m/s, hasta 3 ecos. Una Chispa Gris (30 de vida) cae en 2 golpes, como con el arpón, pero más rápido y más ancho. Visual placeholder `EspadaFaro_Visual` (cubos). Ver [[Combate]].

## Niveles de herramienta

Pendiente desde F2-07: qué mejora cada nivel además de abrir nodos. Datos en `ToolData` (`bonusPerHit`, `hitCooldownMultiplier`):

| Nivel | Abre nodos | Por golpe | Cadencia | Clip |
| --- | --- | --- | --- | --- |
| 1 Madera | `MinToolTier` 1 | lo del nodo (`AmountPerHit`) | ×1 (0,5 s) | ×1 |
| 2 Metal | `MinToolTier` ≤ 2 (naufragios de la Zona 2, F4) | +1 | ×0,8 (0,4 s) | ×1,25 |
| 3 Cristal (Zona 3, sin hacer) | `MinToolTier` ≤ 3 | +2 | ×0,65 | — |

- El extra por golpe solo suma con la herramienta adecuada para el nodo. Con la herramienta equivocada sigue siendo como a mano.
- Las herramientas **no dañan a los ecos** en ningún nivel (sigue la regla de F2-07): el daño es cosa de las armas.
- Ejemplo: un árbol (2 por golpe, 3 golpes) da 6 de madera con el hacha de madera y 9 con la de metal, y se tala un 20 % más rápido.

## Ecos y bote

- **Trepador:** trepa por el **casco** de la Base hasta 1,8 m y golpea la estructura (integridad). No usa la torre, así que el piso 2 no le afecta. Límite: no trepa a la galería ni a la torre más alta.
- **Ecos de cubierta** (`DeckRaiderBehaviour`): 7 obstáculos circulares "Escalera_*" en `LighthouseDeckLayout` (rumbos 220°–340°, a 3,2 m, radio 0,65), con `minFloor` 2: solo cuentan con el piso 2 construido. No suben a la galería: un jugador allí no es objetivo de cubierta.
- **Bruma** ([[Derrota]]): mide en horizontal (12 m), así que alcanza también a quien está en la galería.
- **Bote:** el amarre está a 90° y la escalera de 210° a 345°: no se tocan.

## Herramientas y armas iniciales

Siguen **encendidas**: `GatheringConfig.giveStarterTools = true` (hacha, pico y red de madera en las teclas 2–4) y `CombatConfig.giveStarterWeapon = true` (remo-garrote en la tecla 1). La decisión de apagarlas es del usuario (ver devlog del 2026-11-17). `ToolsBuilder` ahora solo pone como iniciales las de nivel madera. Con las dos apagadas la partida se puede empezar: madera a mano → pico (5 Madera) → piedra.

## Builders

- Orden de datos: `ItemsBuilder` → `ToolsBuilder` → **`FloorsBuilder`** → `CombatBuilder` (enlaza `EspadaFaro_Visual`).
- Tras `LighthouseBuilder` (rehace el faro): `CraftingBuilder` → `StorageBuilder` → `LighthouseStateBuilder` → `LampBuilder` → `BeamBuilder` → `DefeatBuilder` → `BoatBuilder` → **`FloorsBuilder`**.
- `FloorsBuilder` (`ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs`) es idempotente: borra y rehace `Piso2_Taller` y `Obra_Piso2`, conserva `LighthouseFloorsConfig` y los ingredientes de las recetas ya creadas. No rehace el faro.
- `CraftingBuilder` ya no borra la mesa del Taller ni quita recetas ajenas de `RecipeDatabase`.

## Depuración

`FaroALaDeriva.Lighthouse.FloorsDebug.` para `script eval`:

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Pisos, obra, linterna, origen del haz, jugador local y aviso |
| `GiveCost(playerId, veces)` / `TakeCost(playerId)` | Host | Da o quita el material del piso siguiente |
| `GoToSite(playerId, distancia)` | Host | Delante de la obra |
| `BuildAsPlayer(playerId)` | Host | Construye como si ese jugador pulsara E |
| `SetFloors(n)` | Host | Fija los pisos sin coste |
| `GoToRamp(playerId)` / `GoToTaller(playerId)` | Host | Al pie de la escalera / delante de la mesa del Taller |
| `Climb()` / `ClimbStatus()` / `StopClimb()` | Dueño | Sube la escalera con el input de red real (`DebugSetMove`) |
| `PressInteract()` | Dueño | E por el input de red |
| `SendToClones("Climb")` | Editor MPPM | `Dump`, `Last`, `PressInteract`, `Climb`, `ClimbStatus`, `StopClimb` |

Para probar las recetas de metal: `CraftingDebug.SetUnlocked(-1, 2)` (zona 2) e `InventoryDebug.Give(3, n)` (Metal).

## Pruebas (2026-11-20)

**Sin conexión** (`StartOfflineTest`, escenario MPPM `DosJugadores`):

- Partida nueva: 1 piso, obra visible, piso 2 oculto, linterna a 5,1 m. Aviso "Construir piso 2: Taller (Piedra 0/20 · Madera 0/15 · Fibra 0/10)".
- E sin material: `NoMaterials`, sin cambios. Con material a 4 m: `TooFar`, sin cambios.
- E junto a la obra con 20/15/10: `Built`. Inventario sin Piedra, Madera ni Fibra; piso 2 visible, obra oculta, linterna a 8,4 m, origen del haz a 8,4 m.
- Subida con `Climb` (input real) del pie de la escalera a la galería en 5,9 s: altura 5,15 m, sobre el faro (`plataforma=faro`), sin quedarse enganchado.
- Mesa del Taller: aviso "[E] Mesa del Taller". Hacha de metal (11) en zona 1: `Locked`. Con zona 2 (depuración) y Metal dado por depuración: hacha de metal (11) y espada de faro (53) `Crafted`, 10 de Metal gastados.
- Hacha de metal en un árbol: +3 de Madera por golpe (2 + 1).
- Haz forzado y apuntado a un Trepador desde 8,4 m: dentro del cono, 22 pulsos de daño. Un Trepador nuevo trepa por el casco y golpea la estructura igual que antes (9 golpes, 18 de integridad).

**En red** (MPPM, anfitrión + clon):

- El clon construye con E: el host valida y cobra su inventario. El clon recibe `Built` y los dos ven el piso 2, la obra oculta y la linterna a 8,4 m.
- Los dos suben a la vez con `Climb`: el clon llega a la galería en 7,5 s y el host lo ve allí (5,15 m). El host se queda a un paso del final porque el clon ocupa el último punto de la ruta de prueba.
- El clon craftea en la mesa del Taller: pico de metal (12) en zona 1 `Locked`; con zona 2 `Crafted` (mesa a 0,51 m, medido en el host).
- Haz desde arriba: el host mata a un Trepador con el haz (origen a 8,31 m); el clon ve el mismo origen (8,42 m en su instante de render) y al Trepador dentro del cono.
- **Entrada tardía:** partida nueva, el host fija 2 pisos antes de que entre el clon. El clon entra y ve el piso 2 sin recibir el evento de cambio; sube a la galería en 4,7 s.
- Sin errores en la consola de las dos instancias.

## Pendientes

- **@personajes:** modelos de la galería, escalera y columna (hoy cubos y prismas), visuales de las herramientas de metal (reutilizan los de madera) y de la espada de faro (placeholder de cubos).
- **@ui:** iconos de los items nuevos. El panel de crafteo ya muestra las recetas bloqueadas ("Bloqueada: piso 2, zona 2").
- **@mundo (F4-05):** la fuente de Metal (naufragios, ruinas) en las islas de la Zona 2 y nodos con `MinToolTier` 2.
- **@audio:** sonido de obra al construir (`OnFloorsChanged`).
- **F4:** piso 4 (añadir a `LighthouseFloorsConfig` y otro `LighthouseFloorLevel` con su obra, como el 3), paso de zona real (sustituye `DayNightCycle.Zone` en el desbloqueo). **F4-09:** trampas en la mesa del Taller. **F4-13:** cargar `Floors` con `HostSetFloors`.
- No se probó con 3–4 jugadores ni la subida con teclado real (solo con `DebugSetMove`, que va por el mismo input de red).

← [[PROGRESS]] · [[Estado del faro]] · [[Navegación del faro]] · [[Crafteo]] · [[GDD]]
