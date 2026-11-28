---
tipo: diseño
fecha: 2026-11-18
tarea: F3-08
estado: vigente
tags: [combate, armas, luz, linterna, ecos, red, datos]
---

# Linterna

Primera arma de luz del [[Guardafaro]] (tarea F3-08). Regla del [[GDD]] §5: **armas de luz: linterna (cono que aturde)… gastan Aceite de Luz**. Las bengalas y la ballesta de cristal son de otras tareas. Estado en [[PROGRESS]].

![[linterna-noche.png]]

*Sin conexión, noche 1: el guardafaros mantiene el clic y el cono amarillo sale de la linterna hacia la mesa de trabajo. Las Chispas de la oleada le rodean por detrás, fuera del cono.*

## Cómo se usa

| Acción | Control |
| --- | --- |
| Equipar | Teclas 1–6 o rueda: la linterna es un item del inventario ([[Inventario]]) |
| Encender | **Mantener** el clic izquierdo (acción `Attack`) |
| Apagar | Soltar el clic, cambiar de ranura, abrir una ventana o caer como Alma |

- El cono sale **delante del cuerpo** (el mismo frente que usa el remo-garrote, ver [[Combate]]). Para apuntar hay que girar el cuerpo moviéndose.
- Con la linterna en la mano, el clic **ni ataca ni recolecta**.
- Se puede usar nadando.

## Qué hace

- **Aturde** a los ecos dentro del cono: no se mueven ni atacan. Siguen aturdidos mientras estén en la luz y **1,5 s** después de salir o de apagarla.
- **No hace daño.** Es una herramienta de apoyo: otro jugador remata.
- **Cuenta como "dentro de una luz"** para el ×2 de las armas cuerpo a cuerpo: un remo-garrote hace 24 en vez de 12 a un eco dentro del cono de cualquier linterna. Decisión: sí cuenta, igual que el haz del faro. Reutiliza `LightBeamQuery` (la linterna implementa `ILightBeam`).
- **Trepador en la pared** ([[Trepador]]): al aturdirlo se suelta y cae al agua (`fallOnStun`, ya existía). Deja de dañar la integridad del faro.
- **Sin fuego amigo:** solo busca ecos.

## Aceite de Luz

- Gasta **1 Aceite de Luz cada 8 s** encendida. Lo quita del inventario del jugador que la lleva.
- Al encender sin carga se paga una unidad al momento. **La carga que sobra al apagar se guarda** (`Charge`): pulsar y soltar no tira aceite.
- **Sin carga ni aceite no enciende** y sale el aviso "La linterna necesita Aceite de Luz" en la HUD ([[Interfaz]]).
- Si se acaba encendida, se apaga y sale "La linterna se apagó: no queda Aceite de Luz".
- La carga es del jugador, no del item: si deja la linterna en el cofre, la carga se queda con él.

## Parámetros

En `Assets/_Game/Data/Weapons/Linterna_LightWeapon.asset` (`LightWeaponData`). Se ajustan en el Inspector.

| Parámetro | Valor | Campo |
| --- | --- | --- |
| Combustible | Aceite de Luz (5) | `fuelItem` |
| Segundos por unidad | 8 s | `fuelSeconds` |
| Alcance | 7 m hasta el borde del eco | `range` |
| Ancho del cono | 40° (±20°), cuenta el ancho del eco | `coneAngle` |
| Altura de la linterna | 1,2 m sobre los pies | `originHeight` |
| Diferencia de altura máxima | 3 m | `maxHeightDifference` |
| Pulso de aturdido | cada 0,2 s | `pulseInterval` |
| Aturdido después | 1,5 s | `lingerSeconds` |
| Cuenta para el ×2 | sí | `countsAsLight` |
| Luz | `#FFD34D`, intensidad 3,25 (banda de armas de luz de [[style]]) | `lightColor`, `lightIntensity` |
| Cono visible | 6° hacia abajo, 24° de alto, núcleo 45 %, fundido 0,08 s | `visualPitch`, `visualVerticalAngle`, `visualCoreWidth`, `fadeSeconds` |

