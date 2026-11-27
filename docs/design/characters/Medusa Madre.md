---
tipo: personaje
categoria: jefe
zona: 1
estado: en-unity
modelo: blender
fecha: 2026-11-20
actualizado: 2026-11-27
tags: [personaje, jefe, eco, medusa-madre]
---

# Medusa Madre

> Primer jefe del juego: una medusa gigante hecha de niebla que emerge junto al faro en la **noche 5 de la Zona 1, Aguas Tranquilas** (ver [[GDD]], "Zonas"). Golpea la cubierta con dos tentáculos de ataque, suelta [[Chispa Gris|Chispas]] desde debajo de la campana y, a mitad de combate, se enfurece: le crece una corona de púas y su luz pasa de violeta a magenta.

> [!info] Modelo propio en Blender
> Desde el 2026-11-24 el modelo, el rig y los clips salen de scripts de Blender ([[Modelos propios en Blender]]). Sustituye al placeholder por código sin cambiar el prefab, el Animator, los parámetros, los materiales ni los puntos que usa la IA. Cómo se rehace: **Origen del modelo**.
>
> **Pasada de detalle (2026-11-27):** campana lobulada, venas ramificadas, núcleo con estructura de órgano, brazos orales en cortina, más tentáculos finos, tentáculos de ataque con placas y mano en ancla, y corona de púas de tres tamaños. Lo que cambió está en **Detalle del modelo**.

![[medusa-madre-unity.png]]

## Silueta

**Cúpula + líneas verticales** ([[style]] §3.2 y §3.3). Se reconoce a cualquier distancia por tres rasgos:

- **Campana en cúpula** de 8 m de diámetro, con 16 lóbulos hinchados, 8 nervios luminosos que se ramifican y 16 lóbulos colgantes en volantes que se deshilachan (los delanteros son cortos para no tapar el núcleo).
- **Cortina de tentáculos**: 16 tentáculos finos, cada uno con un filamento más fino al lado, cuelgan del borde hasta el agua y siguen por debajo. Delante, hacia el faro, dejan un hueco de unos 76° (38° a cada lado). Por el centro bajan 4 brazos orales en cortina.
- **Dos tentáculos de ataque** gruesos, anillados con placas, con una maza de garfios y una mano de garras en la punta. Cuelgan a los lados del núcleo y lo enmarcan. Al atacar se levantan por encima de la campana: esa pose (dos líneas oblicuas sobre la cúpula) avisa del golpe.

Su núcleo asoma **bajo la campana**: desde la cubierta, que queda por debajo del borde, se ven el núcleo (esfera, pétalos y anillo), el hueco iluminado de la subumbrela y los brazos orales.

En la **fase 2** la silueta cambia: una corona de 31 púas de tres tamaños sale de la campana (tres anillos), lo que la convierte en una "mina marina" erizada. Se distingue de la fase 1 también en blanco y negro.

No debe confundirse con nada: es el único ser con forma de cúpula y el más grande del juego (escala de [[style]] §3.4: 14–15 m).

