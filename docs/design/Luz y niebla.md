---
tipo: diseño
fecha: 2026-11-17
tarea: F2-12
estado: vigente
tags: [mundo, luz, niebla, cielo, agua, ciclo, dia, noche]
---

# Luz y niebla

Perfiles de luz, cielo, niebla, agua y post-procesado por fase del ciclo (tarea F2-12), y su mezcla en tiempo real según el [[Ciclo día y noche]]. El [[GDD]] pide "atardeceres cálidos contra noches frías y azules". Los colores salen de [[style]] §1 y la escena es la de [[Mar]]. Estado de la tarea en [[PROGRESS]].

Es **visual y local**: cada instancia calcula la luz con el estado en red del ciclo (`Phase`, `PhaseProgress01`, `CycleProgress01`). No tiene estado `[Networked]` propio, así que el host y los clientes ven lo mismo.

## Capturas

Mismo encuadre en las cuatro: el faro con los cuatro guardafaros y una isla al fondo. Se tomaron en una partida en red (host) con `LightingDebug.Preview`, así que el reloj de depuración de arriba muestra la fase real del ciclo y no la de la vista previa. Los guardafaros 3 y 4 son copias visuales temporales para comparar los cuatro colores.

![[luz-amanecer.png]]

*Amanecer (20 %): sol rosado y rasante (4°), niebla lila que se retira y cielo rosa salmón en el horizonte.*

![[luz-dia.png]]

*Día (50 %): los valores de F1-05, con el sol a 50°.*

![[luz-atardecer.png]]

*Atardecer (30 %): sol naranja a 10°, horizonte naranja, cielo índigo y niebla lila más cerca.*

![[luz-noche.png]]

*Noche (50 %): luna azul pálida, niebla `#33445C` a 15–90 m. Se leen los cuatro abrigos, la etiqueta del nombre y los núcleos cian de los ecos en la isla. El acento naranja del faro es lo más cálido de la escena.*

## Archivos

| Qué | Dónde |
| --- | --- |
| Perfil por fase (`LightingProfile`) | `Assets/_Game/Data/World/Lighting/LP_Amanecer`, `LP_Dia`, `LP_Atardecer`, `LP_Noche`, `LP_NieblaEspesa` |
| Configuración (`DayNightLightingConfig`) | `Assets/_Game/Data/World/Lighting/DayNightLighting.asset`: los 4 perfiles, el de reserva (Día), la Niebla espesa, `DayNightConfig` y `horizonFadeDegrees` (6°) |
| Controlador | `Assets/_Game/Scripts/World/Lighting/DayNightLighting.cs`, en el objeto raíz `LuzDiaNoche` de `Mar.unity` |
| Estado mezclado | `LightingState.cs` (struct) |
| Depuración | `LightingDebug.cs` |
| Builder | `ArtSource/Environment/Lighting/LightingBuilder.cs`: `Run()` (conserva los valores), `ResetProfiles()` (vuelve a escribir los valores de esta nota) y `RefreshProfileValues()` (solo los perfiles; se puede usar en Play) |

El builder solo añade o ajusta `LuzDiaNoche` y sus referencias: la luz `Sol`, el `Global Volume` y el renderer de `Mar_Agua`. No toca los `.mat`, el skybox ni el resto de la escena. Después de `MarBuilder` hay que volver a ejecutarlo.

## Perfiles (valores usados)

Colores en sRGB. "Mezcla desde" es el progreso de la fase a partir del cual empieza a mezclarse con la fase siguiente.

| Campo | Amanecer | Día | Atardecer | Noche | Niebla espesa (F5-06) |
| --- | --- | --- | --- | --- | --- |
| Mezcla desde | 0 | 0,8 | 0,3 | 0,85 | 0 |
| Astro | Sol | Sol | Sol | Luna | Luna |
| Color de la luz | `#FFB38A` | `#FFE2B8` | `#FF9E6B` | `#8FA8CC` | `#8FA8CC` |
| Intensidad / sombra | 0,8 / 0,6 | 1,0 / 0,8 | 0,9 / 0,7 | 0,6 / 0,5 | 0,6 / 0,5 |
| Altura / rumbo a mitad de fase | 10° / 260° | 50° / 215° | 10° / 160° | 35° / 200° | 35° / 200° |
| Ambiente cielo / ecuador / suelo | `#8D93B8` / `#B39EB0` / `#6F7290` | `#9FC3C9` / `#9FC3C9` / `#8AA9AE` | `#8584AA` / `#B48C86` / `#5C5F7E` | `#6A7FA0` / `#56688A` / `#45536E` | igual que Noche |
| Niebla (color, inicio–fin) | `#C4B4C4`, 28–170 m | `#C9D6DC`, 40–250 m | `#B9A4B0`, 30–180 m | `#33445C`, 15–90 m | `#4A5A70`, 8–45 m |
| Cielo, cénit / horizonte | `#4A5A8C` / `#FF9A92` | `#5FB4C9` / `#FFAF7E` | `#3E4A7A` / `#FF8640` | `#0E1726` / `#2A3A52` | `#0E1726` / `#4A5A70` |
| Disco del astro (color, tamaño, halo) | `#FFB38A`, 0,0007, 0,45 | `#FFE2B8`, 0,0006, 0,35 | `#FF9E6B`, 0,0008, 0,5 | `#C8D6EA`, 0,0005, 0,2 | igual que Noche |
| Agua cerca / lejos / espuma, destello | `#3B5C78` / `#2E4A66` / `#E2D2DA`, 0,25 | `#2A9D9A` / `#1F6F7A` / `#E8F4F0`, 0,25 | `#3B5C78` / `#2A4360` / `#E6C9BC`, 0,3 | `#0F2233` / `#0B1A29` / `#2E4866`, 0,15 | igual que Noche |
| Post: exposición / filtro / saturación | +0,4 EV / `#FFF6F4` / 0 | +0,4 EV / blanco / 0 | +0,4 EV / `#FFF2EA` / 0 | +0,4 EV / blanco / 0 | igual que Noche |

