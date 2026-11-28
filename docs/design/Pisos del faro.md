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

`EspadaFaro_Weapon.asset`: 20 de daño, alcance 2,2 m, arco 80°, cadencia 0,65 s, clip ×1,1, empuje 2,5 m/s, hasta 3 ecos. Una Chispa Gris (30 de vida) cae en 2 golpes, como con el arpón, pero más rápido y más ancho. Visual `EspadaFaro_Visual`: alfanje realista de hierro forjado con guarda y pomo de latón (2026-11-27, [[Combate#Modelos realistas en la mano]]). Ver [[Combate]].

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

## Faro realista (paso 3)

Paso 3 de [[Entorno realista con texturas]] (2026-11-27): el faro y sus pisos pasan a realista con texturas PBR, modelados en Blender por script. **Solo cambia el visual**: los colliders, puntos, componentes de red, nombres, capas, escalas y GUID de `Faro_Placeholder` son los de esta nota. Las medidas de las tablas de arriba siguen valiendo.

![[faro-realista-dia.png]]

**Cómo está montado.** Cada pieza low-poly sigue en su sitio con su collider, pero con el `MeshRenderer` apagado. Encima va un hijo `Real_*` con la malla realista (LOD0 + hijo `LOD1` + `LODGroup`). Así los pisos se encienden y apagan igual que antes (`LighthouseFloors`):

| Hijo | Dónde | Qué es |
| --- | --- | --- |
| `Real_Base` | `Piso1_Base` | Casco de sillería con cordón, cubierta de tablones con brocal de piedra, barandilla de hierro (con el hueco de la rampa), rampa de tablones con listones, torre del piso 1: zócalo de sillería, fuste encalado, puerta con marco de piedra y hojas abiertas hacia dentro, 4 ventanas con contraventanas (caras 0°, 90°, 135° y 225°; ninguna detrás de la escalera ni de la lámpara), franja pintada, ménsulas, losa de piedra, techo de madera por dentro y un bolardo junto al amarre |
| `Real_Obra` | `Obra_Piso2/Visual` y `Obra_Piso3/Visual` | Sin construir: sillares, tablones, cubeta de mortero y un andamio detrás. Desaparece al construir, como antes |
| `Real_Piso2` | `Piso2_Taller` | Escalera de peldaños de sillería, galería de tablones con viguetas, barandillas de hierro (borde, hueco y salida), puntales de madera y columna encalada con aspilleras |
| `Real_Remate` | `Piso2_Taller/Torre_Piso2/Tejado` | Franja y tejado del piso 2: se apagan con el piso 3 (`replaces`) |
| `Real_Piso3` | `Piso3_Timon` | Escalera, cubierta de tablones con el hueco, barandillas, puntales, columna, franja y tejado |
| `Real_Linterna` | `Linterna_Haz/Visual` | Sube con la linterna (5,1 / 8,4 / 10,7 m): plataforma con barandilla baja, sala de cristales con montantes, cúpula pintada, ventilador y pararrayos. La lente, el cono y el foco del haz no se tocan |
| `Real_Pedestal`, `Real_Rueda` | `Timon`, `Timon/Rueda` | Bitácora de madera sobre basa de piedra y rueda de 8 radios con cabillas (gira con `HelmWheelVisual`) |

![[faro-realista-pisos.png]]

- **Escaleras:** peldaños de unos 20 cm. La huella de cada peldaño está a la altura de la rampa del collider en su centro: el pie queda como mucho 10 cm por encima o por debajo. Subir con `FloorsDebug.Climb` y `NavigationDebug.Climb3` funciona igual (5,16 m en 4,8 s; 8,45 m en 3,1 s).
- **Lectura:** el amarillo sigue siendo solo de la luz. Ninguna textura de color del faro entra en la banda reservada (`FaroRealistaVerify` y `EntornoRealistaVerify` lo comprueban, también la pintura teñida). El encalado es blanco roto, no blanco puro. El cristal de la linterna no refleja el cielo: de noche, con el faro apagado, no brilla.
- **Presupuesto** ([[style]] §2.1): piso 1 2.764 / 702 tris, piso 2 1.684 / 655 + remate 239 / 79, piso 3 1.905 / 806, linterna 1.490 / 708, timón 868 / 326, obra 220 / 96. Texturas nuevas de 1024 (unos 7 MB en disco; las mallas, 0,6 MB): `T_FaroSilleria_*`, `T_FaroEncalado_*` y `T_FaroHierro_*`.
- **Sin cambiar:** la lámpara de aceite, la mesa de trabajo, la mesa del Taller, el cofre y el bote siguen siendo los placeholders de sus builders.

![[faro-realista-detalle.png]]

### En partida: día, obra, noche, ecos y timón

![[faro-realista-juego-dia.png]]

![[faro-realista-obra-piso3.png]]

![[faro-realista-noche.png]]

![[faro-realista-noche-apagado.png]]

![[faro-realista-trepador.png]]

![[faro-realista-chispas.png]]

![[faro-realista-timon.png]]

### Regenerarlo

1. Blender (desde la raíz del repositorio): `blender.exe --background --factory-startup --python ArtSource/Blender/Entorno/build_entorno.py -- --step=farotex` (texturas) y `--step=faro` (mallas; `--only=Faro_Base` para una). Módulos: `ent_faro_tex`, `ent_faro` (medidas y materiales), `ent_faro_geo`, `ent_faro_torre`, `ent_faro_pisos`, `ent_faro_piezas`.
2. Unity: `ArtSource/Environment/Realista/FaroRealistaSetup.cs` (importa, crea los materiales y pone los `Real_*` en `Mar.unity`) y después `FaroRealistaVerify.cs` (`Verify` y `Capture`).
3. **Si se vuelve a ejecutar `LighthouseBuilder`, `FloorsBuilder` o `BeamBuilder`** (rehacen piezas con los renderers encendidos), hay que volver a ejecutar `FaroRealistaSetup` al final de la cadena de builders.
4. El exportador FBX de `ent_models` deja la malla girada 180° en Y respecto a `W()`: `ent_faro.build` lo compensa. Las rocas y los árboles no lo notaban.

### Pruebas (2026-11-27, sin red)

- `Verify`: 38 colliders de caja y 18 de malla, iguales que antes y ninguno en un `Real_*`; 16 puntos en su sitio; 102 renderers low-poly apagados; materiales estables al validarlos con URP; sin amarillo.
- Partida sin conexión (`StartOfflineTest`): día y noche con el faro encendido y apagado; pisos 2 y 3 construidos con `FloorsDebug` (`GiveCost`, `GoToSite`, `BuildAsPlayer`) y subidos; timón tomado con E y faro navegando hasta la Isla de los Cocos (el bote, atado, lo sigue); haz girando desde 10,7 m; un Trepador trepa el casco a 1,8 m y golpea la estructura; tres Chispas en la cubierta (1,20 m). Sin errores ni avisos en la consola.
- **No probado:** en red (MPPM, host + clon) ni con 3–4 jugadores. Como solo cambian mallas y materiales (sin red), no debería haber diferencias.

## Pendientes

- **@personajes:** visuales propios de las herramientas de metal (hoy reutilizan los realistas de madera: el hacha de metal se ve con cabeza de piedra). La espada de faro ya es realista ([[Combate#Modelos realistas en la mano]]). La galería, la escalera y la columna ya son realistas (ver "Faro realista").
- **@ui:** iconos de los items nuevos. El panel de crafteo ya muestra las recetas bloqueadas ("Bloqueada: piso 2, zona 2").
- **@mundo (F4-05):** la fuente de Metal (naufragios, ruinas) en las islas de la Zona 2 y nodos con `MinToolTier` 2.
- **@audio:** sonido de obra al construir (`OnFloorsChanged`).
- **F4:** piso 4 (añadir a `LighthouseFloorsConfig` y otro `LighthouseFloorLevel` con su obra, como el 3), paso de zona real (sustituye `DayNightCycle.Zone` en el desbloqueo). **F4-09:** trampas en la mesa del Taller. **F4-13:** cargar `Floors` con `HostSetFloors`.
- No se probó con 3–4 jugadores ni la subida con teclado real (solo con `DebugSetMove`, que va por el mismo input de red).

← [[PROGRESS]] · [[Estado del faro]] · [[Navegación del faro]] · [[Crafteo]] · [[GDD]]
