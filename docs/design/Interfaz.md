---
tipo: diseño
fecha: 2026-11-17
tarea: F2-10
estado: vigente
tags: [faro, ui, hud, inventario, crafteo, cofre]
---

# Interfaz

HUD provisional y ventanas de inventario + crafteo y del cofre (tarea F2-10). Reglas del [[GDD]] ("UI/UX, arte y audio" → Interfaz): vida y estamina abajo a la izquierda, barra rápida abajo al centro e inventario y crafteo en una sola ventana. Paneles de madera y latón, tipografía clara e iconos grandes. Paleta de interfaz de [[style]] §1.8. Datos de [[Inventario]], [[Crafteo]], [[Cofre compartido]] y [[Combate]]. Estado de la tarea en [[PROGRESS]].

![[hud.png]]

## Tecnología

- **UI Toolkit** (UXML + USS), no uGUI. Los bordes, los colores planos y los remaches de latón salen de la hoja de estilos, sin sprites ni assets externos. El arrastrar y soltar usa los eventos de puntero de UI Toolkit. Es la herramienta de la guía del agente de UI para menús y ventanas. El menú provisional de Bootstrap sigue en uGUI y convive sin problema.
- Escala: `PanelSettings_Hud` escala con la pantalla (referencia **1920×1080**, mezcla ancho/alto 0,5). En 1280×720 todo se ve en la misma proporción, a 2/3 del tamaño. El texto más pequeño (pistas) mide 16 px de referencia, unos 11 px en 720p.
- Fuente: la del tema por defecto de Unity (`HudTheme.tss` importa `unity-theme://default`). No se descargó ninguna fuente.
- **Dónde vive:** objeto `GameHud` en `Bootstrap.unity`, hijo de `NetworkLauncher`. Ese objeto no se destruye al cambiar de escena (`DontDestroyOnLoad`), así que la HUD sobrevive a la carga de `Mar` y solo hay una por instancia del juego. Se engancha sola al jugador local (`PlayerInventory.Local`) y se oculta sin él (menú). No se duplica al reaparecer: el jugador no se despawnea al ser Alma. No toca el prefab `Player`.
- **Solo lee y escucha:** estado `[Networked]` y eventos visuales. Las acciones van por las APIs de petición de cada sistema (`RequestMove`, `RequestSplit`, `RequestSelectSlot`, `RequestCraft`, `RequestDeposit`, `RequestWithdraw`, `RequestDepositResources`), que el host valida. Abrir y cerrar ventanas es local.

## Archivos

| Qué | Dónde |
| --- | --- |
| Maquetación y estilo | `Assets/_Game/UI/Hud.uxml`, `Hud.uss`, `HudTheme.tss`, `PanelSettings_Hud.asset` |
| Scripts | `Assets/_Game/Scripts/UI/` (`GameHud`, `HudVitals`, `HudHotbar`, `HudPrompt`, `HudNotices`, `HudMessages`, `InventoryWindow`, `CraftingPanel`, `ChestWindow`, `InventorySlotGrid`, `ItemSlotElement`, `SlotPointerManipulator`, `ItemTooltip`, `HudLayout`, `HudDebug`) |
| Textos (todos, en español) | `Assets/_Game/Data/UI/UiTexts.asset` |
| Tiempos y comportamiento | `Assets/_Game/Data/UI/HudConfig.asset` |
| Constructor | `ArtSource/UI/HudBuilder.cs` (idempotente) |

Constructor:

```
unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/UI/HudBuilder.cs" --entry "HudBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
```

Crea los assets de texto y config si faltan (si existen, los conserva), el `PanelSettings` y el objeto `GameHud` en Bootstrap. **También apaga los flags de depuración** de la tabla de más abajo.

## Disposición de la HUD

| Zona | Qué muestra |
| --- | --- |
| Abajo a la izquierda | Panel de madera con **Vida** (rojo `#D2483A`) y **Estamina** (verde azulado `#4FB3A2`) con el valor "62 / 100" dentro de la barra. Al recibir daño, la barra destella y deja una franja clara que baja poco a poco hasta la vida actual. |
| Abajo al centro | **Barra rápida** de 6 ranuras grandes (88 px). En cada una: número de tecla arriba a la izquierda, color del item con su nombre corto y cantidad abajo a la derecha. La ranura seleccionada lleva borde de latón brillante. Al cambiar de ranura aparece encima el nombre del item durante 1,8 s. |
| Encima de la barra | **Aviso de interacción**: tecla `E` en una tecla de latón + "Mesa de trabajo" o "Cofre compartido". Con una ventana abierta no se dibuja. |
| Abajo a la derecha | **Avisos breves** que se apilan hacia arriba (máx. 5) y se desvanecen a los 2,6 s. Borde verde si es bueno y rojizo si es malo. Si llega el mismo aviso seguido, solo se renueva. |
| Centro, a un 28 % de la altura | **Alma:** "Reapareces en N s". Las barras se atenúan y aparece "Alma" bajo ellas. |
| Sobre Vela, o fijo a la izquierda | **Bocadillo de Vela** (F3-15): tutorial de la primera partida y, más adelante, sus avisos de zona y humores. Ver [[Tutorial de Vela]]. |

