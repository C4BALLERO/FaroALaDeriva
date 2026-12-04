---
tipo: guia
fecha: 2026-11-03
version: 1
estado: vigente
tags: [faro, arte, estilo]
---

# Guía visual — Faro a la Deriva

**Dirección vigente desde el 4 de diciembre de 2026:** [[Dirección Rubber Hose]]. Sus reglas de tinta, silueta, color y animación sustituyen la paleta artística anterior. Los presupuestos técnicos y anclajes de gameplay de esta guía siguen siendo aplicables.

> Fuente única de verdad para el aspecto del juego: paleta, presupuesto de polígonos y siluetas. La usan los agentes `personajes`, `mundo`, `ui` y `audio-vfx` para decidir sin preguntar. Se deriva de la sección "Arte" del [[GDD]]. Si una decisión no está cubierta aquí, aplica las **reglas de oro** y anota la decisión en tu resumen para el orquestador.

## Reglas de oro

1. **El amarillo es la luz del faro.** Ningún otro objeto usa amarillo saturado. Si brilla en amarillo, es luz del faro (o viene de ella).
2. **Nada brilla más que el faro.** La lámpara y el haz son siempre lo más intenso de la pantalla.
3. **Jugadores claros y sólidos; ecos oscuros y difusos.** Los guardafaros tienen colores cálidos, valores medios o altos y bordes duros. Los ecos son casi negros, fríos, de bordes deshilachados y con un núcleo que brilla.
4. **Primero la forma, después el color.** Cada criatura se reconoce en negro sobre gris a 20 m. El color solo confirma.
5. **Low-poly con colores planos.** Sin texturas realistas, sin mapas normales detallados, sin ruido. La riqueza viene de la luz, la niebla y la paleta. *Desde el 2026-11-27, el entorno y los objetos (árboles, rocas, recursos, herramientas y faro) son realistas con texturas PBR: ver [[Entorno realista con texturas]]. Esta regla sigue para personajes, ecos y jefes.*
6. **Un solo estilo.** Si un asset no encaja con esta guía, se adapta (color, escala, material) o se descarta.

---

## 1. Paleta global

Todos los colores están en **sRGB** (los selectores de color de Unity usan sRGB aunque el proyecto esté en espacio lineal). Para emisivos, el HEX es el color base y la intensidad HDR va aparte (ver "Jerarquía de brillo").

### 1.1 Día (8 min)

Cálido y abierto: naranja y turquesa. La niebla está lejos y es clara.

| Uso | HEX | Notas |
| --- | --- | --- |
| Cielo, cénit | `#5FB4C9` | Turquesa claro |
| Cielo, horizonte | `#F2C9A0` | Melocotón suave |
| Luz del sol (direccional) | `#FFE2B8` | Blanco cálido, poco saturado |
| Luz ambiente | `#9FC3C9` | Relleno frío para que las sombras no queden negras |
| Mar | `#2A9D9A` | Turquesa |
| Mar profundo | `#1F6F7A` | Lejos o bajo el faro |
| Espuma | `#E8F4F0` | |
| Arena | `#E9D3A6` | Poco saturada (no es amarillo) |
| Vegetación | `#4E8A45` | Verde medio-oscuro (L ≈ 0,20), más apagado que el verde del jugador 2 |
| Roca | `#8C8478` | Gris cálido |
| Madera | `#8A5A3B` | Faro, botes, muelles |
| Acento cálido | `#E8743B` | Naranja (toldos, banderas, flores) |
| Niebla de día | `#C9D6DC` | Gris perla con un toque azul |

### 1.2 Amanecer y atardecer (1 min cada uno)

El momento más bonito del ciclo: el GDD pide "atardeceres cálidos contra noches frías". El atardecer es más naranja; el amanecer, más rosado y suave.

| Uso | Atardecer | Amanecer | Notas |
| --- | --- | --- | --- |
| Cielo alto | `#3E4A7A` | `#4A5A8C` | Índigo; al amanecer, algo más claro |
| Cielo, horizonte | `#F08A4B` | `#F4A6A0` | Naranja / rosa salmón |
| Nubes | `#C7647A` | `#D98A9A` | Rosa viejo / rosa claro |
| Luz del sol (direccional) | `#FF9E6B` | `#FFB38A` | Baja y rasante |
| Mar | `#3B5C78` | `#3B5C78` | Azul que se oscurece / que se aclara |
| Niebla | `#B9A4B0` | `#C4B4C4` | Lila grisáceo; al atardecer se acerca, al amanecer se retira |

### 1.3 Noche (5 min)

Azules y grises. El único color fuerte es el haz amarillo (y los núcleos fríos de los ecos).

| Uso | HEX | Notas |
| --- | --- | --- |
| Cielo | `#0E1726` | Casi negro azulado |
| Horizonte con niebla | `#2A3A52` | Banda de niebla sobre el mar |
| Luz de luna (direccional) | `#8FA8CC` | Azul pálido, intensidad baja |
| Luz ambiente | `#2C3E5C` | Nunca más oscura: los colores de los jugadores deben seguir leyéndose |
| Mar | `#0F2233` | |
| Brillo del mar (reflejos) | `#5C7A9E` | Gris azulado, sin cian |
| Grises de props | `#4A5566` | Lo que en el día es roca y madera, de noche tiende aquí |
| Niebla de noche | `#33445C` | Fondo de referencia para probar siluetas |
| Niebla espesa (humor) | `#4A5A70` | Más clara y más cerca |

### 1.4 Luz del faro (color reservado)

| Uso | HEX | Intensidad HDR orientativa |
| --- | --- | --- |
| Lámpara (centro) | `#FFF1B0` | 8–10 (lo más brillante del juego) |
| Haz, núcleo | `#FFD34D` | 5,5–7,5 |
| Haz, borde | `#FFB830` | 4–5 |
| Linterna, bengalas, ballesta de cristal | `#FFD34D` | 3–3,5 |
| Aceite de Luz (ítem, medusas luminosas, cristales de aceite) | `#FFC93C` | 2,6–2,9 |
| [[Vela]] (cuerpo y estela) | `#FFF1B0` / `#FFD34D` | 2,2–2,5 |