Cada pulso llama a `EnemyBrain.Stun(lingerSeconds + pulseInterval)`. `Stun` no acorta un aturdido más largo.

## Item y receta

- **Item 152 "Linterna"** (`Assets/_Game/Data/Items/Linterna.asset`), categoría Weapon, pila 1, color latón `#8F7650` (el amarillo queda para la luz). Ver [[Items]].
- **Receta 52** en la mesa de trabajo del piso 1, zona 1: **4 Madera + 3 Fibra + 2 Aceite de Luz** (F3-12). Ver [[Crafteo]].
  - Antes pedía 3 Madera + 3 Metal. Desde la decisión [[Metal solo en la Zona 2]] usa solo recursos de la Zona 1: se puede fabricar jugando (Madera de árboles y restos, Fibra de plantas y algas, Aceite de Luz de las Chispas).
  - Sin Cristal: el Cristal es de la Zona 3 y la linterna tiene que llegar en la Zona 1.

## Flujo en red

Todo lo decide el **host**. El cliente no lo predice.

1. El cliente manda el clic en su input (`PlayerButton.Gather`). El bit viaja mientras se mantiene pulsado.
2. `PlayerCombat` (único lector del clic, `IPrimaryActionRouter`) ve en el host que la ranura seleccionada es un arma de luz (`CombatConfig.lightWeapons`) y llama cada tick a `PlayerLightWeapon.HostTick(arma, mantenido, puede actuar, pulsado)`. Si en un tick falta el input, se toma el último estado conocido: la linterna no parpadea.
3. `HostTick` enciende o apaga (`[Networked] IsLit`, `LitItemId`), gasta aceite (`[Networked] Charge` + `PlayerInventory.TryRemove`) y lanza los pulsos de aturdido (`TickTimer`).
4. Encendida, la linterna se registra en `LightBeamQuery`. `Contains` mide en el estado del tick del host.
5. Los ecos aturdidos lo ven todas las instancias por `EnemyBrain.State` (ya existía: animación `Stunned` y `_Stunned` del material de la [[Chispa Gris]]).
6. Avisos de aceite: RPC del host solo al dueño (`OnLightNotice`), que la HUD convierte en texto.
7. **Visual:** `PlayerLightWeaponVisual` lee `IsLit` en cada instancia y dibuja el cono y el foco. Los demás jugadores ven tu linterna encendida.

## Visual

