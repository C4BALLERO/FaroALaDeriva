---
tipo: personaje
categoria: aliado
zona: todas
estado: en-unity
modelo: blender
tris: 2600
fecha: 2026-11-20
actualizado: 2026-11-27
tags: [personaje, aliado, vela, tutorial]
---

# Vela

> Espíritu-luciérnaga que vive en la lámpara del faro. Es la guía de los guardafaros: hace de **tutorial y narradora**, habla al llegar a cada zona nueva y anuncia el humor de la noche al atardecer (ver [[GDD]], "Personajes" y "Humores de la noche"). Pequeña, cálida y amable: es luz del faro con forma de bichito.

> [!info] Modelo propio en Blender
> Desde el 2026-11-27 el modelo, el rig y los clips salen de scripts de Blender ([[Modelos propios en Blender]]), como el [[Guardafaro]] y la [[Medusa Madre]]. Sustituye al placeholder por código sin cambiar el prefab (mismo GUID), el Animator, sus parámetros, la luz, el material ni los puntos `SpeechAnchor` y `TrailAnchor`. `VelaActor`, `VelaSpeech` y `VelaTutorial` funcionan sin cambios de código. Cómo se rehace: **Origen del modelo**.

![[vela-blender.png]]

Render de Blender. A la izquierda, de cerca y de noche (Idle). A la derecha: Talk (hablando), Point (de lado, lanzada), Happy (ojos felices, al aterrizar la vuelta); abajo Scared, Fly (de lado) e Idle (de espaldas).

## Silueta

**Gota de llama con dos alas ovaladas y dos antenas** ([[style]] §3.3):

- **Cuerpo en gota**, con la punta hacia arriba, un poco hacia atrás y algo torcida a un lado, como la llama de una vela (de ahí su nombre). La punta es más amarilla que el cuerpo.
- **Dos alas ovaladas**, estrechas en la raíz y redondas en la punta, con tres nervios claros y el borde más brillante. Salen de la espalda hacia los lados y atrás, y aletean siempre. De frente se lee como un punto de luz con dos "orejas" que vibran.
- **Dos antenas finas con una bombilla de luz** en la punta, que rebotan con retraso al moverse.
- **Cara:** dos ojos grandes y oscuros con dos brillos cada uno (lo único que no brilla), una boca pequeña en media luna que se abre al hablar, y dos mejillas rosadas. Así es amable y se le leen las emociones.
- **Un surco** en la parte baja del cuerpo (segmento de luciérnaga). Con dos surcos parecía una abeja, así que se dejó uno.
- **Tres motas de luz** que orbitan alrededor del abdomen, por debajo de las alas.

De lejos es un **punto de luz cálida** que flota cerca de la lámpara o del jugador. Su luz puntual ilumina lo que tiene alrededor (3 m).

No debe confundirse con:

- **Un núcleo de eco:** Vela es cálida (crema y amarillo del faro) y los núcleos de los ecos son fríos (cian, violeta, verde). Además ella se mueve a saltitos de luciérnaga, aletea y tiene cara.
- **El Aceite de Luz y las medusas luminosas** (`#FFC93C`, HDR 2,6–2,9): son más anaranjados y más brillantes, y no tienen alas ni ojos.

## Tamaño

- **Cuerpo:** 0,20 m de alto (de −0,08 a 0,12 m) y 0,11 m de ancho. **Alas:** 0,26 m de punta a punta. **Antenas:** hasta 0,10 m sobre el pivote.
- **Luz:** puntual de **3 m** de radio.
- **Pivote en el centro del cuerpo** ([[style]] §2.3: voladores y Vela), 1 unidad = 1 m, Y arriba, mira hacia **+Z**.
- **Triángulos:** **2.600** en LOD0 y **504** en LOD1 (ver **Modelo**).

## Paleta

Vela es la única criatura que usa la banda amarilla reservada ([[style]] §1.4): es luz del faro.

