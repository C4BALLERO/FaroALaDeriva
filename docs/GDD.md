---
tipo: gdd
version: 2026-10-29
tags: [faro, diseño]
---

# Faro a la Deriva — Game Design Document

29 de octubre de 2026

## Resumen

**Faro a la Deriva** es un juego cooperativo de supervivencia en 3D para 2 a 4 jugadores. Los jugadores mantienen encendido un faro flotante en un mar cubierto de niebla: exploran y recolectan de día, y defienden la luz de noche. Entrega: 10 de diciembre de 2026.

**Pitch en una línea:** "Si la luz se apaga, la niebla se lo lleva todo."

| Campo | Definición |
| --- | --- |
| Género | Supervivencia cooperativa + defensa nocturna |
| Jugadores | 2–4 en línea (también se puede jugar solo) |
| Cámara | Tercera persona |
| Motor | Unity 6 (LTS) + Photon Fusion 2 |
| Plataforma | PC (Windows) |
| Duración de una campaña | 6–7 horas para llegar al final, más modo infinito |
| Inspiraciones | Raft (base flotante), Don't Starve Together (ciclo día/noche y presión), Valheim (exploración co-op), Orcs Must Die (defensa con trampas) |

### Pilares de diseño

1. **La luz es vida.** Casi todo gira alrededor del combustible y el alcance del faro. Es el recurso y la condición de derrota a la vez.
2. **Juntos o a oscuras.** Las tareas se reparten: uno navega, otro recolecta, otro repara. Ningún jugador puede hacerlo todo solo a buen ritmo.
3. **Cada noche cuenta una historia.** Las noches son cortas e intensas, con un desafío distinto cada vez y un jefe cada cierto tiempo.

### Qué lo hace distinto (no es una copia)

- La base no se construye libremente como en Raft: el faro **crece hacia arriba por pisos**, y cada piso desbloquea una función nueva.
- La luz del faro es un **arma y una herramienta**: el haz giratorio daña a los enemigos de niebla y revela islas.
- La niebla es un **personaje**: avanza, se retira y tiene "humores" que cambian las reglas de cada noche.

## Historia y mundo

El mundo se llama **el Mar Gris**. Hace generaciones, una niebla viva llamada **la Bruma** cubrió el océano y se tragó las costas. Solo sobreviven fragmentos de tierra: islas sueltas, restos de ciudades y barcos atrapados.

Los jugadores son **guardafaros**: los últimos cuidadores de un faro que se soltó de su roca y ahora flota a la deriva. Según una vieja leyenda, en la cima del Cerro Tunari —la única montaña que la Bruma nunca logró cubrir— existe **el Primer Faro**. Si se enciende, puede disipar la Bruma para siempre.

**Objetivo de la campaña:** sobrevivir, hacer crecer el faro y navegar a través de 3 zonas cada vez más peligrosas hasta llegar al Primer Faro y encenderlo.

### Tono

Melancólico pero esperanzado: atardeceres cálidos contra noches frías y azules. Los textos son breves y se encuentran en el mundo (cartas, bitácoras de otros guardafaros, grabados en piedra). No hay cinemáticas largas.

### Personajes

- **Los guardafaros (jugadores):** un solo modelo de personaje con 4 variantes de color (abrigo y sombrero), todos con la misma jugabilidad.
- **Vela:** un espíritu-luciérnaga que vive en la lámpara del faro. Funciona como tutorial y narrador; habla al llegar a cada zona nueva.
- **La Bruma:** antagonista sin rostro. Sus criaturas son "ecos": formas hechas de niebla que odian la luz.
- **El Guardián Ahogado:** jefe final, el antiguo cuidador del Primer Faro, consumido por la Bruma.
- **El Tío:** espíritu con cuernos que vive en las minas de las ruinas de la Zona 2. Es neutral: si los jugadores le dejan una ofrenda de recursos, les da una bendición temporal (más daño, más estamina o menos consumo de aceite durante una noche). Si lo ignoran, no pasa nada; si le roban, la noche siguiente es más dura.

## Ciclo de juego

El juego avanza en ciclos de unos 15 minutos: un día para preparar y una noche para defender. Una sesión de 1 hora equivale a 4 noches.

```
 1. Amanecer (1 min)          →   2. Día (8 min)
    Recompensas de la noche          Salir en bote a las islas
    construir pisos, mejorar         recolectar, explorar, bitácoras
          ↑ sobreviven                        ↓
 4. Noche (5 min)             ←   3. Atardecer (1 min)
    Defender la luz                  Volver al faro, cargar aceite
    un jefe cada 5 noches            colocar trampas, reparar
          ↓ derrota
    Si la luz se apaga o el faro cae → se repite la noche desde el amanecer
```

