---
tipo: personaje
categoria: eco
zona: 2
estado: en-unity
modelo: procedural-blender
fecha: 2026-12-04
tags: [personaje, eco, enemigo, bebedor-de-luz, F4-06]
---

# Bebedor de Luz

> Eco alto y flaco que **flota directo hacia la lámpara del faro y le roba combustible**. Su bolsa de luz pasa de cian a amarilla cuando ya bebió: es la pista de juego para saber a quién perseguir. Aparece desde la Zona 2 (ver [[GDD]], "Enemigos (ecos)").

## Silueta

Vertical y fina. Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Gota invertida que flota**, ancha arriba y acabada en una punta deshilachada que casi roza el suelo. No tiene piernas.
- **Cuello largo y curvo** que sale de una gorguera de púas y se estira hacia delante. Al atacar y al beber se lanza antes que el cuerpo.
- **Cabeza en embudo**: una boca en forma de trompeta con un anillo de puntas, dos ojos ovalados pequeños y la garganta con un brillo tenue.

Los brazos son finos, cuelgan a los lados y acaban en **tres garras**. La **bolsa del vientre** es el núcleo y el único punto de luz grande.

No debe confundirse con:

- El [[Ahogado]]: el Bebedor es fino y flota; el Ahogado es ancho, macizo y camina.
- Un [[Guardafaro]]: el Bebedor es un poco más alto (2,0 m frente a 1,8 m), no tiene piernas y su cabeza queda adelantada sobre el cuello.
- La [[Gaviota de Bruma]]: la Gaviota es horizontal y rápida; el Bebedor es vertical y lento.

## Tamaño

