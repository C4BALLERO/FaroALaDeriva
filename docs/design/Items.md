---
tipo: diseño
fecha: 2026-11-06
tarea: F2-03
estado: vigente
tags: [faro, items, recursos, inventario, datos]
---

# Items

Definición de datos de los items (tarea F2-03). Cada item es un `ItemData` (ScriptableObject) en `Assets/_Game/Data/Items/` y todos están en el catálogo `ItemDatabase.asset`. Recursos y usos según el [[GDD]] §2 Recolección; estado de la tarea en [[PROGRESS]]. Colores de relleno tomados de la paleta de [[style]].

## Tabla de items

| Id | Nombre | Asset | Categoría | Pila | De dónde sale | Para qué sirve | Color sin icono |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Madera | `Madera.asset` | Recurso | 50 | Árboles, restos flotantes | Construcción básica, botes | `#8A5A3B` |
| 2 | Piedra | `Piedra.asset` | Recurso | 50 | Rocas de islas | Pisos del faro, trampas | `#8C8478` |
| 3 | Metal | `Metal.asset` | Recurso | 50 | Naufragios, ruinas | Herramientas, armas, engranajes | `#7D8A96` |
| 4 | Fibra | `Fibra.asset` | Recurso | 50 | Plantas, algas | Cuerdas, vendas | `#4E8A45` |
| 5 | Aceite de Luz | `AceiteDeLuz.asset` | Recurso | 50 | Medusas luminosas, cristales, enemigos derrotados | Combustible del faro, munición de linterna | `#FFC93C` |
| 6 | Cristal | `Cristal.asset` | Recurso | 50 | Islas de la Zona 3 | Herramientas y armas de nivel alto | `#9DB8E0` |
| 7 | Perla de Bruma | `PerlaDeBruma.asset` | Recurso | 50 | Jefes, cofres raros | Mejoras de alto nivel | `#D9D2E6` |
| 100 | Hacha de madera | `HachaMadera.asset` | Herramienta | 1 | Herramienta inicial provisional (hasta el crafteo, F2-08) | Talar árboles: 2 de madera por golpe en vez de 1 | `#9A6A3C` |
| 101 | Pico de madera | `PicoMadera.asset` | Herramienta | 1 | Herramienta inicial provisional | Picar rocas: sin pico no sale piedra | `#7A6A5E` |
| 102 | Red de pesca | `RedMadera.asset` | Herramienta | 1 | Herramienta inicial provisional | Recoger restos flotantes: 2 de madera por golpe en vez de 1 | `#C9B48A` |
| 110 | Hacha de metal | `HachaMetal.asset` | Herramienta (nivel 2) | 1 | Taller, piso 2 (receta 11, zona 2) | +1 por golpe y 20 % más rápida. Ver [[Pisos del faro]] | `#7A8794` |
| 111 | Pico de metal | `PicoMetal.asset` | Herramienta (nivel 2) | 1 | Taller, piso 2 (receta 12, zona 2) | +1 por golpe, 20 % más rápido, abre nodos de nivel metal | `#66727D` |
| 112 | Red de metal | `RedMetal.asset` | Herramienta (nivel 2) | 1 | Taller, piso 2 (receta 13, zona 2) | +1 por golpe y 20 % más rápida | `#8C99A6` |
| 150 | Remo-garrote | `RemoGarrote.asset` | Arma | 1 | Arma inicial provisional (hasta el crafteo, F2-08) | Golpe corto, ancho y rápido; aparta a los ecos | `#A0703F` |
| 151 | Arpón | `Arpon.asset` | Arma | 1 | Solo depuración por ahora (`CombatDebug.GiveWeapons`) | Golpe largo, estrecho y lento | `#6E7C88` |
| 152 | Linterna | `Linterna.asset` | Arma (de luz) | 1 | Mesa de trabajo (receta 52: 4 Madera + 3 Fibra + 2 Aceite de Luz) | Cono que aturde a los ecos; gasta Aceite de Luz. Ver [[Linterna]] | `#8F7650` |
| 153 | Espada de faro | `EspadaFaro.asset` | Arma | 1 | Taller, piso 2 (receta 53, zona 2) | Golpe rápido y fuerte (20 de daño, 2,2 m, 80°). Ver [[Pisos del faro]] | `#A9B4BE` |
| 300 | Trampa de púas | `TrampaPuas.asset` | Trampa | 5 | Taller, piso 2 (receta 150, zona 1) | Se coloca en la cubierta: pincha a los ecos que la pisan. Ver [[Trampas]] | `#9AA3AB` |
| 301 | Trampa de red | `TrampaRed.asset` | Trampa | 5 | Taller, piso 2 (receta 151, zona 1) | Se coloca en la cubierta: inmoviliza unos segundos a los ecos. Ver [[Trampas]] | `#B89A6A` |

