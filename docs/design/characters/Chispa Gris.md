---
tipo: personaje
categoria: eco
zona: 1
estado: en-unity
modelo: placeholder
fecha: 2026-11-06
tags: [personaje, eco, enemigo, chispa-gris]
---

# Chispa Gris

> El eco más pequeño y común de la Bruma: una bola de humo con púas que corre a saltos y ataca **en grupos** a los guardafaros. Aparece desde la Zona 1 (ver [[GDD]], "Enemigos (ecos)").

> [!warning] Modelo placeholder
> El modelo actual está hecho con mallas low-poly generadas por código (elipsoides, conos y tubos), porque aún no hay packs del Asset Store (F0-07) y el proyecto no hace modelado propio. Ver [[Adelantar islas y enemigos]]. Se conservan el prefab, el Animator, los parámetros y el material cuando llegue el modelo definitivo: solo se cambia el hijo `Model`.

## Silueta

Baja, redonda y erizada. Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Bola de humo baja con púas**: 8 púas asimétricas, exageradas para que sobrevivan a la distancia.
- **Cola de chispas en zigzag**: sube por detrás y asoma por encima de la bola vista de frente; de perfil se lee como un rayo.
- **Siempre en grupo**: la lectura de grupo (varias bolas que saltan juntas) es parte de su silueta.

Un **ojo central** cian es su único punto de luz (núcleo). A más de 30 m la niebla se come el cuerpo y queda el ojo.

No debe confundirse con:

- El [[Trepador]]: el Trepador es largo, delgado y en "X"; la Chispa es redonda y compacta.
- La [[Gaviota de Bruma]] posada: la Chispa no tiene alas.
- Un [[Guardafaro]]: mide un tercio de su altura y es horizontal, no vertical.

**Prueba de silueta** ([[style]] §3.1): material negro sin luz, fondo `#33445C`, cámara a 20 m, 1080p, FOV vertical 60°. La Chispa mide unos 28 px de alto frente a los ~85 px del guardafaro. En la tira, de izquierda a derecha: guardafaro, Chispa de frente, Chispa de perfil, Trepador de frente, Trepador de perfil y Chispa en pleno salto de ataque. La bola con púas y la cola en zigzag se leen en todas las poses.

![[ecos-silueta.png]]

## Tamaño

