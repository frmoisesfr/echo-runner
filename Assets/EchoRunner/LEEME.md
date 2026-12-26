# Echo Runner: guía rápida para el equipo

Abre `Scenes/EchoRunner.unity` y pulsa Play.

| Acción | Móvil | Teclado | Mando |
|---|---|---|---|
| Mover | Joystick izquierdo | WASD / flechas | Stick izquierdo |
| Sigilo | Inclinar poco el joystick | Mayús | Gatillo izquierdo |
| Eco corto / cargado | Tocar / mantener el botón ECO | Espacio | Botón sur |
| Señuelo | Botón verde | E o Q | Botón oeste |
| Pausa | Botón superior derecho | Esc o P | Start |

## Jerarquía de la escena
- **SISTEMAS**: un objeto por responsabilidad (GameManager, LevelManager, EchoWaveSystem, InputReader, AudioManager, VfxManager). Prefabs en `Prefabs/Systems`.
- **CÁMARA Y FX**: cámara adaptable, volumen de posproceso y director de efectos.
- **MUNDO**: jugador, nivel cargado (`Nivel_Actual`) y objetos temporales.
- **INTERFAZ**: cada pantalla es un prefab de `Prefabs/UI`. Están desactivadas salvo el menú: actívalas para editarlas.

## Qué tocar para cambiar cada cosa
| Quiero cambiar | Dónde |
|---|---|
| Alcance, ruido y coste de los pulsos; huella de los pasos | `Data/PulseConfig` |
| Velocidad y vida del jugador | `Data/PlayerConfig` |
| Curva de dificultad completa y ayuda tras varias derrotas | `Data/DifficultyProfile` |
| Oído, velocidad y tiempos de cada enemigo | `Data/Enemies` |
| Comportamiento de un enemigo | `Scripts/Runtime/Enemies/States` (un archivo por estado) |
| Aspecto de la onda | `Shaders/SG_EchoReveal` y los materiales `M_Echo_*` |
| Títulos, colores, pistas y objetivos de un nivel | `Data/Levels` |
| Laberinto de un nivel | Prefab en `Prefabs/Levels`: pinta los Tilemaps `Suelo` y `Muros` y mueve las piezas |
| Sonidos | `Data/AudioLibrary` |
| Posición de la interfaz en vertical u horizontal | Componente `AdaptiveRect`: menú contextual "Capturar como VERTICAL / HORIZONTAL" |

El menú **Echo Runner** permite regenerar niveles, validarlos y encender o apagar la luz del laberinto en el editor. Regenerar un nivel **sustituye** los cambios hechos a mano en su prefab.

## Sprites que reaccionan al eco
Cada canal es una capa: R = línea de neón, G = relleno, B = detalle, A = silueta. En el SpriteRenderer, el color tiñe y el **alfa es brillo propio**: 0 significa invisible hasta que lo toca una onda.

## Pruebas
`Window > General > Test Runner`. EditMode comprueba que los laberintos tienen solución y que la dificultad no baja. PlayMode juega los 12 niveles con un robot, sin enemigos ni púas. `InformeDeEquilibrio` se lanza a mano y mide el juego con enemigos.

## Pantalla y resolución
- **Vertical u horizontal:** cada elemento con `AdaptiveRect` guarda dos disposiciones. Colócalo y usa su menú contextual «Capturar como VERTICAL / HORIZONTAL».
- **Paneles:** `Contenido` tiene `Columna_A` y `Columna_B`: apiladas en vertical y lado a lado en horizontal.
- **Móvil tumbado:** `AdaptiveCanvas` pasa a una referencia más pequeña (`compact`) para que todo se vea grande. Diseña los paneles horizontales con un máximo de 700 de alto.
- **Nitidez:** el juego usa la resolución nativa. `ResolutionGovernor` solo baja la del laberinto si el dispositivo no mantiene la fluidez; la interfaz no pierde detalle.