La noche es la única fase con riesgo de perder; todo el día se usa para prepararla.

### Tres niveles de loop

- **Minuto a minuto:** recolectar, craftear, pelear.
- **Cada ciclo (15 min):** preparar de día, sobrevivir de noche, mejorar el faro al amanecer.
- **Cada zona (unas 2 horas):** 5 noches, un piso nuevo, un jefe y avanzar a la siguiente zona.

## Mecánicas

El juego tiene 6 sistemas. Todos se conectan con un solo recurso central: el **Aceite de Luz**, que alimenta el faro.

### 1. Jugador

- Movimiento en tercera persona: caminar, correr, saltar, nadar (consume estamina) y trepar escaleras.
- **Vida** (100) y **Estamina** (100). No hay hambre ni sed, para no saturar con barras.
- **Inventario** de 16 espacios + barra rápida de 6. Los recursos se apilan hasta 50.
- **Muerte:** el jugador cae como "Alma" y reaparece en el faro tras 15 segundos. Si todos mueren de noche, la noche se pierde (ver "El Faro").

### 2. Recolección

| Recurso | Dónde se consigue | Para qué sirve |
| --- | --- | --- |
| Madera | Árboles, restos flotantes | Construcción básica, botes |
| Piedra | Rocas de islas | Pisos del faro, trampas |
| Metal | Naufragios, ruinas | Herramientas, armas, engranajes |
| Fibra | Plantas, algas | Cuerdas, vendas |
| Aceite de Luz | Medusas luminosas, cristales, enemigos derrotados | Combustible del faro, munición de linterna |
| Cristal | Islas de la Zona 3 | Herramientas y armas de nivel alto |
| Perlas de Bruma | Jefes, cofres raros | Mejoras de alto nivel |

Herramientas: hacha, pico y red. Cada una tiene 3 niveles (madera, metal, cristal). El nivel define qué recursos se pueden sacar.

### 3. Crafteo

- Se craftea en **mesas** que están en los pisos del faro (no en cualquier lugar). Eso obliga a volver a la base.
- Unas 25 recetas en total, desbloqueadas por zona y por piso del faro.
- Categorías: herramientas, armas, consumibles (vendas, bombas de luz), trampas y piezas del faro.

### 4. El Faro (sistema central)

- **Combustible:** el faro gasta Aceite de Luz cada noche. Si llega a 0, la luz se apaga y la Bruma inunda el faro: los jugadores reciben daño continuo hasta reencenderlo.
- **Integridad:** los enemigos atacan la estructura. Si llega a 0, se pierde la noche y se retrocede al último guardado del amanecer.
- **Haz de luz:** gira solo. Daña a los ecos que toca. Se puede mejorar (alcance, velocidad, daño) y, desde el piso 4, un jugador puede controlarlo manualmente.
- **Pisos:** el faro crece hacia arriba. Cada piso cuesta recursos y desbloquea una función:

| Piso | Función que desbloquea |
| --- | --- |
| 1. Base | Mesa de trabajo, cofre compartido, cama (punto de reaparición) |
| 2. Taller | Herramientas y armas de metal, trampas |
| 3. Timón | Navegación entre islas y zonas con mapa |
| 4. Sala del haz | Control manual del haz, mejoras de la lámpara y acceso a la zona final |

### 5. Combate y defensa

- **Armas cuerpo a cuerpo:** remo-garrote, arpón, espada de faro.
- **Armas de luz:** linterna (cono que aturde), bengalas (área), ballesta de cristal (a distancia). Gastan Aceite de Luz.
- **Trampas** que se colocan en plataformas alrededor del faro: púas, redes, espejos que rebotan el haz, campanas que atraen enemigos.
- Los ecos son débiles a la luz: dentro del haz reciben el doble de daño.

### 6. Navegación y exploración

- El faro se mueve lento siguiendo una corriente. Desde el piso 3, los jugadores eligen hacia qué isla dirigirse.
- **Botes de remos** (1–2 jugadores) para ir a islas cercanas durante el día.
- Las islas se generan de forma procedural a partir de piezas armadas a mano (layouts + puntos de recursos + cofres + eventos).
- **Bitácoras** escondidas: 15 en total, cuentan la historia y dan recetas.

## Contenido

