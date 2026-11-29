---
tipo: diseño
fecha: 2026-11-29
tarea: F4-03
estado: vigente
tags: [faro, navegacion, timon, mapa, ui, hud, red]
---

# Mapa del Timón

Carta de navegación del **piso 3 (Timón)** (tarea F4-03). Reglas del [[GDD]]: piso 3 Timón, "navegación entre islas y zonas con mapa", y la pantalla "mapa de navegación" de la interfaz. Usa los datos y eventos de [[Navegación del faro]] (F4-02) y el estilo de [[Interfaz]] (paneles de madera y latón, paleta de [[style]] §1.8). Las islas salen de [[Islas fijas de la Zona 1]] e [[Islas procedurales]]. Estado de la tarea en [[PROGRESS]].

![[mapa-timon.png]]

## Qué se ve

| Zona | Qué muestra |
| --- | --- |
| Cabecera | "Carta de navegación" y la zona actual ("Zona 1"). Botón X para cerrar. |
| Carta (izquierda, 712 px) | Mar oscuro con cuadrícula de 10 m y anillos de distancia cada 20 m alrededor del faro. Norte (+Z del mundo) arriba, con la rosa "N". Islas como círculos a escala (orilla más lejana), con su nombre debajo. Barra de escala abajo a la izquierda. |
| Islas | **Isla de la zona** (fija): verde oliva con borde de latón brillante. **Isla a la deriva** (procedural): pardo con borde de arena. Elegida: borde crema grueso y nombre resaltado. Destino del viaje: borde de latón de 5 px. |
| Faro | Punto crema con borde amarillo y un halo amarillo suave del tamaño de la cubierta (7 m): el único amarillo de la carta (la luz del faro). Se dibuja donde está el faro en esta instancia (pose de render). |
| Rumbo | Tramo recorrido continuo (latón), tramo que falta a trazos (crema) y un aro en el punto de anclaje. Antes de zarpar, el timonel ve una línea fina a trazos hasta el punto de anclaje estimado de la isla elegida. |
| Columna derecha | Estado del rumbo en grande ("Rumbo a Arrecife", "Anclado junto a Playa tropical", "Frenando para virar hacia…"), barra de progreso con "42 % · faltan ~12 s", quién lleva el timón, ficha de la isla elegida (nombre, tipo, "18 m · ~16 s de viaje"), botones **Zarpar (W)** y **Echar el ancla (S)**, aviso en ámbar, resultado de la última orden y la lista de islas ordenada por distancia (con etiquetas "rumbo" y "aquí"). Debajo: "Siguiente zona: aún sin carta" (la zona siguiente se verá bloqueada; el paso de zona es F4-04). |
| Pie | Atajos de teclado. |

![[mapa-timon-viaje.png]]

## Controles

| Tecla / ratón | Acción |
| --- | --- |
| E en la rueda | Toma el timón y **abre la carta** (`NavigationMapConfig.openOnTakeHelm`). E otra vez suelta el timón y la cierra. |
| M (acción nueva `Player/Map`) | Abre o cierra la carta en cualquier sitio. Sin el timón se ve **en solo lectura**: rumbo, progreso e islas, sin botones. |
| Esc (`UI/Cancel`), X | Cierra la carta. El timonel sigue al timón (las teclas siguen valiendo). |
| Clic en una isla (carta o lista) | La elige (`PlayerHelmsman.RequestSelect`). |
| Doble clic en una isla | La elige y zarpa (`RequestSetCourse`). |
| Zarpar (W) | Zarpa hacia la isla elegida. Navegando hacia otra: "Cambiar rumbo" (el faro frena y vira). |
| Echar el ancla (S) | `RequestHalt`. Solo activo navegando. |
| A/D, W o Espacio, S | Siguen como en F4-02 (input de red): la carta lo refleja. |

Con la carta abierta el cursor queda libre (`UiCursor`): la cámara no gira y los clics no golpean. Tab abre el inventario (cierra la carta). El Alma no abre la carta y, al caer, se cierra.

**Mando (pendiente):** los botones no tienen foco todavía, como el resto de ventanas. Las islas y las filas de la lista son elementos propios, así que el foco del mando se podrá añadir encima sin rehacer la ventana. Falta enlazar `Player/Map` a un botón del mando.

## Avisos