Estas intensidades son las mismas de la tabla de la sección 1.9.

**Banda reservada:** tono (hue) entre **35° y 65°**, con **saturación ≥ 50 %** y **brillo (V) ≥ 60 %**. Solo pueden estar dentro de esa banda:

- el haz, la lámpara y cualquier luz que salga del faro;
- el Aceite de Luz en todas sus formas (ítem, recurso, munición, efecto);
- las armas de luz (linterna, bengalas, ballesta de cristal) y sus impactos;
- [[Vela]], que vive en la lámpara;
- el [[Bebedor de Luz]] **solo cuando ya robó combustible** (su bolsa se llena de luz robada: es una pista de juego);
- en la UI, solo el combustible y las alertas del faro;
- el encendido del Primer Faro en el final, el único momento en que el amarillo inunda toda la escena.

Nada más: ni ropa, ni flores, ni cristal, ni lava, ni monedas, ni paneles decorativos. Si un asset del Asset Store trae amarillo (flores, cofres dorados, señales), se recolorea a naranja `#E8743B`, a latón `#8F7650` o a arena `#E9D3A6`.

### 1.5 Niebla y ecos

| Uso | HEX | Notas |
| --- | --- | --- |
| Cuerpo de eco | `#161C28` | Casi negro azulado, sin brillo especular |
| Borde / disolución | `#3A4A63` | Hacia donde se deshilacha el borde |
| Núcleo de eco (todos los ecos comunes) | `#8FF0F5` | Cian espectral, intensidad HDR 1,6–2,0 |
| Núcleo del Bebedor de Luz lleno | `#FFC93C` | Excepción documentada (luz robada), intensidad HDR 1,6–2,0. Se hace con un segundo material `Bebedor_Lleno` del mismo shader `Eco_Niebla`: al robar combustible se cambia el material del renderer (sin `MaterialPropertyBlock`, ver 2.3) |
| Núcleo de la [[Medusa Madre]] | `#C77DFF` | Violeta bioluminiscente |
| Núcleo del [[Capitán de Niebla]] | `#7DFFB2` | Verde espectral |
| Núcleo del [[Guardián Ahogado]] | `#E3F1FF` | Blanco frío; su farol está apagado (gris `#5A6270`) |
| Niebla de muerte (VFX al disolverse) | `#4A5A70` → transparente | Con un destello final del color del núcleo |

**El cian emisivo es de la Bruma.** Solo los ecos y las Perlas de Bruma usan cian brillante. El agua de noche usa grises azulados, nunca cian emisivo, para que un núcleo de eco no se confunda con un reflejo.

### 1.6 Acentos por zona

Cada zona cambia los acentos y el tinte de la noche; la base (día, atardecer, noche, faro, ecos) es la misma en todo el juego.

| Zona | Acentos de día | HEX | Tinte de la noche |
| --- | --- | --- | --- |
| 1. Aguas Tranquilas (playa tropical, arrecife) | Turquesa arrecife · coral · arena · palmera | `#3CC4B4` · `#F27C6B` · `#E9D3A6` · `#3F7F4A` | Azul puro (paleta de noche tal cual) |
| 2. Archipiélago Hundido (ruinas, cementerio de barcos) | Verdín de cobre · ladrillo · madera podrida · metal oxidado | `#5E8C7A` · `#A0563F` · `#5B4636` · `#7A6A5E` | Azul verdoso: niebla de noche `#30484F` |
| 2. Mina del [[El Tío\|Tío]] | Tierra roja del mineral · luz de vela · tejido andino (aguayo) | `#8E3B2E` · `#FF8A3D` · `#B83A6B`, `#2E7D6B`, `#C8643C` | Interior iluminado por velas naranjas; sin niebla dentro del altar |
| 3. El Ojo de la Bruma (volcánica, cristal) | Basalto · lava · cristal · brillo de cristal | `#2B2B33` · `#E0452B` · `#A58BFF` · `#D8CCFF` | Azul violáceo: niebla de noche `#3A3A5C`; la lava da reflejos rojos |
| Cerro Tunari y Primer Faro | Roca andina · nieve de la cima · piedra del Primer Faro | `#7C6F64` · `#E6E9EE` · `#B7AFA3` | La silueta del Tunari siempre se ve por encima de la banda de niebla |

Notas:
- La lava es rojo anaranjado (`#E0452B`), nunca amarilla, ni siquiera en el centro.
- El cristal de la Zona 3 es lavanda (`#A58BFF`), distinto del cian de los ecos y del amarillo del faro.
- El aguayo de la mina del Tío se pinta con magentas, verdes y naranjas; el amarillo tradicional del tejido se sustituye por naranja `#C8643C` para respetar la regla del faro.

### 1.7 Los 4 guardafaros

Un solo modelo ([[Guardafaro]]) con 4 variantes de abrigo y sombrero. Los abrigos están separados por tono **y por luminancia** para que se distingan también con daltonismo y con la luz azul de la noche: en escala de grises quedan en cuatro escalones (0,14 · 0,21 · 0,33 · 0,79).

L = luminancia relativa (0 = negro, 1 = blanco), medida sobre el HEX sRGB.

| Jugador | Abrigo | L abrigo | Sombrero | L sombrero | Lectura en escala de grises |
| --- | --- | --- | --- | --- | --- |
| 1. Rojo bermellón | `#C0392B` | 0,14 | `#7A2219` | 0,05 | Oscuro |
| 3. Violeta | `#8E6AD6` | 0,21 | `#5A3E96` | 0,08 | Medio-oscuro |
| 2. Verde hoja | `#4FAE5A` | 0,33 | `#2E6B37` | 0,11 | Medio |
| 4. Hueso | `#EDE6D6` | 0,79 | `#8A7F70` | 0,22 | Claro |

