---
tipo: escena
fecha: 2026-11-04
tarea: F1-05
escena: Assets/_Game/Scenes/Mar.unity
estado: vigente
tags: [faro, mundo, escena, mar, dia]
---

# Escena Mar

Escena base del mar abierto (tarea F1-05): agua low-poly, cielo, niebla de URP, sol y post-procesado mínimo con la paleta de **día** de [[style]] §1.1 y la niebla de §1.11. Sin red, sin faro, sin islas y sin ciclo día/noche (llegan en F1-06, F3-11 y F2-11/F2-12). Mundo del [[GDD]]: el Mar Gris, Zona 1 (Aguas Tranquilas).

![[mar-dia.png]]

*Vista desde la cámara de previsualización, a 2 m de altura (altura de jugador).*

![[mar-dia-general.png]]

*Vista general desde 16 m: la niebla se come el mar a partir de unos 100 m y lo funde con la banda clara del horizonte.*

## Contenido de la escena

| Objeto | Qué es |
| --- | --- |
| `Sol` | Directional Light, única luz con sombra (soft) de la escena ([[style]] §2.2) |
| `Global Volume` | Volume global con el perfil `VP_Mar_Dia` |
| `Mar_Agua` | Instancia del prefab `Prefabs/World/Mar_Agua` (malla + material de agua, no proyecta sombra) |
| `SpawnPoint_Faro` | Objeto vacío en el origen, referencia para F1-06 (sin lógica) |
| `Camara_Previsualizacion` | Cámara a 2 m de altura con post-procesado y SMAA. Se quita cuando exista la cámara del jugador (F1-03) |

## Valores usados

### Colores (sRGB)

| Uso | HEX | Fuente |
| --- | --- | --- |
| Mar (cerca) | `#2A9D9A` | §1.1 Mar |
| Mar (lejos, de 25 a 150 m) | `#1F6F7A` | §1.1 Mar profundo |
| Espuma (crestas) | `#E8F4F0` | §1.1 Espuma |
| Cielo, cénit | `#5FB4C9` | §1.1 |
| Cielo, horizonte | `#F2C9A0` (objetivo). En el material va `#FFAF7E`, compensado; en pantalla se mide `#CBA585` (tono 28°, saturación 0,35) | §1.1 |
| Banda de niebla del horizonte | `#C9D6DC` | §1.1 Niebla de día |
| Sol (luz y disco) | `#FFE2B8`, intensidad 1,0 | §1.1 |
| Luz ambiente (modo Flat) | `#9FC3C9` | §1.1 |

### Niebla (RenderSettings, lineal)

| Inicio | Fin | Color |
| --- | --- | --- |
| 40 m | 250 m | `#C9D6DC` |

Son los valores de partida de [[style]] §1.11 para el día, sin cambios.

### Post-procesado (`VP_Mar_Dia`)

- **Tonemapping:** Neutral.
- **Bloom:** umbral 1, intensidad 0,6, dispersión 0,6 ([[style]] §1.9). En esta escena no brilla nada: el agua y el cielo están limitados a 0,95 para que el bloom quede reservado a los emisivos (el faro, los ecos).
- **Color Adjustments:** exposición posterior +0,4 EV. El tonemapping neutro oscurecía los tonos medios un 25 % y el cielo y la niebla salían grises. La exposición se aplica después del bloom, así que el umbral 1 sigue midiéndose sobre el color HDR original. Es la exposición base de todos los perfiles de fase ([[style]] §1.9).
- **Compensación del horizonte:** aun con la exposición, Neutral desatura el melocotón y lo vuelve más amarillo (con `#F2C9A0` en el material salía `#C5B39B`, con una saturación de 0,21). Por eso el material lleva `#FFAF7E`. En pantalla da `#CBA585`, con el tono (28° frente a 30°) y la saturación (0,35 frente a 0,34) del HEX de la paleta. Queda algo más oscuro (V 0,80 frente a 0,95): el tonemapping no deja llegar más arriba sin subir la exposición de toda la escena.

