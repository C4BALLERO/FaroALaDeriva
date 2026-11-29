---
tipo: diseño
fecha: 2026-11-29
tarea: F4-05
escena: Assets/_Game/Scenes/Mar.unity
estado: vigente
tags: [mundo, islas, zona2, cofres, recursos, tio, red]
---

# Islas fijas de la Zona 2

Las dos islas especiales fijas del Archipiélago Hundido (tarea F4-05): las **Ruinas de la ciudad hundida** y la **Mina del Tío**. El [[GDD]] pide "2 islas especiales fijas (con historia y una receta clave)" por zona y "una mina en ruinas con el altar del Tío". Funcionan igual que las [[Islas fijas de la Zona 1]]: aparecen siempre en su sitio cuando el faro entra en la zona ([[Zonas]]), y las [[Islas procedurales]] las esquivan. Arte realista con texturas ([[Entorno realista con texturas]]) y paleta de la Zona 2 y de la mina en [[style]] §1.6.

![[zona2-ruinas.png]]
*Ruinas de la ciudad hundida de día, desde el lado del faro: arco y estela en la plaza enlosada, columnata (dos columnas ya en el agua), casa en ruinas con el cofre y restos de madera flotando.*

![[zona2-mina-tio.png]]
*Mina del Tío: peñasco de mineral rojo con la galería entibada, raíles y vagonetas con mineral, vigas, la caseta en ruinas y el cofre (ya abierto en la prueba).*

![[zona2-altar-tio.png]]
*Dentro de la galería: el altar del Tío (banco de piedra, mesa de ofrendas con aguayo, velas y cuencos) con el placeholder del Tío sentado. Render de edición, sin niebla.*

## Las dos islas

Los centros se miden desde el centro de la zona, que es donde está el faro al entrar. El giro de cada isla es el rumbo de su centro, así que el −Z local mira al faro. Las dos quedan lejos del rumbo de salida (20°) y se llega a ellas en el [[Bote de remos]] o nadando desde la rampa.

| | Ruinas de la ciudad hundida | Mina del Tío |
| --- | --- | --- |
| Id (`FixedIsland.IslandId`) | `Z2_Ruinas` | `Z2_MinaTio` |
| Centro | (8,0; −45,3), a 46 m del faro, rumbo 170° | (46,4; 12,4), a 48 m, rumbo 75° |
| Orilla (radio) | 11,8–17,0 m (media 14,1) | 13,2–17,8 m (media 15,4) |
| Huella | 25,2 m | 26,0 m |
| Meseta | 1,6 m de alto, plana hasta el 55 % del radio | 1,1 m, plana hasta el 58 % |
| Pendiente transitable máx. | 27,7° | 25,0° |
| Nado desde la rampa | 22,9 m | 27,4 m (límite 30) |
| Triángulos LOD0 (todo: terreno, piezas, nodos, cofre) | 30.013 | 32.138 (altar y placeholder incluidos) |

- **Presupuesto.** [[style]] §2.1 da 50.000 triángulos por isla especial, y las dos quedan por debajo.
- **Materiales.** Pasan de 6, igual que en la Zona 1:
  - piezas nuevas: `M_Real_Z2_*` (caliza, muro, roca de la mina, aguayo, cera y llama);
  - terreno: arena y verdín de la Zona 2;
  - el resto viene de los nodos, el cofre y las rocas y palmeras realistas.
- **Rendimiento.** Las piezas (`IslandPiece`) tienen LOD0 y LOD1, y las dos llevan `IslandPiece`. El `LODGroup` de `Piezas` muestra el LOD0 hasta el 30 % de pantalla (unos 90 m) y el LOD1 hasta el 1 %. Todo se combina con static batching al instanciar. Los nodos, el cofre y el altar quedan fuera. La única luz es la de las velas.

### Ruinas de la ciudad hundida

- **Desembarco:** por la playa del lado del faro (−Z).
- **Plaza** en lo alto, enlosada:
  - el **arco** de la puerta de la ciudad, que mira al faro;
  - la **estela** con una inscripción en relieve, que es el sitio de la historia.