La tabla está ordenada de más oscuro a más claro; el número de jugador no cambia. El verde del jugador 2 es más claro y saturado que cualquier verde del mundo (vegetación `#4E8A45`, L ≈ 0,20; palmera `#3F7F4A`, L ≈ 0,17), para que un guardafaro no se confunda con un arbusto.

Comunes a los cuatro: pantalón `#3B3F47`, botas y cinturón `#4A3528`, hebillas de latón `#8F7650`. La piel se deja como venga en el pack, sin recolorear.

- Ningún guardafaro usa amarillo, cian, azul oscuro ni gris oscuro (son colores del faro y de la Bruma).
- La UI usa estos mismos colores de abrigo para nombres, flechas de compañeros y el lobby.

### 1.8 Interfaz (paneles de madera y latón)

| Uso | HEX |
| --- | --- |
| Madera oscura (fondo de panel) | `#3E2A1C` |
| Madera media (marco) | `#5A3B26` |
| Madera clara (botón normal) | `#8A5E3C` |
| Latón (bordes, remaches) | `#8F7650` |
| Latón brillante (hover, selección) | `#B9A27A` |
| Texto principal | `#F3E9D2` |
| Texto secundario | `#BFB29A` |
| Vida | `#D2483A` |
| Estamina | `#4FB3A2` |
| Combustible y alertas del faro | `#FFD34D` (banda reservada) |
| Integridad del faro | `#C9D6DC` |

El latón se mantiene por debajo del 50 % de saturación para que nunca parezca la luz del faro. Contraste mínimo del texto sobre la madera: 4,5:1 (el texto `#F3E9D2` sobre `#3E2A1C` cumple con margen).

### 1.9 Jerarquía de brillo (bloom)

El bloom de URP se configura con umbral 1, de modo que solo brillen los emisivos HDR. Orden obligatorio, de más a menos intenso. Los rangos no se solapan: ningún elemento puede superar el mínimo del escalón de arriba.

| Escalón | Elemento | Intensidad HDR |
| --- | --- | --- |
| 1. Faro | Lámpara | 8–10 |
| | Haz, núcleo | 5,5–7,5 |
| | Haz, borde | 4–5 |
| 2. Luz del faro en manos de los jugadores | Linterna, bengalas, ballesta de cristal | 3–3,5 |
| | Aceite de Luz | 2,6–2,9 |
| 3. Seres con luz | Vela | 2,2–2,5 |
| | Núcleos de ecos y jefes (incluido el Bebedor lleno) | 1,6–2,0 (el Ahogado usa 1,6) |
| 4. Entorno | Lava | 1,35–1,5 |
| | Velas de la mina del Tío | 1,2–1,3 |
| | Cristal de la Zona 3 | 1,1–1,2 |
| | Ojos del Tío | 1,0–1,1 |
| 5. Todo lo demás | — | Sin emisión |

Exposición base post-exposure +0,4 EV en el Volume de día (Tonemapping Neutral); todos los perfiles de fase (F2-11/F2-12) usan la misma exposición base para mantener la jerarquía de brillo.

### 1.10 Reglas de legibilidad de los ecos de noche

- **Cuerpo oscuro sobre niebla más clara.** El cuerpo `#161C28` frente a la niebla de noche `#33445C` da un contraste de luminancia de alrededor de 1,6:1: suficiente para la silueta, no para los detalles. Por eso los detalles no importan y la forma sí.
- **Núcleo siempre visible.** El núcleo `#8FF0F5` frente a la niebla de noche da más de 7:1. Debe verse a 20 m incluso con el humor "Niebla espesa".
- **Borde con fresnel** del color del núcleo al 25–40 %, para recortar la silueta contra fondos oscuros (cielo, mar).
- **El shader de eco limita la niebla de escena**: como máximo un 60 % de mezcla con el color de niebla sobre el cuerpo y un 30 % sobre el núcleo, para que un eco a 20–30 m no desaparezca.
- **Los ecos voladores se ven contra el cielo** (más oscuro que la niebla), no contra la niebla: la [[Gaviota de Bruma]] lleva el borde de fresnel más fuerte (50–60 %) y estelas de niebla clara en las puntas de las alas.
- **Los ecos no proyectan sombra.** Son niebla. Además ahorra rendimiento.
- **Prueba de grises:** una captura de noche pasada a blanco y negro debe mostrar jugadores claros, ecos oscuros y núcleos y faro como los puntos más blancos.

### 1.11 Niebla de escena (valores de partida para `mundo`)

| Fase | Inicio | Fin | Color |
| --- | --- | --- | --- |
| Día | 40 m | 250 m | `#C9D6DC` |
| Atardecer | 30 m | 180 m | `#B9A4B0` |
| Noche | 15 m | 90 m | `#33445C` (o el tinte de la zona) |
| Niebla espesa | 8 m | 45 m | `#4A5A70` |

Son puntos de partida (niebla lineal de URP); `mundo` puede ajustarlos siempre que un eco a 20 m siga cumpliendo la sección 1.10. Perspectiva atmosférica en tres capas: cerca (0–30 m) color completo; medio (30–80 m) mitad niebla; lejos, siluetas planas. El Cerro Tunari es la capa más lejana y sobresale siempre de la banda de niebla.

---

## 2. Presupuesto de polígonos y texturas

Objetivo de [[PROGRESS]] F6-07: **60 FPS con 4 jugadores y 40 enemigos en un PC medio** (referencia: GTX 1060 / RX 580, 1080p).

### 2.1 Por tipo de objeto

