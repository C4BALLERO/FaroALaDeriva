---
tipo: checklist
tags: [faro, progreso]
---

# PROGRESS — Faro a la Deriva

> Checklist maestra del proyecto. La editan el orquestador (Claude Code) y tú desde Obsidian (por ejemplo, para marcar las tareas `@humano` que terminaste).
> Fuente de diseño: [[GDD]]. Índice: [[00 Inicio]]. Entrega: **10 de diciembre de 2026**.
> Cada tarea lleva la etiqueta del agente que la hace (ver tabla en `CLAUDE.md`).

## Estado actual

- **Fase actual:** F0 — Preparación
- **Tarea actual:** esperando al usuario (siguiente: F3-10 bote de remos, `red-gameplay`); F2-15 (`qa`) espera a que el usuario pida qa (ver [[Aceite de Luz de las Chispas]]) (ver [[Adelantar combate y animación de nado]]) · qa pendiente de F1-08, F4-01, F2-01, F3-02, F3-03, F3-04, F2-02, F2-03, F2-04, F2-05, F2-06, F2-07, F2-08, F2-09, F2-10, F2-11, F2-12, F2-13, F2-14, F3-01, F3-05, F3-06, F3-07, F3-08, F3-09 y la animación de nadar y golpe (ver [[Adelantar islas y enemigos]]) · F1-09 cuando el usuario pida qa · F0-07 pendiente del usuario
- **Última sesión:** 2026-11-19 — F3-09 derrota (qa pendiente)
- **Bloqueos:** F0-07 (packs) pendiente del usuario; F1-02 usa modelo placeholder hasta entonces; internet de vuelta el 6 nov (commits subidos); quedan pendientes las pruebas en red (MPPM) de F1-08, F4-01, F2-01, F3-03/F3-04 y F2-02
- **Notas de F1-03 para @red:** (1) volver a ejecutar `ArtSource/Gameplay/Player/PlayerBuilder.cs` después de `MarBuilder` o `GuardafaroBuilder` (borran la plataforma, el `PlayerSpawner` y el ajuste del blend tree); F1-06 sustituye `Plataforma_Provisional_F1-06`. (2) El clon de MPPM puede quedarse con otra escena abierta: abrir `Bootstrap` en el clon antes de probar. (3) F1-06: `ThirdPersonCamera` aplica `minWorldHeight` (0,8 m) antes del spherecast; comprobar la colisión de cámara con el faro flotando. (4) Combate: el clic que re-bloquea el cursor también dispara `Attack`, y `PlayerInputProvider.Despawned` desactiva todo el mapa `Player` (incluido `Look`). (5) `Editor/MppmFusionDependencySync.cs` usa reflexión sobre tipos internos de Fusion: revisarlo al actualizar el SDK.
- **Notas de F1-06:** orden de builders si se reconstruye: `MarBuilder` → `PlayerBuilder` → `LighthouseBuilder`. Las olas están duplicadas en `Water_Stylized.shader` y `SeaWaves.Height` (cambiar las dos). `SeaWaves` lee el material en `Awake` (llamar a `Configure` si cambia el material). Si el faro deriva en fases futuras, el ancla debe ser función del tick. Barrera invisible de la barandilla en capa Ignore Raycast, fuera de `CameraConfig.collisionMask`. F1-09: vigilar el coste de `Physics.SyncTransforms()` y de reactivar el `CharacterController` en cada tick, y los avisos "input buffer was full" del clon al unirse.
- **Notas de F1-07 (MPPM):** arrancar las pruebas con `PlayModeScenarioManager.Start()` una sola vez. No usar `EditorApplication.EnterPlaymode()` (cambia el escenario a "Default"), ni `Stop()`+`Start()` seguidos (cuelga el editor), ni `EditorApplication.Exit` en el clon (diálogo modal "Player 2 unexpectedly stopped"). El reenvío de dependencias de B-03 depende de un sondeo de 1 s: vigilar en F1-09. Nombres: la etiqueta propia está oculta; el nombre propio irá en la HUD (@ui).
- **Notas de F2-04:** ejecutar `PlayerBuilder` modifica `Guardafaro_Alma.mat` (keyword `_ALPHAPREMULTIPLY_ON`, `_MainTex`, `_Color`); revisar en el qa de F2-02. Mover/partir pilas no se predice en el cliente (una ida y vuelta de retraso, a tener en cuenta en F2-10). F7 = vista de depuración del inventario. Las teclas 1 y 2 ya no son `Previous`/`Next` (ahora ranuras de la barra rápida).
- **Notas de F2-06:** el jugador que se reconecta recibe un PlayerId nuevo y el inventario vacío (pendiente para guardado/reconexión). En MPPM, `script eval` en el clon congela el editor y pierde inputs: mandar comandos con `GatherDebug.SendToClones(...)`. El primer `Start()` de MPPM tras recompilar puede fallar con "Sharing violation `Library\VP\SystemData.json`": reintentar una vez minutos después. Orden de builders: `... → ResourceNodesBuilder → GatheringBuilder`.
- **Notas de F3-07:** orden de builders `ItemsBuilder → CombatBuilder → PlayerBuilder`. `PlayerCombat` es el único que lee el clic (`IPrimaryActionRouter`) y decide entre atacar y recolectar. Arma inicial provisional en la ranura 1 hasta F2-08 (`CombatConfig.giveStarterWeapon`). El golpe no se predice en el cliente y no comprueba paredes entre jugador y eco. Sin probar: arpón en red, atacar nadando y clic real de ratón. Para F1-09: en una sesión MPPM larga (~7 min) salieron `OnJoinRoomFailed(32758, "Game does not exist")` y un fallo de WebSocket a `ns.photonengine.io` con `[Reconnect]`; la partida siguió con 2 jugadores. `capture game_view` siempre guarda bajo `Assets/`: usar `ScreenCapture.CaptureScreenshot` directo a `docs/adjuntos/`.
- **Notas de F2-07:** orden de builders `ItemsBuilder → ToolsVisualBuilder → CombatBuilder → ToolsBuilder → PlayerBuilder`. `PlayerBuilder` ya no reescribe `Guardafaro_Alma.mat` (arreglado). Herramientas iniciales provisionales en las ranuras 2–4 hasta F2-08: al hacer las recetas, apagar `GatheringConfig.giveStarterTools` y `CombatConfig.giveStarterWeapon`. Para el qa de F2-02: al importar, URP deja la plantilla del Alma en memoria con `_SrcBlend=One` y sin `_EMISSION`, distinto del archivo. Visuales `Hacha_Visual`, `Pico_Visual` y `Red_Visual` son placeholders para @personajes. F3-12: falta decidir qué mejora cada tier además de abrir nodos.
- **Notas de F2-08:** orden de builders `ItemsBuilder → ToolsVisualBuilder → CombatBuilder → ToolsBuilder → CraftingBuilder → PlayerBuilder`; si se ejecuta `LighthouseBuilder` (borra la mesa), volver a ejecutar `CraftingBuilder`. Interacción genérica `IInteractable` + `PlayerInteractor` (E) para F2-09 y F2-14. `UiCursor` libera el cursor con ventanas abiertas (los clics no golpean). Desbloqueo provisional `CraftingConfig.unlockedFloor/unlockedZone = 1` hasta F3-12. `craftSeconds` existe pero no se aplica. La red de pesca debería llevar Fibra cuando exista su nodo. Herramientas y remo iniciales siguen encendidos (`GatheringConfig.giveStarterTools`, `CombatConfig.giveStarterWeapon`). Se quitó `Hold` de la acción `Interact`.
- **Notas de F2-09:** orden de builders `... → CraftingBuilder → StorageBuilder → PlayerBuilder`; si se ejecuta `LighthouseBuilder` (borra mesa y cofre), volver a ejecutar `CraftingBuilder` y `StorageBuilder`. Lógica de ranuras común en `ItemSlotOps` (inventario y cofre). El crafteo solo usa el inventario, no el cofre. El cofre empieza vacío en cada partida hasta el guardado. Riesgo: `EditorPrefs.ScriptCompilationDuringPlay` está en "Recompile And Continue Playing"; editar código con Play activo puede recompilar a mitad de una sesión de Fusion.
- **Notas de F2-10:** HUD en UI Toolkit (`Assets/_Game/UI/`), objeto `GameHud` en `Bootstrap.unity` hijo de `NetworkLauncher`. `HudBuilder` vuelve a apagar todos los paneles de depuración cada vez que se ejecuta. Los clones de MPPM no recargan la escena cambiada en disco: tras `HudBuilder`, `HudDebug.ReloadSceneInClones()` fuera de Play. Faltan eventos C# del faro (`OnFuelChanged`, `OnIntegrityChanged`, fase y segundos del ciclo) para el indicador de F2-11/F2-13. Faltan: petición para reordenar dentro del cofre y un evento de resultado al mover en el inventario. Iconos de items pendientes (@personajes: `ItemData.Icon`).
- **Notas de F2-11:** objeto `CicloDiaNoche` en `Mar.unity` puesto por `CycleBuilder` (volver a ejecutarlo después de `MarBuilder`). La partida empieza en el Amanecer del día 1. Lógica del host: `DayNightCycle.OnHostPhaseChanged` (tick exacto); visuales: eventos locales `OnPhaseChanged`, `OnNewNight`, `OnNightApproaching`. Reloj OnGUI de depuración arriba al centro (`DayNightConfig.showDebugClock`) hasta el indicador real (F6-01). Falta `HostLoad(phase, día, progreso)` para el guardado (F4-13). Pasada la noche 15 el contador sigue y `Zone` se queda en 3.
- **Notas de F2-12:** objeto `LuzDiaNoche` en `Mar.unity` puesto por `LightingBuilder.Run` (volver a ejecutarlo después de `MarBuilder`; `ResetProfiles()` reescribe los valores de `style.md`). Se aparta de `style.md` en el ambiente de noche (más claro, para que los abrigos no se vuelvan negros) y la espuma de noche. El shader del agua solo usa la luz principal: el haz de F3-01 no iluminará el mar sin cambios. `LP_NieblaEspesa` existe solo como dato para F5-06. Faltan perfiles de noche de las zonas 2 y 3.
- **Notas de F2-13:** `LighthouseState` en el NetworkObject del faro puesto por `LighthouseStateBuilder`; si se ejecuta `LighthouseBuilder`, volver a ejecutar `CraftingBuilder`, `StorageBuilder` y `LighthouseStateBuilder`. 1 Aceite de Luz = 5 de combustible; una noche de la zona 1 gasta 50 (10 unidades) y el depósito lleno dura 2 noches. **El Aceite de Luz aún no sale de ningún sitio** (ni nodo, ni receta, ni enemigo): hace falta una fuente para que F2-14 se pueda jugar. `OnFuelChanged` salta casi cada frame de noche. El arreglo de `OilUnitsToFill` compiló pero no se probó en Play.
- **Notas de F2-14:** orden de builders tras `LighthouseBuilder`: `CraftingBuilder` → `StorageBuilder` → `LighthouseStateBuilder` → `LampBuilder`. Lámpara de aceite en la base de la torre (cara de 45°). Se tocaron 4 archivos de la HUD de @ui (`UiTexts.cs`, `HudMessages.cs`, `GameHud.cs`, `HudPrompt.cs`). Suministro de aceite corto (ver botín de las Chispas): decidir reaparición de Chispas en F3-06/F5-11.
- **Notas de F3-01:** `BeamBuilder` pone `Linterna_Haz` sobre `Torre_Piso1/Tejado` (orden tras `LighthouseBuilder`: `CraftingBuilder` → `StorageBuilder` → `LighthouseStateBuilder` → `LampBuilder` → `BeamBuilder`). Haz solo de noche y con el faro encendido; 36 °/s, cono 24°, alcance 40 m (islas a más de 40 m quedan fuera), 10 de daño/s. Las muertes por el haz no dan aceite. No ilumina el agua (shader del mar). `OnBeamHitEnemy` llega ~5 veces/s por eco: limitar el sonido.
- **Notas de F3-05:** la aparición provisional de Trepadores se quitó en F3-06. Los Trepadores vivos al amanecer se quedan. Un Trepador sin molestar baja la integridad a 0 en ~74 s; con 4, en ~20 s (revisar balance). Ejecutar builders que abren `Mar` sigue cambiando `M_Lampara_Aceite/Cristal/Llama.mat` (pierden `_EMISSION`): esos cambios se descartaron (2026-11-18, con permiso del usuario); falta arreglar la causa.
- **Notas de F3-06:** `WaveBuilder` después de `EnemyBuilder`. Al crear un prefab de red nuevo, Fusion puede no encontrarlo ("failed to be translated into a prefab id"): Tools > Fusion > Rebuild Prefab Table fuera de Play + `MppmFusionDependencySync.Resend()`. Oleadas Z1 noches 1–5 en `Data/Enemies/Waves/`; noche 5 con hueco de jefe sin prefab (F3-14). Repoblar islas al amanecer programado pero apagado. Balance a revisar (F5-11): 3 Chispas matan a un jugador quieto en ~15 s; el haz mata Chispas de isla de noche sin dar aceite.
- **Notas de F3-08:** orden de builders `ItemsBuilder → ToolsVisualBuilder → LinternaVisualBuilder → CombatBuilder → ToolsBuilder → CraftingBuilder → StorageBuilder → PlayerBuilder`. Linterna (item 152, receta 52: 3 Madera + 3 Metal) con `PlayerLightWeapon` en el host: 1 Aceite de Luz cada 8 s, cono 7 m / 40°, aturde (pulso 0,2 s + 1,5 s después), sin daño; cuenta como luz para el ×2 del remo (`LightBeamQuery`). El Metal aún no tiene nodo (@mundo): la receta no se puede hacer jugando. El cono sigue el frente del cuerpo, no la cámara. `CraftingBuilder` vuelve a colocar la mesa y cambia `Mar.unity`, `MesaDeTrabajo.prefab` y `M_Mesa_*.mat` solo con fileIDs y redondeos (no se subieron). Balance (F5-11): dos linternas pueden bloquear un grupo; tira a los Trepadores de la pared; encender y apagar sale barato.
- **Notas de F3-09:** `DefeatBuilder` pone `BrumaFlood`, `BrumaFloodVisual` y `NightRetry` en `Faro_Placeholder` (orden tras `LighthouseBuilder`: `CraftingBuilder` → `StorageBuilder` → `LighthouseStateBuilder` → `LampBuilder` → `BeamBuilder` → `DefeatBuilder`). Bruma: 4 de daño/s a jugadores vivos a menos de 12 m del faro, solo de noche, hasta recargar. Derrumbe: pausa de 4 s, ecos disueltos sin botín, vuelta al Amanecer del mismo día con día, combustible e integridad de la instantánea (`DawnSnapshot` en memoria, para F4-13); inventarios, cofre y posiciones se conservan; las Almas reviven. Ojo: repetir lanza `OnHostPhaseChanged(Night, Dawn)` sin subir el día; recompensas de "noche superada" deben ignorarlo si `NightRetry.Instance.IsBusy`. Quien entra tarde durante la pausa no recibe los avisos (RPC). Tinte OnGUI provisional hasta la niebla de @mundo.
- **Notas de F1-05 para @red:** (1) flotación del faro (F1-06) y botes: `SeaHeight` del shader depende de la distancia a cámara y de `_Time.y` locales; usar un `_SeaTime` global alimentado por el tick de red y una altura de gameplay sin aplanado. (2) F1-03/F1-04: el agua debe seguir a la cámara en pasos de 2,5 m y hay que quitar `Camara_Previsualizacion` de `Mar.unity`. (3) Fase del faro: el shader del agua solo usa la luz principal; decidir si el haz ilumina el mar (bucle de luces adicionales de Forward+). (4) Para F2-05/F2-06 (@mundo): la espuma del mar sale en manchas pálidas de 5–10 m que pueden confundirse con restos flotantes; revisar umbral (0,65–0,7) o mezcla (0,25) cuando existan.

