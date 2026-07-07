# TakeHomeAssignment — TrainBeyond

Prueba técnica para **TrainBeyond**: un minijuego 3D en Unity donde el jugador explora un pequeño entorno en primera persona, se acerca a un BOP (Blowout Preventer) y debe apretar sus 8 tuercas en el orden correcto.

## Requisitos

- Unity **2022.3.62f3** (ver `ProjectSettings/ProjectVersion.txt`)
- Render pipeline **HDRP** 14.0.12
- Sin dependencias externas de build/test — es un proyecto Unity abierto directamente en el Editor

## Cómo abrir y jugar

1. Abrir el proyecto con Unity Hub (versión `2022.3.62f3`).
2. Abrir la escena `Assets/Scenes/Main.unity`.
3. Si la escena está vacía, generar el layout desde el menú **Tools > BOP Minigame > Build Scene** (`Assets/Editor/BOPSceneBuilder.cs`), que arma el entorno, el jugador, el BOP y la UI a partir de los modelos importados.
4. Entrar en Play mode.

### Controles

| Acción | Tecla |
|---|---|
| Moverse | WASD |
| Mirar | Mouse |
| Interactuar con la estación de tuercas | `E` |
| Seleccionar una tuerca | Click izquierdo |
| Salir del modo de apriete | `ESC` |
| Reiniciar minijuego (debug) | `R` |

## Flujo de juego

1. **Exploración**: el jugador camina en primera persona ([`FirstPersonController`](Assets/Scripts/Player/FirstPersonController.cs)) desde el spawn hasta la estación del BOP, guiado por una flecha en el piso.
2. **Interacción**: al entrar en el trigger de la estación ([`BoltStationTrigger`](Assets/Scripts/Gameplay/BoltStationTrigger.cs)) aparece el prompt "Presiona [E]"; al presionar `E` se cambia a una cámara fija sobre el BOP y se muestra el selector de modo.
3. **Selección de modo**:
   - **Práctica**: muestra el número de orden sobre cada tuerca y un indicador de "siguiente tuerca".
   - **Normal**: sin ayudas visuales; 3 errores consecutivos reinician el minijuego.
4. **Apriete de tuercas**: cada tuerca es un [`NutSocket`](Assets/Scripts/Gameplay/NutSocket.cs) con una posición fija (1-8) en la secuencia correcta. [`BoltTighteningManager`](Assets/Scripts/Gameplay/BoltTighteningManager.cs) valida el orden, anima la tuerca correcta y marca en rojo la incorrecta.
5. **Victoria**: al completar las 8 tuercas en orden se muestra el mensaje de completado.

Todo el flujo de alto nivel (cámaras, UI, transiciones entre exploración/selección/juego) lo coordina [`GameFlowManager`](Assets/Scripts/Gameplay/GameFlowManager.cs).

> **Nota**: el orden de apriete usado en `BOPSceneBuilder` (`orderByPosition`) es un patrón placeholder tipo estrella (1,5,3,7,2,6,4,8), ya que no se contó con la imagen de referencia real del orden correcto. Ajustar el campo `order` de cada `Socket_N` (o el array `orderByPosition`) si se dispone de la secuencia real.

## Estructura relevante

```
Assets/
├── Scenes/Main.unity              # Escena principal
├── Scripts/
│   ├── Player/FirstPersonController.cs
│   └── Gameplay/
│       ├── GameFlowManager.cs         # Orquestación de estados/cámaras/UI
│       ├── BoltTighteningManager.cs   # Lógica y validación del minijuego
│       ├── NutSocket.cs               # Tuerca individual (orden, animación, error)
│       ├── BoltStationTrigger.cs      # Zona de interacción junto al BOP
│       └── Bobber.cs                  # Animación de flotación de la flecha guía
├── Editor/BOPSceneBuilder.cs      # Genera la escena completa desde los assets de arte
└── Models/                        # Assets 3D importados (BOP, tornillos/tuercas, ladder, etc.)
```
