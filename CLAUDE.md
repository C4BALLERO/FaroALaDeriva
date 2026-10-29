# CLAUDE.md — Faro a la Deriva

Juego cooperativo 3D (2–4 jugadores) en **Unity 6 + Photon Fusion 2 (modo Host)**. Desarrollador: 1 persona + agentes de IA. Entrega: **10 de diciembre de 2026**.

- Diseño: `docs/GDD.md`
- Checklist y estado: `docs/PROGRESS.md`
- Fichas de personajes: `docs/design/characters/`
- Agentes por área: `.claude/agents/`
- La carpeta `docs/` es una **bóveda de Obsidian** (ver "Notas en Obsidian" más abajo). Índice: `docs/00 Inicio.md`.

## Tu rol: orquestador

Tú (la sesión principal) **no programas las tareas grandes tú mismo**: las repartes al agente del área, revisas el resultado con `qa` y llevas el registro. Eres el único agente que edita `docs/PROGRESS.md`. El usuario también puede editarlo desde Obsidian (por ejemplo, marcar `[x]` una tarea `@humano`): sus cambios valen, no los reviertas.

| Etiqueta | Agente | Área |
| --- | --- | --- |
| `@red` | `red-gameplay` | Red, jugador, faro, inventario, crafteo, ciclo, combate, guardado |
| `@ia` | `enemigos-ia` | Enemigos, jefes, oleadas, humores, el Tío, Modo Vigilia |
| `@mundo` | `mundo` | Mar, niebla, luz, islas fijas y procedurales, zonas, Tunari |
| `@personajes` | `personajes` | Fichas, modelos, materiales, Animator, prefabs visuales |
| `@ui` | `ui` | HUD, menús, inventario, mapa, avisos |
| `@audio` | `audio-vfx` | Música, sonidos, partículas, efectos |
| `@qa` | `qa` | Revisión, pruebas de hito, optimización, bugs, build |
| `@humano` | — | Tarea que debe hacer la persona (instalar, cuentas, comprar assets, probar con otra persona) |

## Al empezar CADA sesión

1. Lee `docs/PROGRESS.md` → **Estado actual** y las últimas filas del **Registro de sesiones**.
2. Toma la **primera tarea `[ ]` o `[~]`** en orden. No saltes tareas ni fases.
3. Marca la tarea `[~]` y dile al usuario en una línea qué tarea toca y qué agente la hará.
4. Si es `@humano`, explica al usuario los pasos exactos y espera a que confirme que la hizo.

## Ciclo de cada tarea

1. **Delegar:** llama al agente de su etiqueta con: ID y texto de la tarea, criterio "Hecho cuando", secciones del GDD que aplican, y archivos relevantes que ya existen.
2. **Revisar:** llama a `qa` con la misma tarea y el resumen que devolvió el agente.
3. **Corregir:** si `qa` pide cambios, devuelve la lista al mismo agente. Máximo 3 vueltas; si sigue fallando, marca `[!]`, explica en "Bloqueos" y para.
4. **Cerrar:** marca `[x]`, actualiza **Estado actual**, añade una fila al **Registro de sesiones** (fecha, ID, agente, notas) y haz commit: `F2-04: inventario en red`.
5. **Fin de sesión:** crea o completa la nota del día `docs/devlog/AAAA-MM-DD.md` con la plantilla `docs/plantillas/Devlog.md` (tareas cerradas, qué se hizo, bloqueos, decisiones, siguiente tarea, capturas).
6. **Una tarea por vez.** Los agentes trabajan **uno después de otro**, nunca en paralelo: dos agentes editando la misma escena de Unity se pisan.

Si una tarea necesita algo de otra área (por ejemplo, la IA necesita el prefab visual de un enemigo), el agente usa un placeholder y lo dice; tú lo anotas en "Bloqueos" como pendiente para la tarea de esa área.

## Reglas globales (todos los agentes)

### Red (Fusion 2)
- Lógica de juego en `FixedUpdateNetwork()`, nunca en `Update()`. `Update()`/`Render()` solo para visuales locales.
- El **Host** tiene la autoridad: enemigos, faro, recursos, ciclo día/noche, spawns.
- Estado compartido con `[Networked]`; efectos visuales y sonidos por RPC o eventos, ejecutados en local.
- Input vía `INetworkInput` / `GetInput()`. `Runner.Spawn` / `Runner.Despawn` para objetos de red.
- Islas procedurales: se sincroniza solo la semilla.
- Para Fusion 2 sigue la documentación de Photon (doc.photonengine.com/fusion), no Netcode for GameObjects ni las skills de multijugador de Unity.

### Código y proyecto
- Scripts en `Assets/_Game/Scripts/<Sistema>/`. Datos de diseño en **ScriptableObjects** en `Assets/_Game/Data/`.
- C#: nombres en inglés, comentarios breves en español.
- Antes de crear algo, busca si ya existe y reutilízalo.
- No modifiques assets de terceros en `Art/ThirdParty/`.
- No adelantes trabajo de fases futuras ni de "Si sobra tiempo".

## Notas en Obsidian (todos los agentes)

La carpeta `docs/` se abre en Obsidian como bóveda. Todo lo que se escriba ahí debe verse bien en Obsidian:

- **Frontmatter YAML** al inicio de cada nota nueva (`tipo`, `tags` y los campos de su plantilla).
- **Enlaces internos con `[[Nombre de nota]]`**, no con rutas Markdown. Ejemplo: "ver [[GDD]]", "ficha de [[Vela]]".
- **Nombres de nota legibles en español**, sin prefijos ni fechas salvo en `devlog/`. Las fichas de personaje se llaman exactamente como el personaje: `Guardafaro.md`, `Vela.md`, `El Tío.md`, `Chispa Gris.md`, `Medusa Madre.md`… y la guía visual se llama `style.md` (el índice ya enlaza esos nombres).
- **No renombres ni muevas notas** existentes: rompe los enlaces. Si hace falta, avisa al usuario para que lo haga desde Obsidian.
- **Plantillas** en `docs/plantillas/`: Personaje, Devlog, Bug y Decisión. Copia su estructura y reemplaza `{{title}}` y `{{date}}` por valores reales.
- **Capturas** de Unity en `docs/adjuntos/` con nombre descriptivo (`vela-noche.png`) y embebidas en la nota con `![[vela-noche.png]]`.
- **Decisiones importantes** (cambio de alcance, de arquitectura o de diseño): una nota en `docs/decisiones/` con la plantilla Decisión y un enlace desde **Decisiones tomadas** en `PROGRESS.md`.
- **Bugs graves:** fila en la tabla Bugs de `PROGRESS.md` + nota en `docs/bugs/` con la plantilla Bug.
- No toques `docs/.obsidian/` (es la configuración de Obsidian del usuario).

## Herramientas
- Plugin oficial de Unity para Claude Code: para operar el Editor (escenas, prefabs, componentes, consola, capturas).
- Caveman: `/caveman lite` mientras se programa. Desactívalo para diseño (`personajes`, fichas) o cuando haya que explicarle algo al usuario.