### Agua

- **Malla:** `Mesh_WaterGrid`, rejilla de 90 × 90 quads, **16.200 triángulos** (8.281 vértices). El presupuesto de [[style]] §2.1 es de 20.000. Es más densa en el centro (2,5 m por quad) que en el borde (21,7 m) y mide 800 × 800 m. Solo tiene posición (sin normales ni UV) y no es legible desde la CPU (`isReadable` = false).
- **Shader:** `FaroALaDeriva/Water Stylized` (HLSL escrito a mano, compatible con el SRP Batcher). Hace el movimiento sin scripts:
  - 3 olas senoidales por desplazamiento de vértices. Cada una tiene dirección, amplitud (0,22 / 0,13 / 0,07 m) y longitud (21 / 12 / 7 m), y velocidad de agua profunda × 0,55.
  - Cada ola se aplana entre 3 y 9 veces su longitud de distancia a la cámara, para evitar el parpadeo donde la malla es menos densa.
  - Sombreado plano por normal de cara, con contraste de facetas × 3.
  - Recibe la sombra del sol al 55 %. Destello del sol por faceta.
  - Espuma: se interpola la altura de la ola y se corta en el fragmento donde pasa del 55 % de la altura máxima (mezcla 0,35). Así la espuma sigue el contorno de las crestas y no rellena triángulos sueltos.
  - Niebla de URP.
  - No proyecta sombra y no usa texturas.
- **Cielo:** `FaroALaDeriva/Skybox Gradient`, un degradado plano en espacio sRGB con la curva 1 − (1 − y)^3,5. Así el melocotón se lee a la altura de los ojos (los primeros 5–10° sobre el horizonte) antes de pasar al turquesa. La banda del color de la niebla es estrecha: todo bajo el horizonte y se desvanece en ~1°, para que el borde del mar se funda con el cielo. El disco de sol es suave y sale de la dirección de la luz principal.

## Archivos

- Escena: `Assets/_Game/Scenes/Mar.unity` (en Build Settings).
- Agua: `Assets/_Game/Art/Environment/Sea/` (`Water_Stylized.shader`, `M_Water_Day.mat`, `Mesh_WaterGrid.asset`).
- Cielo y post-procesado: `Assets/_Game/Art/Environment/Sky/` (`Skybox_Gradient.shader`, `M_Skybox_Day.mat`, `VP_Mar_Dia.asset`).
- Prefab: `Assets/_Game/Prefabs/World/Mar_Agua.prefab`.
- Scripts de editor de un solo uso (fuera de `Assets/`): `ArtSource/Environment/Sea/MarBuilder.cs` (genera todo), `MarCapture.cs` (capturas) y `MarVerify.cs` (comprobación). La cabecera de cada uno dice cómo ejecutarlo.

## Pendiente para otras tareas

- **F1-03:** el agua debe seguir a la cámara del jugador, moviéndose en pasos de 2,5 m para que las facetas no "naden". Hay que quitar `Camara_Previsualizacion`.
- **F2-11/F2-12:** pasar el cielo, la niebla, el sol y el post-procesado a perfiles por fase (día, atardecer, amanecer, noche) y por zona. Los valores de esta nota son los del día. Los perfiles por fase ya están hechos (F2-12): ver [[Luz y niebla]]. Faltan los perfiles por zona.
- Si algún sistema necesita la altura del agua (botes, flotación), debe repetir la fórmula de `SeaHeight` del shader con los mismos parámetros del material.
  - Hecho: `SeaWaves.Height` (F1-06) y `SeaFloat` (F3-10), compartido por el faro y el [[Bote de remos]].
- El Cerro Tunari en el horizonte no está en esta tarea.

← [[00 Inicio]] · [[GDD]] · [[style]]