| Uso | Color (hex) | Intensidad HDR |
| --- | --- | --- |
| Cuerpo | `#FFF1B0` (crema del centro de la lámpara) | 2,4 |
| Borde y estela | `#FFD34D` (amarillo del haz) | mezcla hacia la silueta |
| Punta de llama | `#FFF1B0` × color de vértice (1; 0,72; 0,32) | más amarilla que el cuerpo |
| Alas | `#FFF1B0` × color de vértice ámbar (0,52; 0,43; 0,16); nervios (0,92; 0,80; 0,38), borde (0,74; 0,62; 0,26) | ≈ 1,25 en rojo; nervios y borde más claros |
| Antenas | Tallo ámbar oscuro (0,42; 0,33; 0,14); bombilla (1; 0,86; 0,5) | — |
| Ojos | Casi negro cálido (color de vértice 0,045; 0,032; 0,025) con brillos blancos (1) | ≈ 0,1 |
| Boca y mejillas | Boca (0,10; 0,045; 0,035) con lengua (0,62; 0,30; 0,20); mejillas (1; 0,52; 0,36) | — |
| Motas | (1; 0,9; 0,55) | — |
| Luz puntual | `#FFD34D` | 1,2 en reposo (ver **Luz propia**) |

Intensidad del cuerpo dentro del escalón 3 de la jerarquía de brillo (2,2–2,5, [[style]] §1.9): por debajo de la linterna y del Aceite de Luz, por encima de los núcleos de los ecos.

> [!note] Ojos más oscuros que en el placeholder
> Con el bloom de Unity los ojos de (0,1; 0,07; 0,05) se veían marrón claro. Ahora son (0,045; 0,032; 0,025): siguen siendo "casi negro cálido" y se leen mejor. Las alas bajaron de 0,62 a 0,52 para que se vean los nervios.

## Materiales

- **Un solo material**, `Assets/_Game/Art/Characters/Vela/Materials/Vela.mat`, del shader propio **`FaroALaDeriva/Vela Luz`** (`Assets/_Game/Art/Characters/Vela/Vela_Luz.shader`). No ha cambiado con el modelo nuevo. No usa el shader de niebla: Vela no es un eco.
- El shader es **sin iluminación** (Vela es luz): color HDR del cuerpo × color de vértice × intensidad, con un borde más cálido hacia la silueta. Opaco (sin overdraw), sin sombras, con pasadas DepthOnly y DepthNormals, compatible con el SRP Batcher. Limita la niebla de escena al 30 % para que se vea como un punto de luz dentro de la niebla. Funciona igual con `SkinnedMeshRenderer`.
- **Color de vértice RGB** = cuánto brilla cada zona (tabla de **Paleta**). En el modelo de Blender va por cara (atributo `Color` por esquina, exportado en lineal), así que cada faceta tiene un color plano.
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
- La intensidad la anima el Animator, fotograma a fotograma (la calcula el mismo script que mueve los huesos):

| Clip | Intensidad |
| --- | --- |
| Idle | 1,10–1,31 (titila) |
| Fly | 1,25–1,35 |
| Talk | 1,40–2,00 (sube con cada sílaba) |
| Point | 1,20 → 2,20 al lanzarse → 1,20 |
| Happy | 1,20 → 2,30 en lo alto del salto → 1,20 |
| Scared | 0,43–0,57 (parpadea) |

## Prefab

`Assets/_Game/Prefabs/Characters/Vela_Visual.prefab` (mismo GUID que el placeholder). Jerarquía (las rutas importan: los clips animan estos nombres). `Root`, `Body`, `Wing_L` y `Wing_R` son los mismos objetos que en el placeholder (mismo fileID); ahora son huesos y ya no llevan mallas:

```
Vela_Visual                (Animator, sin root motion)
└─ Model                   (LOD Group)
   ├─ Vela_LOD0            (SkinnedMeshRenderer, 2.600 tris)
   ├─ Vela_LOD1            (SkinnedMeshRenderer, 504 tris)
   └─ Root                 (revolotea, se inclina, gira; pivote en el centro del cuerpo)
      ├─ Body              (late con su escala)
      │  ├─ Flame → Flame_Tip
      │  ├─ Mouth
      │  ├─ Eye_L, Eye_R
      │  ├─ Antenna_L → Antenna_L_Tip
      │  └─ Antenna_R → Antenna_R_Tip
      ├─ Motes
      ├─ Wing_L → Wing_L_Tip
      ├─ Wing_R → Wing_R_Tip
      ├─ Light             (luz puntual #FFD34D, 3 m)
      ├─ SpeechAnchor
      └─ TrailAnchor
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. Componentes: `Animator`, `Light`, `LODGroup`, `SkinnedMeshRenderer`, `Transform`.
- `Animator`: Culling Mode "Cull Update Transforms" y `Apply Root Motion` desactivado. Fuera de cámara deja de animarse (la luz se queda con su último valor).
- Los renderers no proyectan ni reciben sombras, y no usan sondas de luz ni de reflejos (el shader no las lee).
- **LOD Group** en `Model`: LOD0 hasta el 2,5 % de la altura de pantalla (unos 10 m con FOV 60° a escala 1; 13 m con la escala ×1,3 del tutorial) y LOD1 hasta el 0,08 % (unos 300 m): Vela no desaparece por distancia.

### Puntos hijos para @ui

Posiciones en reposo, en metros, desde el pivote de Vela. Los tres son hijos de `Root`, así que siguen el revoloteo. No han cambiado.

| Punto | Ruta | Posición | Para qué |
| --- | --- | --- | --- |
| `Light` | `Model/Root/Light` | (0; 0; 0) | Su luz puntual. Para apagarla lejos de la cámara, desactivar el componente |
| `SpeechAnchor` | `Model/Root/SpeechAnchor` | (0; 0,2; 0) | Encima de la punta y de las antenas: de aquí sale el bocadillo de texto o la flecha que apunta a Vela en pantalla |
| `TrailAnchor` | `Model/Root/TrailAnchor` | (0; −0,07; −0,03) | Debajo y detrás: estela de chispas (partículas, @audio) |

## Modelo

**Triángulos** ([[style]] §2.1):

| Pieza | LOD0 | LOD1 |
| --- | --- | --- |
| Cuerpo (gota, surco, punta de llama) | 1.200 | 192 |
| Mejillas | 20 | — |
| Ojos (con dos brillos cada uno) | 164 | 22 |
| Boca (con lengua) | 44 | 6 |
| Antenas (tallo y bombilla) | 268 | 76 |
| Alas (dos caras, canto y tres nervios por cara) | 880 | 208 |
| Motas | 24 | — |
| **Total** | **2.600** | **504** |

Medido en Unity: 4.672 y 1.076 vértices (por las normales por cara).

> [!warning] Por encima del objetivo de [[style]] §2.1
> La tabla de [[style]] da a Vela 800 triángulos y ≤ 10 huesos. Esta versión detallada (pedida para el tutorial, donde va cerca de la cámara) tiene 2.600 triángulos y 16 huesos. Respeta el límite duro de personajes (5.000) y el LOD1 (504) queda dentro de los 800. En el total por escena ([[style]] §2.2) Vela suma 2.600 en vez de 1.000. Si hace falta, el orquestador decide si se actualiza [[style]].

**Esqueleto:** Generic, **16 huesos**, sin Avatar.

| Hueso | Qué mueve |
| --- | --- |
| `Root` | Revoloteo, inclinación, giro, lanzarse y saltar |
| `Body` | Late con su escala (al hablar, al encogerse, al estirarse y aplastarse) |
| `Flame`, `Flame_Tip` | La punta de llama se mece con retraso |
| `Eye_L`, `Eye_R` | Parpadean (escala Y), se abren de susto, se cierran felices y miran a los lados |
| `Mouth` | Se abre por sílabas al hablar |
| `Antenna_*`, `Antenna_*_Tip` | Rebotan con retraso (latigazo al señalar, caídas cuando tiene miedo) |
| `Wing_*`, `Wing_*_Tip` | Aleteo (giro Z), adelante y atrás en ocho (giro Y), la punta se dobla con retraso |
| `Motes` | Las tres motas orbitan (un tercio de vuelta por ciclo: el bucle cierra sin salto) |

- Todos los huesos tienen rotación identidad en reposo, salvo `Eye_*` y `Mouth`: van girados con la piel (su Y sigue la superficie hacia arriba y su Z es la normal), así que al parpadear el ojo se cierra en una línea pegada a la piel. `VelaBlenderSetup` toma posición y giro de las bindposes.
- Pesos: cuerpo `Body` hasta la mitad, de ahí pasa a `Flame` y en la punta a `Flame_Tip`; alas y antenas pasan a su `_Tip` a mitad de largo. Mejillas con `Body`; ojos, boca, motas y bombillas, rígidos con su hueso.
- **Prueba de cruces** (`vl_check.py`, en cada construcción): 12 poses por clip en los 6 clips. Mira si ojos, boca, antenas, alas o motas se meten dentro de la gota. Medido: nada en ojos, boca y motas; como mucho 1,9 mm en la raíz de una antena (Scared) y 1,7 mm en la raíz de un ala (Happy). Tolerancia: 2 mm.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Vela/Animations/Vela.controller`. **No cambia:** mismos parámetros, estados, umbrales, transiciones y tiempos de salida. Solo cambia el clip de cada estado. Vela no pelea, así que no lleva `Attack`, `Hit`, `Stunned` ni `Die`; sí `Speed`, con el mismo significado que en todos los personajes.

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
| Idle (por defecto) | `Vela_Idle` (3,6 s, bucle) | `Speed < 0,1` y `Talking = false` | Fly, Talk, Point, Happy, Scared |
| Fly | Blend tree 1D por `Speed`: `Vela_Fly` (0,6 s, bucle) a 0,5 m/s (timeScale 0,7) y a 5 m/s (timeScale 1,3) | `Speed > 0,0999` | Idle, Talk (al pararse, si habla), Point, Happy, Scared |
| Talk | `Vela_Talk` (2,4 s, bucle) | `Talking = true` y parada | Idle (`Talking = false`), Fly (`Speed > 0,0999`), Point, Happy, Scared |
| Point | `Vela_Point` (1,2 s) | trigger `Point` desde Idle, Fly o Talk | Talk, Idle o Fly al 90 % (según `Talking` y `Speed`); Scared |
| Happy | `Vela_Happy` (1,4 s) | trigger `Happy` desde Idle, Fly o Talk | Igual que Point |
| Scared | `Vela_Scared` (1,0 s, bucle) | `Scared = true` desde cualquier estado | Idle con `Scared = false` |