- Alto: **1,98 m** en reposo (de la punta de la cola a la cabeza). Ancho: 0,73 m con los brazos. Fondo: 0,97 m (la cabeza asoma 0,72 m por delante del pivote).
- Pivote a los pies (suelo en y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z. **La IA sube la raíz** para que vuele hasta la lámpara; el modelo no se eleva solo.
- **Triángulos:** LOD0 **1.357**, LOD1 **544** (con el estilo Rubber Hose; antes 1.173 / 488) (límite de [[style]] §2.1 para ecos medianos: 3.000 / 1.200). **14 huesos** (límite 30).

## Paleta

Colores de [[style]] §1.5. El amarillo solo aparece cuando ya robó luz del faro (excepción documentada en §1.5).

| Uso | Color (hex) |
| --- | --- |
| Cuerpo | `#161C28` |
| Borde / disolución | `#3A4A63` |
| Núcleo vacío (bolsa, ojos, garganta) y fresnel | `#8FF0F5` (HDR 1,8) |
| Núcleo lleno (material `Bebedor_Lleno`) | `#FFC93C` (HDR 1,8) |

## Materiales

- `Eco_BebedorDeLuz.mat` (`Assets/_Game/Art/Characters/BebedorDeLuz/Materials/`): copia de la plantilla `Eco_Niebla_Base.mat` con el shader compartido `FaroALaDeriva/Eco Niebla`. Valores propios: `_CoreColor` `#8FF0F5`, `_CoreIntensity` 1,8, `_FrayAmount` 0,45, `_WobbleAmount` 0,015 m, `_NoiseScale` 6, `_FresnelStrength` 0,32.
- `Bebedor_Lleno.mat` (misma carpeta): idéntico, con `_CoreColor` `#FFC93C`. **Cuando el Bebedor roba combustible, la IA cambia el `sharedMaterial` de los dos renderers (LOD0 y LOD1)** por este. Nada de `MaterialPropertyBlock` ([[style]] §2.3). Como el fresnel usa el color del núcleo, todo el borde se tiñe de amarillo: se lee mejor de lejos.
- **Color de vértice:** R = núcleo (bolsa, ojos y garganta a 0,4), G = deshilachado (punta de la cola, gorguera, garras y jirones).
- Sin sombras (los ecos son niebla), sin texturas.

## Prefab

`Assets/_Game/Prefabs/Enemies/BebedorDeLuz_Visual.prefab`. Es una **variante del FBX** `Assets/_Game/Art/Characters/BebedorDeLuz/BebedorDeLuz.fbx`: si se reexporta el modelo, el prefab se actualiza solo.

```
BebedorDeLuz_Visual        (Animator, LOD Group)
├─ BebedorDeLuz_LOD0       (SkinnedMeshRenderer, 1.357 tris)
├─ BebedorDeLuz_LOD1       (SkinnedMeshRenderer, 544 tris)
└─ Model
   └─ Root
      ├─ Body
      │  ├─ Bag            (la bolsa: núcleo, se hincha al beber)
      │  ├─ Neck1 → Neck2 → Neck3 → Head → Mouth   (Mouth: punto que se pega a la lámpara)
      │  ├─ Arm_L → Hand_L
      │  └─ Arm_R → Hand_R
      └─ Tail1 → Tail2
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. El prefab de red de F4-07 lo anida y escribe los parámetros del Animator.
- `Animator`: sin root motion. LOD Group: LOD0 hasta 12 % de pantalla, LOD1 hasta 1,5 %; tamaño 2 m.
- **Hueso `Mouth`**: en reposo está en (0; 1,83; 0,56) m desde el pivote. Sirve para enganchar el VFX del chorro de luz y para colocar al Bebedor contra la lámpara (la boca a unos 0,1 m del cristal).

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/BebedorDeLuz/Animations/BebedorDeLuz.controller`. Es el contrato estándar de los ecos (igual que [[Trepador]] y [[Chispa Gris]]) más un bool `Drinking`.

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad en m/s (blend tree de 0,5 a 4 m/s) |
| `IsGrounded` | bool (por defecto `true`) | Estándar; sin uso |
| `Attack` | trigger | Mordisco con el cuello (a un jugador que lo estorbe) |
| `Drinking` | bool | **Propio.** Mientras sea `true`, bebe de la lámpara en bucle |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdido mientras sea `true` |
| `Die` | trigger | Muere; no hay salida |

Prioridad: Die > Hit > Stunned > Drink > Attack > locomoción. Se entra en Drink desde Idle o Move con `Drinking = true` (o al 70 % de un ataque si `Drinking` ya está activo) y se sale a Idle con `Drinking = false`. Un golpe o un aturdido lo despegan: Hit y Stunned interrumpen Drink.

- [x] Idle (`BebedorDeLuz_Idle`, 2,4 s, bucle): flota, el cuello oscila y la bolsa respira.
- [x] Moverse (`BebedorDeLuz_Move`, 1,6 s, bucle; `Speed`): se inclina hacia delante con el cuello estirado y la cola ondulando.
- [x] Atacar (`BebedorDeLuz_Attack`, 1,0 s; `Attack`): anticipa (0–0,3 s), lanza el cuello (0,3–0,45 s), muerde y vuelve. **El mordisco llega a los 0,42 s.**
- [x] Beber (`BebedorDeLuz_Drink`, 1,2 s, bucle; `Drinking`): pegado a la lámpara, dos tragos por ciclo; un bulto baja por el cuello hasta la bolsa, que se hincha.
- [x] Recibir golpe (`BebedorDeLuz_Hit`, 0,5 s; `Hit`): retrocede con el cuello encogido y la bolsa se infla un instante.
- [x] Aturdido (`BebedorDeLuz_Stunned`, 1,6 s, bucle; `Stunned`): baja un poco, el cuello cae hacia delante y la cabeza se balancea de lado a lado.
- [x] Morir (`BebedorDeLuz_Die`, 1,4 s; `Die`): se encabrita, luego se desploma hacia delante, encoge y la bolsa se vacía; la disolución la hace el material.

## Notas para @ia (F4-07)

- **Volar:** la IA mueve la raíz del prefab de red (posición y altura). El clip Move solo inclina el cuerpo.
- **Beber:** al llegar a la lámpara, `Drinking = true`; coloca al Bebedor para que el hueso `Mouth` quede junto al cristal. Resta combustible con un temporizador propio en `FixedUpdateNetwork()` (cada trago dura 0,6 s, por si se quiere sincronizar el ritmo). Al primer trago cambia el material a `Bebedor_Lleno`.
- **Al soltarse** (golpe, aturdido o muerte): `Drinking = false`. El material lleno se queda (es la pista de que lleva combustible robado).
- **Colisión orientativa:** cápsula vertical de radio 0,3 m y 1,6 m de alto, centro en (0; 0,9; 0,1) m; esfera de radio 0,25 m en la cabeza como hurtbox extra.
- **Golpe, aturdido y muerte en el material:** `_HitFlash` de 1 a 0 en ~0,2 s; `_Stunned` a 1 mientras dure; `_Dissolve` de 0 a 1 en ~1,4 s (lo que dura Die) y luego `Runner.Despawn`. Siempre con una instancia temporal del material, nunca con `MaterialPropertyBlock`.

## Origen del modelo

- **Modelo procedural hecho con Blender por script**, sin Asset Store ni generador de IA (los ecos de la Zona 2 no tenían pack). Es reproducible: `ArtSource/Blender/BebedorDeLuz/build_bebedor.py` genera la malla, el rig, los clips y el FBX en unos segundos (cabecera con el comando). Kit común de la Zona 2: `ArtSource/Blender/PersonajesZona2/z2kit.py`.
- Después, en Unity: `ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs` (entrada `PersonajesZona2Setup.RunBebedor`) configura la importación, los materiales, el controller y el prefab. `PersonajesZona2Verify.cs` lo comprueba y `PersonajesZona2Capture.cs` rehace las capturas.
- Ya sigue parte de la [[Dirección Rubber Hose]]: ojos ovalados y manos de tres garras. Falta la tinta (contorno) de RH-06.
- **Si se quiere sustituir por un modelo de IA**, prompt (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized creature made of dark smoke, tall inverted teardrop body floating with no legs, a long curved neck rising from a ruff of spikes, small head with a trumpet-shaped funnel mouth ringed with points, two small oval eyes, thin dangling arms with three claws, a round translucent belly sac, about 2 m tall, single flat dark color

  Mantener los nombres de huesos y los clips para no romper el controller.

## Comportamiento (resumen)

Aparece de noche desde la Zona 2. Ignora a los jugadores y vuela recto hacia la lámpara del faro; allí se pega y bebe combustible hasta que lo echan. Si alguien lo estorba, muerde. Ver [[GDD]], [[Estado del faro]] y [[Oleadas nocturnas]]. La lógica es la tarea F4-07.

## Estilo Rubber Hose

> [!info] RH-06 (2026-12-04)
> Pasado al estilo de [[Dirección Rubber Hose]], igual que la [[Chispa Gris]]. No cambian el prefab ni su GUID, los huesos, los parámetros del Animator ni la duración de los clips.

- **Material**: las cuatro opciones del shader compartido `FaroALaDeriva/Eco Niebla`, con los valores de la [[Chispa Gris]] (el shader no cambia): `_ECO_TRANSLUCENT` (fantasma traslúcido, interior al 80 %, borde al 95 %, cola Transparent 3000), `_ECO_OUTLINE` (contorno de tinta `#211923`, grosor 0,006, máximo 0,09), `_ECO_TOON` (sombra dura en N·L 0,1, parte en sombra 0,35) y `_ECO_EYE` (ojo de dibujo). `_LightResponse` sube de 0,35 a 0,5 para que se vea el corte de la sombra. Los colores del núcleo y la intensidad HDR no cambian.  `Bebedor_Lleno` lleva las mismas opciones: al beber cambia el núcleo a amarillo y el contorno sigue igual.
- **Ojos**: más grandes y ovalados, de 8,4 × 11,2 cm. Llevan UV de ojo de dibujo: anillo de tinta y pupila con una cuña recortada por donde asoma el cian. La bolsa y la garganta siguen brillando enteras, sin tinta.
- **Brazos en arco de manguera**: los brazos no tienen codo. La transición de pesos entre el brazo y la mano es ancha, así que el brazo se dobla en curva. Las garras siguen siendo tres.
- **Caras hacia fuera.** Las mallas de F4-06 salían del revés: las normales y el orden de las caras miraban hacia dentro. Con el contorno, el casco tapaba todo el eco. Ahora `z2kit.build(..., outward=True)` las invierte y el verify comprueba el volumen con signo.
- **Triángulos**: LOD0 1.357 y LOD1 544 (antes 1.173 y 488). Siguen los 14 huesos.
- **Animación**: squash/stretch con volumen constante en el hueso `Body`, que lleva todo el cuerpo. En el ataque se encoge al anticipar (0,3 s), se estira en el lanzamiento (0,45 s) y se pasa un poco hacia atrás al recuperarse (0,86 s). El cuello, la cabeza, los brazos y la cola también se pasan un poco. Hay squash/stretch suave en reposo, marcha, beber, golpe, aturdido y muerte. **Las duraciones y el momento del mordisco (0,42–0,45 s) no cambian.** Los clips no tienen eventos de animación.

Día: en reposo junto a un guardafaros (1,8 m) y el mordisco.

![[rh-bebedor-de-luz-dia.png]]

Noche: bolsa vacía (cian) y bebiendo con `Bebedor_Lleno` (amarillo).

![[rh-bebedor-de-luz-noche.png]]

## Capturas

Día: a la izquierda en reposo junto a un guardafaros (1,8 m); a la derecha, el mordisco.

![[bebedor-de-luz-dia.png]]

Noche: en reposo con la bolsa vacía (cian) y bebiendo con el material `Bebedor_Lleno` (amarillo).

![[bebedor-de-luz-noche.png]]

## Relacionado

- Tareas: [[PROGRESS]] (F4-06 visual, F4-07 lógica)
- Guía visual: [[style]] §1.5, §2.1 y §3.3
- Otros ecos: [[Chispa Gris]], [[Trepador]], [[Ahogado]], [[Gaviota de Bruma]]
