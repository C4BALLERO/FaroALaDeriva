---
tipo: personaje
categoria: eco
zona: 2
estado: en-unity
modelo: procedural-blender
fecha: 2026-12-04
tags: [personaje, eco, enemigo, ahogado, F4-06]
---

# Ahogado

> Eco grande y macizo que **sale chorreando del mar, sube a la cubierta y avanza despacio**, difícil de tumbar. Golpea con los brazos y con la cadena de lastre que arrastra. Aparece desde la Zona 2 y abunda en las noches de **marea alta** (ver [[GDD]], "Enemigos (ecos)" y "Humores de la noche").

## Silueta

Cuadrada y pesada. Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Bloque encorvado de hombros muy anchos**, con una joroba cubierta de percebes y la cabeza pequeña, baja y adelantada.
- **Brazos larguísimos en arco** que llegan casi al suelo y acaban en **manos de tres dedos**.
- **Una cadena con lastre** cuelga de la mano derecha y rompe la simetría. Algas cuelgan de los hombros, los antebrazos y la barbilla.

El núcleo es una **grieta en el pecho**, algo descentrada; dos ojos pequeños completan el brillo. Es el único punto de luz grande.

No debe confundirse con:

- El [[Bebedor de Luz]]: el Bebedor es fino, sin piernas y flota; el Ahogado es ancho y camina.
- El [[Capitán de Niebla]]: el Ahogado no lleva sombrero, es más bajo (2,3 m frente a 4 m) y mucho más macizo.
- Un [[Guardafaro]]: el Ahogado es más alto, el doble de ancho y sus brazos tocan el suelo.

## Tamaño

