---
tipo: personaje
categoria: jefe
zona: 2
estado: en-unity
modelo: procedural-blender
fecha: 2026-12-04
tags: [personaje, jefe, enemigo, capitan-de-niebla, F4-06]
---

# Capitán de Niebla

> **Jefe de la Zona 2 (noche 10).** Un antiguo capitán consumido por la Bruma: el doble de alto que un guardafaros, con tricornio, casaca abierta que se deshace en niebla y un sable. Ataca con el sable e invoca ecos. Derrotarlo abre la Zona 3 (ver [[GDD]], "Zonas", y [[Zonas]]).

## Silueta

Un **triángulo** de 4 m. Se reconoce a 20 m por tres rasgos ([[style]] §3.3):

- **Tricornio** grande de tres puntas angulosas, con los lados levantados: es la forma dominante y se ve por encima de la niebla.
- **Casaca abierta** por delante que se ensancha hasta un bajo deshilachado, con **dos faldones largos detrás**. **No tiene piernas**: flota con el bajo a ~0,4 m del suelo y jirones de niebla por debajo.
- **Hombros anchos con charreteras** de flecos, cuello alto, bandolera cruzada y un **sable curvo** en la mano derecha. La mano izquierda es una garra de tres dedos.

El rostro no tiene rasgos: solo **dos ojos ovalados verde espectral** y una barba de bruma. Los ojos y un brillo tenue en el filo del sable son los únicos puntos de luz.

No debe confundirse con:

- Un [[Guardafaro]]: el parecido (sombrero y abrigo) es intencional, porque fue un capitán. Se distingue por la **escala** (el doble de alto), el **sombrero anguloso** (no redondo), la **ausencia de piernas** y los **bordes deshilachados**.
- El [[Ahogado]]: el Ahogado no lleva sombrero, es más bajo y macizo y camina.

## Tamaño

- Alto: **3,83 m** hasta la punta del tricornio en reposo (flota 0,08 m arriba y abajo). Ancho: 1,98 m (charreteras y faldones). Fondo: 1,76 m.
- Pivote en el suelo bajo el cuerpo (y = 0), 1 unidad = 1 m, Y arriba, mira hacia +Z. El bajo de la casaca queda a unos 0,03–0,4 m del suelo.
- **Triángulos:** LOD0 **3.816**, LOD1 **1.580** (con el estilo Rubber Hose; antes 3.301 / 1.335) (límite de [[style]] §2.1 para jefes: 15.000 / 6.000; queda margen para detalle si hiciera falta). **22 huesos** (límite 75). 1 material (límite 2).

## Paleta

Colores de [[style]] §1.5. Sin amarillo.

| Uso | Color (hex) |
| --- | --- |
| Cuerpo | `#161C28` |
| Borde / disolución | `#3A4A63` |
| Núcleo (ojos, filo del sable) y fresnel | `#7DFFB2` verde espectral (HDR 1,9) |
| Destello de golpe | `#C9D6DC` |

## Materiales

- `Eco_CapitanDeNiebla.mat` (`Assets/_Game/Art/Characters/CapitanDeNiebla/Materials/`): copia de `Eco_Niebla_Base.mat` con el shader compartido `FaroALaDeriva/Eco Niebla`. Valores propios: `_CoreColor` `#7DFFB2`, `_CoreIntensity` 1,9, `_FrayAmount` **0,55** (la casaca se disuelve en niebla por el bajo), `_WobbleAmount` 0,025 m, `_NoiseScale` 4, `_FresnelStrength` 0,3.
- **Color de vértice:** R = núcleo (ojos; filo del sable a media intensidad), G = deshilachado (bajo de la casaca, faldones, flecos y barba). La casaca es de doble cara.
- Sin sombras, sin texturas.

## Prefab

`Assets/_Game/Prefabs/Enemies/CapitanDeNiebla_Visual.prefab`, **variante del FBX** `Assets/_Game/Art/Characters/CapitanDeNiebla/CapitanDeNiebla.fbx` (se actualiza al reexportar).

```
CapitanDeNiebla_Visual     (Animator, LOD Group)
├─ CapitanDeNiebla_LOD0    (SkinnedMeshRenderer, 3.816 tris)
├─ CapitanDeNiebla_LOD1    (SkinnedMeshRenderer, 1.580 tris)
└─ Model
   └─ Root
      └─ Hips
         ├─ Coat_F_L / Coat_F_R          (delanteros de la casaca)
         ├─ Coat_S_L / Coat_S_R          (costados)
         ├─ Coat_B_L → Coat_B_L2, Coat_B_R → Coat_B_R2   (faldones de atrás)
         └─ Spine → Chest
            ├─ Neck → Head → Hat
            ├─ Arm_L → Forearm_L → Hand_L
            └─ Arm_R → Forearm_R → Hand_R → Sword
```