| Tipo | Tris LOD0 (máx.) | LOD1 | Textura | Materiales | Huesos |
| --- | --- | --- | --- | --- | --- |
| [[Guardafaro]] | 5.000 (objetivo 3.500; el modelo de Tripo queda en 4.199, ver [[Modelos de Tripo para personajes y ecos]]) | 2.000 (Tripo: 1.800) | Paleta 512 compartida (1024 si el pack la trae así) | 1 | ≤ 45 (Humanoid) |
| Herramientas y armas en mano | 500 | — | Paleta compartida | 1 | — |
| Herramientas y armas en mano (realistas, desde 2026-11-27) | 2.000 (objetivo 1.500) | — (siempre en la mano, cerca de la cámara) | PBR 512 compartidas: madera, madera vieja, cuerda, piedra, hierro, latón y red (ver 2.3) | ≤ 3 | — |
| [[Vela]] | 800 | — | Sin textura o 256 | 1 + partículas (≤ 30) | ≤ 10 |
| Ecos pequeños: [[Chispa Gris]], [[Gaviota de Bruma]] | 1.500 (Chispa, perro de Tripo: 1.498 con el ojo) | 600 (Chispa: 598) | Sin textura (máscara de núcleo en color de vértice); la Chispa lleva además un mapa normal 512 BC5 horneado del modelo de Tripo | 1 (`Eco_Niebla`; la Chispa en modo traslúcido con contorno Rubber Hose) | ≤ 20 (Chispa: 20) |
| Ecos medianos: [[Trepador]], [[Bebedor de Luz]] | 3.000 (Bebedor, procedural en Blender: 1.173) | 1.200 (Bebedor: 488) | Igual | 1 (`Eco_Niebla`; el Bebedor cambia a `Bebedor_Lleno`) | ≤ 30 (Bebedor: 14) |
| Ecos grandes: [[Ahogado]] | 5.000 (procedural en Blender: 2.594) | 2.000 (984) | Igual | 1 (`Eco_Niebla`) | ≤ 40 (21) |
| [[El Tío]] | 5.000 (procedural en Blender: 2.848) | 2.000 (1.092) | 512–1024 (usa una paleta de 4 × 4 colores en 64 px + emisión de los ojos) | ≤ 2 (1, Simple Lit) | ≤ 45 (19) |
| Jefes: [[Medusa Madre]], [[Capitán de Niebla]], [[Guardián Ahogado]] | 15.000 (Capitán, procedural en Blender: 3.301) | 6.000 (Capitán: 1.335) | 1024 (2048 solo el Guardián Ahogado; el Capitán no lleva textura) | ≤ 2 (Capitán: 1) | ≤ 75 (Capitán: 22) |
| Faro, cada piso | 6.000 | 3.000 | Paleta del mundo 512 + atlas 1024 | ≤ 2 por piso | — |
| Lámpara / sala del haz | 4.000 | 2.000 | Atlas del faro | ≤ 2 (uno emisivo) | — |
| Faro, cada piso (realista, desde 2026-11-27) | 10.000 (orientativo 8.000–10.000) | 3.000 | PBR 1024 compartidas por todo el faro: sillería, encalado, hierro y los tablones del paso 1 (ver 2.3) | ≤ 5 por piso, los mismos en todos | — |
| Linterna del haz (realista) | 4.000 | 2.000 | Hierro y encalado teñido del faro; cristal sin textura | 3 (hierro, cristal, pintura) | — |
| Timón, obra de un piso (realista) | 1.500 / 800 | 500 / 250 | Las del faro | ≤ 3 | — |
| Trampa | 300 | — | Paleta compartida | 1 | — |
| Bote de remos | 2.000 | 800 | Paleta compartida | 1 | — |
| Naufragio decorativo | 10.000 | 3.000 | Paleta compartida | ≤ 2 | — |
| Isla especial completa | 50.000 | 15.000 | Paleta compartida + 1 atlas por bioma | ≤ 6 por isla | — |
| Pieza de isla procedural | 8.000 | 3.000 | Paleta compartida | ≤ 3 | — |
| Árbol / palmera (realista, desde 2026-11-27) | Palmera 3.000, árbol 4.000 | 800 / 1.000 | PBR 1024: corteza y atlas de hojas con alfa (ver 2.3) | 2 (corteza + hojas) | — |
| Tocón (agotado de un árbol, realista) | 500 | 150 | La corteza y el atlas de hojas del árbol | 2 | — |
| Roca (realista, desde 2026-11-27) | 1.500 | 450 | PBR 1024: color, normal y máscara (ver 2.3) | 1 | — |
| Prop pequeño (realista) | 800 | 250 | PBR 1024 | 1 | — |
| Nodo de recurso, restos flotantes incluidos (realista) | 2.500 | 800 | PBR 1024 | ≤ 2 | — |
| Malla de agua (alrededor de la cámara) | 20.000 | — | Shader | 1 | — |
| Silueta del Cerro Tunari (horizonte) | 6.000 | — | Color plano | 1 | — |
| Cima del Tunari (escena final) | 40.000 | 15.000 | Paleta + atlas 1024 | ≤ 6 | — |

