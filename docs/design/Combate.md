---
tipo: diseño
fecha: 2026-11-08
tarea: F3-07
estado: vigente
tags: [faro, combate, armas, red, jugador]
---

# Combate

Combate cuerpo a cuerpo del [[Guardafaro]] (tarea F3-07, adelantada: ver [[Adelantar combate y animación de nado]]). Regla del [[GDD]] §5: **armas cuerpo a cuerpo (remo-garrote y arpón; la espada de faro es posterior)** y **los ecos reciben el doble de daño dentro del haz**. Estado de la tarea en [[PROGRESS]].

Las armas son items del inventario ([[Items]], [[Inventario]]): se equipan al seleccionarlas en la barra rápida.

## Armas

| Arma | Item (id) | Daño | Alcance | Arco | Cadencia | Velocidad del clip | Impacto | Ecos por golpe | Empuje | Golpes a una [[Chispa Gris]] (30 de vida) |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Remo-garrote | `RemoGarrote` (150) | 12 | 1,8 m | 100° | 0,6 s | ×1,2 | 0,19 s | 3 | 4 m/s | 3 |
| Arpón | `Arpon` (151) | 18 | 2,8 m | 35° | 0,9 s | ×0,8 | 0,28 s | 2 | 1,5 m/s | 2 |

- **Remo-garrote:** corto, ancho y rápido. Pega a varios ecos a la vez y los aparta.
- **Arpón:** largo, estrecho y lento. Pega fuerte a lo que tiene justo delante.
- Las dos: **×2 dentro de una luz** (`beamDamageMultiplier`), sin aturdir (`stunSeconds` = 0), recolectan a mano si no hay ecos cerca (`gathersByHand`).
- El **alcance** se mide en horizontal desde el centro del guardafaros hasta el **borde** del eco (`hurtboxRadius` de su `EnemyData`). El **arco** también cuenta el ancho del eco: basta con que su borde entre en el sector.
- **Altura:** el centro del eco puede estar como mucho 1,4 m por encima o por debajo del pecho (`CombatConfig.verticalReach`).
- El **impacto** llega a `PlayerAnimator.AttackImpactSeconds / velocidad del clip` del inicio: el mismo momento en que el arma toca en la animación.

Los números están en `Assets/_Game/Data/Weapons/RemoGarrote_Weapon.asset` y `Arpon_Weapon.asset` (`WeaponData`) y se ajustan en el Inspector. Las reglas comunes, en `Assets/_Game/Data/Combat/CombatConfig.asset`.

## Controles

| Acción | Control |
| --- | --- |
| Elegir arma | Teclas 1–6 o rueda (ranura de la barra rápida) |
| Golpear | Clic izquierdo (acción `Attack`). Mantener pulsado no repite golpes |

Arma inicial **provisional** (hasta el crafteo, F2-08): cada jugador aparece con un remo-garrote en la ranura de la tecla 1. Se apaga con `CombatConfig.giveStarterWeapon`. Para probar, `giveTestHarpoon` da también un arpón en la tecla 2 (apagado por defecto).

## Qué hace cada clic

Un solo componente lee el clic: `PlayerCombat`. Decide en el host y hace **una sola cosa por clic** (un golpe, una animación):

1. **Sin arma** en la ranura seleccionada (mano vacía, un recurso o una herramienta): recolecta ([[Nodos de recursos]], F2-06 y F2-07).
2. **Con arma:**
   - Si hay un eco vivo cerca delante (alcance del arma + 1,5 m, arco del arma + 40°): **ataca**.
   - Si no hay ecos cerca y hay un nodo de recurso al alcance: **recolecta a mano**. Así no hace falta cambiar de ranura para recoger madera.
   - Si no hay ni eco ni nodo: **ataca al aire**.
3. Mientras corre la cadencia del arma o la de recolección, los clics se ignoran.