- **Solo al timonel** (respuesta del host, `OnLocalNotice`). Con la carta abierta van a la línea de resultado de la carta (la pila de avisos queda detrás de la ventana); con la carta cerrada, a la pila de avisos (salvo `CourseSet`, `Queued` y `Halted`, que ya cuenta el aviso para todos): "Rumbo fijado: Arrecife", "El faro frena y después vira hacia…", "Ancla echada", "Ya estás junto a…", "No hay paso libre hasta Peñón Gris: hay islas en medio" (`Blocked`), "De noche no se navega: espera al amanecer" (`NotDaytime`), "Otro guardafaro lleva el timón" (`HelmBusy`), "El faro ya está parado" (`NotMoving`).
- **Para todos** (`OnCourseChanged`, con la carta cerrada; con la carta abierta lo dice su estado): "El faro zarpa hacia Arrecife", "El faro ancla junto a Arrecife", "El faro echa el ancla", "Cae la tarde: el faro echa el ancla" (al empezar el atardecer).
- **En la carta**, sin esperar al host: el botón Zarpar se apaga y sale "De noche no se navega: el faro espera al amanecer" en el Atardecer y la Noche. Sin piso 3: "Construye el piso 3 (Timón) para navegar". Sin timón: "Solo quien lleva el timón elige el rumbo". `Blocked` no se puede saber antes: lo decide el host al planear el camino.
- **Tira de viaje** (arriba al centro, todos, mientras el faro navega y la carta está cerrada): "Rumbo a Arrecife · ~12 s", la tecla M y una barra de progreso. Al echar el ancla: "El faro echa el ancla…" en ámbar. Va dentro de `topCenter`, a 72 px del borde para no tapar las lecturas provisionales del reloj y del faro (OnGUI de depuración); el indicador del faro (F6-01) puede ir encima en el mismo contenedor y subirla.

![[mapa-timon-tira.png]]

## Red

- La UI es local y **no cambia estado de red**. Las órdenes van por `PlayerHelmsman`: `RequestSelect(índice)`, `RequestSetCourse(índice)` y `RequestHalt()`. En un cliente son una RPC `InputAuthority → StateAuthority`; en el host se aplican directamente. El host comprueba que el jugador sigue llevando el timón (`AtHelm` y `Helmsman`) y aplica la orden con las mismas reglas que las teclas (`HostSelectIndex`, `HostSetCourse`, `HostHalt`). Si no, la ignora.
- `LighthouseNavigation.HostSelectIndex(índice)` es nuevo (F4-03): elige una isla concreta (las teclas A/D siguen con `HostSelect(paso)`).
- La isla pedida se ve elegida al instante y, si el host no la confirma en `HudConfig.pendingTimeout` (1,2 s), vuelve a la del estado de red.
- Los demás jugadores ven lo mismo (rumbo, progreso, isla elegida por el timonel, quién lleva el timón) leyendo el estado `[Networked]` de `LighthouseNavigation`. La columna de luz (`CourseMarker`) sigue igual.

## Archivos

| Qué | Dónde |
| --- | --- |
| Maquetación | `Assets/_Game/UI/Hud.uxml` (`mapWindow`, `topCenter/voyageStrip`) y `Assets/_Game/UI/NavigationMap.uss` |
| Scripts | `Assets/_Game/Scripts/UI/Navigation/`: `NavigationMapWindow` (ventana), `NavigationChart` (carta, Painter2D), `HudVoyageStrip` (tira), `NavigationMessages` (textos de avisos), `NavigationMapConfig` (datos), `NavigationMapDebug` (pruebas). `GameHud` añade la ventana `Map` |
| Red (cambio mínimo en @red) | `PlayerHelmsman` (`Request*` + RPC), `LighthouseNavigation.HostSelectIndex` |
| Datos | `Assets/_Game/Data/UI/NavigationMapConfig.asset` (escala, colores pintados, comportamiento), enlazado desde `HudConfig.navigationMap` |
| Textos | `UiTexts`, cabeceras "Mapa del timón (F4-03)" y "Avisos: navegación (F4-03)" |
| Tecla M | Acción `Player/Map` en `Assets/InputSystem_Actions.inputactions` |
| Constructor | `ArtSource/UI/NavigationMapBuilder.cs` (idempotente; no toca escenas) |

```
unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/UI/NavigationMapBuilder.cs" --entry "NavigationMapBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120
```

## Escala