Prioridad: Scared > Point/Happy > Talk > vuelo. Volando y con `Talking = true`, sigue volando y pasa a Talk al pararse. Asustada, `Point` y `Happy` no hacen nada (el trigger queda cargado: haz `ResetTrigger`). La simulación de `VelaBlenderVerify` recorre todas las transiciones y pasa.

Idle, Talk y Scared son más largos que en el placeholder (1,2 / 0,8 / 0,5 s) para que quepan un parpadeo, una mirada o una frase entera sin repetirse cada segundo. Point y Happy duran lo mismo.

Los clips que usa el controller están en `Animations/Blender/Vela_<Clip>.anim`: son las curvas de los huesos del FBX más la curva de la luz. Los `.anim` del placeholder (`Animations/Vela_*.anim`) y sus mallas (`Meshes/`) quedan **obsoletos**: no se usan, pero no se han borrado.

**Lista**

- [x] **Idle** (3,6 s): revolotea en su sitio (18 aleteos, bajada rápida y subida lenta), sube y baja 2,5 cm, respira con el cuerpo, mira a un lado y al otro (los ojos van por delante del giro), parpadea al cambiar de lado y las antenas dan un respingo. La llama y las antenas se mecen con retraso; las motas giran.
- [x] **Fly** (0,6 s): inclinada 18° hacia delante, estirada, aleteo amplio en ocho, llama y antenas hacia atrás, ojos entornados.
- [x] **Talk** (2,4 s): diez sílabas con una pausa en medio. Con cada sílaba abre la boca, el cuerpo late (hasta 1,09), asiente un poco, la luz sube a 2,0 y las antenas y la llama rebotan. Parpadea en la pausa.
- [x] **Point** (1,2 s): se encoge para coger impulso, se lanza 25 cm con la punta por delante (35°), abre mucho los ojos y la boca ("¡ahí!"), las antenas dan un latigazo hacia delante, destella (2,2) y vuelve.
- [x] **Happy** (1,4 s): se agacha, salta 12 cm dando una vuelta entera con los ojos cerrados de alegría y la boca abierta, aterriza aplastándose y rebota. Las motas giran rápido y se abren. Destello de 2,3.
- [x] **Scared** (1,0 s, bucle): se encoge al 80 %, se echa atrás y tiembla; pliega las alas hacia abajo y hacia delante (se abraza), antenas caídas, ojos muy abiertos que miran a los lados con un parpadeo rápido, boca en "o", motas pegadas al cuerpo. Luz a 0,5.
- [ ] Entrar y salir de la lámpara (meterse en la llama). Por ahora `VelaActor` escala la raíz de 0 a 1 en 0,3 s.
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
- **Escala en pantalla:** mide 0,20 m (0,26 m con las alas). El modelo nuevo tiene el mismo tamaño que el placeholder, así que `scale` de `VelaTutorialConfig` (×1,3) sigue valiendo. Se puede escalar el prefab hasta ×1,5 sin romper nada (la luz no escala su rango: `VelaActor` ya lo multiplica por la escala).
- **Luz:** cuenta en el límite de 8 luces visibles ([[style]] §2.2). Si el tutorial pone varias Velas o hay muchas linternas, se apaga el componente `Light` de la que esté lejos.