- Solo es visual: sin `NetworkObject`, colliders ni scripts. El prefab de red de F4-11 lo anida (va en `Oleada_Z2_N10.boss`, ver [[Zonas]]).
- `Animator` sin root motion. LOD Group: LOD0 hasta 20 % de pantalla, LOD1 hasta 0,3 % (un jefe se ve de lejos); tamaño 4 m.
- El hueso `Sword` sirve para enganchar el rastro del sable; `Hat` para el VFX de invocación o de muerte.

## Animaciones

Animator Controller: `Assets/_Game/Art/Characters/CapitanDeNiebla/Animations/CapitanDeNiebla.controller`. Contrato estándar de los ecos más un trigger `Summon`.

| Parámetro | Tipo | Uso |
| --- | --- | --- |
| `Speed` | float | Velocidad en m/s (blend tree de 0,5 a 5 m/s) |
| `IsGrounded` | bool (por defecto `true`) | Estándar; sin uso |
| `Attack` | trigger | Tajo de sable |
| `Summon` | trigger | **Propio.** Invoca ecos |
| `Hit` | trigger | Recibe daño |
| `Stunned` | bool | Aturdido mientras sea `true` |
| `Die` | trigger | Muere; no hay salida |

Prioridad: Die > Hit > Stunned > Summon / Attack > locomoción. Summon se comporta como Attack: entra desde Idle o Move y sale al 90 % a Idle, Move o Stunned. Hit y Stunned lo interrumpen.

- [x] Idle (`CapitanDeNiebla_Idle`, 3,0 s, bucle): flota arriba y abajo, gira la cabeza, los faldones ondean.
- [x] Moverse (`CapitanDeNiebla_Move`, 2,0 s, bucle; `Speed`): se inclina hacia delante y la casaca vuela hacia atrás.
- [x] Atacar (`CapitanDeNiebla_Attack`, 1,6 s; `Attack`): alza el sable (0–0,55 s), tajo en diagonal con una embestida de 0,45 m. **El tajo llega a los 0,88 s.**
- [x] Invocar (`CapitanDeNiebla_Summon`, 2,0 s; `Summon`): abre los brazos, sube 0,4 m, la casaca se abre y el tricornio tiembla. **Momento de invocar: de 0,6 a 1,4 s** (punto álgido hacia 1,0 s).
- [x] Recibir golpe (`CapitanDeNiebla_Hit`, 0,6 s; `Hit`): retrocede, el tricornio se sacude.
- [x] Aturdido (`CapitanDeNiebla_Stunned`, 2,0 s, bucle; `Stunned`): baja 0,15 m, el tricornio se ladea, el sable cuelga.
- [x] Morir (`CapitanDeNiebla_Die`, 2,5 s; `Die`): alza el brazo, se hunde 2,4 m en el suelo o el agua y **el tricornio sale flotando** hacia arriba; la disolución la hace el material.
- [ ] Entrada del jefe (aparición a la noche 10): si F4-11 la quiere distinta del Idle, se puede reutilizar Die al revés o pedir un clip nuevo a @personajes.

## Notas para @ia (F4-11)

- **Flota:** no necesita NavMesh de pie; la IA mueve la raíz. El clip Idle ya hace el vaivén vertical.
- **Ataque:** tajo delante; alcance orientativo **2,5 m** desde el pivote (brazo y sable, más la embestida). Daño a los 0,88 s con un temporizador propio en `FixedUpdateNetwork()`; cadencia de al menos 2 s.
- **Invocación:** `Summon` y spawn de los ecos (con `Runner.Spawn` en el Host) hacia 1,0 s.
- **Colisión orientativa:** cápsula vertical de radio 0,7 m y 3,4 m de alto, centro en (0; 1,9; 0) m.
- **Material:** `_HitFlash`, `_Stunned` y `_Dissolve` (de 0 a 1 en ~2,5 s, lo que dura Die) con una instancia temporal del material, nunca con `MaterialPropertyBlock`.
- Los límites de los renderers son grandes (cubren el hundimiento y el tricornio que sale volando), así que no desaparece por culling a mitad de la muerte.

## Origen del modelo