**Avisos:**

- Recolección: "+2 Madera", "+1 Madera (no caben 1)", "Necesitas Pico de madera", "Inventario lleno".
- Combate: "-12 a un eco", "-24 a 2 ecos · abatido · luz ×2". Los golpes al aire no avisan; se apagan con `HudConfig.showCombatNotices`.
- Crafteo: "+1 Hacha de madera", "Faltan ingredientes para…", "Inventario lleno: no cabe…", "Acércate a la mesa de trabajo"…
- Cofre: "28 Madera al cofre", "+40 Metal del cofre", "62 recursos guardados", "(no cabía todo)", "El cofre está lleno", "Estás demasiado lejos del cofre"…
- Lámpara de aceite (F2-14, solo al que carga): "+20 combustible (4 Aceite de Luz)", "No tienes Aceite de Luz", "El depósito está lleno", "Estás demasiado lejos de la lámpara", "Un Alma no puede cargar la lámpara". Textos en `UiTexts`, cabecera "Avisos: lámpara de aceite (F2-14)". El aviso `[E]` de la lámpara cambia con el aceite que llevas ("Cargar Aceite de Luz (6)"): `HudPrompt.Tick` lo refresca cada frame si cambia el texto. Ver [[Estado del faro]].

**Iconos:** no hay iconos de items todavía. Cada ranura pinta `ItemData.PlaceholderColor` con la primera palabra del nombre ("Hacha", "Remo", "Aceite"). El texto sale claro u oscuro según el color de fondo. Si un `ItemData` tiene `Icon`, la ranura dibuja el icono y no el color.

## Controles

| Tecla | Acción |
| --- | --- |
| Tab o I (mando: Select) | Abre o cierra la ventana de inventario + crafteo. Con cualquier ventana abierta, la cierra. Acción nueva `Player/Inventory` en `InputSystem_Actions` |
| E | Junto a la mesa: abre la misma ventana con el crafteo activo. Junto al cofre: abre la ventana del cofre. Otra vez E: cierra |
| Escape (acción `UI/Cancel`) | Cierra la ventana abierta (y la mesa o el cofre) |
| M (acción `Player/Map`) | Abre o cierra la carta de navegación (F4-03, ver [[Mapa del Timón]]). Al tomar el timón se abre sola |
| 1–6 y rueda | Eligen ranura de la barra rápida (input de red, como antes) |
| Ratón (ventanas) | Arrastrar, clic, clic derecho y pasar por encima (ficha del item) |

Con una ventana abierta el cursor queda libre (`UiCursor`), la cámara no gira y los clics no golpean. Al cerrarla, el cursor se vuelve a bloquear. El jugador sigue pudiendo moverse con WASD, como con los paneles de depuración. El Alma no abre ventanas, y al caer como Alma se cierra la que esté abierta.

## Ventana de inventario + crafteo

![[ventana-inventario.png]]

- **Izquierda:** mochila (8×2, ranuras 6–21) y, separada por una línea, la barra rápida (ranuras 0–5, con su número).
  - **Arrastrar** una ranura a otra pide `RequestMove`: mueve, junta pilas del mismo item o intercambia.
  - **Clic derecho** pide `RequestSplit` (parte la pila por la mitad; hace falta 2 o más).
  - **Clic en la barra rápida** la selecciona.
  - Pasar el ratón por encima muestra la ficha: nombre, categoría, cantidad/pila y descripción.
- **Pendiente:** mover y partir no se predicen. Las ranuras afectadas se ven atenuadas hasta que llega el estado del host (o 1,2 s si el host lo rechaza sin cambios).
- **Derecha, crafteo:** se ve siempre.
  - Sin mesa: lista todas las recetas para consultar costes y dice "Acércate a una mesa de trabajo y pulsa E para craftear".
  - Con la mesa abierta (E): "Mesa de trabajo · piso 1" en verde y solo sus recetas.
  - Cada receta muestra el resultado, los ingredientes "Madera 18/4" (verde si tienes, rojo si falta) y el botón **Craftear**.
  - El botón solo se activa con la mesa abierta, la receta desbloqueada y todos los ingredientes. Tras pulsarlo queda inactivo hasta que llega la respuesta (evita dobles clics).
  - Debajo se ve el resultado del host ("+1 Red de pesca") durante 4 s.
