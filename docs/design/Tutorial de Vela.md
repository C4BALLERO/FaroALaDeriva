---
tipo: diseño
fecha: 2026-11-23
tarea: F3-15
estado: vigente
tags: [ui, hud, tutorial, vela, onboarding]
---

# Tutorial de Vela

Tutorial de la primera partida (tarea F3-15). [[Vela]], el espíritu-luciérnaga que vive en la lámpara del faro, guía al jugador con un bocadillo en la HUD. Cada paso se cumple **haciendo la acción**; solo el saludo pide una tecla. Reglas del [[GDD]]: "Vela funciona como tutorial y narrador" y "0–0,5 h: tutorial con Vela, primera isla, primera noche fácil". Estilo y HUD en [[Interfaz]]. Estado de la tarea en [[PROGRESS]].

![[vela-tutorial.png]]

## Cómo se ve

- **Vela en el mundo:** copia local del prefab `Vela_Visual` (sin red, sin scripts en el prefab). Flota unos 0,3 m sobre el farolillo de la lámpara de aceite (`homeOffset` (−0,05; 1,55; 0,05) desde `LamparaAceite`), a escala ×1,3 para que se lea en la cámara de tercera persona. Al empezar sale de la lámpara (crece en 0,3 s).
- **Acompaña al jugador durante el tutorial.** La lámpara está dentro de la base del faro (`Piso1_Base`) y desde la cubierta no se ve, así que mientras dura el tutorial Vela flota junto al hombro del jugador (2,1 m de alto y 0,9 m a la derecha de la cámara) y mira a la cámara. Vuelve a la lámpara si el jugador se aleja más de 28 m de ella (en una isla), en el paso de cargar la lámpara, de noche (se refugia asustada) y al terminar el tutorial. En el paso de craftear vuela a la mesa.
- **Bocadillo** (UI Toolkit, `velaBubble` en `Hud.uxml`, clases `.vela-*` en `Hud.uss`): panel de madera oscura con borde de latón claro, nombre "Vela" con un punto crema (su luz; es el único toque de la banda amarilla), contador "Tutorial 3/9", el texto a 22 px y, abajo, las teclas `F Seguir` y `F1 Saltar tutorial` como teclas de latón.
  - Si Vela se ve en pantalla y está a menos de 18 m de la cámara, el bocadillo sale de su `SpeechAnchor` con un pico hacia ella.
  - Si no (lejos, detrás de la cámara, fuera de pantalla, tapada por una pared o con una ventana abierta), queda **fijo a la izquierda** (28 px, 120 px desde arriba), sin pico. Así se lee siempre, también en una isla.
- Las ventanas (inventario, cofre) se dibujan por encima del bocadillo.

## Pasos

Total: 9. El contador del bocadillo muestra el número del paso.

| # | Paso | Texto (resumen) | Se cumple cuando | Vela |
| --- | --- | --- | --- | --- |
| 1 | Saludo | "¡Hola, guardafaro! Soy Vela…" y "Este faro va a la deriva…" (2 líneas) | Tecla **F** en cada línea | `Talking`; `Happy` al terminar |
| 2 | Moverse y mirar | "Muévete con WASD y mira alrededor con el ratón" | Ha andado 6 m (horizontal, acumulado) **y** ha girado la cámara 90° (acumulado) | `Talking`; `Happy` |
| 3 | Ir a una isla | "¿Ves esa isla? Ve nadando o en bote…" + consejos al nadar ("Nadar gasta estamina…") o al sentarse en el bote ("Rema con W y S…") | El jugador está dentro del radio de una isla + 1,5 m (a pie, nadando o en bote) | `Point` hacia la isla más cercana al faro; `Happy` |
| 4 | Recolectar | "Golpea árboles y arbustos… madera y fibra" | `PlayerGatherer.OnGatherResult` con `Gathered` de Madera o Fibra | `Talking`; `Happy` |
| 5 | Mochila | "Pulsa Tab o I para abrir la mochila" | La ventana de inventario está abierta (`GameHud.Mode`) | `Talking`; `Happy` |
| 6 | Craftear | "Vuelve al faro y usa la mesa de trabajo con E…" | `PlayerCrafting.OnCraftResult` con `Crafted` | Vuela a la mesa más cercana (`Speed`) y al llegar `Point`; `Happy` y vuelve a la lámpara |
| 7 | Cargar la lámpara | "Esta lámpara es el corazón del faro. Trae Aceite de Luz…" | `OilLamp.OnLocalLoadResult` con `Loaded` (o `Full`: ya sabe cargarla) | `Point` a la boca de carga; `Happy` |
| 8 | Atardecer | "Se pone el sol… Defiende el faro: el haz los quema, el remo golpea y la linterna los aturde" | Llega la noche (`OnPhaseChanged` → `Night`) | `Scared` |
| 9 | Primera noche | "¡Ya vienen! Aguanta hasta el amanecer…" | Amanece (`Night` → `Dawn`) sin haber perdido la noche | `Scared`; al amanecer `Scared = false` y `Happy` |

