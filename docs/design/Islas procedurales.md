---
tipo: diseño
fecha: 2026-11-05
tarea: F4-01
escena: Assets/_Game/Scenes/Mar.unity
estado: vigente
tags: [faro, mundo, islas, procedural, red]
---

# Islas procedurales

Versión mínima del generador de islas de la tarea F4-01, adelantada por [[Adelantar islas y enemigos]]. Alrededor del faro aparecen de 4 a 6 islas de la Zona 1 (Aguas Tranquilas) a las que se llega nadando. Cada isla trae marcadores vacíos para recursos, cofres y aparición de enemigos. Mundo y reglas de red en el [[GDD]]; colores y presupuesto en [[style]]; agua en [[Mar]].

> [!info] Islas fijas (F3-11)
> Desde F3-11 el generador instancia primero las dos islas especiales fijas de la Zona 1 (índices 0 y 1) en sitios reservados de `IslandGenConfig.fixedIslands`, y las procedurales las esquivan (7 m entre orillas) y pueden usarlas para el alcance a nado. Sin islas fijas en la config, el resultado es el mismo que antes. Ver [[Islas fijas de la Zona 1]].

![[islas-procedurales.png]]

*Semilla 45: el faro y 6 islas, vistos desde 30 m de altura (captura en edición).*

![[islas-jugador-en-isla.png]]

*El jugador sale del faro por la rampa, nada unos 10 m, sube por la playa y llega a la cima de la isla.*

## Cómo funciona

- **Solo se sincroniza la semilla.** `IslandField` es un objeto de red de escena en `Mar.unity`. Tiene `[Networked] int Seed`. El host la elige en `Spawned`: una aleatoria por partida o `fixedSeed` si la config tiene `useFixedSeed`. Cada instancia genera las islas en local en cuanto ve la semilla (en `Spawned` y, por si llega tarde, en `Render`). Un cliente que entra tarde genera igual. Las islas no tienen `NetworkObject` y no flotan.
- **Determinista.** Todo sale de `IslandRandom`, un SplitMix64 propio (no se usa `UnityEngine.Random` ni `System.Random`). La semilla pasa por el mezclador para que dos semillas consecutivas no den islas repetidas. Cada isla usa su propio stream derivado.
- **Hash para comparar instancias.** Es un FNV-1a de 64 bits sobre posiciones, vértices, piezas y marcadores, redondeados al milímetro. Sale en consola como `[Islas][Host|Client] seed=… hash=0x…`, desactivable con `logGeneration`.

## Colocación

- La orilla de cada isla queda **a 15–35 m del borde del faro** (radio del borde: 7 m). Sale a 15,2–34,5 m en 300 semillas.
- **Alcance a nado.** El jugador sale por la rampa del faro (pie en `rampExit` = (8,2, −8,2)). Cada isla tiene que estar a ≤ 30 m nadando de la rampa, rodeando el casco, o de otra isla ya colocada; en tierra se recupera la estamina. Con 100 de estamina a 5/s y nado a 2 m/s salen 40 m, así que quedan 10 m de margen.
- Las islas no se solapan: entre orillas hay al menos 7 m. Ni siquiera la playa sumergida llega a 14 m del centro del faro, así que el faro puede balancearse sin chocar.
- La colocación es por rechazo: si no caben todas, se colocan menos, y eso también es determinista.

## Piezas de layout

Cada isla es `Isla_NN` (`ProceduralIsland`). Cuelgan de ella `Base`, `Piezas/` y `Marcadores/`; cada pieza lleva `IslandPiece` con su tipo.

| Pieza | Forma | Collider | Material |
| --- | --- | --- | --- |
| Base | Terreno polar con orilla irregular (3 armónicos). Cima con 4 anillos sobre el agua, playa sumergida a 24° hasta −2,6 m y zócalo a 60° hasta −6 m | `MeshCollider` | Arena `#E9D3A6` y vegetación `#4E8A45` (por altura) |
| Roca | Icosaedro deformado (20 tris). La mitad en la orilla, medio sumergidas | `MeshCollider` convexo | Roca `#8C8478` |
| Palmera | Tronco pentagonal curvado e inclinado hacia fuera; 6–8 hojas plegadas de dos caras | `CapsuleCollider` | Madera `#8A5A3B` y palmera `#3F7F4A` |
| Arbusto | 2–3 icosaedros | Ninguno (se atraviesa) | Palmera `#3F7F4A` |

No hay amarillo. Los materiales usan Simple Lit con colores planos, sin especular y compatibles con el SRP Batcher.

**Tamaños:** de 8 a 20 m de diámetro en la línea de agua; la cima mide de 0,20 a 0,30 veces el radio.