Medido en el paso 1 del entorno realista ([[Entorno realista con texturas]], 2026-11-27): rocas decorativas 1.000–1.450 / 300–420 tris; nodos de roca 1.450–2.300 / 420–680; restos flotantes 720–920 / 270–285; planta de fibra y alga 1.800 / 600; agotados 330–1.400 / 60–450. Paso 2 (árboles, procedurales en Blender): palmera del nodo 2.674 / 550 (con cocos), palmeras decorativas 1.882–2.314 / 390–430, árbol tropical 2.187 / 335, tocones 157–314 / 35–55. Las palmeras decorativas de las islas fijas solo usan el LOD0 (el `LODGroup` de `Piezas` las apaga de lejos). Paso 3 (faro, procedural en Blender, [[Pisos del faro]] § Faro realista): piso 1 (casco, cubierta, rampa y torre) 2.764 / 702, piso 2 1.684 / 655 + remate 239 / 79, piso 3 1.905 / 806, linterna 1.490 / 708, rueda del timón 744 / 248, pedestal 124 / 78, obra 220 / 96: el faro entero con 3 pisos ronda 9.100 tris en LOD0, por debajo de la fila de 6.000 por piso que tenía el low-poly. Paso 4 (herramientas y armas en mano, procedurales en Blender, [[Combate#Modelos realistas en la mano]]): hacha 1.144, pico 1.120, red 1.300, remo-garrote 1.676, arpón 1.838, espada de faro 1.408 y linterna 1.712 tris, sin LOD1; con 4 jugadores son como mucho unos 7.400 tris en la mano, dentro de las 22.000 de "4 guardafaros + herramientas" de 2.2.

Los límites de personajes (≤ 5.000) y jefes (≤ 15.000) son duros. Los demás son objetivos: se pueden superar en un objeto si otro de la misma escena queda por debajo, mientras el total de la escena se respete.

### 2.2 Total por escena (peor caso: noche con jefe)

| Elemento | Tris estimados |
| --- | --- |
| 4 guardafaros + herramientas | 22.000 |
| Vela | 1.000 |
| 40 ecos (mezcla, con LOD) | 60.000–100.000 |
| 1 jefe | 15.000 |
| Faro de 4 pisos + lámpara | 28.000 |
| Islas visibles (1 cerca, 2 lejos con LOD) | 80.000 |
| Agua | 20.000 |
| Botes, restos y trampas | 25.000 |
| Tunari | 6.000 |
| **Total** | **≈ 260.000–300.000** |

**Límites de escena:**

| Métrica | Límite |
| --- | --- |
| Triángulos en cámara | ≤ 400.000 (≤ 800.000 contando pasadas de sombra) |
| SetPass calls | ≤ 150 |
| Batches | ≤ 1.500 |
| Mallas con esqueleto activas | ≤ 50 (4 jugadores + 40 ecos + jefe + Vela + Tío) |
| Partículas vivas | ≤ 3.000 (la niebla se lleva la mayor parte) |
| Luces en tiempo real con sombra | 1: solo el sol o la luna. **El haz no proyecta sombra** |
| Luces puntuales y focos visibles a la vez (objetivo de diseño) | ≤ 8: haz, lámpara, Vela, linternas o bengalas activas y velas de la mina. Las luces de las armas son cortas y se apagan al terminar el efecto |

Si F6-07 no llega a 60 FPS, recortar en este orden: (1) partículas de niebla y su overdraw, (2) distancias de LOD más agresivas para ecos e islas, (3) distancia de culling de props, (4) resolución y distancia de sombras del sol.

### 2.3 Materiales y texturas en URP

- **Textura de paleta compartida.** La mayoría de los modelos del mundo usan una sola textura de paleta (cuadrícula de colores planos, 256 o 512 px) mapeada por UV. Recolorear una zona o una variante es cambiar la paleta o un material, no repintar modelos. Guardarlas en `Assets/_Game/Art/Palette/`.
- **Paletas sin sangrado de color:** celdas de al menos 16 px, filtro Point o Bilinear con mipmaps limitados, compresión BC7.
- **Shaders:** `Universal Render Pipeline/Simple Lit` para props y mundo (colores planos, barato); `Lit` solo si un material necesita reflejo (agua, cristal, latón). Todos compatibles con el **SRP Batcher**.
- **Sin mapas normales** salvo el agua. Sombreado plano (normales por cara) para el estilo low-poly.
- **Entorno realista (desde 2026-11-27, [[Entorno realista con texturas]]).** Rocas, restos flotantes, plantas de fibra, árboles y palmeras (y después faro y herramientas) no siguen las tres reglas anteriores:
  - Shader `Universal Render Pipeline/Lit` (flujo metálico), un material por superficie y como mucho 2 por modelo. Sin GPU instancing en el material (SRP Batcher).
  - Texturas de **1024**, con mipmaps, compresión de calidad alta (BC7 en PC; las normales también salen en BC7 en Unity 6): `T_<Mat>_Color` (sRGB), `T_<Mat>_Normal` (mapa normal **OpenGL**, +Y, el que espera Unity) y `T_<Mat>_Mask` (lineal: R metálico, G oclusión, A suavidad). Poly Haven trae `arm` (R oclusión, G rugosidad, B metálico): se reordena con `ArtSource/Blender/Entorno/ent_tex.py`. La misma máscara va en `_MetallicGlossMap` y `_OcclusionMap`.
  - **Mapas normales permitidos** en el entorno. En las rocas reducidas, la normal se hornea desde el modelo original sobre la malla reducida (mismas UV).
  - Sombreado suave en rocas y plantas; por ángulo (40°) en madera y metal.
  - **Lectura:** el color de las rocas se desatura (×0,55–0,6) y se iguala a una luminancia media de 0,45 para que encajen con el gris cálido de la roca (`#8C8478`) y se lean de noche. Ninguna textura de color entra en la banda amarilla del faro (lo comprueba `EntornoRealistaVerify`). La veta de mineral es cuarzo claro (`#D2D0C8`), no amarilla.
  - **Hojas (paso 2):** las genera `ArtSource/Blender/Entorno/ent_leaf.py` (no hay descarga): un atlas de 1024 por especie con color + alfa (PNG), normal y máscara. En el mismo atlas van el coco y el disco del corte del tocón, separados de las hojas por un margen transparente (si no, de lejos el alfa opaco se mete en el borde de las tarjetas). Material URP Lit opaco con **recorte alfa a 0,5** (cola AlphaTest, nada de transparencia: sin problemas de orden con la niebla), **doble cara**, **sin reflejos del entorno** y suavidad baja (con normales hacia arriba, el Fresnel rasante las blanqueaba de noche). La textura de color conserva la cobertura del alfa en los mipmaps (`mipMapsPreserveCoverage`) para que las hojas no se deshagan ni parpadeen de lejos.
  - **Normales del follaje:** propias, hacia fuera de la copa y hacia arriba (palmera: del plano de la hoja hacia arriba y hacia fuera). Así las dos caras se iluminan igual y la copa se lee como un volumen, no como tarjetas planas.
  - Sin viento por ahora; si se añade, solo en el shader o en `Update`/`Render` local, nunca en la simulación de red.
  - **Faro (paso 3):** cinco materiales compartidos por todos los pisos: `M_Real_FaroSilleria` (seaworn_sandstone_brick de Poly Haven, desaturada ×0,7 y a luminancia 0,45), `M_Real_FaroEncalado` (white_plaster_rough_02 pasada a blanco roto, luminancia media 0,67, con humedad y costra de sal abajo y chorretones arriba; la V recorre la altura de cada tramo de muro), `M_Real_FaroPintura` (el mismo encalado teñido con el acento `#E8743B`: franjas y cúpula, sin textura propia), `M_Real_FaroHierro` (hierro pintado de negro con óxido, generado por script) y `M_Real_FaroCristal` (transparente, gris azulado, doble cara, **sin sombra y sin reflejos del entorno**: con la sonda del cielo de día brillaba de noche más que la lámpara). La madera es `M_Real_Tablones` del paso 1. Todo a **1024**: el fuste no necesita 2048 (la textura se repite una vez por cara y por tramo, unos 2 m). El encalado es lo más claro del faro pero no deslumbra: de noche la lente y el haz siguen siendo lo más brillante (capturas en [[Pisos del faro]]).
  - **Herramientas y armas en mano (paso 4):** siete materiales `M_Real_Herr*` (`Assets/_Game/Art/Tools/Realista/`), todos con texturas generadas por script (`ArtSource/Blender/Entorno/ent_herr_tex.py`, sin descargas) de **512** (son objetos de 0,3 a 1,9 m: unos 2.000 px/m): `HerrMadera` (mango pardo con veta), `HerrMaderaVieja` (madera gris del remo, con grietas y restos de pintura gris azulada), `HerrCuerda` (8 cabos por textura con los torones en diagonal; en las ligaduras, una vuelta = un cabo), `HerrPiedra` (sílex gris con lascas y córtex), `HerrHierro` (forjado, con martillazos, cascarilla y óxido; metálico 0,8), `HerrLaton` (latón `#8F7650` deslustrado, con cardenillo; saturación < 50 %) y `HerrRed` (rombos de cuerda con alfa: **recorte a 0,5, doble cara, sin reflejos del entorno** y cobertura del alfa en los mipmaps, como las hojas). La lente de la linterna usa `M_Real_FaroCristal` del faro. Como mucho 3 materiales por herramienta. Sin emisión: el cono y el foco de la linterna siguen saliendo de `PlayerLightWeaponVisual`. `HerramientasRealistaVerify` comprueba que ninguna textura de color entra en la banda amarilla.
  - Los materiales se validan con el `ShaderGUI` de URP al crearlos. Si un material de URP Lit lleva emisión, necesita `globalIlluminationFlags` con `RealtimeEmissive` o `BakedEmissive`: si no, la validación del Editor (al cargar o abrir la escena) le quita `_EMISSION`.
  - Coste: unos 1,3 MB de memoria de vídeo por textura (BC7 1024 con mipmaps); el paso 1 son 25 texturas, unos 33 MB; el paso 2 añade 12 (la corteza de palmera es de 512 × 1024), unos 14 MB.
- **Pocos materiales:** 1 por personaje; el emisivo va en el mismo material con máscara de emisión, no en un material aparte.
- **Variantes de color de los guardafaros:** 4 materiales del mismo shader con distinta paleta (o un shader con color de abrigo y sombrero por máscara). Nada de `MaterialPropertyBlock` en objetos que deban batchear: rompe el SRP Batcher.
- **Ecos: un solo shader `Eco_Niebla`** (Shader Graph, lo crea F3-02) con parámetros: color del cuerpo, color del núcleo, intensidad del núcleo, fuerza del fresnel, disolución (0–1) y límite de niebla. Un material por tipo de eco (5) y por jefe (3), todos del mismo shader, más un segundo material `Bebedor_Lleno` para el Bebedor de Luz cuando robó combustible (se cambia el material del renderer). Para la muerte, el material se instancia temporalmente desde un pool y se anima la disolución.
- **Ecos opacos con alpha clip y dither** en los bordes (aspecto difuso) en vez de transparencia real: 40 ecos transparentes generan demasiado overdraw y problemas de orden. La sensación de niebla la completan partículas ligeras alrededor.
- **Props repetidos** (rocas, árboles, restos, trampas): **GPU Resident Drawer** de Unity 6. Requiere el renderer de PC en **Forward+** y "BatchRendererGroup Variants" en "Keep All" (Project Settings > Graphics). No usar GPU Instancing en los materiales: con el SRP Batcher activo se ignora.
- **Geometría fija de las islas** (terreno, rocas grandes, ruinas): **static batching**. En las islas procedurales, que se arman en tiempo de ejecución, se combinan al terminar de generarlas con `StaticBatchingUtility.Combine`. Comprobar en el Frame Debugger qué rinde mejor si un mismo objeto podría ir por las dos vías.
- **LOD Group** en ecos, islas, árboles y naufragios. Distancias orientativas: LOD0 hasta 15 m, LOD1 hasta 40 m, culling a 80 m (ecos) o 150 m (islas). **El LOD1 debe conservar la silueta** (cuernos, alas, brazos, sombrero): se reduce primero el interior.
- **Animator** de ecos con Culling Mode "Cull Update Transforms". GPU skinning activado.
  - **Advertencia de red:** con este modo, un eco fuera de la cámara del Host deja de animarse en el Host. Por eso la lógica del Host (momento del daño, hitboxes, alcance de ataque, movimiento) **no puede depender** de eventos de animación, root motion ni posiciones de huesos: va en `FixedUpdateNetwork()` con tiempos y volúmenes propios. La animación solo acompaña lo que la lógica ya decidió.
- **Escala:** 1 unidad = 1 metro, eje Y arriba, pivote a los pies (o en el centro para voladores y Vela).

---

## 3. Reglas de silueta

### 3.1 Prueba de silueta (obligatoria antes de aprobar una ficha)

En una escena de prueba: modelo con material negro sin iluminación, fondo plano `#33445C`, cámara a **20 m**, 1080p, campo de visión vertical 60°. A esa distancia un guardafaro de 1,8 m mide unos **85 px** de alto y un Chispa Gris de 0,6 m unos **28 px**. Se ponen todos los personajes en fila: cada uno debe reconocerse solo por la forma. Si dos se confunden, se cambia el **rasgo único** de uno de ellos (tabla 3.3), no el color.

### 3.2 Lenguaje de formas

| Grupo | Formas | Bordes | Color y valor |
| --- | --- | --- | --- |
| Guardafaros y aliados | Vertical, curvas suaves, proporciones humanas | Duros y limpios | Cálidos, valor medio o alto |
| Ecos | Triángulos, picos, asimetría | Deshilachados, se disuelven | Casi negros, fríos, núcleo brillante |
| [[El Tío]] | Masa sólida, cuadrada, estable, sentada | Duros, como tallado en mineral | Tierras rojas y cálidas; nunca material de niebla |
| Jefes | Una forma geométrica dominante cada uno (cúpula, tricornio, columna) | Deshilachados en los extremos | Como los ecos, con núcleo propio |

### 3.3 Silueta por personaje

Las alturas son de referencia; cada ficha las confirma.

| Personaje | Tamaño | Forma dominante | Rasgo único (no lo comparte nadie) | Núcleo / luz | No debe parecerse a |
| --- | --- | --- | --- | --- | --- |
| [[Guardafaro]] | 1,8 m | Vertical, abrigo largo en trapecio | Sombrero de ala ancha y redonda | Su linterna, cuando la usa | Capitán de Niebla (ver abajo) |
| [[Vela]] | 0,2 m (luz de 3 m de radio) | Gota redonda con dos alas ovaladas | Es un punto de luz que flota cerca del faro o del jugador | Todo su cuerpo, color del faro | Un núcleo de eco: Vela es cálida, los ecos son fríos |
| [[Chispa Gris]] | 0,6 m de alto, 0,7 m de largo | Bola de humo baja con púas | Cola de chispas en zigzag; siempre en grupos | Un ojo central | Gaviota en el suelo: Chispa no tiene alas |
| [[Trepador]] | 0,7 m de alto, 1,4 m de largo | Horizontal y en "X": cuerpo largo, 4–6 patas finas | Garras largas; se ve de perfil pegado a las paredes del faro | Dos ojos en fila | Chispa Gris: el Trepador es largo y delgado, no redondo |
| [[Bebedor de Luz]] | 2,0 m, flota | Gota invertida sobre cuello largo, sin piernas | Bolsa translúcida que se llena de luz robada (`#FFC93C`) | La bolsa: cian vacía, amarilla llena | Ahogado: el Bebedor es fino y flota, el Ahogado es ancho y camina |
| [[Ahogado]] | 2,3 m | Cuadrado, encorvado, hombros anchos | Brazos que llegan al suelo y algas o cadenas colgando; sale chorreando del agua | Brillo en el pecho, cian común en el mínimo del rango (HDR 1,6) | Capitán de Niebla: el Ahogado no lleva sombrero y es más bajo y macizo |
| [[Gaviota de Bruma]] | 1,8 m de envergadura | "M" o "V" en el cielo | La única que vuela; alas largas con puntas deshilachadas | Ojos blancos y estelas en las puntas de las alas | Bebedor de Luz: la Gaviota es horizontal y rápida, el Bebedor vertical y lento |
| [[El Tío]] | 1,6 m sentado (≈ 2,4 m de pie) | Figura sentada, cuadrada y estable | Cuernos y postura serena en su altar | Ojos de mineral brillante (`#E0603A`), velas a su alrededor | Ningún eco: es sólido, cálido y quieto |
| [[Medusa Madre]] | Campana de 8 m de diámetro; 14 m con tentáculos | Cúpula + líneas verticales | Tentáculos largos que cuelgan y se arrastran por el agua | Violeta `#C77DFF` dentro de la campana | — |
| [[Capitán de Niebla]] | 4 m | Triángulo: tricornio arriba, casaca abierta que se disuelve en niebla | Tricornio de tres puntas angulosas; sin piernas (flota) | Ojos verde espectral `#7DFFB2` | Guardafaro: el doble de alto, sombrero anguloso (no redondo), sin piernas, bordes deshilachados |
| [[Guardián Ahogado]] | 6 m | Columna alta, como un faro con capucha | Lleva un farol enorme y apagado | Blanco frío `#E3F1FF`; el farol gris `#5A6270` | — |

Sobre el Capitán de Niebla: el parecido con el guardafaro (sombrero y abrigo) es intencional, porque es un capitán consumido por la Bruma. Se distingue por **escala, sombrero anguloso, ausencia de piernas y bordes deshilachados**.

Sobre El Tío: es una figura de la cultura minera boliviana y se trata con respeto. Se presenta sereno e imponente, nunca como monstruo, caricatura ni criatura de la Bruma. Su ficha desarrollará los detalles.

### 3.4 Proporciones y lectura en grupo

- **Escala como pista:** de menor a mayor, Chispa Gris (0,6) < Trepador (0,7 de alto) < Guardafaro (1,8) < Bebedor de Luz (2,0) < Ahogado (2,3) < Capitán (4) < Guardián (6) < Medusa Madre (14). Ningún eco común tiene la altura y la verticalidad exacta de un guardafaro.
- **Movimiento como pista:** Chispa Gris corre a saltos en enjambre; Trepador repta y escala; Bebedor de Luz flota recto hacia la lámpara; Ahogado camina lento y pesado; Gaviota de Bruma planea en círculos y se lanza en picado. Las animaciones deben exagerar esa diferencia.
- **Núcleos a la altura de su rasgo:** el núcleo marca dónde mirar (el ojo del Chispa, la bolsa del Bebedor, el pecho del Ahogado). Nunca más de un punto de luz grande por eco común.
- **Exagerar rasgos:** en low-poly, cuernos, alas, garras y sombreros se hacen un 20–30 % más grandes de lo realista para que sobrevivan a la distancia y al LOD1.

### 3.5 Lectura con niebla

- A más de 30 m la niebla se come el cuerpo de los ecos: lo que queda es el **núcleo**. Por eso cada eco común tiene un único núcleo bien colocado, y los jefes uno propio de distinto color.
- Los guardafaros mantienen su color hasta 30 m; más allá se leen por la forma vertical y el sombrero, y la UI añade nombre y flecha ([[PROGRESS]] F1-07, F6-04).
- Con "Niebla espesa" el haz alcanza la mitad, pero los núcleos de los ecos deben seguir viéndose a 20 m (límite de niebla del shader, sección 1.10).
- Islas lejanas, naufragios y el Tunari se leen como siluetas planas en capas. No añadir detalle que la niebla vaya a borrar.

---

## 4. Elegir y adaptar assets

### 4.1 Criterios para los packs del Asset Store (F0-07)

Un pack entra si cumple **todo** esto:

1. **Estilo:** low-poly de sombreado plano y colores planos, idealmente con una textura de paleta compartida. Si recolorear el pack entero es cambiar una textura, es el ideal.
2. **Una sola familia:** todos los packs (islas, mar, barcos, ruinas, personaje) del mismo estilo y, si es posible, del mismo autor o familia de packs. Mejor un pack algo menos completo que dos estilos mezclados.
3. **URP:** compatible con Unity 6 y URP, o con materiales estándar que se conviertan sin problemas a `Simple Lit`/`Lit`.
4. **Polígonos dentro del presupuesto** de la sección 2 (la página del pack suele indicarlo).
5. **Personaje:** rig **Humanoid** (para reutilizar animaciones de Mecanim), abrigo y sombrero en zonas separadas de la paleta o en submallas (para las 4 variantes de color), y algún sombrero o pieza recortable que permita el ala ancha.
6. **Licencia:** EULA estándar del Asset Store o licencia libre (por ejemplo CC0). Cada asset importado se anota en [[credits|Créditos]].
7. **Biomas cubiertos:** playa tropical y arrecife (Zona 1), ruinas y barcos hundidos (Zona 2), roca volcánica y cristal (Zona 3), mar y botes.

Descartar: texturas realistas o PBR detalladas, estilos "hand-painted" con mucho detalle, packs con contorno toon (no encajan con el resto), packs con mucho amarillo saturado imposible de recolorear y personajes sin rig Humanoid.

Ejemplos del tipo de estilo buscado (como referencia, no como compra obligatoria): las familias de packs low-poly con textura de paleta como POLYGON de Synty, o los packs CC0 de Kenney para props sueltos. La elección final es del usuario.

Animaciones: si el pack no trae las necesarias, se pueden usar animaciones Humanoid gratuitas (por ejemplo de Mixamo) retargeteadas en Unity; se anotan en Créditos.

### 4.2 Adaptar modelos generados con IA

Los modelos de IA son para el faro, los ecos, los jefes y lo que los packs no cubran. Se adaptan, no se modelan de cero.

**Prompt base** (añadir la descripción del personaje de su ficha):

> low-poly stylized game asset, flat shading, solid flat colors, simple bold shapes, clear readable silhouette, no texture detail, no realistic materials, single mesh, A-pose (si es bípedo), centered, neutral lighting

Negativo, si el generador lo admite: realistic, PBR, photorealistic, high detail, noise, text, logo.

**Pasos de adaptación:**

1. **Escala y orientación:** 1 unidad = 1 m, Y arriba, pivote a los pies; altura según la tabla 3.3.
2. **Reducir polígonos** hasta el presupuesto con decimado (Blender u otra herramienta solo para reducir, unir y reparar; nada de modelado propio). Revisar que la silueta no cambie y que no queden agujeros ni normales invertidas.
3. **Sombreado plano:** normales por cara.
4. **Color:** quitar la textura horneada del generador. Para personajes y props, reasignar a la textura de paleta (proyección simple de UV a las celdas de la paleta) o cuantizar la textura a los colores de esta guía. Para **ecos y jefes de niebla**, la textura no importa: el color lo da `Eco_Niebla`; solo hace falta marcar el núcleo en el canal rojo del color de vértice.
5. **Rig:** bípedos con auto-rig (Humanoid) para reutilizar animaciones; criaturas no humanas con rig Generic y pocas articulaciones (ver huesos en la tabla 2.1).
6. **Prueba de silueta** (3.1) y **prueba de grises** (1.10) antes de aprobar la ficha.
7. **Originales generados:** siempre **fuera de `Assets/`**, en `ArtSource/Characters/<Nombre>/` en la raíz del repositorio (junto con el prompt usado en un `prompt.txt`). Así Unity no importa mallas densas que no se usan en el juego. Los `.glb`, `.fbx`, `.obj` y `.blend` ya van por Git LFS según `.gitattributes`. Las versiones adaptadas, materiales y prefabs visuales van en `Assets/_Game/Art/Characters/<Nombre>/` y `Assets/_Game/Prefabs/Characters/<Nombre>_Visual`. Lo que está en `Art/ThirdParty/` no se modifica nunca: se crean variantes.

---

## 5. Guía rápida por agente

- **personajes:** paleta 1.5 y 1.7, presupuesto 2.1, materiales 2.3, siluetas 3 completas, adaptación 4.2. Cada ficha cita esta guía y pasa las pruebas 3.1 y 1.10.
- **mundo:** paletas 1.1–1.3 y 1.6, niebla 1.11, presupuesto de islas, faro y agua en 2.1, límites de escena 2.2, LOD y paleta compartida en 2.3, lectura con niebla 3.5, criterios de packs 4.1.
- **ui:** paleta de interfaz 1.8, colores de jugadores 1.7, banda reservada 1.4 (amarillo solo para combustible y alertas del faro).
- **audio-vfx:** jerarquía de brillo 1.9, colores del faro 1.4, niebla y muerte de ecos 1.5, límite de partículas 2.2. Las bendiciones del Tío usan tonos tierra y cobre (`#C8643C`, `#8E3B2E`), nunca amarillo; el encendido del Primer Faro es el único momento en que el amarillo llena la escena.

---

← [[00 Inicio]] · [[GDD]] · [[PROGRESS]]
