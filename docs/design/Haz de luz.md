---
tipo: diseño
fecha: 2026-11-18
tarea: F3-01
estado: vigente
tags: [faro, haz, luz, combate, ecos, red, datos]
---

# Haz de luz

Haz giratorio del faro (tarea F3-01). Reglas del [[GDD]]:

- §4 "El Faro": el haz **gira solo** y **daña a los ecos que toca**. Se podrá mejorar (alcance, velocidad, daño) y, desde el piso 4, controlar a mano.
- §5: **dentro del haz los ecos reciben el doble de daño** (ver [[Combate]]).

Colores y brillo de [[style]] §1.4: núcleo `#FFD34D` (5,5–7,5) y borde `#FFB830` (4–5). El amarillo saturado es solo del faro. Estado de la tarea en [[PROGRESS]].

![[haz-noche.png]]

*Noche 1, partida en red (anfitrión): el haz sale de la linterna de lo alto de la torre y barre las islas.*

## Cuándo está activo

El haz gira y daña **solo de noche** y **solo con el faro encendido** (`LighthouseState.IsLit`, ver [[Estado del faro]]).

- Es cuando el faro gasta combustible: sin aceite no hay haz. Al llegar a 0 se apaga y vuelve al recargar.
- De amanecer, día y atardecer está apagado (visual incluido). Las fases se pueden cambiar en `LightBeamConfig` (`activeAtDawn`, `activeAtDay`, `activeAtDusk`, `activeAtNight`). Ver [[Ciclo día y noche]].
- El rumbo sigue girando aunque esté apagado (es una función del tick). Al encenderse aparece donde le toca.
- Con poco combustible (`IsFuelLow`) se ve más tenue y parpadea. Sigue dañando igual.

## Valores (`LightBeamConfig`)

Asset: `Assets/_Game/Data/Lighthouse/LightBeamConfig.asset`.

| Dato | Valor | Nota |
| --- | --- | --- |
| `rotationSpeed` | 36 °/s | Una vuelta cada 10 s |
| `coneAngle` | 24° | Ancho total del cono (12° a cada lado) |
| `range` | 40 m | Distancia en horizontal desde el eje de la linterna |
| `minRange` | 0 m | Más cerca no cuenta. 0 = desde el eje |
| `thickFogRangeMultiplier` | 0,5 | Para el humor "Niebla espesa" (F5-06) |
| `damagePerSecond` | 10 | A cada eco dentro del cono |
| `damageInterval` | 0,2 s | 13 ticks a 64 Hz = 2,03 de daño por pulso |
| `stunOnHit` / `stunSeconds` | No / 0,5 s | Si se activa, cada pulso también aturde |
| Fases | Solo Noche | Además, solo con el faro encendido |
| Visual | Núcleo `#FFD34D` 6,5 · borde `#FFB830` 4,5 · opacidad 0,12 · inclinación 5° · alto 7° · núcleo 45 % del ancho | Solo locales |
| Combustible bajo | Brillo 55 % · parpadeo 20 % | Solo visual |
| Foco | Sí, intensidad 6, sin sombras | Ilumina islas y ecos |

**Cuánto tarda en matar una Chispa Gris** (30 de vida):

- **Dentro del haz todo el rato:** 15 pulsos, unos **3 s** (medido: 2,84 s entre el primer y el último pulso).
- **Con el haz girando y el eco quieto:** el haz le pasa por encima 0,67 s por vuelta (24° / 36°/s), unos 3 pulsos. Hacen falta 5 vueltas: unos **50 s** (medido: 49,97 s, 15 pulsos). Es un daño medio de 0,67/s (10 × 24 / 360).

## Geometría del cono

Es la misma para el daño del haz y para el ×2 del combate (`Contains`):

- **2D, en el plano XZ**, desde el eje de la linterna. La altura no cuenta.
- Dentro si `minRange ≤ distancia ≤ range × RangeScale` y si el rumbo al punto se separa del rumbo del haz como mucho `coneAngle / 2`.
- **Sin oclusión:** las islas, los árboles y el faro no tapan el haz.
- **Rumbo en el mundo:** 0° = +Z, 90° = +X. No depende del balanceo del faro.
- **El origen sigue al faro:** es la linterna. `LighthouseFloat` la coloca antes de cada tick.
- El haz **no daña jugadores** ni el faro: solo recorre `EnemyRegistry`.

## Estado de red

`LightBeam` es un `NetworkBehaviour` en `Faro_Placeholder/Piso1_Base/Linterna_Haz`, dentro del `NetworkObject` de escena del faro. Quien entra tarde lo recibe con el resto del faro.

**Ángulo determinista:** el ángulo no se envía cada tick. El host fija tres valores `[Networked]`:

- `StartTick`
- `StartAngle`
- `Speed` (°/s)

Todas las instancias calculan `rumbo = StartAngle + Speed × (tick − StartTick) × DeltaTime`. Si cambia la velocidad o se apunta a mano, el host "rebasa": el rumbo actual pasa a ser `StartAngle` y el tick actual `StartTick`, sin saltos.