- **Columnata del este:**
  - en tierra, una columna en pie con capitel, una rota y un muñón;
  - dentro del agua, dos columnas más: la ciudad sigue bajo el mar.
- **Columna caída** en tambores, en la plaza.
- **Casa en ruinas** al oeste: un muro con ventana y una esquina en L. El cofre está dentro.
- **Nodos (10):**
  - 3 vetas de metal;
  - 1 roca apilada y 1 roca con veta (piedra);
  - 1 árbol tropical y 2 restos flotantes (tablones y barril) junto a la orilla del faro (madera);
  - 2 plantas de fibra.
- **Ecos:** 3 marcadores `EnemySpawn`.
- **Decoración:** 2 palmeras supervivientes, 5 matas de musgo y 4 rocas realistas.

### Mina del Tío

- **Explanada** de tierra delante de un **peñasco de mineral rojo** (unos 13 × 10 m y 8 m de alto). Ocupa la parte de atrás de la isla.
- **Boca de la mina:** mira al faro, con un entibado de madera y un cartel colgado.
  - La **galería** mide 3,5 m de ancho, 3 m de alto y 6 m de fondo.
  - Al fondo, un derrumbe la ciega.
  - Dentro está el **altar del Tío**.
- **Raíles** desde la boca hasta la playa: una vagoneta con mineral sobre la vía y otra volcada junto a la orilla.
- **Más piezas:** una pila de vigas, un barril, la caseta de los mineros en ruinas y el cofre en la explanada.
- **Nodos (9):**
  - **6 vetas de metal**, al pie del peñasco y en la orilla;
  - 1 roca apilada;
  - 1 planta de fibra;
  - 1 resto flotante (madera).
- **Ecos:** 3 marcadores `EnemySpawn` en la explanada y a los lados. Ninguno está dentro de la galería.
- **Decoración:** 6 rocas realistas (4 tapan el pie del peñasco) y 3 matas de musgo.

## El altar del Tío (sitio preparado)

Es el objeto `Altar_Tio`, hijo de la isla. No es una pieza, así que no se combina. Lleva el componente **`TioAltarSite`**, que no tiene lógica ni red:

| Parte | Qué es |
| --- | --- |
| `Visual` | Malla `Z2_Altar_Tio`: tarima, banco con respaldo, mesa con aguayo (magenta, verde y naranja, sin amarillo), 9 velas con llama y 2 cuencos. 764 tris |
| Colliders | 3 `BoxCollider` en `Altar_Tio`: la tarima, la mesa de ofrendas y el banco con el respaldo. Probado: el jugador entra en la galería y la mesa lo para |
| `Ancla_Tio` | Asiento del banco, a 0,6 m del suelo. Su +Z mira a la boca de la mina |
| `PuntoOfrenda` | Sobre la mesa, a 0,75 m |
| `Luz_Velas` | Luz puntual naranja `#FF8A3D`, 7 m de alcance, sin sombras. Las velas de la mina entran en las 8 luces de [[style]] |
| `Tio_Placeholder` | **Placeholder**: figura sentada y cuadrada hecha con primitivas, con cuernos y ojos naranjas. Sin colliders |

- **F4-06** (@personajes): poner el modelo del Tío ([[El Tío]]) como hijo de `Ancla_Tio` y borrar `Tio_Placeholder`.
- **F4-12** (@ia): la lógica de ofrendas y bendiciones.
  - Añadir un `IInteractable` en `Altar_Tio`, que ya tiene los colliders, y usar `OfferingPoint` como punto de uso.
  - El estado va en un `NetworkObject` de escena, como `IslandChestNetState`: la isla es local y se rehace al cambiar de semilla.

## Historia y receta clave (F5-10)

| Isla | `StoryId` | Sitio | Propuesta para F5-10 |
| --- | --- | --- | --- |
| Ruinas | `Z2_Ruinas_Historia` | Delante de la estela de la plaza | Inscripción de la ciudad. Receta clave: algo de metal del Taller |
| Mina | `Z2_MinaTio_Historia` | Junto al cartel de la boca de la mina | Los mineros dejaban ofrendas al Tío. Receta clave: relacionada con el Tío (ofrenda o amuleto) |