- **Modelo procedural hecho con Blender por script**, sin Asset Store ni generador de IA. Reproducible con `ArtSource/Blender/CapitanDeNiebla/build_capitan.py` (cabecera con el comando) y el kit común `ArtSource/Blender/PersonajesZona2/z2kit.py`.
- En Unity: `ArtSource/Characters/PersonajesZona2/PersonajesZona2Setup.cs` (entrada `PersonajesZona2Setup.RunCapitan`), `PersonajesZona2Verify.cs` y `PersonajesZona2Capture.cs`.
- Ya sigue parte de la [[Dirección Rubber Hose]]: ojos ovalados y garra de tres dedos. Falta la tinta (contorno) de RH-06.
- **Si se quiere sustituir por un modelo de IA**, prompt (añadir al prompt base de [[style]] §4.2):

  > low-poly stylized ghost sea captain made of dark smoke, 4 m tall, large angular tricorn hat with three sharp points, high collar, epaulettes with fringe, a bandolier, long open coat flaring into a ragged hem with two long tails at the back, no legs (floats), featureless face with two oval glowing eyes and a misty beard, a curved sabre in the right hand, three-fingered claw on the left, single flat dark color

## Comportamiento (resumen)

Aparece en la noche 10 de la Zona 2 como jefe de la oleada final. Combate con el sable a corta distancia e invoca ecos para presionar a los jugadores. Al morir, deja abierto el paso a la Zona 3. Ver [[GDD]], [[Zonas]] y [[Oleadas nocturnas]]. La lógica y las fases del combate son la tarea F4-11.

## Estilo Rubber Hose

> [!info] RH-06 (2026-12-04)
> Pasado al estilo de [[Dirección Rubber Hose]], igual que la [[Chispa Gris]]. No cambian el prefab ni su GUID, los huesos, los parámetros del Animator ni la duración de los clips. Sigue sin parecerse al [[Guardafaro]]: el doble de alto, con tricornio anguloso y sin piernas.

- **Material**: las cuatro opciones del shader compartido `FaroALaDeriva/Eco Niebla`, con los valores de la [[Chispa Gris]] (el shader no cambia): `_ECO_TRANSLUCENT` (fantasma traslúcido, interior al 80 %, borde al 95 %, cola Transparent 3000), `_ECO_OUTLINE` (contorno de tinta `#211923`, grosor 0,006, máximo 0,09), `_ECO_TOON` (sombra dura en N·L 0,1, parte en sombra 0,35) y `_ECO_EYE` (ojo de dibujo). `_LightResponse` sube de 0,35 a 0,5 para que se vea el corte de la sombra. Los colores del núcleo y la intensidad HDR no cambian.
- **Ojos**: ovalados de 10 × 13 cm e inclinados hacia el centro, verde espectral. Llevan UV de ojo de dibujo: anillo de tinta y pupila en cuña. El filo del sable sigue con su brillo tenue, sin tinta.
- **Guantes de tres dedos** con la punta redonda. El guante izquierdo es una garra abierta. El derecho tiene los dedos cerrados sobre la empuñadura del sable.
- **Mangas en arco de manguera**: el brazo se curva hacia fuera, sin codo, y la transición de pesos del codo es ancha. El puño ancho de la manga se mantiene.
- **Telas con grosor**: la casaca (3 cm), el cuello alto (2 cm) y el ala del tricornio (2,5 cm). Con las dos capas en el mismo sitio, el contorno de la capa de atrás salía a manchas sobre la de delante.
- **Caras hacia fuera.** Las mallas de F4-06 salían del revés: las normales y el orden de las caras miraban hacia dentro. Con el contorno, el casco tapaba todo el eco. Ahora `z2kit.build(..., outward=True)` las invierte y el verify comprueba el volumen con signo.
- **Triángulos**: LOD0 3.816 y LOD1 1.580 (antes 3.301 y 1.335). Siguen los 22 huesos.
- **Animación**: squash/stretch con volumen constante en `Hips`, que lleva todo el cuerpo desde la cintura. En el sablazo se enrosca aplastado (0,55–0,7 s), se estira hacia delante al golpear (0,88 s) y se pasa un poco al recuperarse (1,3 s). El tricornio llega a destiempo. En la invocación se agacha (0,25 s) antes de alzarse (0,6 s) y se asienta pasándose un poco (1,7 s). Hay squash suave en reposo, marcha, golpe, aturdido y muerte. **Las duraciones y el momento del sablazo (0,88 s) no cambian.** Los clips no tienen eventos de animación.

Día: en reposo junto a un guardafaros (1,8 m) y el sablazo.

![[rh-capitan-de-niebla-dia.png]]

Noche: en reposo e invocando ecos.

![[rh-capitan-de-niebla-noche.png]]

## Capturas

Día: a la izquierda en reposo junto a un guardafaros (1,8 m); a la derecha, el tajo de sable.

![[capitan-de-niebla-dia.png]]

Noche: en reposo e invocando.

![[capitan-de-niebla-noche.png]]

## Relacionado

- Tareas: [[PROGRESS]] (F4-06 visual, F4-11 lógica)
- Guía visual: [[style]] §1.5, §2.1 y §3.3
- Otros jefes: [[Medusa Madre]], [[Guardián Ahogado]]. Parecido buscado con el [[Guardafaro]].