- El daño y el ×2 usan el tick de simulación del host.
- El visual usa `LocalRenderTime` en el host y `RemoteRenderTime` en los clientes, el mismo tiempo con el que el cliente ve a los ecos.

**Resto de `[Networked]`:**

- `RangeScale`: multiplicador del alcance (1 = normal).
- `Active`: lo decide el host cada tick.
- `ForceMode`: depuración (automático, siempre activo o siempre apagado).
- `HitSerial`, `HitIdCount` y `HitIds` (hasta 8): eventos de golpe.

**Daño (solo el host, en `FixedUpdateNetwork`):** cada 13 ticks recorre `EnemyRegistry` y aplica `ApplyDamage(2,03, DamageKind.LightBeam, atacante = el faro)` a cada eco dentro.

- Cada pulso cuenta como un golpe: el eco destella y frena 0,15 s (`hitStaggerDuration`). Mientras está en el haz va casi parado.
- **No da Aceite de Luz:** `EnemyLoot` solo premia a jugadores. Así el haz no puede convertir aceite en más aceite. Si un jugador da el golpe final con el remo dentro del haz, sí recibe el aceite.
- `LightBeamQuery`: el haz se registra solo mientras está activo. `LightBeamQuery.Count` vale 1 de noche y 0 de día.

## Visual

`LightBeamVisual` solo lee el estado de red; no cambia nada de la red.

- **Cono:** cono elíptico aditivo generado en código. Mide `coneAngle` de ancho y 7° de alto, con un núcleo interior. Se escala con el alcance y apunta 5° hacia abajo, para pasar sobre las islas a 35–45 m.
- **Shader** `FaroALaDeriva/Haz de Luz` (`Assets/_Game/Art/Lighthouse/Haz_Luz.shader`):
  - Sin luz, sin sombras, sin escribir profundidad y sin texturas.
  - Brilla más en el centro y se funde en la silueta, a lo largo del cono y cerca de la cámara.
  - La niebla lineal lo atenúa a la mitad.
- **Lente:** esfera aditiva en la linterna.
- **Foco:** spot sin sombras (`useSpotLight`). Ilumina islas y ecos.
- **Linterna placeholder** sobre el tejado: zócalo de piedra, galería y postes de hierro, aros de latón, cúpula del color de acento y pedestal.
- **Encendido:** se funde en 0,6 s.

**El mar no se ilumina:** el shader del agua solo usa la luz principal (ver [[Luz y niebla]]). El cono aditivo ya se ve sobre el agua, y no se ha tocado el shader del mar.

**Coste:** 98 vértices y 48 triángulos en una sola pasada aditiva, más la lente y un spot sin sombras (Forward+). El daño es O(ecos) cada 13 ticks, como mucho 40 ecos. No hay RPC: solo los valores `[Networked]` de arriba, que cambian muy poco.

![[haz-eco.png]]

*El haz cruza una isla con ecos dentro (captura con el haz quieto y el alcance ×1,2).*

## Eventos

Eventos locales, en todas las instancias (en `Render`):

- `LightBeam.OnBeamActiveChanged(bool)`: el haz se enciende o se apaga.
- `LightBeam.OnBeamHitEnemy(EnemyBrain, Vector3, bool muerto)`: un evento por cada eco golpeado en cada pulso, como mucho 8 por pulso. Va unos 5 por segundo y por eco.

## Depuración (`BeamDebug`)

| Orden | Quién | Qué hace |
| --- | --- | --- |
| `Dump()` | Cualquiera | Estado de red, rumbo (tick, render, pivote), ecos dentro o fuera, medidas del host |
| `Events()` / `ResetEvents()` | Cualquiera | Contadores de los eventos |
| `SetSpeed(°/s)` | Host | Cambia la velocidad sin saltos |
| `PointAt(°)` | Host | Apunta y deja el haz quieto. `SetSpeed` lo vuelve a girar |
| `PointAtNearest(desvío)` | Host | Apunta al eco más cercano (más el desvío) |
| `ForceActive(bool)` / `Auto()` | Host | Fuerza encendido o apagado, o vuelve al modo automático |
| `SetRangeScale(x)` | Host | Alcance ×x (prueba de Niebla espesa) |
| `ResetBeam()` | Host | Vuelve a la velocidad, el alcance y el modo de la config |
| `LogHits(bool)` | Cualquiera | El host escribe cada pulso (en memoria) |
| `SendToClones("Dump")` | Editor MPPM | Lo ejecuta cada clon (`Dump`, `Events`, `ResetEvents`, `SetSpeed`, `PointAt`, `PointAtNearest`, `ForceOn`, `ForceOff`, `Auto`, `SetRangeScale`, `ResetBeam`) |

El host escribe `[Haz][Host] …` al activarse, al apagarse y con cada muerte (pulsos, daño y segundos). Se apaga con `logChanges`.

