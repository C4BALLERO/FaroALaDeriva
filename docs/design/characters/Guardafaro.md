---
tipo: personaje
categoria: jugador
zona: todas
estado: en-unity
modelo: placeholder
fecha: 2026-11-04
tags: [personaje, jugador, guardafaro]
---

# Guardafaro

> Los jugadores: los últimos cuidadores del faro a la deriva. Un solo modelo con 4 variantes de color de abrigo y sombrero, todos con la misma jugabilidad (ver [[GDD]], "Personajes" y "Jugador").

> [!warning] Modelo placeholder
> El modelo actual está hecho con mallas low-poly generadas por código (troncos de cono, cajas y esferas facetadas), porque aún no hay packs del Asset Store (F0-07) y el proyecto no hace modelado propio. Ver [[Adelantar F1 sin Fusion]]. El prefab, el Animator, los parámetros y los materiales por variante se conservan cuando llegue el modelo definitivo; solo se cambia el hijo `Model`.

## Silueta

Vertical, de proporciones humanas y bordes limpios. Se reconoce de lejos por dos rasgos:

- **Abrigo largo en trapecio**: estrecho en los hombros y abierto hasta las rodillas.
- **Sombrero de ala ancha y redonda**: es su rasgo único ([[style]] §3.3). El ala está exagerada un 25 % (0,76 m de diámetro) para que sobreviva a la distancia y al LOD1.

No debe confundirse con el [[Capitán de Niebla]], que también lleva sombrero y abrigo: el Capitán mide el doble, su tricornio es anguloso, no tiene piernas y sus bordes se deshilachan. El guardafaro siempre tiene piernas visibles bajo el abrigo y un sombrero redondo.