### Cómo se usa

- `[ ]` pendiente · `[~]` en progreso · `[x]` terminada · `[!]` bloqueada (explicar en "Bloqueos")
- Una tarea está terminada solo si cumple su **"Hecho cuando"** (o la descripción), pasó la revisión de `qa` y, si toca la red, se probó con 2 instancias.
- Trabajar **en orden**. No empezar una fase sin cerrar la anterior.

---

## F0 — Preparación (29 oct – 31 oct)

- [x] **F0-01** `@humano` Instalar Unity 6 LTS + Windows Build Support. *Hecho cuando:* Unity Hub abre un proyecto 3D URP vacío.
- [x] **F0-02** `@humano` Crear proyecto `FaroALaDeriva` (plantilla 3D URP) y repositorio Git con `.gitignore` de Unity y Git LFS para binarios. *Hecho cuando:* primer commit subido.
- [x] **F0-03** `@humano` Instalar Claude Code + plugin oficial de Unity + caveman; copiar `CLAUDE.md`, `docs/PROGRESS.md` y `.claude/agents/` a la raíz del proyecto. *Hecho cuando:* Claude Code ve el Editor por MCP y `/agents` lista los 7 agentes.
- [x] **F0-04** `@humano` Crear cuenta Photon, App ID de Fusion 2 e importar Fusion 2 SDK. *Hecho cuando:* el App ID está en Photon App Settings y el proyecto compila.
- [x] **F0-05** `@red` Activar Multiplayer Play Mode (o ParrelSync). *Hecho cuando:* 2 jugadores virtuales arrancan a la vez.
- [x] **F0-06** `@red` Crear carpetas `Assets/_Game/{Scripts,Prefabs,Scenes,Art,Audio,UI,Data}` y `docs/design/characters/`. *Hecho cuando:* carpetas creadas y commiteadas.
- [ ] **F0-07** `@humano` Elegir y descargar pack(s) low-poly del Asset Store (islas, mar, personaje, barcos), un solo estilo. *Hecho cuando:* importados en `Art/ThirdParty`.
- [x] **F0-08** `@humano` Confirmar que `docs/GDD.md` (incluido en el paquete) está en el repositorio y commiteado.
- [x] **F0-09** `@personajes` Guía visual: paleta global (día, noche, luz), presupuesto de polígonos y reglas de silueta en `docs/design/style.md`.

