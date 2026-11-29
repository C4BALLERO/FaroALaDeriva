---
tipo: diseño
fecha: 2026-11-29
tarea: F4-04
escena: Assets/_Game/Scenes/Mar.unity
estado: vigente
tags: [mundo, zonas, islas, niebla, luz, oleadas, red, navegacion]
---

# Zonas

Paso de la Zona 1 (Aguas Tranquilas, noches 1–5) a la Zona 2 (Archipiélago Hundido, noches 6–10), tarea F4-04. Zonas del [[GDD]] ("Contenido" → Zonas); colores de [[style]] §1.6 y niebla §1.11. El faro navega con el [[Mapa del Timón]] ([[Navegación del faro]]); las islas salen del generador de [[Islas procedurales]]. Decisión: [[Paso de zona dentro de la Bruma]]. Estado en [[PROGRESS]].

![[zona1-a-zona2.png]]

*El faro cruza hacia el Archipiélago Hundido con un compañero al timón: la Bruma del borde se cierra y las islas de la Zona 1 se apagan detrás.*

![[zona2-niebla-noche.png]]

*Zona 2 de noche: niebla azul verdosa `#30484F`, una isla de cementerio de barcos (mástil y costillar) y otra de ruinas (columna y muro de ladrillo), con los ecos en las islas.*

## Cómo se pasa de zona

1. **Desbloqueo.** La Medusa Madre cae a manos de los jugadores (`BossPhases.OnHostDefeated`, solo host) y se desbloquea la Zona 2. Si se retira al amanecer, no cuenta. Aviso para todos ("La Medusa Madre ha caído: el Timón ya tiene la carta del Archipiélago Hundido") y Vela lo comenta.
2. **Carta.** La carta del timón dice "Siguiente zona: Archipiélago Hundido (bloqueada: derrota a la Medusa Madre)" y, desbloqueada, "(carta abierta: fija rumbo al borde)". Aparece un destino más, **Rumbo al Archipiélago Hundido**, a 70 m del centro de la zona en el rumbo 20°. Se elige como una isla (A/D, clic o doble clic en la carta) y se zarpa con W o "Zarpar". Solo de día, como siempre.
3. **Cruce.** El faro navega hacia el borde todo lo que dejan las islas y ahí se para. Desde que sale, la **Bruma se cierra durante 14 s**: la niebla se acerca hasta 1–16 m, se agrisa (`#73828F`), el horizonte desaparece y la luz y el mar empiezan a tirar hacia la Zona 2 (mezcla al 50 %). Durante el cruce no se puede cambiar de rumbo (responde `Blocked`); sí se puede echar el ancla.
4. **Entrada.** Con la Bruma cerrada y el faro parado, el host cambia de zona **donde esté el faro**: las islas de la Zona 1 desaparecen dentro de la niebla y salen las de la Zona 2 alrededor del faro. Quien esté a más de 16 m del faro (en una isla, nadando o en el bote) vuelve a su punto del faro. Aviso "Entráis en el Archipiélago Hundido" y Vela: "Mira esas ruinas... aquí hubo una ciudad antes de la Bruma. En los barcos varados hay vetas de metal: llévalo al Taller."
5. **Se abre la niebla.** En 14 s la niebla vuelve a su distancia y la luz termina de pasar a la de la Zona 2.

Por qué así y no anclar en un borde lejano: las islas de la Zona 1 rodean al faro con su radio libre de casco y casi nunca dejan una recta hasta fuera. Ver [[Paso de zona dentro de la Bruma]].

## Datos de cada zona

`ZoneProfile` (un asset por zona en `Assets/_Game/Data/World/Zones/`) y `ZoneCatalog.asset` con las zonas en orden y las reglas del cruce.

| Dato | Zona 1 | Zona 2 |
| --- | --- | --- |
| Asset | `Zona1_AguasTranquilas` | `Zona2_ArchipielagoHundido` |
| Noches | 1–5 | 6–10 |
| Islas | `IslandGenConfig` (tropical + 2 fijas) | `IslandGenConfig_Zona2` (ruinas y cementerio de barcos, sin fijas: F4-05) |
| Recursos | `ResourceNodeLayout` | `ResourceNodeLayout_Zona2` (vetas de metal) |
| Luz por fase | `DayNightLighting` | `DayNightLighting_Zona2` (`LP_Z2_*`) |
| Oleadas | `WaveSchedule` | `WaveSchedule_Zona2` (`Oleada_Z2_N6..N10`) |
| Jefe que abre la siguiente | Medusa Madre (`MedusaMadre_Jefe`) | Capitán de Niebla (vacío hasta F4-11) |
| Sal de la semilla | 0 (semilla base tal cual) | 2 |

