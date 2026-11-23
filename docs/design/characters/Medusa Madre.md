---
tipo: personaje
categoria: jefe
zona: 1
estado: en-unity
modelo: placeholder
fecha: 2026-11-20
tags: [personaje, jefe, eco, medusa-madre]
---

# Medusa Madre

> Primer jefe del juego: una medusa gigante hecha de niebla que emerge junto al faro en la **noche 5 de la Zona 1, Aguas Tranquilas** (ver [[GDD]], "Zonas"). Golpea la cubierta con dos tentáculos de ataque, suelta [[Chispa Gris|Chispas]] desde debajo de la campana y, a mitad de combate, se enfurece: le crece una corona de púas y su luz pasa de violeta a magenta.

> [!warning] Modelo placeholder
> El modelo actual está hecho con mallas low-poly generadas por código (cúpula, elipsoides, conos y tubos), porque aún no hay packs del Asset Store (F0-07) y el proyecto no hace modelado propio. Ver [[Adelantar islas y enemigos]]. Cuando llegue el modelo definitivo se conservan el prefab, el Animator, los parámetros, los puntos hijos y los materiales: solo se cambia el hijo `Model`.

## Silueta

**Cúpula + líneas verticales** ([[style]] §3.2 y §3.3). Se reconoce a cualquier distancia por tres rasgos:

- **Campana en cúpula** de 8 m de diámetro, con 8 nervios luminosos que bajan de la cima al borde y 16 lóbulos colgantes que se deshilachan.
- **Cortina de tentáculos**: 16 tentáculos finos cuelgan del borde hasta el agua y siguen por debajo; 4 brazos orales ondulados bajan por el centro.
- **Dos tentáculos de ataque** gruesos, con púas en la punta, que cuelgan del borde delantero. Al atacar se levantan por encima de la campana: esa pose (dos líneas oblicuas sobre la cúpula) avisa del golpe.

Su núcleo violeta asoma **bajo la campana**: desde la cubierta, que queda por debajo del borde, se ve el núcleo, el hueco iluminado de la subumbrela y los brazos orales.

En la **fase 2** la silueta cambia: una corona de 24 púas sale de la campana (dos anillos), lo que la convierte en una "mina marina" erizada. Se distingue de la fase 1 también en blanco y negro.

No debe confundirse con nada: es el único ser con forma de cúpula y el más grande del juego (escala de [[style]] §3.4: 14–15 m).