## F1 — Prototipo en red (1 nov – 4 nov) · Hito: 2 jugadores se mueven alrededor de un faro

- [x] **F1-01** `@red` Escena `Bootstrap` + `NetworkRunner` en modo Host con menú mínimo: Crear partida / Unirse con código.
- [x] **F1-02** `@personajes` Ficha del guardafaros + prefab visual con 4 variantes de color y Animator (Speed, IsGrounded, Jump).
- [x] **F1-03** `@red` Prefab de jugador en red con movimiento en 3ª persona (caminar, correr, saltar) usando `FixedUpdateNetwork` y el prefab visual de F1-02.
- [x] **F1-04** `@red` Cámara en 3ª persona local (solo sigue al jugador propio).
- [x] **F1-05** `@mundo` Escena `Mar`: plano de agua, skybox, niebla básica de URP.
- [x] **F1-06** `@red` Faro placeholder (piso 1) flotando con balanceo suave, sincronizado.
- [x] **F1-07** `@red` Spawn de jugadores en el faro; nombre visible sobre cada jugador.
- [~] **F1-08** `@red` Nadar: al caer al agua, movimiento lento + consumo de estamina. *(hecho, qa pendiente)*
- [ ] **F1-09** `@qa` Prueba de hito con 2 instancias. *Hecho cuando:* ambos jugadores se ven moverse sin tirones en las 2 ventanas.

## F2 — Sistemas base (5 nov – 11 nov) · Hito: recolectar, craftear y ciclo día/noche

- [~] **F2-01** `@red` `PlayerStats` en red: Vida (100) y Estamina (100) como `[Networked]`. *(hecho, qa pendiente; falta la prueba en red)*
- [~] **F2-02** `@red` Muerte → estado Alma → reaparición en el faro a los 15 s. *(hecho, qa pendiente; falta la prueba en red)*
- [~] **F2-03** `@red` Items con ScriptableObjects (`ItemData`): Madera, Piedra, Metal, Fibra, Aceite de Luz, Cristal, Perla de Bruma. *(hecho, qa pendiente)*
- [~] **F2-04** `@red` Inventario en red: 16 espacios + barra rápida de 6, apilado hasta 50. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-05** `@mundo` Nodos de recursos (árbol, roca, restos flotantes) como prefabs visuales colocables. *(hecho, qa pendiente; mismo hash de nodos en host y clon con MPPM)*
- [~] **F2-06** `@red` Lógica de nodos de recursos: estado agotado/regenerado sincronizado. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-07** `@red` Herramientas hacha, pico y red (nivel madera) con animación de golpe. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-08** `@red` Recetas con ScriptableObjects (`RecipeData`) + mesa de trabajo en el piso 1. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-09** `@red` Cofre compartido en el faro. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-10** `@ui` HUD provisional (vida, estamina, barra rápida) + ventana simple de inventario y crafteo. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-11** `@red` `DayNightCycle` en red: amanecer 1 min, día 8 min, atardecer 1 min, noche 5 min (valores en un ScriptableObject). *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-12** `@mundo` Perfiles de iluminación y niebla por fase (cálido de día, azul de noche) que reaccionan al ciclo. *(hecho, qa pendiente; misma luz en host y clon con MPPM)*
- [~] **F2-13** `@red` `LighthouseState` en red: combustible e integridad; consumo de combustible por noche. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F2-14** `@red` Cargar Aceite de Luz en la lámpara (interacción). *(hecho, qa pendiente; probado en red con MPPM)*
- [ ] **F2-15** `@qa` Prueba de hito con 2 instancias. *Hecho cuando:* un jugador recolecta, el otro craftea con el cofre compartido y pasa un ciclo completo.