| Cruce (`ZoneCatalog`) | Valor |
| --- | --- |
| Bruma que se cierra | 14 s (`fogInSeconds`) |
| Niebla que se abre | 14 s (`revealSeconds`) |
| Niebla en lo más espeso | 1–16 m, color de la fase mezclado al 40 % con `#73828F` |
| Cielo en lo más espeso | 80 % niebla |
| Vuelta al faro | Jugadores a más de 16 m |

## Islas de la Zona 2

Mismo generador y mismas reglas que la Zona 1 (colocación, alcance a nado, pendientes, marcadores); cambia el bioma de cada isla y sus piezas. Cada isla elige bioma con su propio stream: **ruinas de ciudad** o **cementerio de barcos** (50/50).

| Bioma | Piezas | Material |
| --- | --- | --- |
| Ruinas | Muro de ladrillo roto (tramos de distinta altura y ladrillos sueltos), columna en pie (plinto, fuste octogonal, capitel o tambor roto), columna caída en tambores, losas | Ladrillo `#985C48` (el `#A0563F` de la guía, algo apagado: con la exposición se veía naranja), piedra `#9A9488` |
| Cementerio de barcos | Casco varado de costado y escorado (proa o popa, con tablones perdidos), costillar, mástil con verga, cañón | Madera podrida `#5B4636`, metal oxidado `#7A6A5E` |
| Las dos | Rocas, matas de musgo y alguna palmera superviviente (15 %) | Arena gris `#9C9281`, cima de verdín `#5E8C7A`, roca `#7F7A70`, musgo `#4F6B55` |

Colliders: muro y casco con `MeshCollider`, columna y mástil con cápsula, columna caída y cañón con `MeshCollider` convexo; losas y costillar sin collider. Todo en `Assets/_Game/Art/Environment/Islands/Zona2/` (Simple Lit, colores planos) y mallas en `IslandBiomeMeshes`.

**Comprobación (`ZonesVerify.Verify`, 300 semillas base, centro desplazado a (34,2; 94)):** sin diferencias de hash al repetir, 4–6 islas, como mucho 5.423 triángulos por campo (presupuesto de [[style]]: 8.000 por pieza), pendiente transitable máxima 35,9°, terreno a 17,7 m o más del faro, 731 islas de ruinas y 770 de cementerio. Piezas: 862 muros, 852 columnas, 158 losas, 1.409 cascos, 636 mástiles, 383 costillares, 591 cañones.

### Metal

`Nodo_Metal_Veta.prefab` (variante de `Nodo_Roca_Veta` con la veta en óxido `#9A6A52`, `M_Real_VetaMetal.mat`, sin amarillo) y `Nodo_Metal.asset`: 1 Metal por golpe, 4 golpes, **pico de madera** (nivel 1), vuelve a los 360 s. En la Zona 2 el segundo marcador de recurso de cada isla es siempre una veta (`ensureMetal`) y el resto sale árbol 35 %, roca 30 % o veta 35 %. Con 300 semillas: de 4 a 19 vetas por partida, media 9,1 (unos 36 de Metal por pasada; las recetas 11–13 y 53 piden 17 en total). Las recetas de metal se desbloquean al **llegar** a la Zona 2 (`PlayerCrafting.UnlockedZone` lee la zona del mar). Probado: golpe con el pico de madera a una veta, +1 Metal.

## Luz, niebla y mar

Perfiles `LP_Z2_*` (copias de los de la Zona 1 con el tinte de la zona, §1.6):

| Fase | Cambios |
| --- | --- |
| Día | Niebla `#B7C6C2` de 32 a 200 m, cénit `#6FA6AE`, horizonte medio hacia la niebla, sol `#F6E4C8`, ambiente verdoso, mar `#2E8580` / `#1E5A5E`, saturación −8 |
| Amanecer / Atardecer | Niebla `#B6B1B8` / `#A89BA0`, horizonte y mar algo más grises, saturación −6 |
| Noche | Niebla `#30484F` (la de la guía), ambiente, cielo y mar azul verdosos |