**Prueba de silueta** ([[style]] §3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, FOV vertical 60°. Está en el tercer panel de cada captura (sección **Capturas**), con un [[Guardafaro]] de 1,8 m a escala a su izquierda. Ese panel es de 640 × 900 px (unos 39 px por metro a 20 m, en vez de los 47 de 1080p). La Medusa no cabe en un recorte de 1080p a 20 m; su lectura importa más de lejos, desde la cubierta y con niebla.

## Tamaño

- **Campana:** 8 m de diámetro (8,5 m con los lóbulos). La cima está a **10,6 m** sobre el agua y el borde a unos **5,2 m**.
- **Tentáculos finos:** del borde hasta **−3,4 m** (bajo el agua). **Tentáculos de ataque:** salen a 2 m del eje y llegan hasta unos −4,4 m en reposo (unos 9 m de largo en cuatro tramos).
- **Alto total:** 14,7 m de la cima a la punta de los tentáculos de ataque; la cima queda a 10,6 m sobre el agua (11,4 m con la corona de la fase 2).
- **Pivote a nivel del mar** (y = 0), 1 unidad = 1 m, Y arriba, mira hacia **+Z** (hacia el faro).
- **Triángulos:** **14.055** (LOD0) y **5.031** (LOD1); antes de la pasada de detalle, 10.036 y 3.432. Límites de los jefes en [[style]] §2.1: 15.000 y 6.000. LOD Group: LOD1 por debajo del 25 % de la pantalla; se oculta al 1 %.
- **Huesos:** **70** (límite 75), los mismos que antes; como mucho 4 por vértice.

| Parte | LOD0 | LOD1 | Qué es |
| --- | --- | --- | --- |
| Campana | 2.688 | 640 | Cara exterior con 16 lóbulos y pliegue en la cima, subumbrela con anillos musculares y grosor del borde |
| Lóbulos del borde | 768 | 256 | 16 láminas de doble cara con volantes |
| Nervios | 1.696 | 544 | 8 nervios, venas secundarias con ramitas, venas de los surcos y canal del borde (en el LOD1, sin ramitas ni venas de los surcos) |
| Núcleo | 1.534 | 543 | Esfera, 5 pétalos, anillo, 10 filamentos (5 en el LOD1), tallo y 4 gónadas |
| Brazos orales | 1.536 | 384 | 4 brazos de 3 aletas en cortina con volantes |
| Tentáculos finos | 2.624 | 1.088 | 16 principales (8 con nódulos) y 16 filamentos secundarios |
| Tentáculos de ataque | 2.124 | 956 | 2, con 12 placas, 14 garfios y 4 garras cada uno (6, 6 y 3 en el LOD1) |
| Corona | 1.085 | 620 | 31 púas de tres tamaños en tres anillos (escala 0 en la fase 1) |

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

- `Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre.mat`: fase 1. Es el único material que lleva el prefab (los dos LOD lo comparten).
- `Assets/_Game/Art/Characters/MedusaMadre/Materials/Eco_MedusaMadre_Fase2.mat`: fase 2. Lo pone F3-14 cambiando el material de los renderers (como el `Bebedor_Lleno` de [[style]] §1.5). Con este son 2 materiales, el máximo de los jefes.
- **Color de vértice:** R = núcleo (esfera del núcleo 1; gónadas 0,8; pétalos 0,8–0,55; anillo del núcleo 0,7; filamentos 0,6–0,3; nervios 0,55; canal del borde 0,5; puntas de las púas y de los garfios 0,5; tallo 0,45; venas secundarias 0,42–0,35; nódulos de los tentáculos 0,4; subumbrela 0,26–0,36; arranque de los brazos orales 0,3; placas de los tentáculos de ataque 0,18; maza 0,12). G = deshilachado (lóbulos, parte baja de la campana, puntas de los tentáculos y bordes de los brazos). Se exporta como color lineal. La jerarquía de R hace que el núcleo sea lo más brillante y que los nervios y las placas queden por debajo.
- **Normales suaves dentro de cada pieza** (como el placeholder): el shader desplaza cada vértice por su normal (`_WobbleAmount`) y con normales por cara se abren rendijas.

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
MedusaMadre_Visual                 (Animator, sin Avatar ni root motion)
└─ Model                           (armature del FBX desempaquetada + LOD Group; girada 90° en X por el eje del FBX)
   ├─ MedusaMadre_LOD0 / _LOD1     (SkinnedMeshRenderer)
   ├─ SlamTarget_L / _R            (marcas fijas: donde golpean los tentáculos de ataque)
   └─ Root                         (flota, se inclina, se hunde al morir)
      ├─ Bell                      (campana: late con su escala)
      │  ├─ BeamTarget
      │  ├─ Spikes                 (corona de la fase 2; escala 0 en la fase 1)
      │  └─ Bell_Rim_0..7          (borde: se contrae en cada latido)
      │     └─ Tentacle_00..15 → _1   (16 tentáculos finos, dos por hueso del borde)
      ├─ Core                      (núcleo)
      │  ├─ WeakPoint
      │  └─ SummonOrigin
      ├─ OralArms → OralArm_0..3 → _1 → _2
      └─ TentacleL / TentacleR → _1 → _2 → _Tip → Hitbox_Tentacle{L,R}
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `LODGroup`, `SkinnedMeshRenderer`, `Transform`. El prefab de red de F3-14 lo anida (como "Visual") y escribe los parámetros del Animator.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado ([[style]] §2.3). Los renderers no proyectan ni reciben sombras.

### Puntos hijos para @ia

Posiciones en reposo, en metros, en el espacio del prefab (pivote a nivel del mar, +Z hacia el faro).

| Punto | Ruta | Posición | Para qué |
| --- | --- | --- | --- |
| `BeamTarget` | `Model/Root/Bell/BeamTarget` | (0; 7,5; 0) | Centro de la campana: a dónde apuntan el haz, la linterna y el arpón; ancla de la barra de vida del jefe |
| `WeakPoint` | `Model/Root/Core/WeakPoint` | (0; 5,2; 0) | Centro del núcleo: **punto débil**. Se ve desde la cubierta, bajo el borde de la campana |
| `SummonOrigin` | `Model/Root/Core/SummonOrigin` | (0; 3,8; 1,2) | Origen de las [[Chispa Gris\|Chispas]] invocadas y de cualquier proyectil (sale entre los brazos orales, hacia delante) |
| `Hitbox_TentacleL` / `_R` | `Model/Root/Tentacle{L,R}/…_1/…_2/…_Tip/Hitbox_Tentacle{L,R}` | (±2,00; −3,41; 3,00) en reposo (antes ±1,46; −3,12; 3,29: los tentáculos de ataque salen más abiertos) | Centro del tramo con púas. **Sigue la animación**: sirve para VFX, sonido y depuración, no para la lógica |
| `SlamTarget_L` / `_R` | `Model/SlamTarget_{L,R}` | (±2,05; 1,2; 8,76) | **Fijos.** Donde cada tentáculo de ataque cruza la altura de la cubierta (1,2 m sobre el mar) en el impacto del clip (1,0 s). El clip `Attack` está hecho para caer ahí: `MedusaMadreVerify` mide 0,00 m a 1,0 s (0,02–0,07 m mientras se retuercen hasta 2,4 s) |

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
| Attack | `MedusaMadre_Attack` (3,0 s; **impacto a 1,0 s**, sobre la cubierta hasta **2,4 s**) | trigger `Attack` desde Idle o Move | Idle, Move o Stunned al 90 %; Hit, Stunned, PhaseChange o Die en cualquier momento |
| Summon | `MedusaMadre_Summon` (2,0 s; **suelta a 1,0 s**) | trigger `Summon` desde Idle o Move | Igual que Attack |
| Hit | `MedusaMadre_Hit` (0,6 s) | trigger `Hit` desde Idle, Move, Attack, Summon o Stunned | Idle, Move o Stunned al 90 %; PhaseChange o Die |
| Stunned | `MedusaMadre_Stunned` (2,4 s, bucle) | `Stunned = true` desde Idle, Move, Attack o Summon (y al terminar Attack, Summon, Hit o PhaseChange) | Idle con `Stunned = false`; Hit, PhaseChange o Die |
| PhaseChange | `MedusaMadre_PhaseChange` (2,6 s) | trigger `PhaseChange` desde cualquier estado vivo | Idle, Move o Stunned al 90 %; Die. **No la interrumpe un `Hit`** |
| Die | `MedusaMadre_Die` (3,2 s) | trigger `Die` desde cualquier estado | Ninguna |
| Emerge | `MedusaMadre_Emerge` (4,0 s) | Solo con `Animator.Play("Emerge")`: **nadie lo llama todavía** | Idle al 95 %; Die |

Prioridad en cada estado: Die > PhaseChange > Hit > Stunned > Attack/Summon > deriva. Aturdida, `Attack` y `Summon` no hacen nada (el trigger queda cargado: haz `ResetTrigger`).

**Capa "Fase2"** (override, peso 1). Solo anima la escala de `Spikes` y de `Core`, así que se suma a cualquier estado de la capa base:

| Estado | Clip | Cuándo |
| --- | --- | --- |
| Fase1 (por defecto) | `MedusaMadre_Fase1` (4 s, bucle): sin púas; el núcleo late despacio (escala 1–1,06) | `Phase2 = false` |
| Fase2 | `MedusaMadre_Fase2` (1,6 s, bucle): púas a escala 1–1,12; núcleo grande que late rápido (1,1–1,22) | `Phase2 = true`; las púas crecen en un fundido de 1,5 s |

La simulación de `MedusaMadreVerify` recorre todas las transiciones y pasa: Idle → Move → Attack → Move → Idle → Summon → Idle → Hit → Idle → Stunned (Attack ignorado) → Idle → PhaseChange (con `Phase2`) → Idle/Fase2 con púas → Attack en fase 2 → Die (y nada la saca de Die).

**Lista**

- [x] Idle: flota subiendo y bajando 35 cm; la campana se contrae una vez cada 4 s y los tentáculos se mecen a destiempo.
- [x] Moverse (`Speed`): deriva apenas inclinada (3°, para no tapar el núcleo), late más rápido y los tentáculos quedan atrás.
- [x] Atacar (`Attack`): enrosca los dos tentáculos junto a la campana, los levanta por encima (0,8 s) y los descarga hacia delante (impacto a 1,0 s); se quedan sobre la cubierta retorciéndose hasta 2,4 s, se despegan hacia arriba y se recogen.
- [x] Invocar o lanzar (`Summon`): se encoge, se echa atrás y escupe hacia delante con los brazos orales (a 1,0 s).
- [x] Recibir golpe (`Hit`): sacudida hacia atrás y la campana se aplasta.
- [x] Aturdida (`Stunned`): se hunde 0,8 m, se tambalea y los tentáculos cuelgan flojos.
- [x] Cambio a fase 2 (`PhaseChange` + `Phase2`): se encoge, sube 1,6 m y se abre de golpe con los tentáculos en abanico; crece la corona de púas.
- [x] Morir (`Die`): se infla, se desploma y se hunde 4,5 m inclinándose; la disolución la hace el material.
- [ ] Barrido lateral con un tentáculo (segundo ataque). Si F3-14 lo quiere, se añade como trigger `Sweep` en una vuelta de @personajes.
- [x] Emerger (`Emerge`, 4 s): sube con la campana cerrada y los tentáculos recogidos y se abre al final. Clip y estado hechos; falta que la IA lo llame. No mueve la raíz (la sube `MedusaMadreBehaviour`).

Son tomas del FBX (30 fps, rig Generic **sin Avatar**; rutas `Model/Root/...`). Máscaras `MedusaMadre_Base.mask` (todo menos `Spikes` y `Core`) y `MedusaMadre_Fase.mask` (solo esos dos), para que la capa Fase2 no pise a la base.

**Nada atraviesa la cubierta:** en los nueve clips de la capa base, los tentáculos de ataque quedan 1 m o más por encima de la cubierta o fuera de ella, salvo en el golpe (1,0–2,4 s). Excepción conocida: si `Hit`, `PhaseChange` o `Die` cortan el golpe, la mezcla los recoge en línea recta y atraviesan el borde un instante.

## Notas para @ia (F3-14)

Valores orientativos de la parte visual. La lógica decide; la animación solo acompaña.

- **Dónde ponerla:** raíz sobre el nivel del mar (y = 0; puede seguir las olas), mirando al faro con su +Z. Distancia recomendada entre el centro de la Medusa y el del faro: **unos 14 m**. Así el borde de la campana (4,2 m de radio) queda a unos 3 m del borde de la cubierta, y los `SlamTarget` caen a unos 5,2 m del centro del faro, sobre la cubierta (entre la torre, a 2,6 m, y el borde, a 6,5 m). Entre 13 y 15 m caen entre 4,2 y 6,2 m.
- **Hurtboxes sugeridas:** esfera de unos **4,2 m** de radio en `BeamTarget` para la campana y esfera de **1,3 m** en `WeakPoint` para el núcleo. Los tentáculos no necesitan colisión.
- **Ataque de tentáculos:** el clip avisa durante 0,8 s (los tentáculos suben por encima de la campana) y **golpea a 1,0 s**. Aplica el daño en ese momento con un temporizador propio en `FixedUpdateNetwork()`, en dos zonas de impacto fijas alrededor de `SlamTarget_L` y `SlamTarget_R` (por ejemplo cápsulas de 1 m de radio, de 2 m de largo hacia el faro). Cadencia mínima: lo que dura el clip, 3,0 s.
- **Invocar o lanzar:** suelta a **1,0 s**. Las Chispas o el proyectil salen de `SummonOrigin` (3,8 m de alto, delante del núcleo). Las Chispas pueden caer al agua y nadar hacia el faro como las de las oleadas.
- **Al recibir daño:** trigger `Hit` y `_HitFlash` de 1 a 0 en unos 0,2 s.
- **Aturdida** (haz con `stunOnHit`, linterna): `Stunned = true` y `_Stunned` a 1; al terminar, los dos a 0. El clip la hunde 0,8 m; las hurtboxes no tienen que seguirlo.
- **Fase 2:** en el umbral de vida que decida F3-14, dispara `PhaseChange`, pon `Phase2 = true` y cambia el material de **todos los renderers** (los dos LOD) a `Eco_MedusaMadre_Fase2.mat` (los dos materiales tienen las mismas propiedades). `Phase2` debe ser estado de red: quien entra tarde pone el bool y el material sin disparar `PhaseChange`.
  > [!important] `EnemyVisual` y el cambio de material
  > `EnemyVisual` guarda los `sharedMaterials` de cada renderer en `Awake` y los **restaura** al terminar cada destello, aturdido o muerte. Si F3-14 cambia el material desde fuera, el primer golpe lo devolvería al violeta. Hace falta que `EnemyVisual` acepte un cambio de material base (soltar la instancia temporal, cambiar los `sharedMaterials` guardados y el material de origen) o un visual propio del jefe.
- **Al morir:** trigger `Die` y `_Dissolve` de 0 a 1 en **3,2 s** (lo que dura el clip: en su `EnemyData`, `deathDuration` = 3,2). El clip la hunde 4,5 m. Después, `Runner.Despawn`.
- **Velocidad:** el blend tree cubre de 0,5 a 3 m/s. Un jefe casi quieto que deriva a 1–1,5 m/s se ve bien.
- **Nada de eventos de animación ni root motion para la lógica.** Con "Cull Update Transforms", si el Host no la está mirando deja de animarse en el Host ([[style]] §2.3).
- **Cómo animar el material:** nunca con `MaterialPropertyBlock` (rompe el SRP Batcher). Instancia temporal del material, como hace `EnemyVisual`.
- **Oleada:** `Oleada_Z1_N5.boss` ya la espera a los 150 s de la noche 5 (ver [[Oleadas nocturnas]]).

## Detalle del modelo

Pasada de detalle del 2026-11-27. Mismo prefab y GUID, mismos 70 huesos, parámetros, estados, 11 clips, materiales y shader. `BeamTarget`, `WeakPoint`, `SummonOrigin` y `SlamTarget_{L,R}` siguen en las mismas posiciones.

![[medusa-madre-detalle.png]]

*Render de Blender con el material de vista previa. Izquierda: el núcleo desde la borda de la cubierta (ojos a 2,8 m, a 8 m de la Medusa) en la fase 1. Centro: lo mismo en la fase 2. Derecha: la campana desde arriba.*

- **Campana:** 16 lóbulos hinchados entre los 8 nervios y los surcos del centro de cada gajo. Los nervios van en un canal algo más hondo. En la cima hay un pequeño botón rodeado por un pliegue hundido. La subumbrela tiene anillos musculares (ondas en la forma y en el brillo).
- **Capa translúcida:** el shader es opaco (recorte con tramado), así que una capa no se puede ver a través de otra sin cambiar el shader. Se imita sin coste: la parte baja de la cara exterior lleva deshilachado (G) en rampa y su contorno se deshace en tramado como una membrana fina. La capa interior densa es la subumbrela, que brilla un poco.
- **Borde:** 16 lóbulos con volantes, de doble cara. Los de delante siguen cortos.
- **Nervios:** de cada nervio salen venas secundarias que se curvan hacia el surco del gajo; las del medio acaban en dos ramitas. Una vena fina baja por cada surco y un canal circular recorre el borde.
- **Núcleo (punto débil):** esfera central en forma de gota (la más brillante), 5 pétalos a su alrededor (uno mira al faro), un anillo inclinado 50° hacia el faro y 10 filamentos colgantes. Desde la cubierta el anillo se ve casi de frente, como una diana. En la fase 2 todo crece con el hueso `Core` (1,1–1,22) y cambia a magenta con el material.
- **Brazos orales:** cada brazo son 3 aletas en cortina, con volantes en el borde, que giran a lo largo del brazo. Los dos de delante se apartan del frente al bajar.
- **Tentáculos finos:** 16 principales con grosor que decrece. La mitad tiene 3 nódulos luminosos. Cada uno lleva al lado un filamento secundario, más fino y corto, que usa la misma cadena de huesos. Delante queda un hueco de 38° a cada lado.
- **Tentáculos de ataque:** salen más abiertos (a 2 m del eje en vez de 1,46 m), así que enmarcan el núcleo en lugar de taparlo. Tienen 12 placas en relieve con una cresta que brilla poco, una maza con 14 garfios curvos (los del centro, más grandes) y una mano de 4 garras en ancla que se vuelven hacia la raíz. La articulación de la punta sigue cayendo en `SlamTarget`.
- **Corona de la fase 2:** 31 púas de tres tamaños en tres anillos, con un cuello ancho en la base, alternando grandes y pequeñas y con algo de curva.
- **Sin medusas satélite:** no caben en el presupuesto sin pasar de ~14.000 tris y necesitarían huesos propios para moverse.

**Cuánto se ve el núcleo desde la cubierta** (`check_medusa_madre.py`: fracción de rayos que llegan a un disco de 0,8 m alrededor de `WeakPoint` desde 6 puntos de la cubierta, con la Medusa a 13,5 m y sin contar la geometría del propio núcleo):

| Pose | Antes | Ahora |
| --- | --- | --- |
| Idle, 0 s | 45 % | 79 % |
| Idle, 2 s | 45 % | 94 % |
| Move, 0,5 s | 42 % | 85 % |
| Fase 2 en reposo (corona 1,1 y núcleo 1,16) | 45 % | 79 % |

Desde el centro de la borda se ve entre el 75 % y el 100 %. Desde 3 m a un lado, a 8 m de la Medusa, entre el 90 % y el 95 % (antes, entre el 9 % y el 27 %).

**La cubierta**, con el mismo script (malla LOD0 deformada, fotograma a fotograma, solo lo que queda por encima de −1 m sobre el disco de la cubierta):

- Fuera del golpe, ningún clip baja a la altura de la cubierta, salvo `Attack` justo después de la ventana: a 2,43 s la mano queda 0,35 m por encima (antes, con el mismo método, 0,34 m).
- En el golpe (1,0–2,4 s) la punta se hunde hasta 0,79 m bajo la superficie de la cubierta (antes, 0,73 m).
- La torre (2,6 m de radio): en `Attack` a 2,47 s, al despegarse, la mano llega a 2,51 m del eje (antes, 2,47 m). Es decir, roza la torre durante un fotograma, como antes.
- Antes, los tentáculos finos de delante cruzaban la altura de la cubierta en `Hit`, `PhaseChange` y `Die`. Con el hueco delantero ya no la cruzan. En `PhaseChange` lo más bajo sobre la cubierta es la mano, a 2,00 m.

## Origen del modelo

Modelo propio hecho con scripts de Blender 5.3 ([[Modelos propios en Blender]]). No usa nada de `Art/ThirdParty/`.

**Cómo se regenera** (desde la raíz del repositorio)

1. Modelo, rig y clips (unos 20 s):
   `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/MedusaMadre/build_medusa_madre.py`
   Escribe `ArtSource/Blender/MedusaMadre/MedusaMadre.blend` (3 MB) y `Assets/_Game/Art/Characters/MedusaMadre/MedusaMadre.fbx` (5,1 MB), los dos en Git LFS.
2. Unity: `ArtSource/Characters/MedusaMadre/MedusaMadreBlenderSetup.cs` (importador, máscaras, clips del controller y prefab; se puede repetir). Obligatorio si cambia la duración de un clip o un hueso.
3. Comprobación: `MedusaMadreVerify.cs`, en la misma carpeta. Si cambia algún punto, `BossBuilder.cs` lo copia a `MedusaMadreData`.
4. Render de la ficha: `render_medusa_madre.py` sobre el `.blend` (con `-- --detalle`, el primer plano del núcleo y la campana).
5. Medidas: `check_medusa_madre.py` sobre el `.blend` (menos de un minuto).

| Script | Qué tiene |
| --- | --- |
| `mm_rig.py` | Medidas, puntos, postura del golpe y esqueleto |
| `mm_geometry.py` | Parámetros de LOD0 y LOD1, montaje de las piezas y objeto de Blender |
| `mm_shapes.py` | Formas básicas (tubos, láminas de doble cara, esferas, elipsoides, anillos) y pesos |
| `mm_bell.py` | Superficie de la campana, cara exterior, subumbrela y lóbulos del borde |
| `mm_veins.py` | Nervios, venas secundarias, venas de los surcos y canal del borde |
| `mm_core.py` | Núcleo (esfera, pétalos, anillo, filamentos), tallo y gónadas |
| `mm_tentacles.py` | Brazos orales y tentáculos finos |
| `mm_attack.py` | Tentáculos de ataque (placas, garfios, mano) |
| `mm_spikes.py` | Corona de la fase 2 |
| `mm_anim.py` | Los 11 clips |
| `mm_util.py` | Conversión de ejes (se modela en coordenadas de Unity) |
| `check_medusa_madre.py` | Mide sobre el `.blend`: tris, huesos, cuánto se ve el núcleo desde la cubierta y si algo atraviesa la cubierta o la torre en cada clip |

**Placeholder retirado.** `MedusaMadreBuilder.cs` no hace nada si existe el FBX; para rehacerlo a propósito hay que poner `MedusaMadreBuilder.ForcePlaceholder = true`. Sus mallas (`Meshes/*.asset`) y clips (`Animations/*.anim`) siguen en el proyecto, sin uso.

## Comportamiento (resumen)

Jefe de la noche 5 de la Zona 1. Aparece junto al faro, golpea la cubierta con sus tentáculos de ataque y suelta Chispas. A mitad de combate pasa a una segunda fase más agresiva. Es un eco: odia la luz y recibe ×2 dentro del haz. Al derrotarla suelta Perlas de Bruma ([[GDD]], "Recolección"). La lógica y las dos fases son de F3-14.

## Comportamiento en juego (F3-14)

Detalle completo, valores y pruebas en [[Jefe Medusa Madre]]. En corto:

- **Aparece** en la noche 5 a los 150 s, a **13,5 m** del centro del faro (los `SlamTarget` caen a unos 5,2 m del centro, sobre la cubierta). Sube desde −10 m en 4 s; mientras sube no ataca ni recibe daño. Aviso "La Medusa Madre emerge de la Bruma" y barra de vida.
- **Vida:** 1.200 con 1–2 jugadores (+35 % por cada jugador más). **Fase 2 al 50 %**: `PhaseChange` (2,6 s, invulnerable), `Phase2 = true` y `Eco_MedusaMadre_Fase2.mat` en todos los renderers.
- **Golpe de tentáculos** (clip `Attack`, 3,0 s): marcas en la cubierta desde el inicio, impacto a 1,0 s en dos cápsulas desde `SlamTarget_{L,R}` 2 m hacia el centro (1,1 m de radio). 25 de daño (30 en la fase 2) y 1 de integridad por tentáculo. Los tentáculos quedan 1,4 s sobre la cubierta: es la única ventana para las armas. En la fase 2 puede encadenar un golpe doble.
- **Invocar** (clip `Summon`, suelta a 1,0 s): 3 Chispas (4 en la fase 2) desde delante de `SummonOrigin`; asaltan la cubierta como las de la oleada.
- **Lluvia de niebla** (fase 2, clip `Summon`): 6 proyectiles desde `SummonOrigin` a puntos marcados de la cubierta (uno sobre cada guardafaros), 15 de daño, caen 1,4 s después de soltarlos.
- **Debilidad:** la luz. El **núcleo** (`WeakPoint`) arde 10/s mientras lo toca la linterna o el haz. Las armas no llegan al núcleo. **Inmune al aturdido.**
- **Muerte:** `Die` y disolución en 3,2 s. Si la derrotan, cada jugador recibe 3 de Aceite de Luz y 1 Perla de Bruma. Al amanecer se hunde sin botín.
- **Red:** todo lo decide el host; fase, ataque en curso y marcas son estado de red (`BossPhases`). Quien entra tarde ve la fase 2 con su material sin la animación de cambio.
- **Material de la fase 2 y `EnemyVisual`:** resuelto con `EnemyVisual.SetBaseMaterial` (el material base cambia y los destellos ya no lo devuelven al de la fase 1).
- **Hecho con el modelo de Blender:** los tentáculos se quedan sobre la cubierta hasta 2,4 s y existe el clip `Emerge`. **Pendiente:** que la IA llame a `Emerge`; un clip propio para la lluvia (hoy reutiliza `Summon`).

![[medusa-fase2.png]]

## Capturas

**Modelo de Blender** (pasada de detalle, 2026-11-27). Render de Blender: reposo en la fase 1, y ataque en alto y golpe en la fase 2. El material es de vista previa, no el shader del juego:

![[medusa-madre-blender.png]]

Primer plano del núcleo y de la campana: ver **Detalle del modelo**.

En el juego, de noche desde la borda de la cubierta (Play sin red, `BossDebug`, cámara a 5,8 m del centro del faro y a 2,7 m de altura): fase 1 al principio de esta ficha y fase 2 aquí, con la corona y el material magenta:

![[medusa-madre-unity-fase2.png]]

**Tiras de día, noche y silueta** (`MedusaMadreCapture.cs`, rehechas el 2026-11-27 con el modelo de detalle). Tres paneles: **de día** desde la cubierta, detrás de un [[Guardafaro]]; **de noche** (luna `#8FA8CC`, ambiente `#2C3E5C`, niebla lineal `#33445C` de 15 a 90 m) con un foco `#FFD34D` de intensidad 6 que hace de haz sobre la campana; y la **prueba de silueta** a 20 m. Escena temporal con un faro de prueba (cubierta de 6,5 m de radio a 1,2 m y torre de 2,6 m) y la Medusa a 16 m. A esa distancia la cámara queda más alta que en la borda y el borde de la campana tapa la mitad de arriba del núcleo.

Fase 1, en reposo:

![[medusa-madre.png]]

Fase 2 (material `Eco_MedusaMadre_Fase2` y capa Fase2): de día en reposo; de noche y en silueta, en lo alto del ataque (0,8 s), con los dos tentáculos levantados por encima de la campana:

![[medusa-madre-fase2.png]]

## Relacionado

- Guía visual: [[style]] (§1.5 niebla y ecos, §1.9 jerarquía de brillo, §2 presupuesto y materiales, §3 siluetas)
- Decisiones: [[Modelos propios en Blender]] · [[Adelantar islas y enemigos]]
- Combate: [[Haz de luz]] · [[Combate]] · [[Estado del faro]] · [[Oleadas nocturnas]]
- Personajes: [[Chispa Gris]] (la invoca) · [[Trepador]] · [[Vela]] · [[Guardafaro]]
- Tareas: [[PROGRESS]]. F3-13 (esta ficha y el prefab visual), F3-14 (IA del jefe y sus dos fases: [[Jefe Medusa Madre]])