**Herramientas (F2-07):** hacha, pico y red no son armas. Con una herramienta seleccionada el clic va siempre a la recolección (`PlayerGatherer`), aunque haya un eco delante: golpea el nodo que tenga al alcance o, si no hay ninguno, da un golpe al aire. **No hace daño a los ecos.** Para pelear hay que cambiar a la ranura del arma. Probado sin conexión y en red: con el hacha y un eco delante el eco no pierde vida; con el remo-garrote, 30 → 18. Detalle en [[Nodos de recursos#Herramientas (F2-07)]].

## Flujo en red

Todo el golpe lo simula el **host**. El cliente no lo predice.

1. El cliente manda el clic en su input (`PlayerButton.Gather`). Si se pierde un paquete, el bit dura 3 ticks.
2. El host, en `FixedUpdateNetwork`, ve la pulsación y decide (ver arriba). Si ataca:
   - sube `AttackCount` y guarda `AttackItemId` (`[Networked]`);
   - arranca el `TickTimer` del impacto y el de la cadencia.
3. **Todas las instancias** ven subir `AttackCount` en `Render` y llaman a `PlayerAnimator.PlayAttack(velocidad del arma)`.
4. Al vencer el impacto, el host busca ecos en el sector (`EnemyRegistry`). Cada eco recibe **como mucho un impacto por golpe**, los más cercanos primero, hasta el máximo del arma. Aplica `ApplyDamage(daño, DamageKind.Melee, atacante)` y, si sobrevive, el empuje.
5. Cada eco golpeado sube su `HitCount` y destella en todas las instancias (`EnemyVisual`, ya existía).
6. El host avisa del resultado solo al jugador que golpeó (RPC). Lo usan el aviso de depuración y, más adelante, la HUD.

El **arma visible** la decide cada instancia: lee la ranura seleccionada (en red) y cuelga el modelo del arma del `Hand_R_Socket`. Desde F2-07 `PlayerWeaponVisual` hace lo mismo con las herramientas: armas (`WeaponData`) y herramientas (`ToolData`) comparten la base `EquippableData` (item, velocidad del clip, modelo y ajuste en la mano).

## Reglas

- **Sin fuego amigo:** el golpe solo busca ecos, nunca jugadores.
- **El Alma no ataca** y no lleva el arma visible. Si muere entre el inicio y el impacto, el golpe se anula.
- **Nadando se puede atacar** con el arma. Los ecos no entran al agua, así que solo sirve contra los que estén en la orilla.
- **Haz del faro:** el combate pregunta a `LightBeamQuery.IsInBeam(punto)`. El haz del faro se registra mientras está activo y el remo hace ×2 (24) a un eco dentro. Ver [[Haz de luz]].
- **Linterna (F3-08):** el cono de una linterna encendida también cuenta como luz para el ×2. Con la linterna en la mano el clic no ataca: mantenerlo la enciende. Ver [[Linterna]].
- **Empuje:** aparta al eco sin sacarlo de su isla (se queda en la NavMesh).
- El arma inicial **no se duplica** al reaparecer: el host la da una sola vez por jugador y el inventario se conserva al morir.

## Comandos de depuración

Con `script eval` del Unity CLI (`FaroALaDeriva.Combat.CombatDebug.…`):

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Arma de cada jugador, golpes, arma visible, inventario y ecos. |
| `Last()` | Jugador local | Resultado del último golpe. |
| `GiveWeapons(playerId)` | Host | Da remo-garrote y arpón si no los tiene. |
| `Select(slot)` | Jugador local | Elige ranura de la barra rápida (0 = tecla 1). |
| `Press()` | Jugador local | Un clic por el input de red real. |
| `GoToEnemy(playerId)` | Host | Lleva al jugador junto al eco más cercano. |
| `TeleportTo(x, y, z, yaw)` | Host | Lleva al jugador a un punto y orientación exactos. |
| `Place(distancia, ángulo, playerId, n)` | Host | Pone el n-ésimo eco más cercano delante del jugador y lo aturde. |
| `SetForceBeam(true)` | Host | Todo cuenta como dentro del haz (prueba del ×2). |
| `SendToClones("Press")` | Editor principal | Lo ejecuta el clon de MPPM. También `Select` (con ranura), `Dump` y `Last`. |

`playerId` = `PlayerRef.PlayerId`; −1 = jugador local. En el clon, mejor `SendToClones` que `script eval` (ver [[Nodos de recursos]]).

Aviso en pantalla del daño hecho (OnGUI, provisional hasta la HUD de F2-10): `CombatConfig.showDebugNotice`. Registro en consola: `logAttacks`. Al seleccionar el jugador en la escena se dibuja el sector del arma.

## Pruebas

![[combate-remo.png]]

*Partida en red (MPPM): el anfitrión (rojo) golpea a una Chispa Gris con el remo-garrote; el clon (verde) lleva el suyo en la mano.*

**Sin conexión** (`StartOfflineTest`, 2026-11-08), con ecos aturdidos y colocados con `Place`:

- Remo-garrote: una Chispa Gris muere en 3 golpes (30 → 18 → 6 → muerta).
- Remo-garrote, alcance: eco a 1,90 m recibe; eco a 2,45 m no.
- Remo-garrote, arco: eco a 40° recibe; eco a −75° no.
- Remo-garrote, tres ecos dentro del arco: cada uno pierde 12 una sola vez (36 en total).
- Empuje: el eco golpeado se aleja unos 0,25 m.
- Haz forzado: 24 de daño (×2).
- Arpón: una Chispa Gris muere en 2 golpes (30 → 12 → muerta).
- Arpón, alcance: eco a 3,00 m recibe; eco a 3,45 m no.
- Arpón, arco: eco a 10° recibe; eco a −30° no.
- Sin arma: el clic recolecta (+1 madera) y no ataca.
- Con remo, sin ecos cerca y con árbol delante: recolecta a mano, un solo golpe.
- Con remo, eco delante y árbol delante: ataca y no recolecta.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon, 2026-11-10):

- Arma inicial: los dos jugadores aparecen con un remo-garrote en la tecla 1, y cada instancia ve el arma en la mano del otro.
- Cadencia: dos clics separados 0,48 s cuentan como un solo golpe; el siguiente clic, pasada la cadencia, es el segundo.
- El clon ataca y el anfitrión aplica el daño: la Chispa Gris baja 30 → 18 → 6 y muere al tercer golpe. Vida y muerte se ven igual en las dos instancias.
- Animación: cada golpe del anfitrión se anima en el clon y cada golpe del clon en el anfitrión, a la velocidad del arma (×1,2).
- Sin fuego amigo: los dos jugadores se golpean de frente a 1 m y ninguno pierde vida.
- Clon con remo, sin ecos cerca y con árbol delante: cada clic recolecta una vez (+1 madera) y no ataca. Con un eco delante, el clic ataca y no recolecta.
- Alma (anfitrión y clon): el clic no ataca y el arma deja de verse en las dos instancias.
- Al reaparecer, cada jugador sigue con un solo remo-garrote.
- Al cambiar de ranura, el arma aparece y desaparece en las dos instancias.

Durante la prueba el clon perdió la conexión con Photon Cloud ("Game does not exist", fallo de reconexión). La partida siguió por la conexión directa y las pruebas no se vieron afectadas. No es del combate: revisarlo en la prueba de red de F1-09.

**Sin probar:** el arpón en red (usa el mismo código que el remo), atacar nadando y el clic real de ratón (las pruebas usan `Press`, que pasa por el mismo input de red).

## Archivos

- **Scripts:** `Assets/_Game/Scripts/Combat/`.
  - `PlayerCombat`: el clic, el golpe y el arma inicial.
  - `PlayerWeaponVisual`: el arma en la mano.
  - `WeaponData` y `CombatConfig`: los datos.
  - `PlayerCombatDebugView`: el aviso OnGUI.
  - `CombatDebug`: los comandos.
  - `DamageKind.Melee` (en `DamageSource.cs`).
- **Luz:** `Assets/_Game/Scripts/Lighthouse/LightBeamQuery.cs` (`ILightBeam`, `LightBeamQuery`).
- **Clic compartido:** `Assets/_Game/Scripts/Player/IPrimaryActionRouter.cs`. `PlayerGatherer` no lee el clic si el jugador tiene un router.
- **Otros cambios:** `EnemyBrain.Knockback` y `EnemyNavigator.AddVelocity` (empuje), `PlayerInventory.TryAddToSlot` (arma en su ranura), `PlayerAnimator` (anima los golpes de `PlayerCombat`), `ItemCategory.Weapon`.
- **Builders:** `ArtSource/Gameplay/Items/ItemsBuilder.cs` (items 150 y 151) → `ArtSource/Gameplay/Combat/CombatBuilder.cs` (armas y config) → `ArtSource/Gameplay/Player/PlayerBuilder.cs` (componentes del jugador).

## Modelos realistas en la mano

Desde el 2026-11-27 las herramientas y armas que se ven en la mano son **realistas con texturas PBR** (paso 4 de [[Entorno realista con texturas]]). Las hicieron náufragos con lo que da la receta ([[Crafteo]], [[Pisos del faro#Recetas del Taller]]). Están modeladas en Blender con scripts, sin descargas. Solo cambia el visual: los prefabs, sus GUID, el punto de agarre (origen = centro del puño), la orientación (+Z hacia la punta, −Y el lado que golpea) y el hijo `Tip` siguen igual. Los datos (`ToolData`, `WeaponData`, `LightWeaponData`) no cambian.

![[herramientas-realistas.png]]
*Muestrario de día. Izquierda: hacha, pico, red de pesca y linterna. Derecha: remo-garrote, espada de faro y arpón.*

![[herramientas-en-mano.png]]
*Un [[Guardafaro]] por herramienta, en el mismo orden. Arriba, en reposo; abajo, en el impacto del golpe (0,225 s del clip `Attack`).*

| Prefab | Modelo | Tris | Materiales |
| --- | --- | --- | --- |
| `Tools/Hacha_Visual` | Mango tallado con pomo; cabeza de sílex en cuña, filo a −Y, atada con vueltas de cuerda y cabos cruzados (Madera + Piedra) | 1.144 | Madera, Piedra, Cuerda |
| `Tools/Pico_Visual` | Mango tallado; cabeza de hierro forjado curvada hacia el mango (punta larga a −Y, cincel a +Y), atada y acuñada | 1.120 | Madera, Hierro, Cuerda |
| `Tools/Red_Visual` | Aro de rama doblada cuyos extremos se atan al mango; bolsa de red con alfa que cuelga a −Y | 1.300 | Madera, Cuerda, Red |
| `Weapons/RemoGarrote_Visual` | Remo de bote gastado por el sol, con restos de pintura y mellas; puño de cuerda y una ligadura de arreglo | 1.676 | Madera vieja, Cuerda |
| `Weapons/Arpon_Visual` | Asta de madera, puño de cuerda, punta de sílex con dos aletas atada en la horquilla y lazo para el cabo en el regatón (Madera + Piedra) | 1.838 | Madera, Piedra, Cuerda |
| `Weapons/EspadaFaro_Visual` | Alfanje forjado en el Taller: hoja de hierro de un filo, algo curva, con el filo a −Y; guarda oval y pomo de latón; puño de cuerda | 1.408 | Hierro, Latón, Cuerda |
| `Weapons/Linterna_Visual` | Linterna sorda de latón con chimenea, puño de cuerda y lente bombeada al frente. Ver [[Linterna]] | 1.712 | Latón, Cuerda, Cristal del faro |

- **Presupuesto** ([[style]] §2.1): 2.000 tris por herramienta (objetivo 1.500), sin LOD1 (siempre van en la mano), ≤ 3 materiales. Los puños miden 2,3–2,9 cm de radio: caben en la mano en mitón del Guardafaro.
- **Texturas:** siete juegos de 512 generados por script (color, normal y máscara), compartidos por todas: unos 4,6 MB en disco y unos 7 MB en la GPU. Materiales `M_Real_Herr*` (URP Lit) en `Assets/_Game/Art/Tools/Realista/`. La red usa recorte alfa y doble cara, como las hojas de los árboles. Nada emite ni entra en la banda amarilla del faro: la luz y el cono de la linterna siguen saliendo de `PlayerLightWeaponVisual`.
- **Herramientas de metal** (110–112): usan los mismos prefabs que las de madera. El hacha de metal se ve con cabeza de piedra.
- **Espada de faro:** el placeholder de cubos (`Puno`, `Pomo`, `Guarda`, `Hoja`, `Punta`) se borró; ahora tiene un hijo `Model` como las demás. El filo pasa a mirar a −Y, como el del hacha (antes la hoja era plana en Y y el filo daba a los lados).

### Cómo se rehacen

1. Blender: `ArtSource/Blender/Entorno/build_entorno.py`, paso `herrtex` (texturas, `ent_herr_tex.py`) y paso `herr` (mallas, `ent_herr.py` con `ent_herr_geo.py`, `ent_herr_piezas.py` y `ent_herr_armas.py`). Cada paso tarda menos de 5 s.
2. Unity: `ArtSource/Environment/Realista/HerramientasRealistaSetup.cs` (importa, crea los materiales y pone la malla en el `Model` de cada prefab) y `HerramientasRealistaVerify.cs` (`Verify` debe dar `ERRORES: 0`; `Capture` hace las dos capturas de arriba).
3. **No ejecutar** `ToolsVisualBuilder`, `WeaponsVisualBuilder`, `LinternaVisualBuilder` ni `FloorsBuilder` (rehacen los placeholders). Si se ejecutan, hay que volver a pasar `HerramientasRealistaSetup`.

### Pruebas (2026-11-27, sin conexión)

- **En la mano:** las siete cuelgan del `Hand_R_Socket` con su malla realista (`PlayerWeaponVisual.ShownInstance`), en reposo y en el golpe.
- **Talar:** palmera con el hacha, +6 de madera en 3 golpes. **Picar:** roca con el pico, +2 de piedra por golpe. **Red:** restos flotantes con la red nadando, +2 por golpe.
- **Golpes:** remo-garrote, 12 de daño a una Chispa; espada de faro, 20 de daño y la abate.
- **Linterna de noche:** encendida con el cono y el foco saliendo de la lente. Ver [[Linterna]].
- Consola: ningún error ni aviso del juego.
- **Pendiente de revisar:** el arpón dio dos golpes "al aire" con una Chispa colocada a 1,5 m y a 2,2 m delante. Es lógica de combate, que esta tarea no toca.
- **No probado:** en red (MPPM), con 3–4 jugadores ni el rendimiento.

## Pendiente

- **F2-07 (herramientas):** hecho. `PlayerTools` implementa `IGatherToolProvider` leyendo la ranura seleccionada; el clic con herramienta va a `PlayerGatherer`.
- **F2-08 (crafteo):** recetas del remo-garrote y del arpón. Después, apagar `giveStarterWeapon`.
- **F2-10 (HUD):** escuchar `PlayerCombat.OnAttackResult` (daño hecho) y `PlayerWeaponVisual.OnShownItemChanged` (arma o herramienta en la mano; `OnShownWeaponChanged` avisa solo de armas). Quitar el aviso OnGUI.
- **F3-08 (linterna, hecho):** arma de luz que aturde y gasta Aceite de Luz. Ver [[Linterna]].
- **F3-01 (haz, hecho):** ver [[Haz de luz]]. El daño del haz llega con `DamageKind.LightBeam` y no da botín.
- **Audio (@audio):** `PlayerCombat.OnAttack(arma)` al empezar el golpe, `PlayerAnimator.OnAttackImpact` en el impacto del clip y `EnemyBrain.HitCount` para el golpe recibido.
- El golpe no se predice en el cliente: el clon ve su animación con un retraso de ida y vuelta.
- El golpe no comprueba paredes ni rocas entre el jugador y el eco.