## Pruebas (2026-11-18)

**Sin conexión** (`StartOfflineTest`, ×1):

- **Fases:** con Amanecer y Atardecer, apagado y `LightBeamQuery.Count` 0. Al pasar a Noche, activo, `Count` 1 y un `OnBeamActiveChanged(True)`.
- **Girando:** en 50 s mató las 6 Chispas a menos de 38 m. Cada una tardó 15 pulsos (49,97 s).
- **Fuera de alcance:** apuntado a ecos a 47–52 m, no les hace daño.
- **Dentro todo el rato:** con el alcance ×1,45 y el haz quieto, tres ecos a 47–52 m bajan 30 → 17,81 y mueren en 2,84 s.
- **Fuera del cono:** apuntado 25° a un lado y al otro de un grupo, ningún eco pierde vida.
- **Remo:** con el eco fuera del haz, 12 por eco (dos ecos, 24 en total, "0 en la luz"). Dentro del haz, 24 por eco (dos ecos, 48 en total, "2 en la luz").
- **Jugadores:** con el haz quieto apuntando al jugador (`Contains` = sí), su vida sigue en 100.
- **Combustible a 0:** el haz se apaga (`OnBeamActiveChanged(False)`, `Count` 0, visual apagado). Con `AddOil(2)` vuelve a encenderse.
- **Forzado:** `ForceActive(true)` lo enciende de amanecer.

**En red** (MPPM, escenario DosJugadores, anfitrión + clon):

- **Mismo ángulo:** anfitrión y clon tienen los mismos `StartTick`, `StartAngle` y `Speed`, así que el rumbo de cada tick es idéntico. Con la misma orden de depuración, el render del anfitrión da 176,19° y el del clon 176,47° (diferencia estimada de 1–3° mientras gira; con el haz quieto, igual). El clon va unos 7–8 ticks por delante en su tick local; su render va al tiempo remoto.
- **Misma vida:** con los ecos aturdidos y el haz parado, el anfitrión y el clon ven 23,91 y 17,81 en las mismas Chispas. Los dos tienen `HitSerial` 25, y los dos ven 2 muertes en `OnBeamHitEnemy`.
- **Combustible:** a 0, el clon ve el haz apagado. Al recargar, lo ve activo (`[Haz][Client] apagado` y `activo`).
- **El clon no puede cambiarlo:** `SetSpeed`, `PointAt`, `ForceOn`, `SetRangeScale` y `ResetBeam` enviados al clon se rechazan con "solo el host cambia el haz".
- **Entrar tarde:**
  1. El clon sale de la partida.
  2. El anfitrión apunta a 300° y pone 45 °/s.
  3. El clon vuelve a entrar.
  4. El clon recibe `StartTick` 8192, `StartAngle` 300 y `Speed` 45, y su rumbo coincide con el del anfitrión en el mismo tick (48,28° + 11 ticks × 0,70° = 56,02°).

**No probado:**

- Con 3–4 jugadores.
- En build y con latencia real.
- Muchos ecos a la vez (más de 8 golpes por pulso: los eventos solo salen para 8).
- El rendimiento en GPU de gama baja.

## Qué usará cada tarea

- **F5-01 (mejoras y control manual):**
  - Velocidad: `HostSetSpeed`.
  - Para controlarlo a mano, `HostPointAt` con velocidad 0, o enviar el rumbo por input y rebasar.
  - Alcance, ángulo y daño salen hoy de la config. Para mejorarlos por partida, hacen falta multiplicadores `[Networked]` como `RangeScale`.
  - El cono visual se rehace solo si cambia `coneAngle`.
- **F5-06 (Niebla espesa):** `LightBeam.Instance.HostSetRangeScale(config.thickFogRangeMultiplier)` al empezar la noche y `1` al acabar.
- **F6-06 y @audio:**
  - El chasquido y el impacto con `OnBeamHitEnemy` (posición del eco; limitar el sonido por eco, llega a unos 5 por segundo).
  - El encendido con `OnBeamActiveChanged`.
  - El parpadeo del combustible bajo ya está en el visual.
- **@personajes:** la linterna es un placeholder de primitivas (`BeamBuilder`). El modelo final debe tener el centro de la lente a unos 0,72 m sobre el tejado (pivote `Haz_Pivote`) y dejar hueco para que gire el cono. Cuando haya pisos (F4), la linterna sube con el último piso.
- **F3-06 (oleadas):**
  - Girando, el haz hace un daño medio de 0,67/s a cada eco a menos de 40 m: unos 50 s para una Chispa quieta. Es un apoyo, no mata solo; el ×2 del remo dentro del haz es lo que más cuenta.
  - Los ecos que cruzan el haz casi se paran 0,67 s, por el frenazo de cada pulso.
  - Las islas a 45–52 m quedan fuera del alcance base.
  - Un grupo grande que entra en el haz recibe daño de golpe (todos a la vez).
