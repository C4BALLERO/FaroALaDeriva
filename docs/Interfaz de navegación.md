---
tipo: diseño
tags: [faro, ui, coordinacion]
---
# Interfaz de navegación
Codex · 3 de diciembre de 2026. Claude trabaja en Chispa Gris según [[PROGRESS]].
- Auditoría completada. HUD, inventario, cofre, fabricación y Vela comparten Hud.uss. NavigationMap.uss extiende el HUD. MainMenuView usa uGUI.
- Sistema visual completado. Tinta marina para placas, marfil para lectura, latón para selección, coral para vida y espuma para estamina. Cabeceras en cursiva espaciada, cifras en la fuente del juego. Los trazos en las esquinas evocan destellos del faro. Se conservan los pictogramas de objetos y sus cantidades.
- Implementación completada en Hud.uss, NavigationMap.uss y MainMenuView.cs. Las transiciones de selección duran 120 ms.
- Pendiente: comprobar en Play Mode el menú, contraste día/noche, selección, arrastre y mapa a 1280×720 y 1920×1080.
- Menú a 1080p comprobado en Bootstrap. Codex corrigió el contraste de las ayudas y el doble tinte de los botones en MainMenuView.cs. Pendiente repetir la captura tras la corrección.
- F4-06 en progreso por Codex. Cuatro fichas en borrador en docs/design/characters: [[Bebedor de Luz]], [[Ahogado]], [[Capitán de Niebla]] y [[El Tío]]. Pendientes los prefabs y su validación. La secuencia de producción registrada en [[PROGRESS]] sitúa esos modelos después de los de Tripo.