Al cumplir un paso, Vela dice una línea de "hecho" ("¡Eso es!", "¡Tierra firme!"…) durante 3,2 s (o hasta pulsar F) y pasa al siguiente. Al terminar: "Ya sabes lo básico. Estaré en la lámpara. ¡Buena guardia!".

**Reglas de orden:**

- Los pasos de día (2–7) van en orden, pero **lo que el jugador ya hizo por su cuenta se salta sin decir nada** (por ejemplo, si recolecta antes de llegar al paso 4).
- **La noche manda:** con el atardecer (`Dusk`) o el aviso "la noche llega" (`OnNightApproaching`) se interrumpe el paso de día y se pasa al 8; al hacerse de noche, al 9. Tras el amanecer vuelve al primer paso de día que falte.
- Si los pasos de día se acaban antes del atardecer, Vela dice "Aprovecha el día: junta materiales antes de que anochezca" y calla hasta el atardecer.
- **Noche perdida** (`NightRetry.OnCollapseStarted`): Vela, asustada, dice "Uf, esta vez ganó la Bruma… ¡Otra vez!". La noche se repite desde el amanecer y los pasos 8 y 9 vuelven a quedar pendientes.
- Un jugador que entra con la partida ya de noche hace el saludo y pasa directo al paso 9.

**Animación de Vela** (parámetros del Animator de la ficha):

- `Talking = true` mientras "dice" la línea (0,045 s por letra, entre 1,5 y 5 s). Después el bocadillo sigue visible, pero ella calla.
- `Point` al señalar la isla, la mesa o la lámpara (antes la gira hacia el objetivo).
- `Happy` al completar un paso.
- `Scared` en los pasos 8 y 9 y con la noche perdida. Al asustarse se reinician los triggers `Point` y `Happy` para que no queden cargados.
- `Speed` en m/s mientras vuela (3 m/s) a la mesa y de vuelta. La raíz se mueve por código, sin root motion.
- Su luz puntual se apaga si está a más de 30 m de la cámara (límite de 8 luces de [[style]] §2.2).

## Saltar, guardar y reiniciar

| Qué | Cómo |
| --- | --- |
| Seguir (saludo y líneas de "hecho") | **F** (mando: cruceta arriba) |
| Saltar el tutorial | **F1** dos veces en 4 s (mando: cruceta abajo). La primera pulsación pregunta "¿Saltamos el tutorial? Pulsa F1 otra vez." |
| Se guarda | `PlayerPrefs`, clave `FaroALaDeriva.Tutorial.VelaDone` = 1 al terminar **o** al saltarlo. Las partidas siguientes no lo repiten. Si se sale a mitad, la próxima partida empieza otra vez desde el saludo |
| Reiniciar (editor) | Menú **Faro a la Deriva > Tutorial > Reiniciar tutorial de Vela** (en Play también lo empieza de nuevo). Hay otra opción para marcarlo como hecho |
| Reiniciar (CLI) | `FaroALaDeriva.UI.VelaTutorialDebug.Restart()` o `ResetSaved()` |