## Origen del modelo

Modelo propio hecho con scripts de Blender 5.3 ([[Modelos propios en Blender]]). No usa nada de `Art/ThirdParty/`.

**Cómo se regenera** (desde la raíz del repositorio)

1. Modelo, rig, clips y luz (menos de 10 s):
   `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background --factory-startup --python ArtSource/Blender/Vela/build_vela.py`
   Escribe `ArtSource/Blender/Vela/Vela.blend` (0,6 MB), `ArtSource/Blender/Vela/vela_luz.json` (intensidad de la luz por fotograma de cada clip) y `Assets/_Game/Art/Characters/Vela/Vela.fbx` (1,3 MB). Opciones después de `--`: `--no-fbx`, `--no-blend`, `--fbx=<ruta>`, `--blend=<ruta>`, `--no-check`. Al final escribe la **prueba de cruces** (líneas `cruces`).
2. Unity: `ArtSource/Characters/Vela/VelaBlenderSetup.cs` (importador, clips con la luz, controller y prefab; se puede repetir):
   `unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Characters/Vela/VelaBlenderSetup.cs" --entry "VelaBlenderSetup.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 300`
   Obligatorio cada vez que cambie el FBX o `vela_luz.json` (los clips de Unity se rehacen a partir de los dos).
3. Comprobación: `VelaBlenderVerify.cs`, en la misma carpeta (misma forma de ejecutarlo, entrada `VelaBlenderVerify.Run`). Revisa el contrato de [[Tutorial de Vela]] (parámetros, luz, `SpeechAnchor`), las mallas, las bindposes, que todas las curvas de los clips encuentren su objeto, una muestra de cada clip y simula el Animator. Debe terminar en `ERRORES: 0`.
4. Capturas:
   - Render de Blender: `"C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" --background ArtSource/Blender/Vela/Vela.blend --python ArtSource/Blender/Vela/render_vela.py` escribe `docs/adjuntos/vela-blender.png`. Con `-- --sheet=Talk:0.48:0,Scared:0.2:0,...` (clip, segundo, giro) hace una hoja de poses para revisar clips.
   - Unity: `VelaCapture.cs` (misma carpeta, entrada `VelaCapture.Run`) escribe `docs/adjuntos/vela-unity.png`.

`VelaBuilder.cs` (el constructor del placeholder) responde `SKIP` mientras exista `Vela.fbx`. Para volver al placeholder a propósito: `VelaBuilder.ForcePlaceholder = true` antes de `Run()` (pisa prefab, clips y controller).

