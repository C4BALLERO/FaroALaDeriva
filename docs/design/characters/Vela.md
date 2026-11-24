---
tipo: personaje
categoria: aliado
zona: todas
estado: en-unity
modelo: placeholder
fecha: 2026-11-20
tags: [personaje, aliado, vela, tutorial]
---

# Vela

> Espíritu-luciérnaga que vive en la lámpara del faro. Es la guía de los guardafaros: hace de **tutorial y narradora**, habla al llegar a cada zona nueva y anuncia el humor de la noche al atardecer (ver [[GDD]], "Personajes" y "Humores de la noche"). Pequeña, cálida y amable: es luz del faro con forma de bichito.

> [!warning] Modelo placeholder
> El modelo actual está hecho con mallas low-poly generadas por código (una gota torneada y dos óvalos), porque aún no hay packs del Asset Store (F0-07) y el proyecto no hace modelado propio. Cuando llegue el modelo definitivo se conservan el prefab, el Animator, los parámetros, la luz y los puntos hijos: solo se cambia el hijo `Model`.

## Silueta

**Gota redonda con dos alas ovaladas** ([[style]] §3.3):

- **Cuerpo en gota** con la punta hacia arriba y un poco hacia atrás, como la llama de una vela (de ahí su nombre).
- **Dos alas ovaladas** que salen de la espalda hacia los lados y atrás, y aletean siempre: de frente se lee como un punto de luz con dos "orejas" que vibran.
- **Dos ojos oscuros** en la parte alta del frente: lo único que no brilla. Le dan cara y la hacen amable.

De lejos es un **punto de luz cálida** que flota cerca de la lámpara o del jugador. Su luz puntual ilumina lo que tiene alrededor (3 m).

No debe confundirse con:

- **Un núcleo de eco:** Vela es cálida (crema y amarillo del faro) y los núcleos de los ecos son fríos (cian, violeta, verde). Además ella se mueve a saltitos de luciérnaga y aletea.
- **El Aceite de Luz y las medusas luminosas** (`#FFC93C`, HDR 2,6–2,9): son más anaranjados y más brillantes, y no tienen alas ni ojos.

## Tamaño

- **Cuerpo:** 0,19 m de alto y 0,11 m de ancho. **Alas:** 0,27 m de punta a punta.
- **Luz:** puntual de **3 m** de radio.
- **Pivote en el centro del cuerpo** ([[style]] §2.3: voladores y Vela), 1 unidad = 1 m, Y arriba, mira hacia **+Z**.
- **Triángulos:** **312** en 3 renderers: cuerpo y ojos 264, cada ala 24 (límite de [[style]] §2.1: 800). Sin LOD.

## Paleta

Vela es la única criatura que usa la banda amarilla reservada ([[style]] §1.4): es luz del faro.

| Uso | Color (hex) | Intensidad HDR |
| --- | --- | --- |
| Cuerpo | `#FFF1B0` (crema del centro de la lámpara) | 2,4 |
| Borde y estela | `#FFD34D` (amarillo del haz) | mezcla hacia la silueta |
| Alas | `#FFF1B0` × color de vértice ámbar (0,62; 0,52; 0,2) | ≈ 1,5 en rojo, más ámbar que el cuerpo |
| Ojos | Casi negro cálido (color de vértice 0,1; 0,07; 0,05) | ≈ 0,2 |
| Luz puntual | `#FFD34D` | 1,2 en reposo (ver **Luz propia**) |

Intensidad del cuerpo dentro del escalón 3 de la jerarquía de brillo (2,2–2,5, [[style]] §1.9): por debajo de la linterna y del Aceite de Luz, por encima de los núcleos de los ecos.

## Materiales