Los números de combate de las armas (daño, alcance, arco, cadencia…) no están en el `ItemData`: van en su `WeaponData` (`Assets/_Game/Data/Weapons/`). Ver [[Combate]].

Las herramientas (100–102) y las armas (150–151) ya se craftean en la mesa de trabajo del piso 1 (F2-08): recetas y costes en [[Crafteo]].

Igual con las herramientas: el tipo (hacha, pico, red) y el nivel van en su `ToolData` (`Assets/_Game/Data/Tools/`). Ver [[Nodos de recursos#Herramientas (F2-07)]]. La «Red de pesca» es la red de nivel madera (aro de madera y malla de cuerda).

El amarillo queda reservado a la luz ([[style]]): solo el Aceite de Luz lo usa. El Cristal va en azul pálido para no confundirse con el cian de los núcleos de eco.

## Reglas de los ids

- **0 = espacio vacío.** Ningún item puede tener id 0.
- **Los ids no se cambian ni se reutilizan nunca:** el inventario en red y las partidas guardadas guardan solo el id.
- **Herramientas (100–149):** id = 100 + (nivel − 1) × 10 + (tipo − 1), con tipo 1 hacha, 2 pico y 3 red. Madera: 100, 101 y 102. Metal: **110–112** (F3-12). Quedan reservados **120–122** (cristal, Zona 3); el resto del rango, libre.
- Rangos reservados: **1–99** recursos, **100–149** herramientas de recolección (F2-07), **150–199** armas (F3-07: 150 remo-garrote, 151 arpón; F3-08: 152 linterna; F3-12: 153 espada de faro), **200–299** consumibles (vendas, bombas de luz), **300–349** trampas (F4-09: 300 púas, 301 red; categoría `Trap` = 4, datos en `TrapData`).
- `ItemDatabase` avisa en la consola (al editarla) de huecos vacíos, ids 0 y ids duplicados.

## Cómo se usa en código

- `ItemData`: id, nombre visible, descripción, categoría (`Resource`; `Tool` = 1 para las herramientas de [[Nodos de recursos]]; `Weapon` = 3 para las armas de [[Combate]]; `Consumable` reservada sin lógica), pila máxima, icono (vacío por ahora) y color de relleno.
- `ItemDatabase.TryGet(id, out item)`: busca en O(1). Acceso global: `NetworkLauncher.Instance.Settings.itemDatabase` (el asset `NetworkSessionSettings` ya lo carga Bootstrap). También se puede poner un campo `ItemDatabase` en el componente que lo necesite y asignarlo en su builder. Sin `Resources.Load`.
- `ItemStack` (`ItemId`, `Count`, `IsEmpty`, `WithCount`): un espacio de inventario. Id y cantidad van empaquetados en un solo `uint` (4 bytes, una palabra de Fusion; con dos campos separados el weaver de Fusion ocuparía 8). Apto para `[Networked]` y `NetworkArray`. Lo usa el inventario en red: ver [[Inventario]] (F2-04).
- Los assets los crea o corrige `ArtSource/Gameplay/Items/ItemsBuilder.cs` (idempotente: si un item ya existe solo fuerza id y categoría; el resto se edita en el Inspector).