La carta se ajusta sola para que quepan el faro, todas las islas y el viaje en curso, con 10 m de margen y un medio lado mínimo de 45 m (`NavigationMapConfig`). Con las islas de la Zona 1 (orillas a 15–35 m del faro) la carta cubre unos 110–130 m de lado. `visibleRange` (0 = todas) permite más adelante mostrar solo las islas cercanas cuando haya más.

La ventana mide unos 1.300 × 830 px de referencia (1920×1080). `PanelSettings_Hud` escala con la pantalla, así que en 1280×720 y 2560×1440 se ve igual de proporcionada.

## Depuración

`FaroALaDeriva.UI.NavigationMapDebug.`: `State()`, `Toggle()` (M), `Islands()`, `Select(i)`, `SailTo(i)` (doble clic), `Sail()`, `Halt()`. En los clones: `HudDebug.SendToClones("MapState" | "MapToggle" | "MapSelect", i | "MapSail" | "MapHalt")`.

## Pruebas (2026-11-29)

Escenario MPPM `DosJugadores` con `PlayModeScenarioManager.Start()`. Sesión 1: sin conexión (`StartOfflineTest`) y después, en la misma sesión de Play, `LeaveGame` + `CreateGame` con el clon unido solo. Sesión 2 (tras recompilar los retoques visuales): solo sin conexión, para las capturas. Piso 3 con `FloorsDebug.SetFloors(3)` y el jugador al timón con `NavigationDebug.GoToHelm` + E por el input de red real (`PressInteract`). Las órdenes del mapa, con `NavigationMapDebug` (los mismos métodos que el clic y los botones).

**Sin conexión:**

- E en la rueda: toma el timón y la carta se abre sola, con el cursor libre. 8 islas (2 fijas y 6 procedurales) en la carta y en la lista, medio lado 65 m.
- Clic en una isla: la elige (el host la confirma). La línea de anclaje estimada sale del faro. Zarpar: `CourseSet`, estado "Rumbo a Peñón Gris", barra de progreso y ETA que bajan, botón Zarpar apagado y Echar el ancla encendido.
- Doble clic en otra isla navegando: `Queued`, estado "Frenando para virar hacia Isla de los Cocos". Al pararse sale hacia la nueva isla.
- Echar el ancla: `Halted`, "Ancla echada en mar abierto" y el aviso "El faro echa el ancla".
- Atardecer: Zarpar se apaga, aviso "De noche no se navega: el faro espera al amanecer". Una orden por doble clic responde `NotDaytime`.
- Carta cerrada navegando: tira de viaje "Rumbo a Arrecife · ~23 s" con barra. M (`ToggleMap`) abre y cierra.
- E con la carta abierta: suelta el timón y la carta se cierra.

**En red (anfitrión + clon):**

- El clon toma el timón con E y su carta se abre sola (6 islas, otra semilla). El anfitrión abre la carta con M **en solo lectura**: sin botones, aviso "Solo quien lleva el timón elige el rumbo" y su clic responde "rechazado".
- El clon elige Arrecife en su carta (RPC al host): el anfitrión ve "Arrecife" elegida al instante. El clon pulsa Zarpar: le llega `CourseSet` y los dos ven "Rumbo a Arrecife" con el mismo progreso.
- Con la carta del anfitrión cerrada, cuando el clon zarpa hacia Cayo Sereno: el anfitrión ve el aviso "El faro zarpa hacia Cayo Sereno" y la tira de viaje.
- Echar el ancla desde el clon con el faro ya anclado: `NotMoving`, "El faro ya está parado" en la carta del clon.
- Consola del anfitrión: 0 errores. En el clon solo los `FileNotFoundException` de `Library/VP/.../Packages/manifest.json` al arrancar MPPM (de antes, no del mapa).

**No probado:**

- `Blocked` desde la carta (con estas semillas ningún destino salió bloqueado). El texto y la ruta del aviso son los mismos que `NotDaytime`.
- Teclas M y Esc pulsadas de verdad: se probó `ToggleMap()` (lo que hace M) y el cierre al soltar el timón; Esc usa el mismo `CloseWindows` que el inventario.
- Clic real con el ratón sobre la carta: se llamó a los mismos métodos que los callbacks de `ClickEvent`.
- 1280×720 y 2560×1440: no se cambió la resolución del Game. `PanelSettings_Hud` escala con la pantalla (referencia 1920×1080), así que en 16:9 la ventana ocupa la misma proporción (unos 1.300 × 830 px de referencia).
- Entrada tardía con la carta abierta.