| Script | Qué tiene |
| --- | --- |
| `build_vela.py` | Punto de entrada: construye, guarda el `.blend`, la luz y exporta el FBX (eje +Y arriba, +Z adelante, 1 u = 1 m) |
| `vl_util.py` | Curvas (bucles, claves, aleteo), utilidades de vectores y la malla con color por cara |
| `vl_rig.py` | Medidas, superficie de la gota y esqueleto |
| `vl_body.py` | Cuerpo: gota, surco y punta de llama |
| `vl_face.py` | Mejillas, ojos con brillos, boca con lengua y antenas |
| `vl_wings.py` | Alas de dos caras con canto, comba y nervios |
| `vl_geometry.py` | LOD0 y LOD1, motas, y objetos de malla (pesos y color) |
| `vl_clips.py` | Los 6 clips (una función de tiempo por clip) y la intensidad de la luz |
| `vl_anim.py` | Poses a huesos, horneado de acciones y `vela_luz.json` |
| `vl_check.py` | Prueba de cruces |
| `render_vela.py` | Render de la ficha |

**Por qué la luz va aparte:** un FBX no anima componentes `Light` de Unity. `vl_clips.py` calcula la intensidad junto con la pose, `build_vela.py` la guarda en `vela_luz.json` y `VelaBlenderSetup` crea los clips de Unity copiando las curvas de huesos del FBX y añadiendo la de `Model/Root/Light`.

**Placeholder (obsoleto):** `VelaBuilder.cs` y las mallas de `Assets/_Game/Art/Characters/Vela/Meshes/`, los clips `Animations/Vela_*.anim` y la captura `docs/adjuntos/vela.png`. No se usan; no se han borrado.

## Pruebas

- `VelaBlenderVerify`: `ERRORES: 0` (2026-11-27). Simulación: Idle → Talk → Point → Talk → Fly → (habla volando) Fly → Talk → Idle → Happy → Idle → Scared (Point ignorado) → Idle. Luz hablando 1,82; asustada 0,47.
- **Tutorial sin red** (`StartOfflineTest` + `VelaTutorialDebug.Restart()`): Vela sale de la lámpara, se pone junto al jugador y el bocadillo apunta a ella; `Continue` pasa al paso 2; con `CycleDebug.SetPhase(3)` se refugia asustada en la lámpara y el bocadillo pasa a fijo. Consola sin errores ni avisos. Sin cambios en `VelaActor`, `VelaSpeech` ni `VelaTutorial`.
- No probado: en red (MPPM) ni el tutorial completo paso a paso con el modelo nuevo (el contrato es el mismo y la verificación lo comprueba).

## Comportamiento (resumen)

Guía de los guardafaros. Enseña lo básico en la primera partida (tutorial, F3-15), habla al llegar a cada zona nueva y anuncia el humor de la noche al atardecer. No pelea ni recibe daño. Ver [[GDD]] y [[Interfaz]].

## Capturas

**En Unity**, tira de tres paneles (`VelaCapture`): **de día** sobre el farolillo de la lámpara de aceite, hablando a un [[Guardafaro]]; **de noche** (luna `#8FA8CC`, ambiente `#2C3E5C`) en el mismo sitio, con su luz sobre el tubo de la lámpara; y **de cerca, de noche**, cuatro poses: arriba Talk (de frente) y Point (de lado, lanzada); abajo Happy (ojos felices) y Scared.

![[vela-unity.png]]

En el juego, al empezar el tutorial (sin red):

![[vela-unity-tutorial.png]]

## Relacionado

- Guía visual: [[style]] (§1.4 luz del faro, §1.9 jerarquía de brillo, §2.1 presupuesto, §2.2 límite de luces, §3.3 silueta)
- Decisión: [[Modelos propios en Blender]]
- Faro: [[Estado del faro]] (lámpara de aceite) · [[Haz de luz]] · [[Luz y niebla]]
- Personajes: [[Guardafaro]] · [[Medusa Madre]] · [[Chispa Gris]] · [[Trepador]]
- Tareas: [[PROGRESS]]. F3-13 (esta ficha y el prefab visual), F3-15 (tutorial con Vela: [[Tutorial de Vela]])
