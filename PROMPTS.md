# Prompts para Claude Code — Faro a la Deriva

## 1. Instalación (una sola vez)

1. Descomprime este paquete en la **raíz de tu proyecto de Unity** (donde están las carpetas `Assets/` y `ProjectSettings/`). Debe quedar así:

```
FaroALaDeriva/
├── Assets/
├── ProjectSettings/
├── CLAUDE.md
├── PROMPTS.md
├── docs/               ← bóveda de Obsidian
│   ├── 00 Inicio.md    ← índice
│   ├── GDD.md
│   ├── PROGRESS.md     ← checklist
│   ├── credits.md
│   ├── design/characters/   ← fichas de personajes
│   ├── devlog/         ← una nota por día
│   ├── decisiones/
│   ├── bugs/
│   ├── adjuntos/       ← capturas
│   ├── plantillas/     ← Personaje, Devlog, Bug, Decisión
│   └── .obsidian/      ← configuración (carpetas de plantillas, adjuntos y notas diarias)
└── .claude/
    └── agents/
        ├── red-gameplay.md
        ├── enemigos-ia.md
        ├── mundo.md
        ├── personajes.md
        ├── ui.md
        ├── audio-vfx.md
        └── qa.md
```

2. Abre una terminal en esa carpeta y ejecuta `claude`.
3. Escribe `/agents`: deben aparecer los 7 agentes. Si no aparecen, revisa que la carpeta se llame exactamente `.claude/agents/`.
4. Añade estas líneas al `.gitignore` del proyecto (para no subir el estado de tus ventanas de Obsidian):

```
docs/.obsidian/workspace*.json
docs/.obsidian/cache
```

### Obsidian

1. Abre Obsidian → **Abrir carpeta como bóveda** → elige la carpeta `docs/` del proyecto (no la raíz: así Obsidian no indexa los miles de archivos de Unity).
2. Abre `00 Inicio`: desde ahí llegas a todo. Los enlaces en gris son notas que los agentes todavía no crearon.
3. Ya viene configurado:
   - **Plantillas** (Ajustes → Plugins principales → Plantillas): carpeta `plantillas`.
   - **Nota diaria**: carpeta `devlog`, formato `AAAA-MM-DD`, con la plantilla Devlog.
   - **Adjuntos**: las imágenes que pegues van a `adjuntos`.
   Si algún plugin aparece desactivado, actívalo en Ajustes → Plugins principales.
4. Claude Code lee y escribe estas notas directamente como archivos; no necesitas ningún plugin ni conexión extra.
5. Puedes marcar tú mismo en `PROGRESS` las tareas `@humano` que termines; Claude respetará tus cambios.
6. Opcional: la **vista de grafo** muestra cómo se conectan personajes, decisiones y devlogs.

---

## 2. Primer prompt (arranque del proyecto)

Copia y pega esto en la primera sesión:

```
Lee CLAUDE.md, docs/PROGRESS.md y docs/GDD.md completos.

Eres el orquestador de este proyecto. Antes de empezar:
1. Confirma que ves los 7 agentes de .claude/agents/ y que puedes operar el Editor de Unity.
2. Resúmeme en 5 líneas qué juego es, la fecha de entrega y cómo vas a repartir el trabajo entre los agentes.
3. Dime qué tareas @humano de la fase F0 tengo que hacer yo y los pasos exactos de cada una.

Después espera mi confirmación y empieza con la primera tarea pendiente siguiendo el ciclo de CLAUDE.md.
```

---

## 3. Prompt de cada sesión (el que usarás todos los días)

```
Continúa con docs/PROGRESS.md: toma la siguiente tarea pendiente, delégala al agente de su área, haz que qa la revise, ciérrala y sigue con la siguiente.
Para después de 3 tareas, o antes si una tarea es @humano o queda bloqueada, y dame un resumen de 3 líneas.
```

Para avanzar de a una tarea (más control):

```
Haz solo la siguiente tarea de docs/PROGRESS.md con su agente y qa. Muéstrame el resultado antes de cerrarla.
```

---

## 4. Prompts útiles

**Retomar después de un bloqueo:**
```
Lee "Bloqueos" en docs/PROGRESS.md. Ya resolví esto: <qué hiciste>. Quita el bloqueo y continúa.
```

**Reportar un bug que encontraste jugando:**
```
Bug: <qué pasó, cómo reproducirlo, en host o cliente>. Añádelo a la tabla Bugs con su área. Si bloquea el hito actual, arréglalo ahora con el agente que corresponda y qa; si no, déjalo para F6-09.
```

**Pedir algo a un agente directo (fuera de la checklist):**
```
Usa el agente personajes para proponerme 3 versiones de la ficha de Vela. No crees prefabs todavía.
```

**Revisión general (una vez por semana):**
```
Usa el agente qa para revisar todo lo hecho esta semana contra CLAUDE.md: reglas de red, carpetas, ScriptableObjects y consola. Dame la lista de problemas ordenada por gravedad, sin corregir nada todavía.
```

**Si vas atrasado:**
```
Compara la fecha de hoy con las fechas de cada fase en docs/PROGRESS.md. Si voy atrasado, propónme qué tareas mover a "Si sobra tiempo" para llegar al 10 de diciembre. No cambies nada hasta que yo apruebe.
```

**Fin del día:**
```
Cierra la sesión: actualiza Estado actual y el Registro de sesiones, escribe la nota de hoy en docs/devlog/ con la plantilla Devlog (con las capturas del día), haz commit y dime cuál es la siguiente tarea para mañana.
```

**Usar tus propias notas de Obsidian:**
```
Lee las notas que escribí en docs/ desde ayer (devlog, ideas o comentarios en las fichas) y dime qué cambia para las próximas tareas. Si alguna idea cambia el diseño, propón la nota de decisión antes de tocar nada.
```

**Resumen de la semana para la presentación:**
```
Lee los devlogs de esta semana en docs/devlog/ y escribe docs/Resumen semana <N>.md con lo logrado, capturas embebidas y lo que falta. Enlázalo desde 00 Inicio.
```

---

## 5. Consejos

- Los agentes trabajan **de a uno**. No pidas dos áreas en paralelo: se pisan en las escenas de Unity.
- Si una sesión se pone muy larga, usa `/clear` y vuelve a pegar el prompt de cada sesión: todo el contexto está en `docs/PROGRESS.md`.
- Prueba el juego tú mismo al final de cada fase. `qa` revisa el código, pero solo tú sabes si es divertido.