## Subir desde el agua

El nadador flota con los pies a 1,3 m bajo la ola y sale del agua por encima de 0,7 m de profundidad (F1-08). La playa sube sin cortes desde −2,6 m, con 24° bajo el agua y como mucho 36° en tierra. El `slopeLimit` es de 45°, y en 300 semillas ningún triángulo transitable pasa de 40°.

**Prueba:** el jugador salió del agua a 19,3 m del faro (`sale del agua`, estamina 62) y llegó caminando a la cima, a 1,84 m de altura.

## Marcadores

`IslandMarker` es un objeto vacío con tipo `Resource`, `Chest` o `EnemySpawn`, `IslandIndex` e `Index`. Se apoya en el suelo transitable (≥ 0,3 m sobre el mar) y mira hacia fuera. Se colocan **antes** que la decoración, para que siempre quepan.

| Tipo | Cantidad por isla |
| --- | --- |
| `EnemySpawn` | 2–4, nunca menos de 2 |
| `Resource` | 3–6, con 1,1 m de radio libre (ver [[Nodos de recursos]]) |
| `Chest` | 1 si el radio es ≥ 6 m; si no, con un 50 % de probabilidad |

Como todas las instancias generan lo mismo, el host puede nombrar un marcador por `(IslandIndex, Index)` sin sincronizar objetos. Se buscan con `IslandField.Instance.Islands[i].GetMarkers(tipo, lista)` y el evento `OnGenerated` avisa cuando están listos.

## Rendimiento

- Cada isla tiene de 400 a 1.100 triángulos; el campo entero, como mucho 5.400 (presupuesto de [[style]]: 8.000 por pieza y 400.000 por escena).
- Cada isla se combina con `StaticBatchingUtility.Combine` al generarse, y `IslandField` borra las mallas cuando se va.
- Todavía sin LOD: las islas están a menos de 60 m y la niebla las cubre desde 40 m.

## Archivos

- **Scripts:** `Assets/_Game/Scripts/World/Islands/`.
  - `IslandField`: red, solo la semilla.
  - `IslandGenerator`: colocación y construcción.
  - `IslandMeshes`: piezas.
  - `IslandRandom`: el PRNG.
  - `IslandMarker`, `IslandPiece` y `ProceduralIsland`.
  - `IslandGenConfig`: los datos.
- **Datos:** `Assets/_Game/Data/World/IslandGenConfig.asset` (número de islas, distancias, tamaños, pendientes, piezas, marcadores, semilla fija opcional).
- **Materiales:** `Assets/_Game/Art/Environment/Islands/M_Isla_*.mat`.
- **Builder:** `ArtSource/Environment/Islands/IslandFieldBuilder.cs`. Es idempotente y añade `IslandField` a `Mar.unity`. Orden: `MarBuilder` → `PlayerBuilder` → `LighthouseBuilder` → `BootstrapBuilder` → `IslandFieldBuilder`.
- **Comprobación y captura:** `ArtSource/Environment/Islands/IslandFieldVerify.cs`. `Verify` recorre 300 semillas y comprueba determinismo, pendientes, distancias y marcadores; `Capture` hace la captura.

> [!info] Zonas (F4-04)
> Desde F4-04 el generador tiene biomas (`IslandGenConfig.biomes`): la Zona 2 usa ruinas de ciudad y cementerio de barcos con piezas propias (`IslandBiomeMeshes`). Sin lista de biomas (Zona 1) no gasta aleatorios nuevos: los hashes de la Zona 1 no cambian. Al pasar de zona `IslandField` regenera las islas con la semilla y el generador de la zona alrededor del faro. Ver [[Zonas]].

## Pendiente (F4)

- Zona 3 (roca volcánica y cristal) y arrecife y coral en las procedurales. Zona 2: hecha en F4-04 ([[Zonas]]).
- LOD y culling de islas lejanas cuando haya más islas o estén más lejos.
- Arte definitivo: sustituir las piezas por las de un pack low-poly (variantes de prefab) si se compra uno.
- Si el faro deriva (fases futuras), las islas tendrán que ir por zonas o regenerarse alrededor del ancla.
- Cofres sobre los marcadores `Chest` de las procedurales. Las islas fijas ya tienen cofres de botín (`IslandChest`, ver [[Islas fijas de la Zona 1]]): bastaría ponerlos sobre estos marcadores. Los nodos de recurso ya se colocan y se recolectan en red: ver [[Nodos de recursos]].

← [[00 Inicio]] · [[GDD]] · [[style]] · [[Mar]] · [[Islas fijas de la Zona 1]] · [[Zonas]]