**Prueba de silueta** (§3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, 1080p, FOV vertical 60°. El personaje mide unos 85–90 px; el ala del sombrero y la forma del abrigo se leen de frente y de perfil, también en pose de carrera.

![[guardafaro-silueta.png]]

## Tamaño

- Altura: **1,8 m** hasta la coronilla; **1,92 m** con el sombrero puesto.
- Ancho: 0,8 m en el bajo del abrigo; ala del sombrero de 0,76 m.
- Pivote a los pies, 1 unidad = 1 m, Y arriba, mira hacia +Z.

## Paleta

Colores de [[style]] §1.7. Los abrigos van de más oscuro a más claro (L 0,14 · 0,21 · 0,33 · 0,79) para distinguirse también con daltonismo y bajo la luz azul de la noche.

| Jugador | Abrigo | Sombrero | Prefab |
| --- | --- | --- | --- |
| 1. Rojo bermellón | `#C0392B` | `#7A2219` | `Guardafaro_Visual_P1_Rojo` |
| 2. Verde hoja | `#4FAE5A` | `#2E6B37` | `Guardafaro_Visual_P2_Verde` |
| 3. Violeta | `#8E6AD6` | `#5A3E96` | `Guardafaro_Visual_P3_Violeta` |
| 4. Hueso | `#EDE6D6` | `#8A7F70` | `Guardafaro_Visual_P4_Hueso` |

Comunes a los cuatro:

| Uso | Color (hex) |
| --- | --- |
| Pantalón | `#3B3F47` |
| Botas, cinturón y cinta del sombrero | `#4A3528` |
| Hebilla de latón | `#8F7650` |
| Piel (solo del placeholder; con el pack se deja la suya) | `#C68E6A` |
| Brillo / núcleo | Ninguno. Solo su linterna, cuando la use (color del faro, `#FFD34D`) |

Ningún guardafaro usa amarillo, cian, azul oscuro ni gris oscuro: son colores del faro y de la Bruma.

## Materiales

- **Un material por variante** (4 en total), shader `Universal Render Pipeline/Simple Lit`, compatible con el SRP Batcher, sin `MaterialPropertyBlock` y sin GPU Instancing.
- Cada material usa una **textura de paleta** de 64×64 px (cuadrícula 4×4 de celdas de 16 px, filtro Point, sin mipmaps, compresión High Quality con BC7 forzado en Standalone, como pide [[style]] §2.3). Se comprobó que tras comprimir todos los píxeles de cada celda conservan su HEX exacto. Las celdas son: abrigo, sombrero, pantalón, cuero, latón y piel; las celdas libres son magenta para detectar UV mal colocadas.
- Las 4 paletas solo cambian las celdas de abrigo y sombrero. Recolorear una variante es editar su PNG.
- Sin emisión y sombreado plano (normales por cara).
- **Especular apagado:** `_SpecularHighlights = 1`. En Simple Lit es el enum `SpecularSource`, donde 0 activa el especular y 1 lo apaga. Los materiales no tienen ningún keyword activo: ni `_SPECULAR_COLOR`, ni `_SPECGLOSSMAP`, ni `_GLOSSINESS_FROM_BASE_ALPHA`.
- Archivos: `Assets/_Game/Art/Characters/Guardafaro/Materials/Guardafaro_P*.mat` y `Textures/Guardafaro_Paleta_P*.png`.

## Prefabs

| Prefab | Qué es |
| --- | --- |
| `Assets/_Game/Prefabs/Characters/Guardafaro_Visual.prefab` | Base. Raíz `Guardafaro_Visual` con el `Animator`; hijo `Model` con el placeholder. Material del jugador 1. |
| `Guardafaro_Visual_P1_Rojo` … `P4_Hueso` | Prefab variants de la base. Solo cambian el material de los 7 renderers, con un override explícito en las cuatro (también en P1, aunque use el mismo material que la base). El Animator se hereda sin overrides. |

Jerarquía (las rutas importan: los clips animan estos nombres):

```
Guardafaro_Visual            (Animator, sin root motion)
└─ Model
   └─ Hips                   (cadera, y = 0,92 m)
      ├─ Torso               (abrigo, cinturón, hebilla)
      │  ├─ Head             (cabeza y cuello)
      │  │  └─ Hat           (sombrero)
      │  ├─ Arm_L
      │  └─ Arm_R
      ├─ Leg_L               (pantalón y bota)
      └─ Leg_R
```

- Solo es visual: sin `NetworkObject`, colliders, scripts ni cámara. El jugador en red (F1-03) anida una variante dentro de su prefab y escribe los parámetros del Animator.
- `Animator`: Culling Mode "Cull Update Transforms", `Apply Root Motion` desactivado. La lógica de movimiento no debe depender de la animación ([[style]] §2.3).
- **Presupuesto:** 466 triángulos y 7 renderers con el mismo material (límite 5.000, objetivo 3.500).

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Guardafaro/Animations/Guardafaro.controller`.

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad horizontal en m/s |
| `IsGrounded` | bool (por defecto `true`) | Está tocando el suelo |
| `Jump` | trigger | Inicio del salto |
| `Attack`, `Hit`, `Die` | trigger | Parámetros estándar del proyecto; aún sin estados |
| `Stunned` | bool | Parámetro estándar del proyecto; aún sin estado |

**Estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `Guardafaro_Idle` (2 s, bucle) | `Speed < 0,1` | Locomotion, Jump, Fall |
| Locomotion | Blend tree 1D por `Speed`: `Guardafaro_Walk` en 4 m/s (timeScale 2), `Guardafaro_Run` en 7 m/s (timeScale 1,4). `GuardafaroBuilder` deja 2/5 m/s y `PlayerBuilder` (F1-03) lo reajusta | `Speed > 0,0999` | Idle, Jump, Fall |
| Jump | `Guardafaro_Jump` (0,35 s) | trigger `Jump` desde Idle o Locomotion | Fall al 90 % del clip |
| Fall | `Guardafaro_Fall` (0,6 s, bucle) | después de Jump, o `IsGrounded = false` (caer de un borde) | Idle o Locomotion cuando `IsGrounded = true`, según `Speed` |

Las condiciones de `Speed` son `Less 0,1` para ir a Idle y `Greater 0,0999` para ir a Locomotion. Así, con `Speed` exactamente en 0,1 siempre hay una salida, también desde Fall.

La zancada de caminar es de ±20° para que las piernas no atraviesen el bajo del abrigo. Al correr (±50°) las piernas salen del abrigo, que es lo esperado en esa pose.

**Lista**

- [x] Idle: respiración (cadera y pecho), cabeza que mira a los lados.
- [x] Moverse (`Speed`): caminar y correr, con balanceo de brazos y piernas; al correr se inclina hacia delante.
- [x] Saltar (`Jump`): agacharse y estirarse con los brazos arriba.
- [x] Caer (`IsGrounded`): brazos abiertos con aleteo.
- [ ] Atacar (`Attack`): con la herramienta o el arma en mano (fase de combate).
- [ ] Recibir golpe (`Hit`).
- [ ] Aturdido (`Stunned`).
- [ ] Morir (`Die`): caer como "Alma" ([[GDD]], "Jugador").
- [ ] Nadar y trepar escaleras ([[GDD]], "Jugador").
- [ ] Recolectar (talar, picar) e interactuar.

Las animaciones actuales son clips por transform sobre las piezas del placeholder: baratas y suficientes para probar el movimiento. Con el modelo definitivo se sustituyen por animaciones Humanoid del pack o de Mixamo (anotadas en [[credits|Créditos]]), con los mismos nombres de estado y parámetros.

## Origen del modelo

- **Ahora:** placeholder generado por código (mallas guardadas como assets en `Assets/_Game/Art/Characters/Guardafaro/Meshes/`). No usa nada de `Art/ThirdParty/`.
- **Asset Store (F0-07):** personaje low-poly con rig Humanoid, de la misma familia que los packs del mundo (por ejemplo, la línea POLYGON de Synty). Requisitos de [[style]] §4.1: abrigo y sombrero en zonas separadas de la paleta o en submallas, y un sombrero de ala ancha o una pieza recortable para hacerlo.
- **O prompt para generador 3D con IA** (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized lighthouse keeper, adult, long trapezoid coat down to the knees, wide round-brimmed hat, belt with a small brass buckle, sturdy boots, simple hands, friendly neutral pose, A-pose, about 1.8 m tall, flat colors: coat red, hat dark red, trousers dark grey, boots dark brown

**Cambiar el placeholder por el modelo definitivo**

1. Importar el modelo en `Art/ThirdParty/` (sin tocarlo) y crear las variantes y materiales en `Assets/_Game/Art/Characters/Guardafaro/`.
2. En `Guardafaro_Visual`, reemplazar el hijo `Model` por el modelo nuevo y asignar su Avatar al `Animator` de la raíz.
3. Sustituir los clips del controller por los Humanoid (mismos estados y parámetros).
4. Volver a aplicar el material de cada variante en los 4 prefab variants (los overrides apuntan a los renderers antiguos).
5. Repetir las capturas y la prueba de silueta.

**Scripts del placeholder**

Están en `ArtSource/Characters/Guardafaro/`, fuera de `Assets/`, así que Unity no los compila. Se ejecutan en memoria contra el Editor abierto con `unity command "script run" --file <script> --entry <Clase>.Run`; la cabecera de cada archivo trae el comando completo.

- `GuardafaroBuilder.cs`: genera o actualiza en su sitio mallas, paletas, materiales, clips, controller, prefab base y variantes. Conserva los GUID y los fileID.
- `GuardafaroVerify.cs`: comprueba parámetros, estados, prefabs, triángulos, keywords, overrides y paletas, y simula el Animator.
- `GuardafaroCapture.cs`: rehace las tres capturas en una escena temporal sin guardar.

## Notas para F1-03

Avisos de qa para quien haga el jugador en red:

- **Trigger `Jump`:** actívalo solo cuando el jugador está en el suelo, o llama a `ResetTrigger("Jump")` al aterrizar. Si se activa en el aire, queda cargado y el personaje vuelve a saltar en cuanto aterriza.
- **Umbrales de `Speed`:** el controller ya usa `Less 0,1` y `Greater 0,0999`, así que ningún estado se queda sin salida con `Speed` en 0,1. Si cambias los umbrales, mantén ese margen.
- **Velocidades de caminar y correr:** el blend tree pone Walk en 2 m/s y Run en 5 m/s. Ajústalos a las velocidades reales del movimiento (o escala la velocidad del estado) para que los pies no patinen.
- `Speed` es la velocidad horizontal en m/s; `IsGrounded` se escribe en cada tick. La lógica no debe depender de la animación: `Cull Update Transforms` y sin root motion.

## Comportamiento (resumen)

Movimiento en tercera persona: caminar, correr, saltar, nadar y trepar escaleras. Vida 100 y estamina 100. Al morir cae como "Alma" y reaparece en el faro a los 15 s. Ver [[GDD]].

## Capturas

De día (luz del sol `#FFE2B8` desde el lado de la cámara, ambiente `#9FC3C9`), en el orden de jugador 1 a 4. Se ven los colores reales de [[style]] §1.7 y el hueso queda blanco cálido:

![[guardafaro-variantes.png]]

De noche (luna `#8FA8CC`, ambiente `#2C3E5C`, fondo de niebla `#33445C`), en poses de idle, caminar, correr y caída. Los cuatro abrigos se siguen distinguiendo por color y por valor:

![[guardafaro-noche.png]]

La prueba de silueta a 20 m está en la sección **Silueta**.

## Relacionado

- Guía visual: [[style]] (§1.7 paleta, §2 presupuesto, §3 siluetas)
- Decisión: [[Adelantar F1 sin Fusion]]
- Personajes: [[Vela]] · [[Capitán de Niebla]]
- Tareas: [[PROGRESS]] (F1-02)