Diferencias con [[style]] y por qué:

- **Ambiente de noche más claro y menos saturado que `#2C3E5C`.** La guía dice "nunca más oscura". Con `#2C3E5C` el abrigo rojo del jugador 1 a contraluz medía `#2D0C0F`, casi negro, como el cuerpo de un eco. Con el gradiente `#6A7FA0` / `#56688A` / `#45536E` mide `#4B1617` y los cuatro abrigos se distinguen (captura de noche).
- **Espuma de noche `#2E4866`** en lugar de `#5C7A9E`. Las manchas de espuma salían como triángulos claros que llamaban más la atención que los jugadores. El brillo gris azulado lo da el destello de la luna, sin cian.
- **Horizonte del cielo compensado.** El tonemapping Neutral desatura y vuelve más amarillos los tonos cálidos. Igual que en F1-05 (`#FFAF7E` para `#F2C9A0`), el material lleva `#FF9A92` (objetivo `#F4A6A0`) y `#FF8640` (objetivo `#F08A4B`). No se midió en pantalla con la misma precisión que en F1-05.
- **Disco del sol más pequeño.** F1-05 usaba 0,006 (unos 6° de radio), y con el sol bajo del atardecer ocupaba media pantalla.
- La exposición es la misma en todas las fases (+0,4 EV): así se mantiene la jerarquía de brillo de [[style]] §1.9.

## Cómo se mezcla

Cada frame (`LateUpdate`, en todas las instancias):

1. **Colores e intensidades.** Se mezcla el perfil de la fase actual con el de la siguiente. El peso es `SmoothStep(InverseLerp(mezclaDesde, 1, PhaseProgress01))`. Al terminar una fase el resultado ya es el perfil siguiente, así que el cambio de fase no salta.
   - El día se mantiene hasta el 80 % (los últimos 96 s van hacia el atardecer).
   - El atardecer mantiene el naranja un 30 % y luego se oscurece hacia la noche.
   - La noche se mantiene hasta el 85 % (los últimos 45 s se aclaran hacia el amanecer).
   - El amanecer va hacia el día durante todo el minuto.
2. **Sol y luna.** La posición sale del segundo del ciclo (`CycleProgress01` × duración del ciclo). Cada perfil da la altura y el rumbo de su astro **a mitad de su fase**, y entre dos mitades se interpola: la altura con `SmoothStep` y el rumbo de forma lineal.
   - Mitades a ×1: amanecer 30 s, día 300 s, atardecer 570 s, noche 750 s.
   - Si cambia el astro (atardecer → noche o noche → amanecer), el primero baja en línea recta hasta 0° justo en el límite de las fases y el segundo sale desde 0°. El rumbo sigue siendo continuo.
   - La luz directa se multiplica por `SmoothStep(altura / 6°)`. En el horizonte vale 0, así que el cambio de sol a luna no se ve. Al empezar la noche hay unos segundos con poca luz directa y manda el ambiente.
   - La luz direccional gira con `Quaternion.Euler(altura, rumbo, 0)` y es la misma `Light` (la luna es la misma luz con otro color).
3. **Sin ciclo** (menú o `Mar` sin sesión): se usa el perfil de reserva (Día) con el sol a 50° / 215°.

Qué toca:

- La `Light` `Sol`: color, intensidad, fuerza de sombra y rotación.
- `RenderSettings`: el ambiente pasa a modo **Trilight** (gradiente) y la niebla lineal (color, inicio y fin).
- Una **copia en memoria** del material del cielo (`Skybox Gradient`): cénit, horizonte, banda de niebla (= color de la niebla) y disco.
- Una **copia en memoria** del material del agua (`Water Stylized`): cerca, lejos, espuma y destello.
- El `Color Adjustments` de una **instancia** del perfil del Global Volume (solo en Play).

Al desactivarse, todo vuelve a su estado original y las copias se destruyen. Los `.mat` y `VP_Mar_Dia` no cambian.

## Rendimiento