La campaña dura **15 noches** repartidas en 3 zonas, unas 6–7 horas para un grupo nuevo. Después se abre el **Modo Vigilia** (noches infinitas con dificultad creciente), que completa el día de juego sin crear contenido nuevo.

### Zonas

| Zona | Noches | Biomas de isla | Recurso nuevo | Jefe |
| --- | --- | --- | --- | --- |
| 1. Aguas Tranquilas | 1–5 | Playa tropical, arrecife | Madera, piedra, fibra | La Medusa Madre (noche 5) |
| 2. Archipiélago Hundido | 6–10 | Ruinas de ciudad, cementerio de barcos | Metal | El Capitán de Niebla (noche 10) |
| 3. El Ojo de la Bruma | 11–15 | Islas volcánicas y de cristal | Cristal, Perlas de Bruma | El Guardián Ahogado (noche 15) |

Cada zona tiene **2 islas especiales** fijas (con historia y una receta clave) más islas procedurales armadas con las mismas piezas.

**El Tunari:** desde la Zona 1 se ve a lo lejos la silueta del Cerro Tunari sobresaliendo de la niebla, y se acerca con cada zona. La Zona 3 termina a sus pies: la batalla final y el encendido del Primer Faro ocurren en su cima.

**La mina del Tío:** una de las 2 islas especiales de la Zona 2 es una mina en ruinas con el altar del Tío (ofrendas y bendiciones).

### Enemigos (ecos)

| Enemigo | Zona | Comportamiento |
| --- | --- | --- |
| Chispa Gris | 1+ | Pequeño, rápido, ataca en grupos al jugador |
| Trepador | 1+ | Escala el faro y daña la estructura |
| Bebedor de Luz | 2+ | Va directo a la lámpara y roba combustible |
| Ahogado | 2+ | Sale del agua, lento y resistente |
| Gaviota de Bruma | 3 | Voladora, ataca a quien esté en lo alto del faro |

### Humores de la noche

Cada noche se sortea uno de 3 modificadores. Vela lo anuncia al atardecer:

- **Marea alta:** más Ahogados.
- **Niebla espesa:** el haz alcanza la mitad.
- **Calma:** noche tranquila con un cofre de recompensa.

### Progresión de un día de juego

| Horas | Qué pasa |
| --- | --- |
| 0–0,5 | Tutorial con Vela, primera isla, primera noche fácil |
| 0,5–2,5 | Zona 1: pisos 1–2, herramientas de metal, primer jefe |
| 2,5–4,5 | Zona 2: navegación con timón, trampas, Capitán de Niebla |
| 4,5–7 | Zona 3: cristal, haz manual, jefe final y final de la historia |
| 7+ | Modo Vigilia: noches infinitas y récord de supervivencia |

### Rejugabilidad

- Islas procedurales y humores aleatorios: ninguna partida es igual.
- Partidas guardadas por grupo (el anfitrión guarda y los demás se unen).
- Logros y cosméticos solo si sobra tiempo.

## Multijugador con Photon Fusion 2

Decisión: **Fusion 2 en modo Host**. Un jugador crea la partida y su PC tiene la autoridad sobre el mundo (enemigos, faro, recursos); los demás se conectan por código de sala. No hace falta servidor dedicado.

**Por qué Host y no Shared:** el juego tiene muchos enemigos controlados por IA y un estado compartido (el faro) que todos modifican. Con una sola autoridad se evitan conflictos y trampas.

### Qué se sincroniza

| Elemento | Autoridad | Cómo |
| --- | --- | --- |
| Movimiento del jugador | Host (input del cliente) | NetworkCharacterController / predicción de Fusion |
| Vida, estamina, inventario | Host | [Networked] properties |
| Faro: combustible, integridad, pisos | Host | Un NetworkObject "LighthouseState" |
| Enemigos e IA | Host | Spawn por el host, NetworkTransform |
| Recursos recolectables | Host | Estado activo/agotado sincronizado |
| Islas procedurales | Host | Se sincroniza solo la semilla (seed); cada cliente genera igual |
| Ciclo día/noche | Host | Tick de red compartido |
| Efectos visuales y sonido | Cada cliente | Local, disparados por RPC o eventos |

### Flujo de conexión

1. Menú principal: **Crear partida** o **Unirse con código**.
2. Sala de espera (lobby): elegir personaje y color, el anfitrión inicia.
3. Si alguien se desconecta, su personaje desaparece y puede volver a entrar a la misma partida.
4. El anfitrión guarda al amanecer; si el anfitrión sale, la sesión termina (limitación aceptada para la entrega).