**Prueba de silueta** ([[style]] §3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, FOV vertical 60°. Está en el tercer panel de cada captura (sección **Capturas**), con un [[Guardafaro]] de 1,8 m a escala a su izquierda. Ese panel es de 640 × 900 px (unos 39 px por metro a 20 m, en vez de los 47 de 1080p). La Medusa no cabe en un recorte de 1080p a 20 m; su lectura importa más de lejos, desde la cubierta y con niebla.

## Tamaño

- **Campana:** 8 m de diámetro (8,5 m con los lóbulos). La cima está a **10,6 m** sobre el agua y el borde a unos **5,2 m**.
- **Tentáculos finos:** del borde hasta **−3,4 m** (bajo el agua). **Tentáculos de ataque:** hasta −4,6 m en reposo (10 m de largo en tres tramos).
- **Alto total:** 15,3 m de la cima a la punta de los tentáculos de ataque. Visibles sobre el agua: 10,6 m.
- **Pivote a nivel del mar** (y = 0), 1 unidad = 1 m, Y arriba, mira hacia **+Z** (hacia el faro).
- **Triángulos:** **4.920** en 12 renderers (límite duro de los jefes en [[style]] §2.1: 15.000; LOD1: 6.000). El placeholder ya cabe en el presupuesto de LOD1, así que no lleva LOD Group; el modelo definitivo sí lo necesitará.

| Renderer | Tris | Qué es |
| --- | --- | --- |
| `Bell` | 1.984 | Cúpula exterior, subumbrela, anillo del borde, 8 nervios y 16 lóbulos |
| `Spikes` | 192 | Corona de la fase 2 (escala 0 en la fase 1) |
| `Core` | 312 | Núcleo (punto débil) y 4 gónadas |
| `OralArms` | 560 | 4 brazos orales |
| `Tentacles_A` / `Tentacles_B` | 768 + 768 | 16 tentáculos finos, en dos grupos alternos |
| `TentacleL` / `TentacleR` (con `Mid` y `Tip`) | 168 + 168 | Tentáculos de ataque en tres tramos |

## Paleta

Colores de [[style]] §1.5. Sin amarillo (es la luz del faro), sin cian (es el núcleo de los ecos comunes) y sin rojo anaranjado (es la lava de la Zona 3).

| Uso | Fase 1 | Fase 2 |
| --- | --- | --- |
| Cuerpo | `#161C28` | `#1C1626` (un punto de violeta) |
| Borde / disolución | `#3A4A63` | `#4A3A63` |
| Núcleo, nervios y fresnel | `#C77DFF` violeta bioluminiscente, HDR **1,9** | `#FF5FA2` magenta, HDR **2,0** |
| Destello de golpe | `#C9D6DC` | `#C9D6DC` |

Las dos intensidades están dentro del escalón 3 de la jerarquía de brillo (1,6–2,0, [[style]] §1.9): nunca más que la linterna ni que el haz.

## Materiales

Los dos son del shader compartido `FaroALaDeriva/Eco Niebla` (`Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader`), **sin cambios en el shader**: los demás ecos no se tocan. Los valores comunes vienen de la plantilla `Eco_Niebla_Base.mat`. El shader está descrito en la ficha de [[Chispa Gris]].

- `Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre.mat`: fase 1. Es el único material que lleva el prefab (los 12 renderers lo comparten).
- `Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat`: fase 2. Lo pone F3-14 cambiando el material de los renderers (como el `Bebedor_Lleno` de [[style]] §1.5). Con este son 2 materiales, el máximo de los jefes.
- **Color de vértice:** R = núcleo (el núcleo a 1; gónadas 0,8; nervios 0,55; subumbrela 0,3; arranque de los brazos orales 0,3; puntas de las púas 0,5). G = deshilachado (lóbulos, puntas de los tentáculos y de los brazos).

| Parámetro | Fase 1 | Fase 2 | Para qué |
| --- | --- | --- | --- |
| `_CoreColor` / `_CoreIntensity` | `#C77DFF` / 1,9 | `#FF5FA2` / 2,0 | Núcleo, nervios y fresnel |
| `_BodyColor` / `_EdgeColor` | `#161C28` / `#3A4A63` | `#1C1626` / `#4A3A63` | Cuerpo y borde |
| `_FresnelStrength` | 0,30 | 0,35 | Borde que recorta la cúpula contra el cielo |
| `_FrayAmount` | 0,45 | 0,55 | Deshilachado |
| `_NoiseScale` / `_NoiseSpeed` | 1,5 / 0,6 | 1,5 / 1,2 | Grano de unos 0,7 m (criatura de 15 m); en la fase 2 la niebla hierve |
| `_WobbleAmount` | 0,06 m | 0,09 m | Bamboleo de vértices |
| `_DissolveEdge` | 0,06 | 0,06 | Borde de la disolución al morir |
| `_HitFlash` / `_Stunned` / `_Dissolve` | 0 | 0 | **Animables** por la IA en una instancia temporal |

Sin luces propias: el violeta lo dan el material y el bloom. No suma al límite de 8 luces ([[style]] §2.2).

## Prefab

`Assets/_Game/Prefabs/Enemies/MedusaMadre_Visual.prefab`. Jerarquía (las rutas importan: los clips animan estos nombres):

```
MedusaMadre_Visual            (Animator, sin root motion)
└─ Model
   ├─ SlamTarget_L / _R       (marcas fijas: donde golpean los tentáculos de ataque)
   └─ Root                    (flota, se inclina, se hunde al morir)
      ├─ Bell                 (campana; pivote en el centro de la cúpula, a 6 m: late con su escala)
      │  ├─ Spikes            (corona de la fase 2; escala 0 en la fase 1)
      │  └─ BeamTarget
      ├─ Core                 (núcleo y gónadas; pivote a 5 m)
      │  ├─ WeakPoint
      │  └─ SummonOrigin
      ├─ OralArms             (4 brazos orales; pivote a 5 m)
      ├─ Tentacles_A          (8 tentáculos finos; pivote a 5,15 m)
      ├─ Tentacles_B          (los otros 8, se mecen a destiempo)
      ├─ TentacleL            (tramo 1 del tentáculo de ataque izquierdo; pivote en el borde delantero)
      │  └─ Mid               (tramo 2, a 3,6 m)
      │     └─ Tip            (tramo 3 con púas, a 3,4 m)
      │        └─ Hitbox_TentacleL
      └─ TentacleR            (igual, a la derecha)
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `MeshFilter`, `MeshRenderer`, `Transform`. El prefab de red de F3-14 lo anida (como "Visual") y escribe los parámetros del Animator.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado ([[style]] §2.3). Los renderers no proyectan ni reciben sombras.

### Puntos hijos para @ia

Posiciones en reposo, en metros, en el espacio del prefab (pivote a nivel del mar, +Z hacia el faro).

| Punto | Ruta | Posición | Para qué |
| --- | --- | --- | --- |
| `BeamTarget` | `Model/Root/Bell/BeamTarget` | (0; 7,5; 0) | Centro de la campana: a dónde apuntan el haz, la linterna y el arpón; ancla de la barra de vida del jefe |
| `WeakPoint` | `Model/Root/Core/WeakPoint` | (0; 5,2; 0) | Centro del núcleo: **punto débil**. Se ve desde la cubierta, bajo el borde de la campana |
| `SummonOrigin` | `Model/Root/Core/SummonOrigin` | (0; 3,8; 1,2) | Origen de las [[Chispa Gris\|Chispas]] invocadas y de cualquier proyectil (sale entre los brazos orales, hacia delante) |
| `Hitbox_TentacleL` / `_R` | `Model/Root/Tentacle{L,R}/Mid/Tip/Hitbox_Tentacle{L,R}` | (±1,6; −3,1; 3,9) en reposo | Centro del tramo con púas. **Sigue la animación**: sirve para VFX, sonido y depuración, no para la lógica |
| `SlamTarget_L` / `_R` | `Model/SlamTarget_{L,R}` | (±2,05; 1,2; 8,76) | **Fijos.** Donde cada tentáculo de ataque cruza la altura de la cubierta (1,2 m sobre el mar) en el impacto del clip (1,0 s). Los calcula el builder sobre el clip `Attack` |

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/MedusaMadre/Animations/MedusaMadre.controller`. Mismo esquema que los ecos ([[Chispa Gris]], [[Trepador]]) con dos estados más y una capa para la fase 2. `EnemyVisual` puede escribir sus parámetros de siempre sin cambios.

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad horizontal en m/s (deriva). Igual que en los ecos |
| `IsGrounded` | bool (por defecto `true`) | Parámetro estándar; sin uso |
| `Attack` | trigger | Golpe con los dos tentáculos de ataque |
| `Summon` | trigger | Invocar Chispas o lanzar un proyectil |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdida (mientras sea `true`) |
| `PhaseChange` | trigger | Animación de enfurecerse (una vez, al pasar a la fase 2) |
| `Phase2` | bool | Aspecto de la fase 2 (corona de púas y núcleo que late rápido). Se queda en `true` |
| `Die` | trigger | Muere. No hay salida de Die |

**Capa base: estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `MedusaMadre_Idle` (4 s, bucle) | `Speed < 0,1` | Move, Attack, Summon, Hit, Stunned, PhaseChange, Die |
| Move | Blend tree 1D por `Speed`: `MedusaMadre_Move` a 0,5 m/s (timeScale 0,5) y a 3 m/s (timeScale 1,4) | `Speed > 0,0999` | Idle y los mismos que Idle |
| Attack | `MedusaMadre_Attack` (2,2 s; **impacto a 1,0 s**) | trigger `Attack` desde Idle o Move | Idle, Move o Stunned al 90 %; Hit, Stunned, PhaseChange o Die en cualquier momento |
| Summon | `MedusaMadre_Summon` (2,0 s; **suelta a 1,0 s**) | trigger `Summon` desde Idle o Move | Igual que Attack |
| Hit | `MedusaMadre_Hit` (0,6 s) | trigger `Hit` desde Idle, Move, Attack, Summon o Stunned | Idle, Move o Stunned al 90 %; PhaseChange o Die |
| Stunned | `MedusaMadre_Stunned` (2,4 s, bucle) | `Stunned = true` desde Idle, Move, Attack o Summon (y al terminar Attack, Summon, Hit o PhaseChange) | Idle con `Stunned = false`; Hit, PhaseChange o Die |
| PhaseChange | `MedusaMadre_PhaseChange` (2,6 s) | trigger `PhaseChange` desde cualquier estado vivo | Idle, Move o Stunned al 90 %; Die. **No la interrumpe un `Hit`** |
| Die | `MedusaMadre_Die` (3,2 s) | trigger `Die` desde cualquier estado | Ninguna |

Prioridad en cada estado: Die > PhaseChange > Hit > Stunned > Attack/Summon > deriva. Aturdida, `Attack` y `Summon` no hacen nada (el trigger queda cargado: haz `ResetTrigger`).

**Capa "Fase2"** (override, peso 1). Solo anima la escala de `Spikes` y de `Core`, así que se suma a cualquier estado de la capa base:

| Estado | Clip | Cuándo |
| --- | --- | --- |
| Fase1 (por defecto) | `MedusaMadre_Fase1` (4 s, bucle): sin púas; el núcleo late despacio (escala 1–1,06) | `Phase2 = false` |
| Fase2 | `MedusaMadre_Fase2` (1,6 s, bucle): púas a escala 1–1,12; núcleo grande que late rápido (1,1–1,22) | `Phase2 = true`; las púas crecen en un fundido de 1,5 s |

La simulación de `MedusaMadreVerify` recorre todas las transiciones y pasa: Idle → Move → Attack → Move → Idle → Summon → Idle → Hit → Idle → Stunned (Attack ignorado) → Idle → PhaseChange (con `Phase2`) → Idle/Fase2 con púas → Attack en fase 2 → Die (y nada la saca de Die).

**Lista**

- [x] Idle: flota subiendo y bajando 35 cm; la campana se contrae una vez cada 4 s y los tentáculos se mecen a destiempo.
- [x] Moverse (`Speed`): deriva inclinada hacia delante, late más rápido y los tentáculos quedan atrás.
- [x] Atacar (`Attack`): levanta los dos tentáculos de ataque por encima de la campana (0,8 s) y los descarga hacia delante (impacto a 1,0 s); la campana se echa hacia delante.
- [x] Invocar o lanzar (`Summon`): se encoge, se echa atrás y escupe hacia delante con los brazos orales (a 1,0 s).
- [x] Recibir golpe (`Hit`): sacudida hacia atrás y la campana se aplasta.
- [x] Aturdida (`Stunned`): se hunde 0,8 m, se tambalea y los tentáculos cuelgan flojos.
- [x] Cambio a fase 2 (`PhaseChange` + `Phase2`): se encoge, sube 1,6 m y se abre de golpe con los tentáculos en abanico; crece la corona de púas.
- [x] Morir (`Die`): se infla, se desploma y se hunde 4,5 m inclinándose; la disolución la hace el material.
- [ ] Barrido lateral con un tentáculo (segundo ataque). Si F3-14 lo quiere, se añade como trigger `Sweep` en una vuelta de @personajes.
- [ ] Emerger del agua al aparecer. Por ahora la IA puede subir la raíz desde −10 m mientras suena el aviso.

Son clips por transform sobre las piezas del placeholder. Con el modelo definitivo se sustituyen por clips con rig Generic, con los mismos estados y parámetros.

## Notas para @ia (F3-14)

Valores orientativos de la parte visual. La lógica decide; la animación solo acompaña.

- **Dónde ponerla:** raíz sobre el nivel del mar (y = 0; puede seguir las olas), mirando al faro con su +Z. Distancia recomendada entre el centro de la Medusa y el del faro: **unos 14 m**. Así el borde de la campana (4,2 m de radio) queda a unos 3 m del borde de la cubierta, y los `SlamTarget` caen a unos 5,2 m del centro del faro, sobre la cubierta (entre la torre, a 2,6 m, y el borde, a 6,5 m). Entre 13 y 15 m caen entre 4,2 y 6,2 m.
- **Hurtboxes sugeridas:** esfera de unos **4,2 m** de radio en `BeamTarget` para la campana y esfera de **1,3 m** en `WeakPoint` para el núcleo. Los tentáculos no necesitan colisión.
- **Ataque de tentáculos:** el clip avisa durante 0,8 s (los tentáculos suben por encima de la campana) y **golpea a 1,0 s**. Aplica el daño en ese momento con un temporizador propio en `FixedUpdateNetwork()`, en dos zonas de impacto fijas alrededor de `SlamTarget_L` y `SlamTarget_R` (por ejemplo cápsulas de 1 m de radio, de 2 m de largo hacia el faro). Cadencia mínima: lo que dura el clip, 2,2 s.
- **Invocar o lanzar:** suelta a **1,0 s**. Las Chispas o el proyectil salen de `SummonOrigin` (3,8 m de alto, delante del núcleo). Las Chispas pueden caer al agua y nadar hacia el faro como las de las oleadas.
- **Al recibir daño:** trigger `Hit` y `_HitFlash` de 1 a 0 en unos 0,2 s.
- **Aturdida** (haz con `stunOnHit`, linterna): `Stunned = true` y `_Stunned` a 1; al terminar, los dos a 0. El clip la hunde 0,8 m; las hurtboxes no tienen que seguirlo.
- **Fase 2:** en el umbral de vida que decida F3-14, dispara `PhaseChange`, pon `Phase2 = true` y cambia el material de **los 12 renderers** a `Eco_MedusaMadre_Fase2.mat` (los dos materiales tienen las mismas propiedades). `Phase2` debe ser estado de red: quien entra tarde pone el bool y el material sin disparar `PhaseChange`.
  > [!important] `EnemyVisual` y el cambio de material
  > `EnemyVisual` guarda los `sharedMaterials` de cada renderer en `Awake` y los **restaura** al terminar cada destello, aturdido o muerte. Si F3-14 cambia el material desde fuera, el primer golpe lo devolvería al violeta. Hace falta que `EnemyVisual` acepte un cambio de material base (soltar la instancia temporal, cambiar los `sharedMaterials` guardados y el material de origen) o un visual propio del jefe.
- **Al morir:** trigger `Die` y `_Dissolve` de 0 a 1 en **3,2 s** (lo que dura el clip: en su `EnemyData`, `deathDuration` = 3,2). El clip la hunde 4,5 m. Después, `Runner.Despawn`.
- **Velocidad:** el blend tree cubre de 0,5 a 3 m/s. Un jefe casi quieto que deriva a 1–1,5 m/s se ve bien.
- **Nada de eventos de animación ni root motion para la lógica.** Con "Cull Update Transforms", si el Host no la está mirando deja de animarse en el Host ([[style]] §2.3).
- **Cómo animar el material:** nunca con `MaterialPropertyBlock` (rompe el SRP Batcher). Instancia temporal del material, como hace `EnemyVisual`.
- **Oleada:** `Oleada_Z1_N5.boss` ya la espera a los 150 s de la noche 5 (ver [[Oleadas nocturnas]]).

## Origen del modelo

- **Ahora:** placeholder generado por código. Las mallas están guardadas como assets en `Assets/_Game/Art/Characters/MedusaMadre/Meshes/`. No usa nada de `Art/ThirdParty/`.
- **Asset Store (F0-07):** una medusa low-poly **animada con rig Generic** (huesos en la campana y en los tentáculos), de 15.000 tris o menos. Buscar "low poly jellyfish", "stylized jellyfish animated" o packs de criaturas marinas low-poly. El color lo da el material de niebla, así que la textura del pack no importa. Lo importante: que la campana sea una cúpula clara y que se puedan separar (o añadir) dos tentáculos gruesos de ataque.
- **O prompt para generador 3D con IA** (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized giant jellyfish boss made of dark smoke, large dome-shaped bell 8 m wide with eight raised ribs from top to rim and a scalloped fringe of hanging lobes, a glowing round core under the bell, four wavy oral arms in the center, sixteen thin long tentacles hanging straight down from the rim, two much thicker front tentacles ending in barbed tips, about 15 m tall, single flat dark color

  Al adaptarlo ([[style]] §4.2): reducir a 15.000 tris o menos, quitar la textura, marcar el núcleo y los nervios en el canal R del color de vértice y las puntas en el canal G, y asignar `Eco_MedusaMadre.mat`. El original va en `ArtSource/Characters/MedusaMadre/` con su `prompt.txt`.

**Cambiar el placeholder por el modelo definitivo**

1. En `MedusaMadre_Visual`, reemplazar el hijo `Model` por el modelo nuevo, con los mismos puntos hijos (`BeamTarget`, `WeakPoint`, `SummonOrigin`, `Hitbox_Tentacle{L,R}`, `SlamTarget_{L,R}`).
2. Sustituir los clips del controller por los nuevos, con los mismos estados, capas y parámetros. La corona de púas puede seguir siendo un renderer aparte que escala la capa Fase2.
3. Añadir un LOD Group (LOD1 de 6.000 tris o menos que conserve la cúpula y los tentáculos de ataque).
4. Repetir las capturas y la prueba de silueta.

**Scripts del placeholder**

Están en `ArtSource/Characters/MedusaMadre/`, fuera de `Assets/`, así que Unity no los compila. Se ejecutan contra el Editor abierto con `unity command "script run" --file <script> --entry <Clase>.Run`; la cabecera de cada archivo trae el comando completo.

- `MedusaMadreBuilder.cs`: genera o actualiza en su sitio las mallas, los dos materiales, los clips, el controller (con la capa Fase2) y el prefab. Conserva los GUID y los fileID. Su sección "Común a los ecos" es copia idéntica de la de `ChispaGrisBuilder.cs` y `TrepadorBuilder.cs`.
- `MedusaMadreVerify.cs`: comprueba la Medusa y [[Vela]] (parámetros, capas, prefab, triángulos, materiales, luces, puntos hijos) y simula sus Animator.
- `MedusaMadreCapture.cs`: rehace las dos capturas en una escena temporal sin guardar.

## Comportamiento (resumen)

Jefe de la noche 5 de la Zona 1. Aparece junto al faro, golpea la cubierta con sus tentáculos de ataque y suelta Chispas. A mitad de combate pasa a una segunda fase más agresiva. Es un eco: odia la luz y recibe ×2 dentro del haz. Al derrotarla suelta Perlas de Bruma ([[GDD]], "Recolección"). La lógica y las dos fases son de F3-14.

## Comportamiento en juego (F3-14)

Detalle completo, valores y pruebas en [[Jefe Medusa Madre]]. En corto:

- **Aparece** en la noche 5 a los 150 s, a **13,5 m** del centro del faro (los `SlamTarget` caen a unos 5,2 m del centro, sobre la cubierta). Sube desde −10 m en 4 s; mientras sube no ataca ni recibe daño. Aviso "La Medusa Madre emerge de la Bruma" y barra de vida.
- **Vida:** 1.200 con 1–2 jugadores (+35 % por cada jugador más). **Fase 2 al 50 %**: `PhaseChange` (2,6 s, invulnerable), `Phase2 = true` y `Eco_MedusaMadre_Fase2.mat` en los 12 renderers.
- **Golpe de tentáculos** (clip `Attack`): marcas en la cubierta desde el inicio, impacto a 1,0 s en dos cápsulas desde `SlamTarget_{L,R}` 2 m hacia el centro (1,1 m de radio). 25 de daño (30 en la fase 2) y 1 de integridad por tentáculo. Los tentáculos quedan 1,4 s sobre la cubierta: es la única ventana para las armas. En la fase 2 puede encadenar un golpe doble.
- **Invocar** (clip `Summon`, suelta a 1,0 s): 3 Chispas (4 en la fase 2) desde delante de `SummonOrigin`; asaltan la cubierta como las de la oleada.
- **Lluvia de niebla** (fase 2, clip `Summon`): 6 proyectiles desde `SummonOrigin` a puntos marcados de la cubierta (uno sobre cada guardafaros), 15 de daño, caen 1,4 s después de soltarlos.
- **Debilidad:** la luz. El **núcleo** (`WeakPoint`) arde 10/s mientras lo toca la linterna o el haz. Las armas no llegan al núcleo. **Inmune al aturdido.**
- **Muerte:** `Die` y disolución en 3,2 s. Si la derrotan, cada jugador recibe 3 de Aceite de Luz y 1 Perla de Bruma. Al amanecer se hunde sin botín.
- **Red:** todo lo decide el host; fase, ataque en curso y marcas son estado de red (`BossPhases`). Quien entra tarde ve la fase 2 con su material sin la animación de cambio.
- **Material de la fase 2 y `EnemyVisual`:** resuelto con `EnemyVisual.SetBaseMaterial` (el material base cambia y los destellos ya no lo devuelven al de la fase 1).
- **Pendiente:** clip de emerger y uno propio para la lluvia (hoy reutiliza `Summon`); que los tentáculos del clip `Attack` se queden sobre la cubierta hasta 2,4 s (el clip dura 2,2 s).

![[medusa-fase2.png]]

## Capturas

Tira de tres paneles: **de día** desde la cubierta, detrás de un [[Guardafaro]]; **de noche** (luna `#8FA8CC`, ambiente `#2C3E5C`, niebla lineal `#33445C` de 15 a 90 m) con un foco `#FFD34D` de intensidad 6 que hace de haz sobre la campana; y la **prueba de silueta** a 20 m. Escena temporal con un faro de prueba (cubierta de 6,5 m de radio a 1,2 m y torre de 2,6 m) y la Medusa a 16 m.

Fase 1, en reposo:

![[medusa-madre.png]]

Fase 2 (material `Eco_MedusaMadre_Fase2` y capa Fase2): de día en reposo; de noche y en silueta, en lo alto del ataque (0,8 s), con los dos tentáculos levantados por encima de la campana:

![[medusa-madre-fase2.png]]

## Relacionado

- Guía visual: [[style]] (§1.5 niebla y ecos, §1.9 jerarquía de brillo, §2 presupuesto y materiales, §3 siluetas)
- Decisión: [[Adelantar islas y enemigos]]
- Combate: [[Haz de luz]] · [[Combate]] · [[Estado del faro]] · [[Oleadas nocturnas]]
- Personajes: [[Chispa Gris]] (la invoca) · [[Trepador]] · [[Vela]] · [[Guardafaro]]
- Tareas: [[PROGRESS]]. F3-13 (esta ficha y el prefab visual), F3-14 (IA del jefe y sus dos fases: [[Jefe Medusa Madre]])