`DayNightLighting` mezcla, además de las fases, la config de la zona de origen y la de destino durante el cruce y aplica el banco de Bruma. Cada instancia lo calcula desde el estado de red (`CrossingStartTick`, `EnteredTick`): lo mismo en todas y en la entrada tardía.

## Oleadas de la Zona 2

`WaveSchedule_Zona2` (solo su lista de noches; las reglas de aparición siguen siendo las del `WaveSchedule` de la escena). Hasta que existan los ecos nuevos, más Chispas y Trepadores. Los **huecos** son tandas con un grupo sin prefab (el spawner los ignora): basta con poner el prefab.

| Noche | Ecos (Chispas + Trepadores) | Huecos |
| --- | --- | --- |
| 6 | 10 + 3 | Bebedor de Luz ×2 (75 s), Ahogado ×1 (110 s) |
| 7 | 15 + 4 | Bebedor ×2, Ahogado ×2 |
| 8 | 18 + 5 | Bebedor ×3, Ahogado ×2 |
| 9 | 24 + 5 | Bebedor ×3, Ahogado ×3 |
| 10 | 11 + 4 | Bebedor ×2, Ahogado ×2 y **jefe** a los 150 s sin prefab (Capitán de Niebla) |

Qué oleada toca (`NightWaveDirector.WaveFor`): la del calendario de la zona del faro y la noche que toque en esa zona (`ZoneDirector.ResolveWaveNight`):

- Mientras el jefe de la zona siga vivo, las noches de más **repiten la del jefe** (en la Zona 1, la Medusa vuelve en la noche 6, 7… hasta que caiga). Así la campaña no se queda sin salida si se retira al amanecer.
- Con el jefe derrotado pero sin cruzar, las noches de más repiten las de la zona creciendo (como antes).
- Si se llega a una zona antes de su primera noche (depuración), sale la primera.

Probado (sin red): Zona 1 bloqueada → noche 6 = `Oleada_Z1_N5`; desbloqueada → noche 6 = `Oleada_Z1_N1` ×1,1; Zona 2 → noches 2 y 6 = `Oleada_Z2_N6`, 10 = `N10`, 11 = `N6` ×1,1. Noche 6 real en la Zona 2: `Oleada_Z2_N6` con 13 ecos. El combustible de la noche usa la zona del mar (`LighthouseState`: 60 por noche en la Zona 2).

## Red

- **Solo viaja la semilla.** `IslandField` guarda `BaseSeed` (la de la partida), `Zone`, `ZoneOrigin` y `Seed` (la de la zona actual). En la Zona 1, `Seed` = `BaseSeed` y las islas salen en el origen: **los hashes de la Zona 1 no cambian** (300 semillas comparadas antes y después de F4-04, islas y nodos: 0 distintas). En la Zona 2, `Seed` = mezcla SplitMix de base, zona y sal, y las islas se generan alrededor de `ZoneOrigin`. Al entrar cambian las tres cosas en el mismo tick; nodos, cofres, NavMesh y ecos de isla ya se rehacían al cambiar la semilla.
- **`ZoneDirector`** (`NetworkBehaviour` en el objeto `IslandField` de `Mar.unity`): `UnlockedZone`, `PreviousZone`, `EnteredTick`, `CrossingStartTick`, `ZoneSerial`. Solo escribe el host, en `FixedUpdateNetwork`. Avisos por RPC fiable: `OnZoneUnlocked`, `OnZoneEntered` (HUD y Vela en `GameHud`).
- **Carta y timón:** el destino del borde se calcula en local en todas las instancias (índice 900, `NavDestinationKind.ZoneEdge`). El host elige el punto de parada (`LighthouseNavigation.PlanZoneEdge`) y lo comparte en el viaje.

## Probado (2026-11-29)

Escenario MPPM `DosJugadores` (Bootstrap), arrancado una vez para la prueba sin red y otra tras recompilar.

**Sin red:** Medusa Madre derrotada con `BossDebug.KillAsPlayer` en la noche 5 → "zona 2 desbloqueada"; carta con el destino del borde y los textos de la siguiente zona; cruce real (el faro navega 14 m, Bruma cerrada en 14 s, entrada a los 17 s) → islas de la Zona 2 alrededor del faro, 32 nodos (8 vetas), NavMesh y 22 ecos de isla; noche 6 con `Oleada_Z2_N6` y luz de noche de la Zona 2; jugador en una isla a 45 m → vuelve al faro al saltar de zona; aviso y línea de Vela en pantalla. Sin errores en consola.