- **Un solo material**, `Assets/_Game/Art/Characters/Vela/Materials/Vela.mat`, del shader propio **`FaroALaDeriva/Vela Luz`** (`Assets/_Game/Art/Characters/Vela/Vela_Luz.shader`). No usa el shader de niebla: Vela no es un eco.
- El shader es **sin iluminación** (Vela es luz): color HDR del cuerpo × color de vértice × intensidad, con un borde más cálido hacia la silueta. Opaco (sin overdraw), sin sombras, con pasadas DepthOnly y DepthNormals, compatible con el SRP Batcher. Limita la niebla de escena al 30 % para que se vea como un punto de luz dentro de la niebla.
- **Color de vértice RGB** = cuánto brilla cada zona: cuerpo 1, alas ámbar a media luz, ojos casi negros.
- **Sin propiedades animables:** el brillo al hablar lo dan la luz puntual y la escala del cuerpo, animadas por el Animator. Nunca `MaterialPropertyBlock`.

| Parámetro | Valor | Para qué |
| --- | --- | --- |
| `_Color` | `#FFF1B0` | Color del cuerpo |
| `_Intensity` | 2,4 | Intensidad HDR (2,2–2,5) |
| `_RimColor` | `#FFD34D` | Borde cálido |
| `_RimPower` / `_RimStrength` | 1,6 / 0,85 | Ancho y fuerza del borde |
| `_FogLimit` | 0,3 | Mezcla máxima de niebla de escena |

## Luz propia

- Hijo `Light`: luz **puntual** `#FFD34D`, rango **3 m**, **sin sombras** (solo el sol o la luna proyectan sombra), sin rebote, modo por píxel.
- **Cuenta en el límite de 8 luces puntuales y focos visibles a la vez** ([[style]] §2.2), que ya la incluye: haz, lámpara, Vela, linternas o bengalas y velas de la mina. Si en una escena sobran luces, Vela es la primera que puede apagarse lejos de la cámara (su cuerpo sigue brillando sin ella).
- La intensidad la anima el Animator: **1,2** en reposo (titila entre 1,1 y 1,3), **1,3** volando, **1,4–2,0** hablando, picos de **2,2–2,3** al señalar y al alegrarse, y **0,45–0,55** asustada.

## Prefab

`Assets/_Game/Prefabs/Characters/Vela_Visual.prefab`. Jerarquía (las rutas importan: los clips animan estos nombres):

```
Vela_Visual          (Animator, sin root motion)
└─ Model
   └─ Root           (revolotea, se inclina, gira; pivote en el centro del cuerpo)
      ├─ Body        (gota y ojos)
      ├─ Wing_L      (ala; pivote en el hombro, aletea con su giro en Z)
      ├─ Wing_R
      ├─ Light       (luz puntual #FFD34D, 3 m)
      ├─ SpeechAnchor
      └─ TrailAnchor
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `Light`, `MeshFilter`, `MeshRenderer`, `Transform`.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado. Fuera de cámara deja de animarse (la luz se queda con su último valor).
- Los renderers no proyectan ni reciben sombras.

### Puntos hijos para @ui

Posiciones en reposo, en metros, desde el pivote de Vela. Los tres son hijos de `Root`, así que siguen el revoloteo.

| Punto | Ruta | Posición | Para qué |
| --- | --- | --- | --- |
| `Light` | `Model/Root/Light` | (0; 0; 0) | Su luz puntual. Para apagarla lejos de la cámara, desactivar el componente |
| `SpeechAnchor` | `Model/Root/SpeechAnchor` | (0; 0,2; 0) | Encima de la punta: de aquí sale el bocadillo de texto o la flecha que apunta a Vela en pantalla |
| `TrailAnchor` | `Model/Root/TrailAnchor` | (0; −0,07; −0,03) | Debajo y detrás: estela de chispas (partículas, @audio) |

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Vela/Animations/Vela.controller`. Vela no pelea, así que no lleva `Attack`, `Hit`, `Stunned` ni `Die`; sí `Speed`, con el mismo significado que en todos los personajes.

**Parámetros**

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad de vuelo en m/s (la escribe quien la mueve) |
| `Talking` | bool | Habla y brilla (mientras haya un mensaje suyo en pantalla) |
| `Point` | trigger | Señala hacia delante: se lanza 25 cm y vuelve |
| `Happy` | trigger | Contenta: salto con una vuelta y un destello |
| `Scared` | bool | Asustada (ecos cerca, faro dañado, la Bruma) |

**Estados**

