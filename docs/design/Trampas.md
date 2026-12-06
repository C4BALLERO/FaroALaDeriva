---
tipo: diseño
fecha: 2026-12-06
tarea: F4-09
estado: vigente
tags: [combate, trampas, faro, cubierta, red, datos]
---

# Trampas

Trampas que se colocan en la cubierta del faro (tarea F4-09). Reglas del [[GDD]]: «Piedra → pisos del faro, trampas», «2. Taller → herramientas y armas de metal, trampas» y «Trampas que se colocan en plataformas alrededor del faro: púas, redes…». Los espejos y las campanas son de otras tareas. Estado en [[PROGRESS]].

## Recetas (mesa del Taller, piso 2)

| Receta | Resultado | Ingredientes | Mesa | Piso | Zona |
| --- | --- | --- | --- | --- | --- |
| 150 | Trampa de púas (300) ×1 | 4 Piedra + 3 Metal + 2 Madera | Taller | 2 | 1 |
| 151 | Trampa de red (301) ×1 | 6 Fibra + 2 Madera + 2 Piedra | Taller | 2 | 1 |

Las trampas se apilan de 5 en 5 (categoría `Trap`). Zona 1: con el Taller construido ya se pueden hacer; así las que se ponen en la Zona 1 siguen en el faro al pasar a la Zona 2 (el faro es el mismo).

## Números

| | Púas | Red |
| --- | --- | --- |
| Usos | 30 (uno por eco dañado en cada pinchazo) | 5 (uno por cada vez que atrapa) |
| Efecto | 10 de daño cada 0,75 s a cada eco encima (×2 dentro de una luz) | Aturde (inmoviliza) 3,5 s a los ecos encima que no estaban aturdidos |
| Rearme | 0,75 s | 5 s desde que atrapa |
| Radio de contacto | 0,5 m + mitad del cuerpo del eco | 0,55 m + mitad del cuerpo del eco |

Una Chispa (30 de vida) cae con 3 pinchazos. El Ahogado se aturde la mitad (1,75 s: `stunDurationScale` 0,5). Los jefes son inmunes al aturdido: la red no gasta usos con ellos.

Límite: **12 trampas a la vez en todo el faro** (`TrapConfig.maxTraps`). Las rotas dejan hueco.

## Colocación

- Selecciona la trampa en la barra rápida (1–6 o rueda). Sobre la cubierta aparece el modelo translúcido en la casilla que apuntas, a 1,6 m delante en la dirección de la cámara: **verde** = vale, **rojo** = no vale.
- **Clic izquierdo** la coloca. Con una trampa en la mano el clic no ataca ni recolecta.
- Rejilla de 1 m en el espacio local del faro. Una casilla vale si la trampa cabe entera dentro de la barrera, no pisa la torre, la lámpara, la mesa, el cofre ni la escalera del piso 2 (`LighthouseDeckLayout`) ni el cabrestante del amarre del bote (`TrapConfig.extraObstacles`: no está en el layout de los ecos), está libre, el jugador está sobre la cubierta (no en el piso de arriba, nadando ni en el bote) y a menos de 3 m.
- El host valida la petición (RPC del jugador), gasta una unidad de la ranura seleccionada y crea la trampa con `Runner.Spawn`. Si no vale, el jugador recibe el motivo (`PlayerCombat.OnTrapPlaceResult`).
- No hay forma de recogerlas: se quedan hasta que se rompen.

## Qué le pasa a cada eco

| Eco | Púas | Red |
| --- | --- | --- |
| Chispa de cubierta | Sí, al pisarlas | Sí |
| Ahogado | Sí, cuando ya está en la cubierta (no mientras se iza) | Sí, la mitad de tiempo |
| Bebedor de Luz | Solo si baja a la cubierta: bebiendo en la lámpara o caído por un aturdido. Volando por encima, no | Igual; atrapado se suelta de la lámpara |
| Trepador | Solo púas **en el borde**: si asoma por la pared justo debajo de unas púas, le pinchan las garras | No: la red está en el suelo de la cubierta y él en la pared (si lo aturdiera, caería al agua) |
| Jefes | No pisan la cubierta | Inmunes |
| Jugadores | Nunca | Nunca |

Los ecos que saltan el borde, nadan o están en una isla no tocan las trampas.

**Botín:** las muertes por trampa **no dan botín**, igual que las del haz: solo hay botín si el golpe final es de un jugador (ver [[Combate]]). Así no se puede «cultivar» botín sin jugar.

## Red y guardado

- Cada trampa es un `NetworkObject` sin `NetworkTransform`: la casilla y los usos van en `[Networked]`. Quien entra tarde las ve en su sitio y con su desgaste.
- El modelo se cuelga del faro en cada instancia: sigue al faro cuando flota o navega.
- Al cambiar de zona no pasa nada: el faro y sus trampas siguen.
- Al perder una noche no se devuelven las trampas gastadas (como los inventarios).
- Gancho para el guardado (F4-13): `DeckTrap.CaptureSave(lista)` devuelve `TrapSaveEntry` (id del item, casilla, usos y posición local) y `DeckTrap.HostRestore(runner, config, lista)` las vuelve a crear.

## Visual (placeholder)

- **Púas:** tablón oscuro, 9 púas de acero claro y un marco rojo óxido con emisión (se ve de noche).
- **Red:** malla de 10 cuerdas, 4 lastres de piedra y un marco de cuerda clara con emisión.
- **Desgaste:** se pierden púas o cuerdas a medida que se gastan los usos, lo que queda se oxida y el marco se apaga. Al dispararse, las púas saltan y la red se encoge. Rota: se aplasta y desaparece a los 0,6 s.
- Pendiente: modelo final e icono de inventario en estilo [[Dirección Rubber Hose]] (@personajes y @ui). Hoy la barra rápida usa el color de relleno.

## Código y datos

- `Assets/_Game/Scripts/Traps/`: `TrapData`, `TrapConfig`, `TrapPlacement` (rejilla y reglas), `TrapContacts` (dónde pisa cada eco, una vez por tick), `DeckTrap` (red y efecto en el host), `DeckTrapVisual`, `TrapPlacementPreview` (local), `TrapDebug`.
- `PlayerCombat`: con una trampa seleccionada lee el clic (`GetInput`) y pide `RPC_RequestTrap`; el host valida en `HostPlaceTrap`.
- Datos: `Assets/_Game/Data/Traps/` (`TrapConfig`, `Trampa_Puas`, `Trampa_Red`), items y recetas nuevos, `CombatConfig.traps`.
- Prefabs: `Assets/_Game/Prefabs/Traps/` (`TrampaPuas`, `TrampaRed` y sus `_Visual`).
- Constructor: `ArtSource/Gameplay/Traps/TrapsBuilder.cs` (no abre escenas).

## Eventos para UI y audio

`DeckTrap.OnTrapPlaced`, `OnTrapTriggered`, `OnTrapBroken`, `OnUsesChanged` (todas las instancias) y `PlayerCombat.OnTrapPlaceResult` (solo quien la pidió). `TrapPlacementPreview.OnPreviewChanged` para un aviso «[Clic] Colocar».