- Alto: **2,33 m** (lomo con percebes). Ancho: **1,95 m** de mano a mano. Fondo: 1,06 m.
- Pivote a los pies (suelo en y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z.
- **Triángulos:** LOD0 **3.442**, LOD1 **1.326** (con el estilo Rubber Hose; antes 2.594 / 984) (límite de [[style]] §2.1 para ecos grandes: 5.000 / 2.000). **21 huesos** (límite 40).

## Paleta

Colores de [[style]] §1.5. Sin amarillo.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo | `#161C28` |
| Borde / disolución | `#3A4A63` |
| Núcleo (grieta del pecho y ojos) y fresnel | `#8FF0F5` (HDR **1,6**, el mínimo del rango, [[style]] §1.9) |
| Destello de golpe | `#C9D6DC` |

## Materiales

- `Eco_Ahogado.mat` (`Assets/_Game/Art/Characters/Ahogado/Materials/`): copia de `Eco_Niebla_Base.mat` con el shader compartido `FaroALaDeriva/Eco Niebla`. Valores propios: `_CoreColor` `#8FF0F5`, `_CoreIntensity` 1,6, `_FrayAmount` **0,35** (macizo: se deshilacha menos que los demás), `_WobbleAmount` 0,02 m, `_NoiseScale` 5, `_FresnelStrength` 0,3.
- **Color de vértice:** R = núcleo (grieta y ojos), G = deshilachado (algas y puntas de los percebes).
- Sin sombras, sin texturas.

## Prefab

`Assets/_Game/Prefabs/Enemies/Ahogado_Visual.prefab`, **variante del FBX** `Assets/_Game/Art/Characters/Ahogado/Ahogado.fbx` (se actualiza al reexportar).

```
Ahogado_Visual             (Animator, LOD Group)
├─ Ahogado_LOD0            (SkinnedMeshRenderer, 3.442 tris)
├─ Ahogado_LOD1            (SkinnedMeshRenderer, 1.326 tris)
└─ Model
   └─ Root
      └─ Hips
         ├─ Leg_L → Shin_L → Foot_L
         ├─ Leg_R → Shin_R → Foot_R
         └─ Spine → Chest
            ├─ Neck → Head
            ├─ Arm_L → Forearm_L → Hand_L
            └─ Arm_R → Forearm_R → Hand_R → Chain1 → Chain2 → Chain3 (lastre)
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. El prefab de red de F4-08 lo anida.
- `Animator` sin root motion. LOD Group: LOD0 hasta 12 % de pantalla, LOD1 hasta 1,5 %; tamaño 2,3 m.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/Ahogado/Animations/Ahogado.controller`. Contrato estándar de los ecos ([[Trepador]], [[Chispa Gris]]) más un estado de entrada.

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad en m/s (blend tree de 0,4 a 2 m/s) |
| `IsGrounded` | bool (por defecto `true`) | Estándar; sin uso |
| `Attack` | trigger | Golpe de martillo con el brazo y la cadena |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdido mientras sea `true` |
| `Die` | trigger | Muere; no hay salida |

**Estado por defecto: `Emerge`.** Al aparecer, el Ahogado sube desde 2,2 m bajo el agua hasta quedar de pie (2,4 s) y al 95 % pasa a Idle o Move según `Speed`. Mientras sale del agua **no lo interrumpen ni `Hit` ni `Stunned`** (solo `Die`). Si se necesita que aparezca ya de pie (por ejemplo, al cargar una partida o en un cliente que entra tarde), llama a `Animator.Play("Idle")`.

Prioridad en el resto de estados: Die > Hit > Stunned > Attack > locomoción.

- [x] Salir del agua (`Ahogado_Emerge`, 2,4 s): asoma con un brazo en alto, se apoya con el otro, se incorpora y sacude la cadena.
- [x] Idle (`Ahogado_Idle`, 3,0 s, bucle): respira pesado, la cabeza gira y la cadena se mece.
- [x] Moverse (`Ahogado_Move`, 1,8 s, bucle; `Speed`): paso lento y balanceado, con los brazos colgando y la cadena arrastrando.
- [x] Atacar (`Ahogado_Attack`, 1,4 s; `Attack`): levanta el brazo derecho por encima de la cabeza (0–0,62 s) y lo deja caer con la cadena. **El golpe llega a los 0,78 s.**
- [x] Recibir golpe (`Ahogado_Hit`, 0,5 s; `Hit`): se echa un poco atrás; la cadena da un latigazo.
- [x] Aturdido (`Ahogado_Stunned`, 2,0 s, bucle; `Stunned`): encorvado, la cabeza cuelga y se balancea.
- [x] Morir (`Ahogado_Die`, 2,0 s; `Die`): cae de rodillas, se hunde 0,9 m y se vence hacia delante; la disolución la hace el material.

## Notas para @ia (F4-08)

- **Aparición:** spawnea el prefab de red con la raíz ya sobre la cubierta o la orilla, donde vaya a quedar de pie. El clip Emerge baja el modelo 2,2 m y lo sube solo; no muevas la raíz durante esos 2,4 s. Su collider debería activarse hacia la mitad del clip (~1,2 s).
- **Velocidad:** lenta, alrededor de **1 m/s**; el blend tree cubre de 0,4 a 2 m/s.
- **Ataque:** golpe de área delante de él; alcance orientativo **1,5 m** desde el pivote. Aplica el daño con un temporizador propio en `FixedUpdateNetwork()` a los 0,78 s; cadencia de al menos 1,6 s.
- **Colisión orientativa:** cápsula vertical de radio 0,5 m y 2,2 m de alto, centro en (0; 1,1; 0,1) m. Para NavMeshAgent: radio 0,6 m, altura 2,3 m.
- **Material:** `_HitFlash` de 1 a 0 en ~0,2 s; `_Stunned` a 1 mientras dure; `_Dissolve` de 0 a 1 en ~2 s (lo que dura Die) y luego `Runner.Despawn`. Con instancia temporal del material, nunca con `MaterialPropertyBlock`.

## Origen del modelo

- **Modelo procedural hecho con Blender por script**, sin Asset Store ni generador de IA. Reproducible con `ArtSource/Blender/Ahogado/build_ahogado.py` (cabecera con el comando) y el kit común `ArtSource/Blender/PersonajesZona2/z2kit.py`.
- En Unity: `ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs` (entrada `PersonajesZona2Setup.RunAhogado`), `PersonajesZona2Verify.cs` y `PersonajesZona2Capture.cs`.
- Ya sigue parte de la [[Dirección Rubber Hose]]: brazos en arco, manos de tres dedos y ojos ovalados. Falta la tinta (contorno) de RH-06.
- **Si se quiere sustituir por un modelo de IA**, prompt (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized drowned giant made of dark smoke, hunched square body with very wide shoulders and a barnacle-covered hump, small head low and forward, very long arched arms reaching the ground with three-fingered mitts, short thick legs, a heavy chain with an anchor weight hanging from the right hand, strands of seaweed hanging from shoulders and chin, a glowing crack in the chest, about 2.3 m tall, single flat dark color

## Comportamiento (resumen)

Aparece de noche desde la Zona 2: sale del agua junto al faro, sube a la cubierta y camina despacio hacia los jugadores o el faro. Aguanta mucho daño. En las noches de marea alta salen más. Ver [[GDD]] y [[Oleadas nocturnas]]. La lógica es la tarea F4-08.

## Estilo Rubber Hose

> [!info] RH-06 (2026-12-04)
> Pasado al estilo de [[Dirección Rubber Hose]], igual que la [[Chispa Gris]]. No cambian el prefab ni su GUID, los huesos, los parámetros del Animator ni la duración de los clips.

- **Material**: las cuatro opciones del shader compartido `FaroALaDeriva/Eco Niebla`, con los valores de la [[Chispa Gris]] (el shader no cambia): `_ECO_TRANSLUCENT` (fantasma traslúcido, interior al 80 %, borde al 95 %, cola Transparent 3000), `_ECO_OUTLINE` (contorno de tinta `#211923`, grosor 0,006, máximo 0,09), `_ECO_TOON` (sombra dura en N·L 0,1, parte en sombra 0,35) y `_ECO_EYE` (ojo de dibujo). `_LightResponse` sube de 0,35 a 0,5 para que se vea el corte de la sombra. Los colores del núcleo y la intensidad HDR no cambian.
- **Ojos**: ovalados de 8,4 × 11 cm, con UV de ojo de dibujo: anillo de tinta y pupila en cuña. La grieta del pecho sigue brillando entera.
- **Guantes de tres dedos**: dedos gordos con la punta redonda y un puño abombado en la muñeca.
- **Brazos y piernas en arco de manguera**: los brazos se curvan hacia fuera, sin codo. El codo y la rodilla tienen una transición de pesos ancha y se doblan en curva.
- **Caras hacia fuera.** Las mallas de F4-06 salían del revés: las normales y el orden de las caras miraban hacia dentro. Con el contorno, el casco tapaba todo el eco. Ahora `z2kit.build(..., outward=True)` las invierte y el verify comprueba el volumen con signo.
- **Triángulos**: LOD0 3.442 y LOD1 1.326 (antes 2.594 y 984). Siguen los 21 huesos.
- **Animación**: squash/stretch con volumen constante en `Root`. El pivote está en los pies, así que el cuerpo se aplasta contra el suelo. En el ataque se agacha antes de alzar los brazos (0,25 s), se estira con los brazos arriba (0,5–0,62 s) y se aplasta al golpear (0,78 s). Al recuperarse se pasa un poco hacia atrás (1,15–1,2 s). Al salir del agua se estira y se asienta. También pisa con peso al andar y tiene squash en golpe, aturdido, reposo y muerte. **Las duraciones y el golpe del ataque (0,78 s) no cambian.** Los clips no tienen eventos de animación.

Día: en reposo junto a un guardafaros (1,8 m) y el golpe con los dos brazos.

![[rh-ahogado-dia.png]]

Noche: en reposo y saliendo del agua.

![[rh-ahogado-noche.png]]

## Capturas

Día: a la izquierda en reposo junto a un guardafaros (1,8 m); a la derecha, el golpe con la cadena.

![[ahogado-dia.png]]

Noche: en reposo y saliendo del agua.

![[ahogado-noche.png]]

## Relacionado

- Tareas: [[PROGRESS]] (F4-06 visual, F4-08 lógica)
- Guía visual: [[style]] §1.5, §2.1 y §3.3
- Otros ecos: [[Chispa Gris]], [[Trepador]], [[Bebedor de Luz]], [[Gaviota de Bruma]]