## F3 — Zona 1 jugable (12 nov – 18 nov) · Hito: Zona 1 de principio a fin en multijugador

- [~] **F3-01** `@red` Haz de luz giratorio que daña a enemigos dentro del cono. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F3-02** `@personajes` Shader/material compartido de "niebla" para los ecos + fichas y prefabs visuales de Chispa Gris y Trepador. *(hecho, qa pendiente)*
- [~] **F3-03** `@ia` IA base reutilizable (`EnemyBrain`: buscar → moverse → atacar → aturdido → morir), solo en el Host. *(hecho, qa pendiente; falta la prueba en red)*
- [~] **F3-04** `@ia` Enemigo Chispa Gris (ataca jugadores en grupo). *(hecho, qa pendiente; falta la prueba en red)*
- [~] **F3-05** `@ia` Enemigo Trepador (escala el faro y daña integridad). *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F3-06** `@ia` Spawner de oleadas nocturnas por datos (`WaveData`), límite 40 enemigos activos. *(hecho, qa pendiente; probado en red con MPPM)*
- [~] **F3-07** `@red` Combate cuerpo a cuerpo: remo-garrote y arpón; daño doble a ecos dentro del haz. *(hecho, qa pendiente; probado en red con MPPM; el ×2 dentro del haz ya funciona con F3-01)*
- [~] **F3-08** `@red` Arma de luz: linterna (cono que aturde, gasta Aceite de Luz). *(hecho, qa pendiente; probado en red con MPPM; ver [[Linterna]])*
- [~] **F3-09** `@red` Derrota: combustible 0 → daño continuo; integridad 0 → repetir la noche desde el amanecer. *(hecho, qa pendiente; probado en red con MPPM; ver [[Derrota]])*
- [ ] **F3-10** `@red` Bote de remos (1–2 jugadores) sincronizado.
- [ ] **F3-11** `@mundo` 2 islas fijas de la Zona 1 (playa tropical, arrecife) con recursos y cofres.
- [ ] **F3-12** `@red` Piso 2 del faro (Taller) construible + herramientas/armas de metal.
- [ ] **F3-13** `@personajes` Ficha y prefab visual de la Medusa Madre y de Vela.
- [ ] **F3-14** `@ia` Jefe 1: La Medusa Madre (noche 5), 2 fases de ataque.
- [ ] **F3-15** `@ui` Vela: tutorial con mensajes en pantalla en la primera partida.
- [ ] **F3-16** `@qa` Prueba de hito con 2 instancias. *Hecho cuando:* se juegan las noches 1–5 y se derrota al jefe sin errores de red.

## F4 — Zona 2 y exploración (19 nov – 25 nov) · Hito: navegación, procedural y Zona 2

- [~] **F4-01** `@mundo` Generador de islas procedural por semilla (piezas de layout + puntos de recurso + cofres). Solo se sincroniza la semilla. *(hecho, qa pendiente; falta la prueba en red)*
- [ ] **F4-02** `@red` Piso 3 (Timón): elegir hacia qué isla va el faro.
- [ ] **F4-03** `@ui` Mapa de navegación del Timón.
- [ ] **F4-04** `@mundo` Transición entre zonas (cambio de bioma, niebla y spawns).
- [ ] **F4-05** `@mundo` 2 islas fijas de la Zona 2: ruinas y la mina del Tío.
- [ ] **F4-06** `@personajes` Fichas y prefabs visuales de Bebedor de Luz, Ahogado, Capitán de Niebla y el Tío.
- [ ] **F4-07** `@ia` Enemigo Bebedor de Luz (roba combustible).
- [ ] **F4-08** `@ia` Enemigo Ahogado (sale del agua, lento y resistente).
- [ ] **F4-09** `@red` Trampas: púas y redes colocables en plataformas del faro.
- [ ] **F4-10** `@red` Armas: bengalas (área) y ballesta de cristal.
- [ ] **F4-11** `@ia` Jefe 2: El Capitán de Niebla (noche 10).
- [ ] **F4-12** `@ia` El Tío: altar con ofrendas → bendición temporal por una noche; robarle → noche más dura.
- [ ] **F4-13** `@red` Guardado al amanecer (host): faro, inventarios, noche, semilla. Cargar partida desde el menú.
- [ ] **F4-14** `@red` Reconexión: un jugador que se cae puede volver a la misma sesión.
- [ ] **F4-15** `@qa` Prueba de hito con 2 instancias. *Hecho cuando:* se guarda en Zona 2, se cierra, se carga y se sigue jugando.

## F5 — Zona 3, final y Vigilia (26 nov – 2 dic) · Hito: contenido congelado

- [ ] **F5-01** `@red` Piso 4 (Sala del haz): control manual del haz + mejoras de alcance/velocidad/daño.
- [ ] **F5-02** `@mundo` 2 islas fijas de la Zona 3 (volcánica, cristal).
- [ ] **F5-03** `@mundo` Silueta del Cerro Tunari en el horizonte desde la Zona 1, que se acerca en cada zona; cima del Tunari como escenario final.
- [ ] **F5-04** `@personajes` Fichas y prefabs visuales de Gaviota de Bruma y Guardián Ahogado.
- [ ] **F5-05** `@ia` Enemigo Gaviota de Bruma (voladora).
- [ ] **F5-06** `@ia` Humores de la noche: Marea alta, Niebla espesa, Calma; Vela los anuncia al atardecer.
- [ ] **F5-07** `@ia` Jefe final: El Guardián Ahogado (noche 15) en la cima del Tunari.
- [ ] **F5-08** `@red` Encendido del Primer Faro + pantalla de final.
- [ ] **F5-09** `@ia` Modo Vigilia: noches infinitas con dificultad creciente y récord.
- [ ] **F5-10** `@mundo` 15 bitácoras repartidas por las islas (texto + receta).
- [ ] **F5-11** `@qa` Balance: duración de noches y costes para que la campaña dure 6–7 h.
- [ ] **F5-12** `@humano` **Congelar contenido.** Desde aquí solo arreglos y pulido.

## F6 — UI, audio, pulido y entrega (3 dic – 10 dic)

- [ ] **F6-01** `@ui` HUD final: vida, estamina, barra rápida, indicador del faro (combustible, integridad, reloj).
- [ ] **F6-02** `@ui` Ventana final de inventario + crafteo unificada.
- [ ] **F6-03** `@ui` Menús: principal, lobby (personaje y color), pausa, ajustes (audio, gráficos, controles), victoria/derrota.
- [ ] **F6-04** `@ui` Avisos en pantalla e indicadores de compañeros.
- [ ] **F6-05** `@audio` Música dinámica (día, atardecer, combate, jefes) y sonidos clave (campana, susurros, haz).
- [ ] **F6-06** `@audio` Efectos visuales: niebla final, impactos del haz, muerte de ecos, bendiciones del Tío, encendido del Primer Faro.
- [ ] **F6-07** `@qa` Optimización: 60 FPS con 4 jugadores y 40 enemigos en un PC medio.
- [ ] **F6-08** `@humano` Prueba completa con otra persona en otra red.
- [ ] **F6-09** `@qa` Corregir bugs encontrados (cada uno en la tabla Bugs).
- [ ] **F6-10** `@qa` Build final de Windows + README con cómo jugar y controles.
- [ ] **F6-11** `@humano` Video o capturas para la presentación.
- [ ] **F6-12** `@humano` **Entrega — 10 de diciembre.**