| Estado | Clip | Entra cuando | Sale a |
| --- | --- | --- | --- |
| Idle (por defecto) | `Vela_Idle` (1,2 s, bucle) | `Speed < 0,1` y `Talking = false` | Fly, Talk, Point, Happy, Scared |
| Fly | Blend tree 1D por `Speed`: `Vela_Fly` a 0,5 m/s (timeScale 0,7) y a 5 m/s (timeScale 1,3) | `Speed > 0,0999` | Idle, Talk (al pararse, si habla), Point, Happy, Scared |
| Talk | `Vela_Talk` (0,8 s, bucle) | `Talking = true` y parada | Idle (`Talking = false`), Fly (`Speed > 0,0999`), Point, Happy, Scared |
| Point | `Vela_Point` (1,2 s) | trigger `Point` desde Idle, Fly o Talk | Talk, Idle o Fly al 90 % (según `Talking` y `Speed`); Scared |
| Happy | `Vela_Happy` (1,4 s) | trigger `Happy` desde Idle, Fly o Talk | Igual que Point |
| Scared | `Vela_Scared` (0,5 s, bucle) | `Scared = true` desde cualquier estado | Idle con `Scared = false` |

Prioridad: Scared > Point/Happy > Talk > vuelo. Volando y con `Talking = true`, sigue volando y pasa a Talk al pararse. Asustada, `Point` y `Happy` no hacen nada (el trigger queda cargado: haz `ResetTrigger`). La simulación de `MedusaMadreVerify` recorre todas las transiciones y pasa.

**Lista**

- [x] Idle revoloteando: aletea 6 veces en 1,2 s, sube y baja 2,5 cm, se balancea y su luz titila.
- [x] Volar o ir hacia algo (`Speed`): se inclina hacia delante 18° y aletea más amplio.
- [x] Hablar / brillar (`Talking`): el cuerpo late como sílabas (hasta 1,12) y la luz sube a 2,0.
- [x] Señalar (`Point`): se lanza 25 cm con la punta por delante, destella (2,2) y vuelve.
- [x] Contenta (`Happy`): salto de 12 cm con una vuelta completa y un destello (2,3).
- [x] Asustada (`Scared`): se encoge al 80 %, se echa atrás, tiembla, pliega las alas hacia abajo y su luz baja a 0,5.
- [ ] Entrar y salir de la lámpara (meterse en la llama). Por ahora se puede escalar la raíz a 0 en 0,3 s desde el código de @ui.
- [ ] Estela de chispas (≤ 30 partículas, [[style]] §2.1) en `TrailAnchor`: es de @audio.

## Notas para @ui (F3-15)

> [!info] Hecho en F3-15
> El tutorial, el bocadillo y cómo se mueve Vela están en [[Tutorial de Vela]]. Durante el tutorial acompaña al jugador (la lámpara queda dentro de la base y no se ve desde la cubierta); fuera de él, flota sobre el farolillo.

- **Es un prefab local**, sin red: el tutorial es de cada jugador, así que cada cliente instancia su propia Vela. Si algún día tuviera que verse igual para todos, el prefab de red la anida como hace `EnemyVisual` con los ecos.
- **Dónde vive:** junto a la lámpara. Con la lámpara de aceite actual (`LamparaAceite`, ver [[Estado del faro]]), su farolillo está en (−0,13; 1,23; −0,08) desde el pivote de la lámpara; Vela queda bien flotando unos 0,3 m por encima. En la captura está en (−0,05; 1,55; 0,05) desde la lámpara.
- **Moverla:** desde el código, moviendo la raíz del prefab (sin root motion) y escribiendo `Speed` en m/s; gira la raíz para que su +Z mire a donde va o a lo que explica. Velocidad cómoda: 2–4 m/s (el blend tree cubre de 0,5 a 5 m/s). Al llegar, `Speed = 0`.
- **Hablar:** `Talking = true` mientras su mensaje esté en pantalla; `false` al cerrarlo. El bocadillo se ancla en `SpeechAnchor`.
- **Señalar algo:** girarla hacia el objeto y disparar `Point`; para "ir hacia algo", volar hasta él con `Speed` y después `Point`.
- **Reacciones:** `Happy` al completar un paso del tutorial; `Scared = true` cuando se acerca la noche o hay ecos cerca, y `false` al pasar.
- **Escala en pantalla:** mide 0,19 m. A 4 m de la cámara de tercera persona se ve pequeña pero es lo más brillante de su entorno (bloom). Si hace falta que se lea mejor en el tutorial, se puede acercar a la cámara o escalar el prefab hasta ×1,5 sin romper nada (la luz no escala su rango: subir `range` a la vez si se escala).
- **Luz:** cuenta en el límite de 8 luces visibles ([[style]] §2.2). Si el tutorial pone varias Velas o hay muchas linternas, se apaga el componente `Light` de la que esté lejos.