### Reglas de desarrollo

- Nada de lógica de juego en `Update()`: usar `FixedUpdateNetwork()`.
- Probar siempre con 2 instancias (Multiplayer Play Mode de Unity o ParrelSync) desde la semana 1.
- Verificar el límite de jugadores simultáneos (CCU) del plan gratuito de Photon antes de la presentación.

## UI/UX, arte y audio

### Interfaz

- **HUD:** vida y estamina (abajo izquierda), barra rápida (abajo centro), y arriba al centro un indicador del faro con combustible, integridad y reloj día/noche.
- **Pantallas:** menú principal, crear/unirse, lobby, inventario + crafteo (en una sola ventana), mapa de navegación, pausa, ajustes (audio, gráficos, controles) y pantalla de derrota/victoria.
- **Avisos en pantalla:** "La noche llega en 30 s", "Combustible bajo", "Un Trepador sube por el lado norte".
- **Indicadores de compañeros:** nombre y flecha en el borde de la pantalla cuando están lejos.
- Estilo: paneles de madera y latón, tipografía clara, íconos grandes. Teclado y ratón; mando solo si sobra tiempo.

### Arte

- **Estilo low-poly estilizado** con colores planos y buena iluminación.
- Paleta: día en tonos cálidos (naranja, turquesa); noche en azules y grises, con el haz amarillo como único color fuerte.
- La niebla es el efecto visual más importante: volumétrica o con partículas + fog de Unity.
- Assets: packs low-poly del Asset Store (islas, barcos, personajes) + modelos generados con IA para el faro, los ecos y los jefes si hace falta. Sin modelado 3D propio.

### Audio

- Música dinámica: tema tranquilo de día, tensión creciente al anochecer, tema de combate y tema por jefe.
- Sonidos clave: campana del faro al llegar la noche, susurros de la Bruma cuando se acerca, chasquido del haz al tocar enemigos.
- Chat de voz: opcional (se puede usar Discord); si sobra tiempo, Photon Voice.

## Alcance, riesgos y cronograma

Hay 6 semanas y **una sola persona** hasta el 10 de diciembre. La regla: **primero un juego completo pequeño, después más contenido.** Al 18 de noviembre debe existir la Zona 1 jugable de principio a fin en multijugador. La IA escribe la mayor parte del código; el arte sale del Asset Store.

### Alcance por prioridad

| Prioridad | Incluye |
| --- | --- |
| Imprescindible (MVP) | Multijugador 2–4, faro con combustible e integridad, día/noche, recolección, crafteo, 4 enemigos, zonas 1–2 con sus jefes, guardado, menús |
| Importante | Zona 3, Gaviota de Bruma, jefe final, humores de la noche, Modo Vigilia, bitácoras |
| Si sobra tiempo | Logros, cosméticos, Photon Voice, soporte de mando, más islas especiales |

### Riesgos

| Riesgo | Plan |
| --- | --- |
| Demasiado trabajo para una persona | Cortar la fila "Si sobra tiempo" sin dudar; nada de modelado 3D propio; reutilizar el mismo esqueleto de IA para todos los enemigos |
| Errores de sincronización en red | Probar con 2 instancias desde el día 1; nada se da por terminado sin probarlo en red |
| No llegar a un día de juego | Las horas salen de sistemas (procedural, humores, Vigilia), no de contenido hecho a mano; ajustar la duración de las noches |
| Arte que no se ve unificado | Un solo pack o estilo low-poly y una sola paleta desde la semana 1 |
| El agente de IA pierde el hilo | Checklist en `docs/PROGRESS.md` + reglas en `CLAUDE.md` + agentes por área |
| Rendimiento por la niebla y los enemigos | Límite de 40 enemigos activos; niebla por partículas si la volumétrica pesa |

### Hitos

| Fecha | Hito |
| --- | --- |
| 4 nov | Prototipo en red: 2 jugadores se mueven alrededor de un faro |
| 11 nov | Recolección, inventario, crafteo y ciclo día/noche |
| 18 nov | Zona 1 completa y jugable en multijugador |
| 25 nov | Timón, islas procedurales y Zona 2 |
| 2 dic | Zona 3, jefe final y Modo Vigilia; se congela el contenido |
| 10 dic | Pulido, pruebas y entrega |

### Preguntas abiertas

- ¿La presentación pide una build de PC o también otra plataforma?
- ¿Con quién se probará el multijugador antes de la entrega?

← [[00 Inicio]] · [[PROGRESS]]