**En red (anfitrión + clon):** el clon toma el timón, elige el borde en la carta y zarpa (RPC). El cruce se ve igual en los dos (banco 0,59 / 0,64 a la misma hora). Tras entrar, host y clon tienen la misma zona, centro, semilla (`670191589`), hash de islas (`0xB3B0440BFA3D2DE2`), hash de nodos y destinos. **Entrada tardía:** el clon sale y vuelve a entrar ya en la Zona 2: mismo estado, islas, nodos y luz. Sin errores nuevos en el host ni en el clon (solo los avisos de siempre de "input buffer was full" y, en el clon, "Asset Database is set to Read Only" de cuando se reconstruyeron assets con el clon abierto).

**No probado:** el cruce con el Trepador o la Medusa a bordo (no se navega de noche), 3–4 jugadores, el bote con gente durante la entrada (se baja al remero y vuelve al faro; el bote se queda en el mar de la zona anterior), echar el ancla a mitad del cruce (el código entra en la zona donde se pare), un cruce en el atardecer (el faro echa el ancla al atardecer y la zona cambia donde se pare, ya de noche).

## Depuración

`FaroALaDeriva.World.Zones.ZoneDebug.` para `script eval`:

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Zona, desbloqueo, cruce, semillas, islas y biomas, hash de islas y nodos, luz mezclada, borde y faro |
| `DefeatGateBoss()` | Host | Mata al jefe vivo de la zona como un jugador o, sin jefe, la da por derrotada |
| `Unlock(2)` | Host | Desbloquea la Zona 2 |
| `SailToNextZone()` | Host | Rumbo al borde con las reglas del timón (de día) |
| `JumpToZone(2)` | Host | Entra ya en la Zona 2 alrededor del faro, sin viaje |
| `SendToClones("Dump")` | Editor MPPM | El clon escribe su `Dump` en su consola (también `Unlock`, `JumpToZone`) |

Scripts del editor (fuera de `Assets/`): `ArtSource/Environment/Zones/ZonesBuilder.cs` (crea los datos y engancha `ZoneDirector`; idempotente), `ZonesVerify.cs` (`Verify`, `Preview`, `Shot`) y `ZoneHashBaseline.cs` (huella de la Zona 1 para comparar).

## Pendiente

- **F4-05 (@mundo):** las 2 islas fijas de la Zona 2 (ruinas y mina del Tío) van en `IslandGenConfig_Zona2.fixedIslands`, como en la Zona 1. Ahí, plantas de fibra (las procedurales de la Zona 2 no tienen) y cofres.
- **F4-07 / F4-08 (@ia):** poner los prefabs del Bebedor de Luz y del Ahogado en los grupos vacíos de `Oleada_Z2_N6..N10` (tandas "hueco F4-07" y "hueco F4-08").
- **F4-11 (@ia):** prefab del Capitán de Niebla en `Oleada_Z2_N10.boss` y su `BossData` en `Zona2_ArchipielagoHundido.gateBoss` (abrirá la Zona 3 cuando exista su `ZoneProfile`).
- **Zona 3:** un `ZoneProfile` más en el catálogo; el cruce ya funciona igual.
- **@audio:** sonido del banco de Bruma y de la entrada (eventos `ZoneDirector.OnZoneEntered`, `OnZoneUnlocked`; `CrossingStartTick` para el cruce).
- **@red:** el bote vacío lejos del amarre se queda en el mar de la zona anterior (se puede botar otro). Y `PlayerMovement.ReturnToSpawn` en el cambio de zona lo hace el host: el cliente recibe la corrección (un salto).
- **Arte:** piezas de ruina y naufragio hechas con primitivas; si se hacen realistas como el resto del entorno ([[Entorno realista con texturas]]), sustituir las mallas de `IslandBiomeMeshes`. El Cerro Tunari aún no está en la escena (el rumbo de salida, 20°, debería apuntar a él).

← [[PROGRESS]] · [[Navegación del faro]] · [[Islas procedurales]] · [[Oleadas nocturnas]] · [[GDD]]