## Origen del modelo

- **Ahora:** placeholder generado por código. Las mallas están guardadas como assets en `Assets/_Game/Art/Characters/Vela/Meshes/`. No usa nada de `Art/ThirdParty/`.
- **Asset Store (F0-07):** un hada, luciérnaga o "wisp" low-poly con alas y rig Generic sencillo (≤ 800 tris, ≤ 10 huesos). Buscar "low poly fairy", "firefly", "wisp" o "spirit". Se recolorea con `Vela.mat` (o se marca su emisión con el color de vértice) y se le quita cualquier detalle humano: Vela es una gota, no una persona con alas. Como el placeholder ya es muy sencillo, también puede quedarse.
- **O prompt para generador 3D con IA** (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized tiny firefly spirit, teardrop-shaped glowing body with the tip pointing up like a candle flame, two small oval wings on its back, two small dark round eyes, cute and friendly, no arms, no legs, about 0.2 m tall, single flat warm cream color

  Al adaptarlo: reducir a 800 tris o menos, quitar la textura, poner el brillo de cada zona en el color de vértice (cuerpo 1, alas ámbar a media luz, ojos casi negros) y asignar `Vela.mat`. El original va en `ArtSource/Characters/Vela/` con su `prompt.txt`.

**Scripts del placeholder**

Están en `ArtSource/Characters/Vela/`, fuera de `Assets/`, así que Unity no los compila. Se ejecutan contra el Editor abierto con `unity command "script run" --file <script> --entry <Clase>.Run`; la cabecera de cada archivo trae el comando completo.

- `VelaBuilder.cs`: genera o actualiza en su sitio las mallas, el material, los clips, el controller y el prefab (con su luz). Conserva los GUID y los fileID. El shader `Vela_Luz.shader` está escrito a mano en `Assets/`.
- `VelaCapture.cs`: rehace la captura en una escena temporal sin guardar.
- La verificación está en `ArtSource/Characters/MedusaMadre/MedusaMadreVerify.cs` (comprueba los dos personajes de F3-13).

## Comportamiento (resumen)

Guía de los guardafaros. Enseña lo básico en la primera partida (tutorial, F3-15), habla al llegar a cada zona nueva y anuncia el humor de la noche al atardecer. No pelea ni recibe daño. Ver [[GDD]] y [[Interfaz]].

## Capturas

Tira de tres paneles: **de día** sobre el farolillo de la lámpara de aceite, hablando a un [[Guardafaro]]; **de noche** (luna `#8FA8CC`, ambiente `#2C3E5C`) en el mismo sitio: su luz tiñe el tubo de la lámpara; y **de cerca, de noche**, cuatro poses: arriba Talk (de frente) y Point (de lado, lanzada hacia la derecha); abajo Scared (alas plegadas) y Happy (girando).

![[vela.png]]

## Relacionado

- Guía visual: [[style]] (§1.4 luz del faro, §1.9 jerarquía de brillo, §2.1 presupuesto, §2.2 límite de luces, §3.3 silueta)
- Faro: [[Estado del faro]] (lámpara de aceite) · [[Haz de luz]] · [[Luz y niebla]]
- Personajes: [[Guardafaro]] · [[Medusa Madre]] · [[Chispa Gris]] · [[Trepador]]
- Tareas: [[PROGRESS]]. F3-13 (esta ficha y el prefab visual), F3-15 (tutorial con Vela: [[Tutorial de Vela]])