- **Sin asignaciones por frame:** medido con `GC.GetAllocatedBytesForCurrentThread`, 0 bytes en 1000 llamadas.
- **Coste:** unos 3,5 µs por frame (1000 llamadas en 3,5 ms en el editor).
- Sin `FindObjectOfType` por frame. Las referencias vienen del builder y, si faltan, se buscan una sola vez al activar.
- **Ambiente:** el modo Trilight solo hace que Unity recalcule la sonda ambiente (armónicos esféricos) a partir de los 3 colores. No hay rebake ni GI en tiempo real: el proyecto no usa Realtime GI, y la escena no tiene datos de iluminación horneados.
- No se llama a `DynamicGI.UpdateEnvironment` ni se tocan reflection probes. La reflexión por defecto sigue siendo la del cielo de día, pero los materiales del proyecto (Simple Lit, suavidad 0,1–0,15) y el agua no la usan de forma visible.
- Los materiales del cielo y del agua son copias: el agua sigue siendo compatible con el SRP Batcher (no hay `MaterialPropertyBlock`).

## Depuración

`FaroALaDeriva.World.Lighting.LightingDebug`, para `script eval` en Play. Es local: no toca el ciclo en red.

| Orden | Qué hace |
| --- | --- |
| `Preview(3, 0.5f)` / `Preview("Dusk", 0.3f)` | Fija la fase (0 Dawn, 1 Day, 2 Dusk, 3 Night) y el progreso. Funciona también sin ciclo |
| `Release()` | Vuelve a seguir el ciclo |
| `Dump()` | Valores aplicados ahora: fuente, fase, mezcla, altura y rumbo, luz, ambiente, niebla, cielo, agua y post |
| `StartRecording()` / `StopRecording()` | Graba cada frame y devuelve el mayor salto entre dos frames, además del salto en cada cambio de fase |

Para ver un ciclo entero en unos 30 s: `CycleDebug.SetSpeed(30)` en el host, y `SetSpeed(1)` al terminar.

No hay vista previa en modo edición (sin Play). Cambiaría la escena y la instancia del prefab del agua, y se podría guardar sin querer.

## Pruebas (2026-11-17)

- **Compilación:** limpia, sin errores ni avisos nuevos.
- **Sin conexión** (`StartOfflineTest`), ciclo completo a ×30 grabado con `StartRecording`: 4897 frames, 4 cambios de fase (Amanecer → Día → Atardecer → Noche → Amanecer).
  - El salto en los cambios de fase fue de 0,0002–0,0004 (1 = un canal de color de 0 a 1).
  - El mayor salto entre frames fue 0,0167, a mitad del día, por un frame lento del editor (el progreso avanzó 0,018 en un frame), no por un cambio de perfil.
- **En red** (MPPM, escenario DosJugadores, host + clon), en la noche:
  - Colores de luz, ambiente, niebla, cielo, agua y post idénticos en las dos instancias.
  - Altura de la luna 1,0° en el host y 1,1° en el clon, leídas con 0,47 s de diferencia (28 ticks).
  - En el amanecer, los valores difieren solo por la diferencia de tick de lectura.
- **Noche legible:** los cuatro abrigos, a contraluz de la luna, se distinguen por color y luminancia (hueso > verde > violeta > rojo). La etiqueta "Guardafaro 2", la HUD y los núcleos cian de los ecos en la isla también se leen.

**No probado:**

- Una build.
- Más de 2 jugadores reales (los guardafaros 3 y 4 de las capturas son copias visuales).
- Un ciclo entero a ×1.
- Un eco de cerca de noche (solo los de la isla, a unos 30 m).

## Pendiente para otras tareas

- **F3-01 (haz y lámpara):** la regla "el faro es lo más cálido y lo más brillante" de noche depende de la lámpara y el haz, que todavía no existen. Ahora lo más cálido es el acento naranja `#E8743B` del faro.
  - El shader del agua solo usa la luz principal (`GetMainLight`): el haz no iluminará el mar si no se añaden luces adicionales al shader o un efecto propio.
  - La direccional de noche es la luna (0,6, `#8FA8CC`), con sombra al 50 %. El haz no debe proyectar sombra ([[style]] §2.2).
- **F5-06 (Niebla espesa):** el perfil `LP_NieblaEspesa` existe solo como dato (`DayNightLightingConfig.thickFog`). Falta decidir cómo se mezcla. Lo más sencillo es añadir a `DayNightLighting` una capa "humor" con peso 0–1 que mezcle el resultado con ese perfil. El humor lo elige el host y llega en red; la mezcla es local.
- **F6-06 (niebla final):** la niebla es solo la lineal de URP más la banda del cielo. Las partículas de niebla deberían tomar `RenderSettings.fogColor` para coincidir con la fase.
- **Zonas:** los perfiles son la base de la Zona 1. Para la Zona 2 (niebla de noche `#30484F`) y la Zona 3 (`#3A3A5C`) se puede añadir un juego de perfiles por zona a la configuración.

← [[00 Inicio]] · [[GDD]] · [[style]] · [[Mar]] · [[Ciclo día y noche]] · [[PROGRESS]]
