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

## Estética: sala industrial
- **Explorador y criaturas:** modelos 3D hechos en Blender (`Arte3D/`, en la raíz del proyecto) y dibujados en hojas `*_Sheet` de `Art/Sprites/Characters`: 8 direcciones (filas) y 9 columnas, quieto y 8 pasos, en celdas de 224 px dentro de una textura de 2048 (alineadas abajo a la izquierda). El componente `DirectionalSprite` elige la imagen según hacia dónde mira el personaje.
- **Hojas de criaturas y objetos:** el canal rojo guarda contraluz, grietas y luces; el verde, el volumen. El shader del eco los colorea.
- **Paredes y suelo:** `T_Walls` y `T_Floor` salen de `Arte3D/tex.py` y `Arte3D/tiles3.py`. El canal azul guarda el óxido y la pintura; su color es `_DetailColor` en los materiales `M_Echo_*`.
- **Ojos de las criaturas:** cian en calma, ámbar cuando han oído algo y rojo en persecución. Se editan en `EnemyVisual`.
- **Onda del explorador:** objeto `Onda_Sonora` del prefab `Player` (`PulseWaveform`). Los anillos que siguen al frente están en `Shaders/Include/EchoWave.hlsl`.
- **Escena del menú:** objeto `Escena` de `Pantalla_Menu`. Capas: sala, criatura, niebla, ondas y explorador. `MenuScene` las anima y `SonarGraphic` dibuja las ondas con la misma perspectiva de la sala. En vertical, la escena se ajusta sola al alto libre.

## Pruebas
`Window > General > Test Runner`. EditMode comprueba que los laberintos tienen solución y que la dificultad no baja. PlayMode juega los 12 niveles con un robot, sin enemigos ni púas. `InformeDeEquilibrio` se lanza a mano y mide el juego con enemigos.

## Pantalla y resolución
- **Vertical u horizontal:** cada elemento con `AdaptiveRect` guarda dos disposiciones. Colócalo y usa su menú contextual «Capturar como VERTICAL / HORIZONTAL».
- **Paneles:** `Contenido` tiene `Columna_A` y `Columna_B`: apiladas en vertical y lado a lado en horizontal.
- **Móvil tumbado:** `AdaptiveCanvas` pasa a una referencia más pequeña (`compact`) para que todo se vea grande. Diseña los paneles horizontales con un máximo de 700 de alto.
- **Nitidez:** el juego usa la resolución nativa. `ResolutionGovernor` solo baja la del laberinto si el dispositivo no mantiene la fluidez; la interfaz no pierde detalle.

## Clasificación
Usa Unity Leaderboards, acceso anónimo y Cloud Code, en el proyecto de Unity Cloud vinculado (entorno `production`).

- **Puntos por partida (máximo teórico 10.000):** memoria hasta 4.000 (menos pulsos), sigilo hasta 3.500 (se divide entre 1 + detecciones) y tiempo hasta 2.500. La tabla global suma la mejor partida de la semana en cada nivel.
- **Ligas:** por nivel, plata desde 5.500 y oro desde 7.500; en la global, plata desde 45.000 y oro desde 80.000.
- **Temporada:** se reinicia los lunes a las 00:00 UTC y guarda un archivo de la anterior.
- **Servidor (`Online/EchoRanking/Cloud`):** el juego envía pulsos, detecciones y tiempo, nunca puntos. `Ranking.cs` valida, calcula y escribe. `EchoRankingAcceso.ac` impide que un jugador escriba en las tablas por su cuenta. El servidor no puede comprobar cuántos pulsos se usaron de verdad: descarta partidas imposibles, no todas las falsas.
- **Cliente:** `Scripts/Runtime/Online/RankingService.cs`. Sin conexión, el juego sigue igual y la partida no puntúa.

Al cambiar un laberinto, su par o la velocidad del jugador, actualiza `RankingRules.cs`: la prueba `ElServidorConoceLosNivelesActuales` avisa si no coincide. Los cambios en `Online` solo llegan a los jugadores tras desplegarlos desde *Services > Deployment*. Para volver a desplegar una tabla (`Online/Tablas/*.lb`), pon antes en `Start` el próximo lunes, porque el servicio no admite fechas pasadas.

El editor y las compilaciones abiertas en `http://localhost` usan el entorno `pruebas`, con sus propias tablas: jugar ahí no toca las reales. Despliega primero en `pruebas` y después en `production`; el entorno activo se elige en *Project Settings > Services > Environments*. Para compilar la versión pública, deja activo `production`.

### Rival, retos y salón de la fama
- **Rival:** al terminar un nivel, `ResultScreen` enseña cuántos puntos faltan para superar a quien va justo por delante. Si hay un reto aceptado, se muestra el reto.
- **Retos:** el botón *Retar* comparte `?reto=nivel-puntos-apodo` (`ChallengeService.cs`, `Pantalla_Reto`). El enlace es solo un objetivo y cualquiera puede editarlo: nunca da puntos.
- **Récords:** tablas `record_XX` y `record_global`, sin reinicio. El servidor solo escribe en ellas cuando una marca mejora.
- **Campeones:** el primero de cada semana cerrada, leído del archivo de cada tabla. La temporada 1 empieza el 28-12-2026; lo jugado antes no da corona (`RankingService.SeasonOne`).