- Modelo `Assets/_Game/Prefabs/Weapons/Linterna_Visual.prefab`: **linterna sorda de latón** realista desde el 2026-11-27 (paso 4 de [[Entorno realista con texturas]]; detalle en [[Combate#Modelos realistas en la mano]]). Cuerpo de latón deslustrado con molduras y chimenea arriba (+Y), puño forrado de cuerda y lente de cristal bombeada al frente (+Z), 1.712 triángulos y 3 materiales (`M_Real_HerrLaton`, `M_Real_HerrCuerda`, `M_Real_FaroCristal`). Cuelga del `Hand_R_Socket` como las demás armas. Su hijo `Tip` (0; 0; 0,21) sigue en el mismo sitio, justo delante de la lente: de ahí sale la luz. La lente no emite: el brillo lo ponen el cono y el foco, como antes.

![[herramientas-realistas.png]]
*Muestrario de las herramientas y armas realistas de día (la linterna, abajo a la izquierda).*

![[linterna-realista-noche.png]]
*Sin conexión, de noche (2026-11-27): el guardafaros mantiene el clic, la linterna de latón está encendida y el cono sale de la lente hacia una Chispa aturdida. El amarillo es solo la luz.*
- Cono: malla de `LightBeamVisual.BuildCone` con `Assets/_Game/Art/Weapons/Materials/M_Linterna_Cono.mat` (shader del [[Haz de luz]], núcleo `#FFD34D` a 3,25, borde `#FFB830` a 2,4, opacidad 0,16).
- Foco: `Light` Spot sin sombras, alcance 8 m, solo activo mientras está encendida.
- **Presupuesto de luces** ([[style]]: ≤ 8 a la vez): un foco por linterna encendida. Con 4 jugadores: 4 linternas + haz + lámpara + [[Vela]] = 7.

## Eventos para otras áreas

| Evento | Dónde se lanza | Para |
| --- | --- | --- |
| `PlayerLightWeapon.OnLitChanged(bool)` | Todas las instancias (Render) | Chasquido de encender y apagar (@audio) |
| `PlayerLightWeapon.OnLightNotice(LightWeaponNotice)` | Solo el dueño (RPC) | Avisos de la HUD (ya conectado en `GameHud`) |
| `PlayerLightWeapon.ChargeFraction` | Cualquier instancia | Barra de carga de la linterna (@ui) |
| `PlayerLightWeapon.IsLit` / `LitWeapon` | Cualquier instancia | Zumbido mientras está encendida (@audio) |

## Comandos de depuración

Con `script eval` (`FaroALaDeriva.Combat.CombatDebug.…`):

| Comando | Dónde | Qué hace |
| --- | --- | --- |
| `GiveFlashlight(oil, playerId)` | Host | Da la linterna y deja exactamente `oil` de Aceite de Luz |
| `SetOil(n, playerId)` | Host | Deja exactamente `n` de Aceite de Luz |
| `Hold(true/false)` | Jugador local | Mantiene o suelta el clic por el input de red real |
| `Light()` | Cualquiera | Linterna de cada jugador (encendida, carga, aceite, fundido del visual, pulsos, aviso) y ecos |
| `SendToClones("Hold", 1)` | Editor principal | El clon mantiene el clic (0 = suelta). También `Light` |

`CombatConfig.giveTestFlashlight` da una linterna y 5 de aceite al aparecer (apagado por defecto). Registro en consola: `CombatConfig.logLightWeapons`. Al seleccionar el jugador en la escena se dibuja el cono.

## Pruebas

**Sin conexión** (`StartOfflineTest`, 2026-11-18). Para que los ecos no mataran al jugador, el daño de la Chispa se bajó a 0 en memoria y se dejó en 8 al terminar (el asset no cambió).

- **Cono:** cuatro Chispas colocadas delante. Las de 4 m a 0° y 6,5 m a 15° quedan `Stunned`. Las de 4 m a 60° y 8,6 m a 0° no.
- **Quietas y sin atacar:** durante 4 s encendida, las Chispas del cono no cambian su `AttackCount` y se mueven menos de 3 cm (lo que se balancea el faro).
- **Aturdido después:** a 2,1 s de soltar ya han vuelto a `Idle`. 1,7 s es lo que manda la configuración (1,5 + 0,2).
- **Chispas de la oleada en la cubierta:** tres Chispas atacando, al girarse hacia ellas quedan las tres `Stunned`, sin atacar.
- **Trepador en la pared:** aturdido a 6,3 m. Se suelta, cae al agua y deja de quitar integridad (−2 cada 1,5 s hasta ese momento).
- **Aceite:** se gasta 1 al encender y 1 cada 8 s. La carga sobrante se guarda al soltar (1,4 s guardados y usados al volver a encender). Al acabarse encendida: se apaga y aviso `RanOut`. Pulsar con 0 de aceite: no enciende y aviso `NoOil`.
- **Alma:** si el jugador cae como Alma, la linterna se apaga.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon, misma sesión de Play):

- **El clon enciende y el host decide:** con `SendToClones("Hold", 1)` el host ve al jugador 2 encendido, gastando aceite y aturdiendo a una Chispa (`[Linterna][Host] [Player:2] aturde a ChispaGris_1050`).
- **Visible para todos:** el host ve la linterna del clon encendida (`visual=1,00`) y el clon ve la del host (`visual=1,00`).
- **Aceite del clon:** con 3 de aceite, el clon se queda sin carga encendido. Le llega `RanOut`. Al pulsar otra vez le llega `NoOil`.
- **×2 en red:** el clon ilumina una Chispa con su linterna y el host la golpea con el remo-garrote: **24 de daño, "1 en la luz, ×2"**.
- **HUD:** en el host, al pulsar sin aceite sale "La linterna necesita Aceite de Luz" (`GameHud.Notices`).
- Consola: 0 errores y 0 warnings de la linterna.

**No probado:** el clic real de ratón (las pruebas usan `Hold`, que pasa por el mismo input de red), 3–4 jugadores, entrar tarde con una linterna encendida (`IsLit` está en red: debería verse), y el aviso en la HUD del clon (le llega el RPC; la HUD usa el mismo código que en el host).

## Archivos

- **Scripts** (`Assets/_Game/Scripts/Combat/`):
  - `LightWeaponData`: los datos.
  - `PlayerLightWeapon`: encendido, aceite, aturdido e `ILightBeam`.
  - `PlayerLightWeaponVisual`: cono y foco.
  - Cambios en `PlayerCombat` (pasa el clic a la linterna), `CombatConfig` (`lightWeapons`, linterna de prueba, registro), `PlayerWeaponVisual` (la linterna en la mano, `ShownInstance`) y `CombatDebug` (comandos).
- **Input:** `PlayerInputProvider.DebugHoldGather` (solo depuración).
- **HUD:** `UiTexts.flashlightNoOil` y `flashlightRanOut`, `HudMessages.LightWeapon` y la suscripción en `GameHud`.
- **Builders:** `ItemsBuilder` (item 152) → `ToolsVisualBuilder` → **`ArtSource/Weapons/LinternaVisualBuilder.cs`** (modelo, prefab y material del cono) → `CombatBuilder` (`Linterna_LightWeapon`) → `ToolsBuilder` → `CraftingBuilder` (receta 52) → `StorageBuilder` → `PlayerBuilder` (`PlayerLightWeapon` y `PlayerLightWeaponVisual`).

## Pendiente

- **@personajes:** modelo definitivo hecho (realista, 2026-11-27; `holdPosition`/`holdEuler` siguen en cero). Falta una pose de brazo extendido mientras está encendida (hoy se usa la pose de reposo).
- **@audio:** chasquido al encender y apagar (`OnLitChanged`), zumbido mientras está encendida y sonido de eco aturdido.
- **@ui:** icono de la linterna y barra de carga (`ChargeFraction`) en la barra rápida.
- **Apuntar sin moverse:** el cono sigue el frente del cuerpo, igual que el remo. Girar el cuerpo hacia la cámara mientras está encendida tocaría `PlayerMovement` (predicción): queda para pulir el combate.
- **Sin oclusión:** el cono no mira paredes ni la torre, igual que el haz y los golpes.
- **Jefes:** el aturdido vale para cualquier eco. Los jefes necesitarán resistencia o inmunidad (@ia).

## Riesgos de balance

- **Bloqueo total:** dos jugadores con linterna pueden tener a un grupo aturdido mientras otros los matan con ×2. Lo frena el aceite: 1 cada 8 s, frente a las 10 unidades por noche que gasta el faro (50 de combustible a 5 por unidad). Una Chispa suelta 1–2 de aceite y un Trepador 2–3.
- **Trepadores:** la linterna los tira de la pared a 7 m. Puede volver triviales las noches de Trepadores. Si pasa, poner `fallOnStun` a falso en el Trepador o bajar el alcance.
- **Sin coste inicial alto:** como se guarda la carga, toques cortos salen baratos. Si se abusa, cobrar una fracción al encender.