- Si la ventana la abrió la mesa, se cierra cuando se cierra la mesa: al pulsar E, al alejarse o al caer como Alma. Si se abrió con Tab y luego se usó la mesa, también.

## Ventana del cofre

![[ventana-cofre.png]]

- **Arriba:** las 24 ranuras del cofre (8×3), con "Cofre (9/24)" y cuántos jugadores lo están usando. **Abajo:** la mochila y la barra rápida del jugador.
- **Clic** en el cofre saca la pila (`RequestWithdraw`). **Clic** en el inventario la deposita (`RequestDeposit`). **Clic derecho**: la mitad.
- **Arrastrar** del inventario al cofre deposita y del cofre al inventario saca. El destino exacto lo elige el host: primero apila y después usa la primera ranura vacía. Dentro del inventario, arrastrar mueve (`RequestMove`). **Dentro del cofre no se reordena**: no existe esa petición (ver [[Cofre compartido]]).
- Botón **Guardar recursos** (`RequestDepositResources`).
- El contenido se actualiza en vivo con `SharedChest.OnChestChanged`: lo que mete otro jugador aparece al momento.
- Se cierra con E, Escape o el botón X. También al alejarse o al caer como Alma (los eventos de `PlayerStorage` ya lo hacen).

## Paneles de depuración apagados

La HUD los sustituye. Los componentes siguen en el prefab (y siguen ejecutando las órdenes MPPM de sus `…Debug`); solo se apagó su dibujo. Para volver a verlos, poner el flag a `true` en el Inspector. **Ojo:** `HudBuilder` los vuelve a apagar cada vez que se ejecuta.

| Asset | Flag | Qué dibujaba |
| --- | --- | --- |
| `Data/Inventory/InventoryConfig` | `showDebugView` | Las 22 ranuras OnGUI arriba a la derecha (F7) |
| `Data/Gathering/GatheringConfig` | `showDebugNotice` | "+1 Madera" OnGUI |
| `Data/Combat/CombatConfig` | `showDebugNotice` | "-24 2 ecos" OnGUI |
| `Data/Crafting/CraftingConfig` | `showDebugPanel` | Panel OnGUI de la mesa |
| `Data/Interaction/InteractionConfig` | `showDebugPrompt` | "[E] Mesa de trabajo" OnGUI |
| `Data/Storage/StorageConfig` | `showDebugPanel` | Panel OnGUI del cofre |
| `Data/Player/PlayerConfig` | `showRespawnCountdown` | "Reapareces en N s" OnGUI |
| `Data/Player/PlayerConfig` | `editorShowHealthBar`, `editorShowStaminaBar` | Barras `[debug]` de `PlayerDebugLog` |

La tecla de daño de depuración (`PlayerConfig.editorDebugDamageKey`) sigue activa.

## Otros cambios

- `MainMenuView`: en partida se oculta el texto de estado del menú ("Partida creada. Código: …"), que tapaba la barra rápida. "Sala: …" y "Salir" siguen arriba a la izquierda hasta que exista el menú de pausa.
- `InputSystem_Actions.inputactions`: acción nueva `Player/Inventory` (Tab, I, Select del mando). No se tocó ninguna acción existente.
- F2-11: `GameHud` muestra avisos de cambio de fase y "La noche llega en 30 s" (textos en `UiTexts`); el reloj provisional es OnGUI. Ver [[Ciclo día y noche]].

## Depuración

`FaroALaDeriva.UI.HudDebug`, para `script eval`:

| Comando | Qué hace |
| --- | --- |
| `State()` | Lo que muestra la HUD: jugador, ventana, barras, barra rápida, aviso, avisos y cofre en la ventana |
| `Toggle()` / `Close()` | Como Tab / Escape |
| `Drop(desde, hasta)` / `Click(ranura, botón)` / `ClickChest(ranura, botón)` | Lo mismo que el ratón en la ventana abierta |
| `Craft(idReceta)` / `DepositResources()` | Los botones |
| `SendToClones("State")` | Lo ejecuta cada clon de MPPM (también `Toggle`, `Close`, `Drop`, `Click`, `ClickChest`, `Craft`, `DepositResources`) |
| `ReloadSceneInClones()` | Fuera de Play: cada clon vuelve a abrir Bootstrap (ver abajo) |

**MPPM:** los clones no recargan la escena que tienen abierta cuando cambia en disco. Después de ejecutar `HudBuilder` (o cualquier builder que toque Bootstrap), el clon seguía entrando en Play con la Bootstrap vieja, sin HUD. Antes de probar con clones, fuera de Play, hay que ejecutar `HudDebug.ReloadSceneInClones()`.