Las teclas son rutas del Input System en `VelaTutorialConfig` (`continueBindings`, `skipBindings`), así que se puede cambiar el mando sin tocar código. No se usa Intro porque en el mapa `Player` es `Attack`. El menú de ajustes con un botón "Repetir tutorial" es de F6.

Después del tutorial, Vela **se queda en la lámpara**, quieta y sin hablar (`keepVelaAfterTutorial`). Así las tareas de zonas y humores la tienen a mano.

## Red

- **Todo es local.** Cada instancia crea su propia Vela y su propio tutorial, según las acciones de su jugador. Vela no tiene `NetworkObject`. El tutorial solo escucha eventos y lee estado; nunca cambia estado de red.
- **El host no fuerza nada**: no hay RPC ni estado de tutorial en red. Si uno ya lo hizo y otro no, cada uno ve lo suyo. Lo que un jugador ve de Vela en su pantalla no lo ven los demás (todos ven a "su" Vela en la misma lámpara).
- Eventos por jugador que solo llegan a su instancia: recolección, crafteo y carga de la lámpara. El ciclo día/noche y la noche perdida llegan a todas.
- **Entrada tarde:** el tutorial se engancha cuando el jugador local está listo (`GameHud.Bind`). Vela aparece cuando existe la lámpara (`OilLamp.Main`) y se mueve a la escena `Mar`: se descarga con ella.
- **MPPM:** en el editor, el principal y los clones **comparten los PlayerPrefs** (mismo registro de Windows). Si uno termina el tutorial, los demás lo verán hecho en su **siguiente** partida. Con jugadores reales en PCs distintos no pasa.

## Archivos

| Qué | Dónde |
| --- | --- |
| Lógica de pasos | `Assets/_Game/Scripts/UI/Vela/VelaTutorial.cs` (clase normal creada por `GameHud`: `Bind`, `Unbind`, `Tick`) |
| Vela en el mundo | `Assets/_Game/Scripts/UI/Vela/VelaActor.cs` (se añade con `AddComponent` a la copia del prefab) |
| Bocadillo | `Assets/_Game/Scripts/UI/Vela/VelaSpeech.cs`, `velaBubble` en `Assets/_Game/UI/Hud.uxml`, `.vela-*` en `Hud.uss` |
| Ajustes | `Assets/_Game/Scripts/UI/Vela/VelaTutorialConfig.cs` → `Assets/_Game/Data/UI/VelaTutorialConfig.asset`, enlazado desde `HudConfig.velaTutorial` |
| Textos | `UiTexts`, cabeceras "Vela: tutorial (F3-15)" y "Vela: pasos del tutorial" |
| Pruebas | `Assets/_Game/Scripts/UI/Vela/VelaTutorialDebug.cs`, órdenes `Vela*` de `HudDebug.SendToClones`, menú `Assets/_Game/Scripts/UI/Editor/VelaTutorialMenu.cs` |
| Constructor | `ArtSource/UI/VelaTutorialBuilder.cs` (idempotente, solo assets: no toca escenas ni prefabs) |

Orden de constructores: `HudBuilder` (si hace falta) → `VelaBuilder` (prefab, de @personajes) → `VelaTutorialBuilder`.

```
unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/UI/VelaTutorialBuilder.cs" --entry "VelaTutorialBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 120
```

## Gancho para otras tareas

- `GameHud.Instance.Vela.Say(texto, segundos, asustada)`: Vela dice una línea suelta por encima del tutorial (o sin él). Lo usarán los mensajes al llegar a una zona nueva y los humores de la noche al atardecer (tareas futuras). Los textos irán en `UiTexts`.
- Eventos locales `VelaTutorial.OnStepChanged`, `OnStepCompleted` y `OnTutorialEnded(saltado)` para audio y VFX.

## Pruebas