## Si sobra tiempo (no tocar antes de F5-12)

- [ ] **X-01** `@ui` Logros
- [ ] **X-02** `@personajes` Cosméticos (sombreros, colores de lámpara)
- [ ] **X-03** `@red` Photon Voice
- [ ] **X-04** `@ui` Soporte de mando
- [ ] **X-05** `@mundo` Más islas especiales

---

## Bugs

Bugs graves o difíciles: además de la fila, una nota en `bugs/` con la plantilla Bug.

| ID | Descripción | Área | Estado |
| --- | --- | --- | --- |
| B-01 | Notas vacías `docs/style.md`, `docs/Vela.md` y `docs/Chispa Gris.md` (commit 72669b7) capturan los enlaces [[style]], [[Vela]] y [[Chispa Gris]]: el índice no abre la guía visual. Arreglo: borrarlas (con permiso del usuario) | Docs/Obsidian | Abierto |
| B-02 | `Mesh_WaterGrid` no es uniforme fuera de unos 5 m del centro (3–5 m por quad a 20–50 m): al seguir a la cámara en pasos de 5 m (`WaterFollowCamera`), la espuma y las facetas a media distancia cambian un poco en cada ajuste. Propuesta: núcleo uniforme de 2,5 m hasta 40–60 m o diagonal fija; valorar adelantar la zona densa | @mundo | Abierto (menor) |
| B-03 | Tras reiniciar el editor, el clon de MPPM falla con "Failed to load NetworkProjectConfigAsset" hasta reenviar las dependencias de Fusion: `MppmFusionDependencySync` solo actúa al abrir el editor principal. Arreglo temporal: salir de Play, llamar a `MppmFusionDependencySync.Resend()` con el clon parado y volver a entrar | @red | Resuelto en F1-07 (`MppmFusionDependencySync` reenvía al conectarse un clon) |
| B-04 | El clon de MPPM registra "GetBool can only be called from the main thread" al hacer ping a regiones: MPPM recibe un log que Photon Realtime escribe desde un hilo secundario (`RegionPinger`). No afecta al juego | @red | Abierto (bajo) |
| B-05 | Tras `OnDisconnectedFromServer` (p. ej. timeout del cliente), el cliente se queda en `InSession` con el runner vivo y no vuelve al menú: no puede volver a unirse sin `LeaveGame()` manual (`NetworkLauncher`) | @red | Abierto |

## Decisiones tomadas

Cada decisión tiene su nota en `decisiones/`:

- [[Fusion 2 en modo Host]]
- [[Destino final en el Cerro Tunari]]
- [[Agentes por área]]
- [[Adelantar F1 sin Fusion]]
- [[Adelantar islas y enemigos]]
- [[Adelantar combate y animación de nado]]
- [[Aceite de Luz de las Chispas]]
- Estilo low-poly con assets del Asset Store; sin modelado 3D propio.

## Registro de sesiones

Detalle de cada día en `devlog/` (una nota por fecha, ej. [[2026-10-29]]).

