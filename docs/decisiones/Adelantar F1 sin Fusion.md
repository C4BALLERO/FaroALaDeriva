---
tipo: decision
fecha: 2026-11-04
estado: vigente
tags: [decision, proceso]
---

# Adelantar F1 sin Fusion

## Contexto
El 4 de noviembre es la fecha del hito F1, pero F0 no está cerrada. Faltan dos tareas `@humano`:
- **F0-04:** importar el SDK de Fusion 2. La descarga no funciona desde el navegador del agente.
- **F0-07:** packs del Asset Store.

La regla de [[PROGRESS]] es no empezar una fase sin cerrar la anterior.

## Decisión
Se adelantan **F1-02** (guardafaros) y **F1-05** (escena `Mar`), que no dependen de Fusion. Las dos se hacen con placeholders: el modelo del guardafaros se arma con primitivas, siguiendo [[style]], hasta que haya packs.

El resto de F1 espera al SDK.

## Por qué
- **Esperar sin hacer nada:** descartado. Retrasa el hito y no hay nada más en F0 que el agente pueda hacer.
- **Prototipo jugable sin red:** descartado. El movimiento habría que rehacerlo con Fusion, y es trabajo que se tira.
- **Las dos tareas elegidas** son trabajo que se conserva: el Animator, la ficha, las variantes de color y la escena del mar siguen sirviendo cuando llegue Fusion.

## Consecuencias
- Cuando se importen los packs de F0-07, hay que cambiar el modelo placeholder del guardafaros por el definitivo. El prefab, el Animator y los parámetros se mantienen.
- F1-01, F1-03, F1-04, F1-06, F1-07 y F1-08 siguen bloqueadas hasta que se cierre F0-04.

← [[PROGRESS]] · [[GDD]]