`keyRecipeId` queda vacío, como en la Zona 1. Las bitácoras y las recetas son trabajo de F5-10.

## Cofre de la Zona 2

Las dos islas usan `Cofre_Isla_Zona2.prefab`, una **variante** de `Cofre_Isla` que solo cambia el botín: `Data/World/Chests/CofreIsla_Zona2.asset`. Funciona igual que en la Zona 1: `IslandChestNetState`, el host decide y el botín sale una sola vez por partida.

| Item | Cantidad | Probabilidad |
| --- | --- | --- |
| Metal | 3–6 | 100 % |
| Madera | 3–6 | 100 % |
| Aceite de Luz | 1–3 | 75 % |
| Perla de Bruma | 1 | 25 % |

Son 4 entradas como mucho, porque el cofre guarda 4 pilas.

## Cómo encajan con el generador

- `IslandGenConfig_Zona2.fixedIslands` tiene las dos islas. Se instancian primero, con los índices 0 y 1.
- Las procedurales quedan a 7 m o más de sus orillas.
- Las fijas cuentan para el alcance a nado.
- Sus nodos toman los primeros `NodeId`.
- Solo viaja la semilla.
- **La Zona 1 no cambia:** no se tocó el generador.
- `ZonesBuilder` ya no vacía `fixedIslands` si se vuelve a ejecutar.
- La carta del Timón ([[Mapa del Timón]]) muestra los dos destinos con su nombre, "Ruinas de la ciudad hundida" y "Mina del Tío". Lo hace porque `LighthouseNavigation` lee `FixedIsland.DisplayName`.

## Pruebas (2026-11-29)

**En edición** (`FixedIslandsZona2Verify.Verify`, 300 semillas base de la Zona 2 alrededor de un centro desplazado):

- el hash de islas y el de nodos no cambian al repetir (0 diferencias);
- las fijas están siempre en su sitio con los índices 0 y 1;
- separación mínima procedural–fija de 7,0 m, sin fallos;
- salen 4–6 procedurales;
- como mucho 61 nodos de 96;
- NodeId bien y ningún resto flotante dentro de una fija;
- de 5 a 16 vetas de metal procedurales por partida, más las 9 de las fijas;
- como mucho 42.260 tris por campo;
- **Zona 1:** `ZoneHashBaseline`, con 300 semillas antes y después, da **0 líneas distintas**.

**Sin red** (escenario MPPM `DosJugadores`, `StartOfflineTest` y `ZoneDebug.JumpToZone(2)`):

- **Islas:** 7, con las dos fijas primero. NavMesh en las 7 y 3 Chispas en cada fija.
- **Carta:** los destinos "Ruinas de la ciudad hundida" y "Mina del Tío".
- **Metal:** 4 golpes con el pico de madera a una veta de la mina dan +4 Metal; la veta queda agotada (vuelve en 360 s).
- **Cofre de la mina:** +3 Metal, +6 Madera y +1 Perla de Bruma; queda vacío.
- **Galería:** se entra caminando (suelo a 1,13 m) y la mesa del altar para al jugador.
- **Bote:** remando hasta la explanada de la mina. Al bajar del bote, el jugador queda nadando a 2 m de la orilla y sale caminando.
- En la primera pasada, las Chispas de la mina tumbaron al jugador (Alma). Es el comportamiento normal de los ecos de isla.

**En red** (anfitrión + clon):

- **Mismo estado:** semilla 1235007762, hash de islas `0xF316C64C0E681296` y de nodos `0x1EDD1D7D66301621` en los dos, con las fijas en el mismo sitio.
- **Cofre de las Ruinas:** el clon lo abre con su E y recibe +5 Metal, +6 Madera y +2 Aceite de Luz. El anfitrión lo ve `Empty`, abierto por `[Player:2]`.
- **Metal:** el clon saca 4 Metal de una veta de las Ruinas. Queda agotada en las dos instancias, sin desajustes.
- **Consola:** sin errores nuevos.
  - En el anfitrión solo salen avisos previos (`last-child` en la carta, "only one active Event System").
  - En el clon, el error de siempre de MPPM (`Packages/manifest.json` del clon).