- Alto: **0,6 m** la bola con púas; **0,86 m** con la punta de la cola.
- Largo: **0,9 m** con la cola (0,34 m hacia delante del pivote y 0,56 m hacia atrás). Ancho: 0,65 m.
- Pivote a los pies (suelo en y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z.
- **Triángulos:** 420 en 4 renderers (límite de [[style]] §2.1 para ecos pequeños: 1.500 en LOD0, 600 en LOD1). El placeholder ya cabe en el presupuesto de LOD1, así que no lleva LOD Group; el modelo definitivo sí lo necesitará.

## Paleta

Colores de [[style]] §1.5. Sin amarillo: es exclusivo de la luz del faro.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo | `#161C28` (casi negro azulado, sin especular) |
| Borde / disolución | `#3A4A63` |
| Núcleo (ojo) y borde fresnel | `#8FF0F5` (cian espectral, intensidad HDR 1,8) |
| Destello de golpe | `#C9D6DC` |

## Materiales

- **Un solo material**, `Eco_ChispaGris.mat`, del shader compartido de niebla de los ecos `FaroALaDeriva/Eco Niebla` (`Assets/_Game/Art/Characters/Ecos/Eco_Niebla.shader`). Los valores comunes vienen de la plantilla `Eco_Niebla_Base.mat`; el material de la Chispa solo cambia los que se indican abajo.
- **Opaco con alpha clip y dither** en los bordes (aspecto deshilachado sin transparencia real ni overdraw), ruido animado en el tiempo y un ligero bamboleo de vértices. Cada eco ondula distinto según su posición en el mundo, sin propiedades por instancia.
- **Color de vértice como máscara**: R = núcleo (1 = brilla; solo el ojo), G = deshilachado extra (puntas de las púas y cola). No hace falta textura.
- **Niebla de escena limitada** ([[style]] §1.10): como máximo un 60 % sobre el cuerpo y un 30 % sobre el núcleo, para que el eco no desaparezca a 20–30 m.
- **No proyecta ni recibe sombras** (el shader no tiene pasada ShadowCaster y los renderers tienen las sombras apagadas).
- Compatible con el SRP Batcher y con Forward+. Sin GPU Instancing.
- Archivo: `Assets/_Game/Art/Characters/ChispaGris/Materials/Eco_ChispaGris.mat`.

> [!note] Shader escrito a mano
> [[style]] §2.3 pedía un Shader Graph. Se hizo en HLSL porque el límite de niebla por capa, el dither Bayer compartido entre el color y las pasadas de profundidad y el bucle de luces de Forward+ son más sencillos de controlar así. Los parámetros son los que pide la guía, así que para quien lo use no cambia nada.

**Parámetros del material**

| Parámetro | Valor en la Chispa | Para qué |
| --- | --- | --- |
| `_BodyColor` | `#161C28` | Cuerpo |
| `_EdgeColor` | `#3A4A63` | Borde y hacia dónde se deshilacha |
| `_LightResponse` | 0,35 | Cuánto lo tiñe la luz de la escena |
| `_CoreColor` | `#8FF0F5` | Núcleo y fresnel |
| `_CoreIntensity` | **1,8** | Intensidad HDR del núcleo (1,6–2,0) |
| `_FresnelStrength` / `_FresnelPower` | **0,3** / 2,5 | Borde que recorta la silueta |
| `_FrayAmount` | **0,55** | Deshilachado de bordes (más que el Trepador) |
| `_NoiseScale` / `_NoiseSpeed` | **7** / 0,8 | Grano y velocidad del ruido |
| `_WobbleAmount` | **0,02** m | Bamboleo de vértices |
| `_HitFlash` | 0 | **Animable.** Destello de golpe (0–1) |
| `_HitColor` | `#C9D6DC` | Color del destello |
| `_Stunned` | 0 | **Animable.** Aturdido (0–1): el núcleo parpadea y el ruido se acelera |
| `_Dissolve` | 0 | **Animable.** Disolución al morir (0–1) |
| `_DissolveEdge` | 0,08 | Ancho del borde cian que avanza al disolverse |
| `_FogLimitBody` / `_FogLimitCore` | 0,6 / 0,3 | Mezcla máxima de niebla de escena |

En **negrita** los valores propios de la Chispa; el resto son los de la plantilla.

## Prefab

`Assets/_Game/Prefabs/Enemies/ChispaGris_Visual.prefab`. Jerarquía (las rutas importan: los clips animan estos nombres):

```
ChispaGris_Visual          (Animator, sin root motion)
└─ Model
   └─ Root                 (salto del ataque y del correr)
      ├─ Body              (bola, ojo y púas; y = 0,28 m)
      │  ├─ Tail           (cola de chispas)
      │  └─ CoreAnchor     (el ojo: (0; 0,33; 0,30) m desde el pivote)
      ├─ Legs_Front
      └─ Legs_Back
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `MeshFilter`, `MeshRenderer`, `Transform`. El prefab de red de F3-04 lo anida y escribe los parámetros del Animator.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado ([[style]] §2.3).
- `CoreAnchor` marca el ojo: sirve para enganchar VFX (muerte, golpe) y como punto al que apuntar.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/ChispaGris/Animations/ChispaGris.controller`. Es el mismo esquema que el del [[Trepador]].

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad horizontal en m/s |
| `IsGrounded` | bool (por defecto `true`) | Parámetro estándar; sin uso por ahora |
| `Attack` | trigger | Inicio de un ataque |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdido (mientras sea `true`) |
| `Die` | trigger | Muere. No hay salida de Die |

**Estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `ChispaGris_Idle` (1,2 s, bucle) | `Speed < 0,1` | Move, Attack, Hit, Stunned, Die |
| Move | Blend tree 1D por `Speed`: `ChispaGris_Move` a 1 m/s (timeScale 0,5) y a 6 m/s (timeScale 1,2) | `Speed > 0,0999` | Idle, Attack, Hit, Stunned, Die |
| Attack | `ChispaGris_Attack` (0,5 s) | trigger `Attack` desde Idle o Move | Idle, Move o Stunned al 90 % del clip; Hit, Stunned o Die en cualquier momento |
| Hit | `ChispaGris_Hit` (0,3 s) | trigger `Hit` desde cualquier estado vivo | Idle, Move o Stunned al 90 %; Die en cualquier momento |
| Stunned | `ChispaGris_Stunned` (1 s, bucle) | `Stunned = true` desde Idle, Move o Attack (y al terminar Attack o Hit) | Idle con `Stunned = false`; Hit o Die |
| Die | `ChispaGris_Die` (0,8 s) | trigger `Die` desde cualquier estado | Ninguna |

Prioridad en cada estado: Die > Hit > Stunned > Attack > locomoción. Aturdido, un `Attack` no hace nada (el trigger queda cargado: haz `ResetTrigger("Attack")`). Las condiciones `Less 0,1` y `Greater 0,0999` garantizan una salida también con `Speed` exactamente en 0,1. La simulación de `EcosVerify` recorre todas las transiciones y pasa.

**Lista**

- [x] Idle: la bola respira, mira a los lados y la cola chisporrotea.
- [x] Moverse (`Speed`): carrera a saltos, con estirar y aplastar; un salto de 0,4 s (unos 2 m a 5 m/s).
- [x] Atacar (`Attack`): se encoge, salta 0,45 m al frente erizada y vuelve.
- [x] Recibir golpe (`Hit`): retrocede aplastada.
- [x] Aturdido (`Stunned`): se tambalea despacio con la cola caída.
- [x] Morir (`Die`): se aplasta y se ladea; la disolución la hace el material.

Son clips por transform sobre las piezas del placeholder. Con el modelo definitivo se sustituyen por clips del pack o del generador con los mismos estados y parámetros.

## Notas para @ia (F3-03 y F3-04)

Valores orientativos de la parte visual. La lógica decide; la animación solo acompaña.

- **Colisión:** esfera de **0,3 m** de radio con el centro en y = 0,3 m (alto total 0,6 m). Como hurtbox se puede usar 0,35 m para que las púas cuenten. Para un NavMeshAgent: radio 0,3 m y altura 0,6 m.
- **Velocidad:** unos **5,5 m/s**. Alcanza a quien camina (4 m/s), pero quien corre (7 m/s) se escapa. El blend tree cubre de 1 a 6 m/s; si se cambia mucho la velocidad, ajusta los umbrales para que los saltos no patinen.
- **`Speed`:** escribe la velocidad horizontal real en m/s en cada tick.
- **Ataque:** distancia de unos **1,0 m** del centro de la Chispa al centro del jugador. En el clip, el salto llega al punto más lejano a los **0,26 s**: aplica el daño en ese momento con un temporizador propio en `FixedUpdateNetwork()`. Cadencia de al menos 0,6 s (el clip dura 0,5 s).
- **Nada de eventos de animación ni root motion para la lógica.** Con "Cull Update Transforms", una Chispa fuera de la cámara del Host deja de animarse en el Host ([[style]] §2.3).
- **Al recibir daño:** trigger `Hit` y `_HitFlash` de 1 a 0 en unos 0,15–0,2 s.
- **Aturdido (haz, linterna):** `Stunned = true` y `_Stunned` a 1; al terminar, los dos a 0.
- **Al morir:** trigger `Die` y `_Dissolve` de 0 a 1 en unos **0,8 s** (lo que dura el clip). Después, `Runner.Despawn`.
- **Cómo animar el material:** nunca con `MaterialPropertyBlock` (rompe el SRP Batcher, ver [[style]] §2.3). Usa una instancia temporal del material (mejor de un pool), solo mientras dura el destello, el aturdido o la muerte, y luego devuelve el `sharedMaterial`. Los cambios son visuales y locales: se disparan por RPC o por un evento de estado en cada cliente.
- **Grupo:** el rasgo de la Chispa es ir en enjambre. El material ya ondula distinto en cada una (el ruido depende de la posición), pero los saltos del Animator no: conviene darle a cada Chispa un pequeño desfase en el tiempo de ataque y empezar su Animator en un punto distinto del ciclo (por ejemplo, `animator.Play("Idle", 0, Random.value)` al aparecer, solo en local).

## Origen del modelo

- **Ahora:** placeholder generado por código. Las mallas están guardadas como assets en `Assets/_Game/Art/Characters/ChispaGris/Meshes/`. No usa nada de `Art/ThirdParty/`.
- **Asset Store (F0-07):** cualquier criatura pequeña y redonda (erizo, bola de pinchos, slime con púas) de un pack low-poly. El color lo da el material de niebla, así que la textura del pack no importa.
- **O prompt para generador 3D con IA** (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized small smoke creature, round low body like a ball of dark smoke, 8 asymmetric sharp spikes on top and sides, one big round eye in the center of the face, zigzag tail of sparks rising behind it, four tiny stubby legs, no wings, about 0.6 m tall and 0.7 m long, single flat dark color

  Al adaptarlo ([[style]] §4.2): reducir a 1.500 tris o menos, quitar la textura, marcar el ojo en el canal R del color de vértice y las puntas y la cola en el canal G, y asignar `Eco_ChispaGris.mat`. El original va en `ArtSource/Characters/ChispaGris/` con su `prompt.txt`.

**Cambiar el placeholder por el modelo definitivo**

1. En `ChispaGris_Visual`, reemplazar el hijo `Model` por el modelo nuevo (con `CoreAnchor` en el ojo).
2. Sustituir los clips del controller por los nuevos, con los mismos estados y parámetros.
3. Añadir un LOD Group (LOD1 de 600 tris o menos, que conserve las púas y la cola).
4. Repetir las capturas y la prueba de silueta.

**Scripts del placeholder**

Están en `ArtSource/Characters/`, fuera de `Assets/`, así que Unity no los compila. Se ejecutan contra el Editor abierto con `unity command "script run" --file <script> --entry <Clase>.Run`; la cabecera de cada archivo trae el comando completo.

- `ChispaGris/ChispaGrisBuilder.cs`: genera o actualiza en su sitio la plantilla `Eco_Niebla_Base.mat`, las mallas, el material, los clips, el controller y el prefab. Conserva los GUID y los fileID.
- `Ecos/EcosVerify.cs`: comprueba shader, parámetros, estados, prefabs, triángulos, medidas, sombras, material y máscara de núcleo, y simula el Animator (Chispa Gris y Trepador).
- `Ecos/EcosCapture.cs`: rehace las cuatro capturas en una escena temporal sin guardar.

## Botín

Al morir suelta **Aceite de Luz**, el combustible del faro. Decisión: [[Aceite de Luz de las Chispas]]. Consumo del faro y suministro por partida en [[Estado del faro]].

| Dato | Valor | Campo de `ChispaGris_Data.asset` |
| --- | --- | --- |
| Item | Aceite de Luz (id 5) | `lootItem` |
| Cantidad | 1–2 unidades (min y max incluidos) | `lootAmount` |

- **Quién lo recibe:** el jugador que da el **golpe final** con un arma. El aceite entra directamente en su inventario: todavía no hay objetos en el suelo.
- **Cantidad:** al azar entre min y max con el aleatorio propio del host de cada eco (no usa `UnityEngine.Random`). Media 1,5 unidades por Chispa.
- **Un solo botín por muerte.** La muerte solo ocurre una vez. Si dos jugadores golpean en el mismo tick, el segundo golpe ya no cuenta y no hay segundo botín.
- **Inventario lleno:** entra lo que cabe y el resto se pierde. El jugador ve "+1 Aceite de Luz (no caben 1)" o "Inventario lleno: se perdió 2 Aceite de Luz".
- **Sin jugador, sin botín:** las muertes de depuración (`KillAll`, `KillNearest`), del entorno o de otros ecos no dan aceite.
- **Aviso:** solo en la HUD de quien lo recibe ("+2 Aceite de Luz"). Si un golpe abate a varias Chispas, sale un solo aviso con el total.
- Lo que gasta una noche y cuánto aceite sale de las islas: ver [[Estado del faro]].

**Cómo funciona (para @ia y @audio)**

- `EnemyBrain.Die` → `GiveLoot` (solo host). La regla está en `EnemyLoot` (`Assets/_Game/Scripts/Enemies/EnemyLoot.cs`): `Receiver(source)` devuelve el `PlayerInventory` del atacante, o nada si no es un jugador. `RollAmount(data, r)` calcula la cantidad. Cualquier eco con `lootItem` usa la misma regla.
- El aviso va por un RPC dirigido al jugador (`[RpcTarget] PlayerRef`). En su instancia se lanza `EnemyLoot.OnLocalLootReceived`, que escucha `GameHud`.
- `[Networked] byte LootDropped` guarda las unidades soltadas. En todas las instancias, `EnemyVisual` lanza `EnemyLoot.OnEnemyLootDropped(posición, item, unidades)` al empezar la muerte, aunque el aceite se pierda por inventario lleno. Ese evento es el enganche del destello ámbar (`#FFC93C`) y del sonido de recoger aceite (pendiente de @audio). No se lanza para quien entra tarde a la partida.
- Depuración (host): `EnemyDebug.KillNearestAsPlayer()` mata el eco más cercano como si lo hubiera golpeado el jugador local. Con `KillNearestAsPlayer(2)`, como el jugador con PlayerId 2. `EnemyDebug.List()` muestra `botín=` de cada eco. `EnemyDebug.LogLoot` (activo por defecto) escribe cada entrega en consola: `[Enemy][Botín] ChispaGris_1030 abatido por [Player:1]: +2 Aceite de Luz`.

**Pruebas (2026-11-18)**

Sin conexión (`StartOfflineTest`):

- Muerte de depuración (`KillNearest`): no da aceite.
- Remo-garrote, Press ×3 contra dos Chispas colocadas: las dos mueren en el tercer golpe y dan +2 cada una (4 en total).
- `KillNearestAsPlayer`: +2 y +1 en el inventario.
- Inventario lleno: "Inventario lleno: se perdió 2 Aceite de Luz" y el inventario no cambia.
- Pila de aceite a 49: +1 y se pierde 1 ("+1 Aceite de Luz (no caben 1)"). Después, "se perdió 1".
- `OnEnemyLootDropped` se lanza una vez por muerte con la posición y las unidades.

En red (MPPM, escenario DosJugadores, anfitrión + clon):

- El clon mata una Chispa con el remo (3 golpes). Recibe el aceite: +1 la primera vez y +1 la segunda. Ve el aviso "+1 Aceite de Luz" en su HUD. El anfitrión no recibe nada ni ve ningún aviso.
- El anfitrión mata una Chispa: recibe el aceite y ve el aviso. El clon no ve ningún aviso.
- Los dos jugadores, a 1,3 m de la misma Chispa (vida 6), pulsan a la vez. El golpe del anfitrión llega primero (tick 6870) y se lleva +2. El del clon ya no la encuentra y golpea a otra. Hubo un solo botín.
- Clon con el inventario lleno: mata una Chispa con el remo y ve "Inventario lleno: se perdió 2 Aceite de Luz". Su inventario no cambia.
- Sin errores ni warnings en la consola del anfitrión ni en el log del clon.

## Comportamiento (resumen)

Aparece en las oleadas nocturnas desde la Zona 1. Corre a saltos en enjambre hacia el guardafaro más cercano y lo ataca en grupo. El haz y la linterna la aturden. Ver [[GDD]].

## Comportamiento nocturno en el faro (F3-06)

De día vive en las islas (prefab `ChispaGris`, `SwarmAttackBehaviour`, NavMesh de la isla): **no cambia**. De noche las oleadas ([[Oleadas nocturnas]]) usan otro prefab de red, `ChispaGris_Noche`, con los mismos datos (`ChispaGris_Data`) y el comportamiento `DeckRaiderBehaviour`:

1. **Nada** desde 26 m hasta el casco del faro a **3,5 m/s** (`swimSpeed`; las de isla no nadan), por la cara por la que llega. Evita la rampa (135° ± 14°) y se separa 5° de las que nadan a la vez.
2. **Salta** a la cubierta por encima del borde en 0,75 s (`deckLeapDuration`, cima a 3 m locales `deckLeapApex`; el borde llega a 2,2 m). El salto dispara el clip `Attack` (salto erizado), solo visual.
3. **En la cubierta** persigue al guardafaro más cercano que esté de pie sobre ella y le ataca en enjambre, como en las islas: anillo de 0,9 m, como mucho 2 atacando a la vez y 0,4 s entre dos ataques. Daño 8 por golpe, impacto a los 0,26 s, cadencia 1,3 + 0–0,5 s.
4. **Sin nadie en la cubierta** (jugadores nadando, en la rampa o en una isla) pasea despacio por ella y espera. A quien nada **lo ignora**.

**Cómo se mueve sin NavMesh.** La cubierta se mueve con el faro, así que vive en el espacio local del faro, como el [[Trepador]] en la pared: posición 2D sobre la cubierta, la torre, la lámpara, la mesa y el cofre como círculos (`LighthouseDeckLayout.asset`) y el octógono de la barrera como límite. Rodea los obstáculos por la tangente. En cada tick se recoloca con la pose del faro de ese tick.

**Red.** `EnemyBrain.PlatformId` (el faro) y la pose local `[Networked]`, igual que el Trepador: `EnemyVisual` la dibuja sobre el faro tal como se ve en cada instancia, sin tirones aunque el faro se balancee. Quien entra tarde la recibe ya colocada.

**Cómo se la combate.** Con el remo o el arpón desde la cubierta (el empuje del golpe la desplaza sobre la cubierta, sin sacarla). El haz del faro la daña (cono 2D desde el eje de la linterna, `minRange` 0) y dentro del haz el remo hace ×2. Botín igual que de día (1–2 Aceite de Luz, solo con el golpe final de un jugador).

**Al amanecer** las que sigan vivas se disuelven con su muerte visual y **sin botín**.


## Capturas

De día (luz del sol `#FFE2B8`, ambiente `#9FC3C9`), tres Chispas junto a un [[Guardafaro]] y dos Trepadores, uno de ellos subiendo por una pared de prueba:

![[ecos-chispa-trepador.png]]

De noche (luna `#8FA8CC`, ambiente `#2C3E5C`, niebla lineal `#33445C` de 15 a 90 m) con ecos a 5, 12, 20 y 30 m, vistos desde la cámara de tercera persona. A 20–30 m del cuerpo de la Chispa casi solo queda el ojo:

![[ecos-noche.png]]

Prueba de grises ([[style]] §1.10): el guardafaro se ve más claro que los ecos, y los núcleos son los puntos más blancos.

![[ecos-noche-grises.png]]

La prueba de silueta a 20 m está en la sección **Silueta**.

## Relacionado

- Guía visual: [[style]] (§1.5 niebla y ecos, §1.10 legibilidad, §2 presupuesto y materiales, §3 siluetas)
- Decisiones: [[Adelantar islas y enemigos]] · [[Aceite de Luz de las Chispas]]
- Personajes: [[Trepador]] · [[Guardafaro]] · [[Gaviota de Bruma]]
- Tareas: [[PROGRESS]]. F3-02 (esta ficha, el shader y el prefab), F3-03 (IA base `EnemyBrain`), F3-04 (enemigo Chispa Gris), F3-05 ([[Trepador]])