| Fecha | Tarea | Agente | Notas |
| --- | --- | --- | --- |
| 2026-10-29 | — | — | Planificación: GDD, checklist, agentes y bóveda de Obsidian |
| 2026-10-29 | F0-01 | — (humano, verificado por orquestador) | Unity 6000.5.6f1 + Windows Build Support; el proyecto abre sin errores de compilación |
| 2026-10-29 | F0-02 | — (humano, hecho por orquestador con permiso) | Git + LFS (.gitattributes), repo privado github.com/C4BALLERO/FaroALaDeriva, primer push |
| 2026-10-29 | F0-03 | — (humano, hecho por orquestador con permiso) | Plugin unity@unity-agent-plugin + paquete com.unity.pipeline 0.9.1-exp.1; Unity CLI ve el Editor (puerto 7800, ready); 7 agentes visibles |
| 2026-10-29 | F0-08 | — | GDD.md incluido en el primer commit y subido |
| 2026-11-03 | F0-05 | red-gameplay + qa | MPPM 2.0.2, escenario `Assets/Settings/PlayMode/DosJugadores.asset` (Main Editor + Player 2); ambas instancias arrancan y avanzan; captura ![[mppm-dos-jugadores.png]]. Escenario activo vive en UserSettings: elegirlo a mano en clones nuevos |
| 2026-11-03 | F0-06 | red-gameplay + qa | `Assets/_Game/{Scripts,Prefabs,Scenes,Art,Art/ThirdParty,Audio,UI,Data}` con .meta y .gitkeep; `docs/design/characters/` ya existía |
| 2026-11-03 | F0-09 | personajes + qa (2 vueltas) | [[style]] en `docs/design/style.md`: paleta HEX con amarillo reservado a la luz, presupuesto de tris y límites de escena, siluetas, criterios de packs y de modelos IA. Ver bug B-01 |
| 2026-11-04 | F1-02 | personajes + qa (2 vueltas) | [[Guardafaro]]: prefab `Guardafaro_Visual` placeholder (466 tris) + 4 variantes P1–P4, Animator (Speed, IsGrounded, Jump + Attack/Hit/Die/Stunned), constructor en `ArtSource/Characters/Guardafaro/`. Reemplazar modelo tras F0-07. Ver [[Adelantar F1 sin Fusion]] |
| 2026-11-04 | F0-04 | — (humano + orquestador) | App Fusion 2 `FaroALaDeriva` (20 CCU); SDK Fusion 2.1.4 build 2500 importado; App ID pegado por el usuario en el Fusion Hub (modo Advanced); NetworkProjectConfig creado; compila sin errores en Unity 6000.5 |
| 2026-11-04 | F1-05 | mundo + qa (2 vueltas) | [[Mar]]: `Assets/_Game/Scenes/Mar.unity` con agua low-poly por shader (16.200 tris), skybox degradado, niebla lineal 40–250 m, sol con sombras, Volume (Neutral, bloom umbral 1, +0,4 EV). Builder en `ArtSource/Environment/Sea/` |
| 2026-11-04 | F1-01 | red-gameplay (2 vueltas) + qa | Escena `Bootstrap` (primera en Build Settings) con `NetworkLauncher` (Host/Client, código de sala de 5 caracteres, 4 jugadores, carga `Mar` como escena de red, vuelta al menú con mensaje según `ShutdownReason`) y menú uGUI provisional. Modo prueba MPPM: el Player 2 se une solo. `Editor/MppmFusionDependencySync` arregla "Failed to load NetworkProjectConfigAsset" en el clon. Prueba con 2 instancias OK. Menores de qa pasan a F1-03 |
| 2026-11-05 | F1-03 | red-gameplay + qa | Prefab `Player` (NetworkCharacterController, input `INetworkInput`, caminar 4 / correr 7 m/s, salto 1,2 m) con variante de color por jugador y Animator en `Render`; `PlayerSpawner` del host alrededor de `SpawnPoint_Faro`; plataforma provisional en `Mar`; tuning en `PlayerConfig`; modo prueba MPPM con movimiento automático. Incluye los 4 menores de F1-01. Prueba con 2 instancias OK |
| 2026-11-05 | F1-04 | red-gameplay (2 vueltas) + qa | `ThirdPersonCamera` local (sigue solo al jugador con input authority vía `PlayerCameraTarget`, órbita con ratón/stick, colisión por spherecast, cursor bloqueado) y `CameraConfig`; el yaw del input sale de la cámara. `Camara_Previsualizacion` pasa a `Camara_Jugador`. `WaterFollowCamera`: el agua sigue a la cámara en pasos de 5 m (2 quads, por el damero de diagonales). Ver bug B-02 |
| 2026-11-05 | F1-06 | red-gameplay (2 vueltas) + qa | `Faro_Placeholder` (piso 1: cubierta octogonal, borde 1,0 m + barrera invisible, torre con hueco) que flota con `LighthouseFloat`: pose = función del tick + ancla `[Networked]`, idéntica en host y cliente. `_SeaTime` de red en el shader del agua y `SeaWaves` para la altura de gameplay. `PlayerPlatformRider`: plataforma móvil determinista y corrección visual de los proxies. Plataforma provisional eliminada. Ver bug B-03 |
| 2026-11-05 | F1-07 | red-gameplay (2 vueltas) + qa | 4 puntos de aparición sobre la cubierta, hijos del faro (`LighthouseSpawnPoints`, pose por tick); los jugadores aparecen apoyados y enganchados a la plataforma, y el reset por caída vuelve a su punto. Nombre en red (`PlayerIdentity`, RPC validado, uno por spawn) desde un campo opcional del menú o "Guardafaro N"; etiqueta con el color del hueco, visible a través de la torre, propia oculta. Resuelto B-03 |
| 2026-11-05 | F1-08 | red-gameplay (qa pendiente) | Nado: `IsSwimming` en red con detección por `SeaWaves.Height` en el tick, flotación por muelle, 2 m/s; `PlayerStamina` (gasta 5/s nadando, recupera 15/s); sin estamina se hunde y vuelve al faro. Rampa placeholder en la cara 3 para subir. Falta clip Swim (@personajes). Ver bug B-05 |
| 2026-11-05 | F4-01 | mundo (qa pendiente) | Adelantada. [[Islas procedurales]]: `IslandField` con `[Networked] int Seed`, generación local determinista (SplitMix64), 4–6 islas a 15–35 m del faro alcanzables nadando, playa subible (≤36°), marcadores Resource/Chest/EnemySpawn. Mismo hash en host y clon; prueba en red real pendiente por falta de conexión |
| 2026-11-05 | F2-01 | red-gameplay (qa pendiente) | Adelantada. `PlayerHealth` (`[Networked] Health`, `IDamageable.ApplyDamage(float, DamageSource)` solo en host, invulnerabilidad 0,5 s, regeneración 2/s tras 5 s; a 0 vuelve al faro con vida llena hasta F2-02) + fachada `PlayerStats`. Modo offline de editor `NetworkLauncher.StartOfflineTest()` (GameMode.Single). Probado offline; prueba en red pendiente |
| 2026-11-06 | F3-02 | personajes (qa pendiente) | Adelantada. Shader HLSL `FaroALaDeriva/Eco Niebla` (sin sombras, SRP Batcher; `_HitFlash`, `_Stunned`, `_Dissolve`) + prefabs `ChispaGris_Visual` (420 tris) y `Trepador_Visual` (600 tris) en `Prefabs/Enemies/` con Animator (Speed, Attack, Hit, Stunned, Die). Fichas [[Chispa Gris]] y [[Trepador]]. Avisos: B-01 sigue capturando [[Chispa Gris]]; `style.md` pedía Shader Graph y ruta `Prefabs/Characters/` |
| 2026-11-06 | F3-03 + F3-04 | enemigos-ia (qa pendiente) | Adelantadas. `EnemyBrain` solo en host (Idle/Patrol/Chase/Attack/Stunned/Dead/Return, `IDamageable`, `Stun()`), NavMesh por isla en tiempo de ejecución sin entrar al agua, `EnemyDirector` spawnea 2–4 Chispas Grises por isla (límite 40), ataque en grupo escalonado (8 de daño), dejan de perseguir si el jugador nada. Pool de `NetworkObject`. Probado offline; prueba en red pendiente. Debug: `EnemyDebug` |
| 2026-11-06 | F2-02 | red-gameplay (qa pendiente) | `PlayerLife` (`[Networked]` Alive/Soul + `TickTimer` 15 s en `PlayerConfig`). A 0 de vida: Alma translúcida (`PlayerSoulVisual`, `Guardafaro_Alma.mat`), sin daño, sin regenerar, los ecos la sueltan; se mueve a 1,5 m/s sin correr, saltar ni gastar estamina. A los 15 s reaparece en el faro con vida y estamina llenas e invulnerable 2 s. Cuenta atrás OnGUI provisional (`PlayerRespawnCountdown`, la HUD real es de @ui). Futuras acciones deben comprobar `PlayerLife.CanAct`. Probado offline (960 ticks = 15,0 s); prueba en red pendiente |
| 2026-11-06 | F2-03 | red-gameplay (qa pendiente) | `ItemData` (id `ushort` estable, 0 = vacío; categoría, pila 50, icono, color placeholder) + 7 assets en `Data/Items/` (ids 1–7; rangos reservados 1–99 recursos, 100–199 herramientas, 200–299 consumibles) + `ItemDatabase` (O(1), validador de ids) referenciada desde `NetworkSessionSettings.itemDatabase` + `ItemStack` (`INetworkStruct` de 4 bytes, inmutable) para F2-04. Builder `ArtSource/Gameplay/Items/ItemsBuilder.cs`. Nota [[Items]]. Iconos pendientes (@ui/@personajes) |
| 2026-11-06 | F2-04 | red-gameplay (qa pendiente) | `PlayerInventory`: `[Networked, Capacity(22)] NetworkArray<ItemStack>` (0–5 barra rápida, 6–21 mochila) + `SelectedSlot` predicho (teclas 1–6 y rueda). API host `TryAdd`/`TryRemove`/`Count`/`HasSpaceFor`; RPC del dueño validadas en host `RequestMove`/`RequestSplit`/`RequestSelectSlot`. El inventario se conserva al morir; el Alma no puede mover ni partir. Vista de depuración OnGUI (F7) y `InventoryDebug`. Probado offline (27/27) y en red con MPPM. Nota [[Inventario]] |
| 2026-11-07 | F2-05 | mundo (qa pendiente) | 6 prefabs procedurales en `Prefabs/World/ResourceNodes/` (2 árboles, 2 rocas, tablones y barril) con estado agotado. `ResourceNodeData` (Árbol: Madera 2×3, hacha; Roca: Piedra 2×4, pico; Restos: Madera 2×2, red; a mano 1/0/1; regeneración 240/300/180 s), `ResourceNodeView`, colocación determinista por semilla (3–6 por isla + 4–8 restos flotantes), `ResourceNodeRegistry` (`NodeId` 0..N-1, máx. 64). `ToolType` en Items. Cambia el layout de islas por semilla (`resourcesPerIsland` 3–6). Mismo hash en host y clon (MPPM). Falta Fibra. Nota [[Nodos de recursos]] |
| 2026-11-07 | F2-06 | red-gameplay (qa pendiente) | `ResourceNodeNetState` en `IslandField` (`[Networked, Capacity(64)]` por `NodeId`: golpes, agotado, `TickTimer` de regeneración; se reinicia al cambiar la semilla). `PlayerGatherer`: golpe con `Attack` (`PlayerButton.Gather`), solo en el host, cadencia 0,5 s, nodo más cercano delante (80°) en alcance; a mano por ahora (`IGatherToolProvider` para F2-07). Inventario lleno: no gasta golpe; parcial: se pierde el resto. Nadando solo restos flotantes. Alma no recolecta. Aviso OnGUI y sacudida apagables (`GatheringConfig`); `GatherDebug`. Probado offline y en red con MPPM (sin duplicados, entrada tarde correcta) |
| 2026-11-07 | Anim. nadar y golpe | personajes (qa pendiente) | Adelantada (ver [[Adelantar combate y animación de nado]]). Clips procedurales Swim (crol, 1,1 s), SwimIdle (2,2 s) y Attack (0,5 s, impacto a 0,225 s = 45 %) en `Guardafaro.controller`: parámetros `IsSwimming`, `AttackSpeed`, trigger `Attack`; capa UpperBody con máscara (golpea caminando o nadando). `PlayerAnimator.PlayAttack()` y `OnAttackImpact`; el golpe de recolección ya se anima. Socket `Hand_R_Socket` y placeholders `RemoGarrote_Visual`/`Arpon_Visual`. Builder idempotente `GuardafaroBuilder.RunSwimAttack`. Probado en Play y en red (MPPM) |
| 2026-11-08 | F3-07 | red-gameplay (qa pendiente) | Adelantada (ver [[Adelantar combate y animación de nado]]). Remo-garrote (id 150: 12 daño, 1,8 m, 100°, 0,6 s, empuje) y Arpón (id 151: 18 daño, 2,8 m, 35°, 0,9 s) como `ItemData` (categoría Weapon) + `WeaponData`. `PlayerCombat` en el host: `AttackCount` en red → animación en todas las instancias, impacto por `TickTimer`, un golpe por eco, sin fuego amigo, Alma no ataca, se ataca nadando. Clic único: con arma y eco delante ataca; si no, recolecta. `LightBeamQuery.IsInBeam` (×2) preparado para F3-01. Arma visual en `Hand_R_Socket`. Probado offline (remo 3 golpes, arpón 2, alcance y arco); prueba en red pendiente: Unity se cerró solo 3 veces (cierres limpios, código 0) |
| 2026-11-10 | F3-07 (prueba en red) | red-gameplay (qa pendiente) | MPPM Host + clon, sin cambios de código. Pasa todo: el clon mata una Chispa en 3 golpes (30 → 18 → 6 → 0) y el daño se ve igual en las dos instancias; animación y arma visibles en ambos sentidos; cadencia (segundo clic a 0,48 s no cuenta); Alma no ataca; arma inicial en los dos jugadores y sin duplicar al reaparecer; sin fuego amigo; con arma y sin ecos recolecta una vez por clic. Sin probar: arpón en red, atacar nadando, clic real. Incidencia de Photon anotada para F1-09 |
| 2026-11-10 | F2-07 | red-gameplay (qa pendiente) | Hacha de madera (id 100), Pico de madera (101) y Red de pesca (102): `ItemData` categoría Tool + `ToolData` (tier 1); ids `100 + (tier−1)×10 + (tipo−1)`. `PlayerTools` implementa `IGatherToolProvider` leyendo la ranura seleccionada. Con la herramienta correcta: árbol 2 Madera, roca 2 Piedra, restos 2 Madera por golpe; equivocada = como a mano. Las herramientas no dañan ecos. `EquippableData` como base común de armas y herramientas; el visual en la mano sirve para ambas. Herramientas iniciales provisionales (ranuras 2–4). Arreglado `PlayerBuilder` + `Guardafaro_Alma.mat`. Probado offline y en red con MPPM. Sin probar: clic y teclas reales, entrada tardía |
| 2026-11-17 | F2-08 | red-gameplay (qa pendiente) | `RecipeData` + `RecipeDatabase` (5 recetas de mesa, piso 1, zona 1: hacha 4 Madera + 2 Piedra, pico 5 Madera, red 5 Madera, remo 6 Madera, arpón 5 Madera + 4 Piedra). Mesa de trabajo placeholder en el piso 1 del faro (cara de 225°). Interacción genérica con E (`IInteractable`, `PlayerInteractor`). Crafteo en el host por RPC: valida Alma, desbloqueo, distancia a la mesa, ingredientes y espacio; todo o nada en el mismo tick. Panel OnGUI de depuración con cursor libre (`UiCursor`). Probado offline y en red con MPPM (sin duplicados, un cliente no craftea para otro). Un corte de internet obligó a repetir la sesión de red |
| 2026-11-17 | F2-09 | red-gameplay (qa pendiente) | `SharedChest` (24 ranuras, `[Networked, Capacity(48)] NetworkArray<ItemStack>`) en el piso 1 del faro (cara de 315°), dentro del `NetworkObject` del faro. Se abre con E; varios jugadores a la vez, tapa animada. `PlayerStorage`: depositar, sacar y depositar todos los recursos por RPC, validado en el host (Alma, distancia, ranura, espacio) y atómico; si no cabe todo, mueve lo que cabe. Lógica común extraída a `ItemSlotOps`. Panel OnGUI de depuración. Probado offline y en red con MPPM: flujo "uno recolecta, el otro craftea", carrera en el mismo tick sin duplicar, entrada tardía ve el contenido |
| 2026-11-17 | F2-10 | ui (qa pendiente) | HUD en UI Toolkit (madera y latón, sin assets externos, escala 1920×1080 y 1280×720): vida y estamina abajo a la izquierda, barra rápida de 6 abajo al centro, prompt de interacción, avisos apilados abajo a la derecha, estado Alma con cuenta atrás. Ventana de inventario + crafteo (Tab/I; E en la mesa activa el crafteo): arrastrar para mover/combinar/intercambiar, clic derecho parte, tooltip, recetas con ingredientes en verde/rojo. Ventana del cofre con depositar/sacar/mitad y "Guardar recursos". Paneles de depuración apagados por config. Nueva acción `Player/Inventory`. Probado offline (teclas y eventos de puntero reales) y en red con MPPM. Sin probar: build y mando |
| 2026-11-17 | F2-11 | red-gameplay (qa pendiente) | `DayNightCycle` en red (host avanza por ticks: fase, día, ticks de inicio y fin, velocidad de pruebas) + `DayNightConfig` (60/480/60/300 s, empieza en Amanecer del día 1, zonas de 5 noches). API de lectura (fase, noche, zona, progreso, segundos restantes, noche de jefe) y eventos locales y del host para F2-12, F2-13, F3-06, F3-09 y F5-06. Reloj de depuración arriba al centro y avisos en la HUD ("Anochece", "La noche llega en 30 s", "Noche N"). `CycleDebug`. Probado offline (atardecer a ×1 = 3840 ticks = 60,0 s) y en red con MPPM (misma fase en host y clon, entrada tardía, el clon no puede cambiar el ciclo). Unity se cerró solo una vez a mitad de la prueba; se repitió |
| 2026-11-17 | F2-12 | mundo (qa pendiente) | `LightingProfile` por fase (Amanecer, Día, Atardecer, Noche + Niebla espesa como dato) con luz, ambiente Trilight, niebla, cielo, agua y post. `DayNightLighting` local mezcla la fase actual con la siguiente sin saltos y mueve el sol/luna con el ciclo (cambio de astro en el horizonte). Sin asignaciones por frame (~3,5 µs). Probado offline (ciclo a ×30 sin saltos) y en red con MPPM (mismos valores en host y clon). Noche legible: abrigos, nombres, ecos y HUD. Nota [[Luz y niebla]] |
| 2026-11-18 | F2-13 | red-gameplay (qa pendiente) | `LighthouseState` en el faro: `[Networked]` combustible, integridad y encendido. Gasta combustible solo de noche, de forma continua (50 por noche en la zona 1, ×1,2/×1,4 en zonas 2/3, ×1,25 noche de jefe). `LighthouseConfig` (100/100, aviso al 25 %, 1 Aceite de Luz = 5). API del host (`HostAddFuel`, `HostConsumeFuel`, `HostDamageIntegrity`, `HostRepair`…) e `IDamageable` que rechaza el daño de jugadores. Eventos locales y del host para F2-14, F3-01, F3-05 y F3-09. Avisos en la HUD y lectura de depuración. Probado offline (dos noches a ×20: 100 → 50 → 0) y en red con MPPM (mismos valores, entrada tardía, el clon no lo cambia) |
| 2026-11-18 | Botín de aceite | enemigos-ia (qa pendiente) | Ver [[Aceite de Luz de las Chispas]]. Al morir por golpe de un jugador, cada Chispa Gris da 1–2 Aceite de Luz directamente al inventario de quien la remata (`EnemyData.lootItem`/`lootAmount`, RNG propio del host). Muertes de depuración o del entorno no dan nada; inventario lleno: se pierde el sobrante con aviso. Un solo botín por muerte (`[Networked] LootDropped`). Aviso "+N Aceite de Luz" solo al que lo recibe. Probado offline y en red con MPPM. Suministro actual: 8–24 Chispas por partida sin reaparición = 12–48 unidades una sola vez; el faro se queda sin aceite hacia la noche 4 sin otra fuente |
| 2026-11-18 | F2-14 | red-gameplay (qa pendiente) | `OilLamp` (`IInteractable` en el NetworkObject del faro, base de la torre a 45°): E carga de una vez `min(aceite, OilUnitsToFill)`; el host quita el aceite y añade combustible en el mismo tick. Aviso dinámico "[E] Cargar Aceite de Luz (N)" / "Depósito lleno". Rechazos: Alma, lejos, sin aceite, lleno. Indicador local (mirilla según combustible, llama ámbar si está encendido). Probado offline y en red con MPPM (carrera en el mismo tick sin pasar del máximo; flujo completo matar Chispas → cargar) |
| 2026-11-18 | F3-01 | red-gameplay (qa pendiente) | `LightBeam` (`ILightBeam`) en el NetworkObject del faro: rumbo determinista por tick (`StartTick`, `StartAngle`, `Speed` en red), activo solo de noche con el faro encendido. El host daña a los ecos dentro del cono (24°, 40 m) a 10/s en pulsos de 0,2 s y se registra en `LightBeamQuery` (el remo hace ×2 dentro). Visual: linterna placeholder, cono aditivo amarillo (shader propio) y foco sin sombras. `LightBeamConfig`, `BeamDebug`. Una Chispa quieta muere en ~50 s girando, ~3 s si el haz se para encima. Probado offline y en red con MPPM (mismo rumbo y vida en host y clon, entrada tardía, el clon no lo cambia). Unity se cerró solo una vez |
| 2026-11-18 | F3-05 | enemigos-ia (qa pendiente) | `TrepadorBehaviour` + `Trepador.prefab` (red, pool) + `Trepador_Data` (vida 55, nada 2 m/s, trepa 1,5 m/s, 2 de integridad cada 1,5 s, botín 2–3 aceite). Nada hasta el faro, se agarra a una pared lisa y trepa en el espacio local del faro (pose local `[Networked]` interpolada: 0 cm de deriva en host y clon), ataca la estructura e ignora a los jugadores. Aturdido cae al agua y vuelve. El haz le afecta. Aviso "Un Trepador sube por el lado X". Aparición provisional de noche y `EnemyDebug.SpawnTrepador`. Probado offline y en red con MPPM (entrada tardía incluida). Se tocó la IA base (`EnemyBrain`, `EnemyBehaviour`, `EnemyVisual`) |
| 2026-11-18 | F3-06 | enemigos-ia (qa pendiente) | `WaveData` (tandas con hora, lado, grupos; hueco de jefe; modificador para humores) + `WaveSchedule` (noches sin asset en bucle con crecimiento, para Vigilia) + `NightWaveDirector` en el host (cola por tick, límite 40 con espera, avisos en la HUD). Noches 1–5 de la Zona 1 (de 6 Ch + 1 Tr a 14 Ch + 4 Tr). Chispas nocturnas (`ChispaGris_Noche`, `DeckRaiderBehaviour`) nadan al faro, saltan a la cubierta y atacan a los jugadores en el espacio local del faro (sin NavMesh). Al amanecer se disuelven sin botín. Quitada la aparición provisional de Trepadores. Aceite por noche: 11,5–31 si todo lo mata un jugador frente a 10 de gasto. Probado offline y en red con MPPM (entrada tardía, ciclo completo noche 3 → noche 4) |
| 2026-11-18 | F3-08 | red-gameplay (qa pendiente) | Linterna: item 152, `LightWeaponData`, `PlayerLightWeapon` (host: `IsLit`, `LitItemId`, `Charge` en red; gasta 1 Aceite de Luz cada 8 s; pulsos de `EnemyBrain.Stun`; avisos `NoOil`/`RanOut` por RPC al dueño) y `PlayerLightWeaponVisual` (cono aditivo + foco #FFD34D). Cuenta como luz para el ×2 del remo. Receta 52 (3 Madera + 3 Metal). Probado sin red y en MPPM (2 jugadores): aturde Chispas y Trepadores, ×2 en red, avisos al clon. Sin probar: clic real, 3–4 jugadores, entrar tarde. Ver [[Linterna]]. |
| 2026-11-19 | F3-09 | red-gameplay (qa pendiente) | `BrumaFlood` (host, `[Networked] Flooding`): con el faro apagado y de noche, 4 de daño/s (`DamageKind.Bruma`) a jugadores vivos a menos de 12 m; para con `OnHostRelit` o al amanecer; tinte local. `NightRetry` (host, `Stage`, `CollapseTimer`, `RetryDay`): integridad 0 → pausa de 4 s, `NightWaveDirector.HostClearWave`, vuelta al Amanecer del mismo día con `DawnSnapshot` (día, combustible, integridad), Almas reviven. `DefeatConfig`, `DefeatDebug`, `DefeatBuilder`. Probado sin red y en MPPM (2 jugadores). Sin probar: derrumbe por Trepador real, 3–4 jugadores, entrar tarde en la pausa. Ver [[Derrota]]. |