## Pruebas (2026-11-17)

**Sin conexión** (`StartOfflineTest`):

- La HUD se engancha al jugador local en 1920×1080.
- Daño de depuración: la vida pasa a 65/100 y la barra baja. Nadando, la estamina baja (89/100).
- Teclas reales por el Input System: 4 elige la ranura 4. Tab e I abren el inventario con el cursor libre y Escape lo cierra con el cursor bloqueado.
- Con eventos de puntero reales de UI Toolkit: arrastrar mueve, junta (10 + 25 = 35 Fibra) e intercambia; el clic derecho parte (50 → 25 + 25); el clic en "Craftear" craftea el pico; arrastrar entre cofre e inventario saca y deposita; "Guardar recursos" mueve 62 recursos. Al arrastrar se ven la copia de la ranura y el resaltado del destino.
- Mesa: aviso "[E] Mesa de trabajo"; E abre la ventana con el crafteo activo (los 5 botones activos); craftear el hacha da "+1 Hacha de madera" en el aviso y en la ventana; E la cierra.
- Avisos de recolección ("+2 Piedra", "Necesitas Pico de madera") y de combate ("-12 a un eco").
- Cofre: aviso "[E] Cofre compartido". Clic deposita ("28 Madera al cofre"), clic derecho la mitad, clic en el cofre saca.
- Muerte: barras atenuadas, "Alma", "Reapareces en 14 s", la ventana se cierra y Tab no abre nada. Reaparece con 100/100.
- Ventanas a 1280×720: se ven enteras, con la misma proporción.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon):

- Cada instancia muestra solo su HUD: el anfitrión, `[Player:1]`; el clon, `[Player:2]`.
- El anfitrión da items y daña al jugador 2: el clon ve su barra rápida (Madera 30, Piedra 9) y su vida (77/100). La HUD del anfitrión no cambia.
- El clon abre el cofre (cursor libre, ventana del cofre con su contenido). Saca 40 Metal y deposita 9 Piedra desde su ventana; el host lo confirma en el cofre y en el inventario del jugador 2.
- Con el anfitrión mirando el cofre a la vez ("2 usándolo"), el "Guardar recursos" del clon aparece al momento en la ventana del anfitrión.
- El clon abre el inventario y arrastra la ranura 4 a la 10: el host lo ve movido.
- Clon como Alma: "Reapareces en 13 s".

**No probado:** una build (UI Toolkit y el tema por defecto se incluyen en el build, pero no se compiló ninguna) y el mando (solo está la tecla Select).

## Notas para tareas siguientes

- **F3-15 (hecho):** tutorial de [[Vela]] con bocadillo en la HUD (`velaBubble`), teclas F (seguir) y F1 (saltar), y gancho `GameHud.Instance.Vela.Say(...)` para zonas y humores. Todo en [[Tutorial de Vela]].

- **F2-11 / F2-13 (indicador del faro, arriba al centro):** añadir un bloque en `Hud.uxml` dentro de `hudRoot`, con su clase en `Hud.uss`. Las variables `--…` de la paleta ya están en `.hud-root`; el combustible usa `#FFD34D` (banda reservada, solo combustible y alertas del faro) y la integridad `#C9D6DC`. Los textos van en `UiTexts` y una clase `HudLighthouse` sigue el patrón de `HudVitals` (se suscribe en `Bind`, se suelta en `Unbind`). Para "Combustible bajo" basta `GameHud.Notices.Push(texto, NoticeKind.Bad)`; las alertas del faro pueden necesitar su propio estilo amarillo.
- **F2-13 (hecho):** combustible, integridad, eventos y avisos mínimos ("Combustible bajo", "El faro se ha apagado", "El faro vuelve a brillar", "El faro se derrumba") en [[Estado del faro]]. El indicador con barras sigue siendo F6-01.
- **@personajes (iconos):** basta asignar `ItemData.Icon` (Sprite cuadrado, fondo transparente, legible a 64 px). La ranura lo usa sola y deja el color de relleno para los items sin icono.
- **@audio:** eventos para sonidos de UI. `GameHud` sabe cuándo se abre o cierra una ventana (`SetMode`). Los resultados ya llegan por `OnCraftResult`, `OnStorageResult`, `OnGatherResult` y `OnAttackResult`. Al soltar una ranura se llama `ISlotHost.OnSlotDrop`. Si hace falta, añadir un evento local `GameHud.OnWindowChanged`.
- **Mando:** las ranuras ya separan la acción (`ISlotHost`) del ratón. Un modo "elegir ranura con foco + botón" puede llamar a los mismos métodos. Los botones tienen `focusable = false` para que Espacio (saltar) no los pulse; con mando habrá que activar el foco y la navegación.