**Sin probar:**

- el clic y las teclas reales;
- 3–4 jugadores;
- entrar tarde con un cofre abierto en la Zona 2;
- llegar en el cruce real (se probó con `JumpToZone`);
- la vista de noche con la luz de las velas;
- el rendimiento medido en el Profiler.

## Depuración

`IslandChestDebug.Islands()`, `GoTo(id)`, `GoToStory(n)` y `Dump()`, y `ZoneDebug.JumpToZone(2)`, como en [[Islas fijas de la Zona 1]] y [[Zonas]]. `FixedIslandsZona2Verify` también tiene:

| Comando | Qué hace |
| --- | --- |
| `Preview(file, 0/1/2)` | Render en edición: ruinas, mina o altar |
| `PreviewAt(...)` | Igual, con la cámara donde se pida |
| `PreviewLod(...)` | Fuerza un LOD |
| `Shot(...)` | Captura en Play a `docs/adjuntos/` |

> [!note] LOD en los renders de edición
> En edición, la primera vez que una cámara temporal renderiza un `LODGroup` nuevo puede dejar las piezas sin dibujar y dibujar solo sus sombras. Con `ForceLOD` o en Play se ve bien.

## Archivos

- **Blender** (`ArtSource/Blender/Entorno/`): pasos `z2tex` y `z2` de `build_entorno.py`, con los módulos `ent_z2_tex`, `ent_z2`, `ent_z2_geo`, `ent_z2_ruinas` y `ent_z2_mina`.
  - Texturas `T_Z2Caliza_*`, `T_Z2RocaMina_*` y `T_Z2Aguayo_Color`, generadas por script, sin descargas.
  - Mallas `Realista/Meshes/Z2_*.fbx`.
- **Unity:**
  - `ArtSource/Environment/Islands/FixedIslandsZona2Builder.cs` (idempotente; no toca la Zona 1 ni `Mar.unity`) y `FixedIslandsZona2Verify.cs`;
  - `Scripts/World/Islands/TioAltarSite.cs`;
  - prefabs `Prefabs/World/Islands/Isla_Z2_Ruinas`, `Isla_Z2_MinaTio` y `Cofre_Isla_Zona2`;
  - terrenos en `Art/Environment/Islands/Fixed/Zona2/`;
  - materiales `Realista/Materials/M_Real_Z2_*` y `Islands/Zona2/M_Z2_Tio*`;
  - `IslandGenConfig_Zona2.fixedIslands`.
- **Orden de ejecución:** `build_entorno.py --step=z2tex`, después `--step=z2`, después `FixedIslandsZona2Builder.Run` y por último `FixedIslandsZona2Verify.Verify`. `ZonesBuilder` ya conserva `fixedIslands`.

## Pendiente

- **F4-06** (@personajes): el modelo del Tío en `Ancla_Tio`, quitando el placeholder.
- **F4-12** (@ia): ofrendas, bendiciones y robo en `Altar_Tio`.
- **F5-10:** bitácoras y recetas clave en los dos `IslandStoryMarker`.
- **@audio:**
  - parpadeo de `Luz_Velas`;
  - ambiente de la mina (goteo, eco);
  - "sin niebla dentro del altar" ([[style]]): hoy la niebla de la zona entra en la galería.
- **@ia:** las fijas usan los ecos generales (Chispas). Los de la Zona 2 llegan con F4-07 y F4-08.
- **Arte:**
  - el peñasco es una cúpula deformada, con una silueta bastante redonda;
  - el terreno sigue siendo low-poly de color plano, como en la Zona 1;
  - el placeholder del Tío pesa unos 4.000 tris por las primitivas de Unity, y desaparece con F4-06.
- **F4-13:** guardar los cofres abiertos de la Zona 2 por `ChestId`.

← [[Zonas]] · [[Islas fijas de la Zona 1]] · [[Islas procedurales]] · [[Nodos de recursos]] · [[El Tío]] · [[GDD]]