Probado el 2026-11-23 en el editor (escenario MPPM "DosJugadores"), con las herramientas de depuración de cada sistema. Sin errores del juego en la consola del principal ni del clon. En el clon solo aparece `GetBool can only be called from the main thread`, que sale de MPPM y Photon y no tiene que ver con el tutorial.

**Sin red** (`StartOfflineTest`):

- Saludo: Vela sale de la lámpara y se pone junto al jugador. El bocadillo apunta a ella. F (`Continue`) pasa las dos líneas.
- Paso 2: andar 6 m (`BoatDebug.WalkTo`) y girar la cámara 120°. Línea de "hecho" y paso 3.
- Paso 3: nadar hacia la isla más cercana. Sale el consejo de nado; al llegar, "¡Tierra firme!". Lejos del faro, Vela vuelve a la lámpara y el bocadillo pasa a fijo.
- Paso 4: talar una palmera con el hacha (`GatherDebug.GoTo` + `Press`). Paso 5: abrir la mochila (`HudDebug.Toggle`).
- Paso 6: Vela vuela a la mesa y la señala. `CraftingDebug.Craft(1)` cumple el paso.
- Paso 7: `OilLampDebug.Prepare` + `GoToLamp` + `PressInteract`.
- Pasos de día hechos: "Aprovecha el día…" y silencio. `CycleDebug.SetPhase(2)` pasa al paso 8 (`Scared`); `SetPhase(3)`, al 9; `SetPhase(0)` lo completa y termina el tutorial. Queda guardado (`PlayerPrefs` = 1).
- Salir y volver a entrar: no se repite y Vela queda quieta en la lámpara.
- `Restart` + F1 una vez: pide confirmación. F1 otra vez: lo salta y lo guarda.
- Noche perdida (`DefeatDebug.Collapse`): "Uf, esta vez ganó la Bruma…". Tras repetir la noche desde el amanecer, vuelve al paso de día que faltaba, con la primera noche pendiente.

**MPPM, 2 jugadores** (host + clon que se une después):

- Cada instancia tiene su Vela junto a su propio jugador y su propio tutorial.
- El host avanza el saludo y el clon sigue en él.
- El host craftea: solo marca el paso en el host. El clon craftea (`CraftingDebug.SendToClones("Craft", 1)`): solo marca el suyo.
- El atardecer y la noche del host llegan a los dos: ambos pasan a los pasos 8 y 9. Al amanecer, los dos completan la noche y vuelven a sus pasos de día pendientes.
- El host salta el tutorial y el clon sigue con el suyo sin problemas.
- El clon ya entra tarde (se une a la partida creada) y no peta. **No probado:** un clon que entra con la partida ya de noche. Por código, hace el saludo y pasa al paso 9.

**Escala:** el bocadillo mide 500 px de referencia dentro de `PanelSettings_Hud` (1920×1080, escala con la pantalla). En 1280×720 queda a 2/3, con el texto a unos 15 px. En 2560×1440, a 4/3. Las capturas son a 1920×1080.

**No probado:** con mando, en una build, y las teclas F/F1 pulsadas de verdad (en las pruebas se usaron las mismas funciones que llaman las teclas).

![[vela-tutorial-noche.png]]

## Pendientes

- **@audio:** sonido de Vela al hablar (gorjeo corto por línea, con `OnStepChanged` o al cambiar el texto), campanita en `OnStepCompleted`, y la estela de chispas en `TrailAnchor` (ficha de [[Vela]]).
- **@personajes:** clip de entrar y salir de la lámpara (ahora la raíz escala de 0 a 1 en 0,3 s). Si el modelo definitivo es más grande, revisar `scale` en `VelaTutorialConfig`.
- **F6 (ajustes):** botón "Repetir tutorial" (llama a `VelaTutorial.ResetSaved` y `StartTutorial`), y que las teclas de los textos ("WASD", "Tab o I", "E") salgan de la configuración de controles cuando se puedan reasignar.
- **Humores y zonas:** usar `Say(...)`. No se hacen en F3-15.
