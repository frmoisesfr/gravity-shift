# Gravity Shift · guía para el equipo

Abre `Scenes/GravityShift.unity` y pulsa Play. Todo el juego está en la carpeta `Assets/GravityShift`.

## Controles

| Acción | Táctil | Teclado | Mando |
|---|---|---|---|
| Moverse | Deslizar en la mitad izquierda | A D, flechas | Palanca o cruceta |
| Cambiar la gravedad | Tocar en la mitad derecha | Espacio | Botón inferior |
| Reiniciar, mapa, pausa | Botones superiores | R, M, Esc | Ver `Settings/Controles.inputactions` |

En **Ajustes → Botones en pantalla** se vuelve a las flechas y al botón «Gravedad». La sensibilidad del gesto está en
`MovePad` (`Prefabs/UI/Partida`, objeto `Gestos/Zona de movimiento`): zona muerta, recorrido y velocidad mínima.

## Jerarquía de la escena

- **SISTEMA**: `GameApp` (pantallas y modos), `LevelSession` (partida en curso), `GameInput`, sonido y efectos.
- **CÁMARA**: seguimiento, encuadre vertical y horizontal.
- **MUNDO**: robot, fondo con parallax, portada y el hueco donde se carga el nivel.
- **INTERFAZ**: una instancia de prefab por pantalla.

## Dónde se cambia cada cosa

| Quiero cambiar… | Está en… |
|---|---|
| Velocidad, gravedad, energía, estrellas por mundo, cristales del reto | `Settings/AjustesDeJuego` |
| Trajes, gorros, ojos, estelas y sus precios | `Settings/Vestuario` |
| Modelo 3D del robot y sus gorros | `Art/Models/Robot.fbx` (editable en Blender) y `Materials/Robot` |
| Animación del robot | `Prefabs/Player/Robot de portada`: `RobotBody` (pasos, saltos y gestos), `Scarf` (bufanda) y `RobotView` (cara, luces y aspecto) |
| Velo que atenúa el fondo de la portada | `Prefabs/UI/Portada`, objeto `Velo` (color y una curva de opacidad por orientación) |
| Colores, terreno, fondos, adornos y música de un mundo | `Settings/Mundos/*` |
| Orden de mundos y niveles | `Settings/Catalogo` |
| Piezas que usan los niveles | `Prefabs/Level` y `Settings/KitDePiezas` |
| Un nivel concreto | `Prefabs/Levels/Mundo N/Nivel N-M` |
| Pantallas, botones y textos | `Prefabs/UI` |
| Partículas | `Prefabs/Vfx` |
| Bloom, aberración y lente | `Settings/Posproceso` |

Cada elemento con dos colocaciones (vertical y horizontal) lleva el componente `AdaptiveRect`.

## Conectar la habilidad de gravedad

El prefab `Player/Robot` lleva el componente `GravityController`. Su método público `FlipGravity()` no tiene
parámetros: arrástralo al evento `On Click` de un botón o a una acción de entrada. En la escena ya está conectado al
gesto de tocar (`INTERFAZ/…/Partida/Gestos/Zona de gravedad`, evento `On Tap`), al botón «Gravedad»
(`…/Partida/Mando de gravedad`) y a la acción «Gravedad» de los controles.

`GravityController` también avisa con los eventos `Flipped`, `EnergyChanged` y `Denied`.

## Vestuario

`Settings/Vestuario` es una lista por categoría. Para añadir un artículo, duplica un elemento, cambia el `id` (único
entre todas las categorías, y no se toca después: es lo que se guarda) y elige colores o dibujo. Con `price` mayor
que 0 se compra con cristales; con `price` 0 se abre al reunir `stars` estrellas. Los trajes tienen dos mejoras
(`upgradePrices`): piezas doradas y aura. El mismo robot sale en el juego (`RobotView`) y en las tarjetas: `RobotStudio` (`MUNDO/Estudio de retratos`) lo fotografía con cada aspecto.

## Editar niveles

**A mano.** Abre un prefab de nivel, mueve piezas y cambia sus tamaños en el inspector. Trabaja en cuadrícula de 1
unidad. Después ejecuta el menú **Gravity Shift → Comprobar que todos los niveles tienen solución**.

**Por texto.** `Levels/campaign.txt` describe los 24 niveles. El menú **Gravity Shift → Regenerar prefabs de nivel
desde el texto…** los vuelve a crear y *sobrescribe* los cambios hechos a mano en esos prefabs.

```
@ Nombre del nivel
hint Consejo que aparece al empezar
time 2.4                         contrarreloj: cuanto menor, más difícil
slack 1                          cambios de sobra respecto a la solución mínima
8|......v.....*......            fila 8: junto al techo
2|S..*......^......E.            fila 2: junto al suelo
z|....iiii...hhh..lll..kkk       zonas: i inversa, h alta, l baja, k bloqueada
l|..L.....M..                    láseres (M va a contratiempo)
```

| Símbolo | Pieza | Símbolo | Pieza |
|---|---|---|---|
| `S` | inicio | `*` | cristal |
| `E` / `X` | salida en suelo / techo | `+` | celda: devuelve un cambio |
| `#` | terreno | `O` | orbe de vórtice (opcional) |
| `^` / `v` | bloque con pinchos en suelo / techo | `=` | plataforma móvil |
| `w` / `m` | pinchos sueltos en suelo / techo | `-` o `|` | recorrido de la plataforma |

Un nivel admite como máximo 10 cristales y celdas en total.

## Progresión

- Tres estrellas por nivel: terminar, no pasar del número mínimo de cambios y llegar antes del tiempo meta.
- Las estrellas abren mundos y algunos artículos del vestuario; los cristales recogidos compran el resto y las mejoras.
- Los cristales solo se consiguen jugando: no hay compras con dinero.
- **Sin fin**: niveles generados cada vez más difíciles, con tres vidas.
- **Reto diario**: un nivel contrarreloj, igual para todos ese día.

- **Ranking mundial**: récords de los 24 niveles y del reto diario, que cambia a medianoche en hora universal.

Los niveles generados se comprueban con el analizador (`Scripts/Core/LevelSolver.cs`) antes de mostrarse.

## Ranking mundial

Usa los servicios de Unity (proyecto «Gravity Shift» de la organización frMoisesfr): sesión anónima, tablas
(Leaderboards) y un módulo de Cloud Code que revisa cada marca antes de guardarla.

| Pieza | Dónde |
|---|---|
| Pantallas | `Prefabs/UI/Ranking`, `Apodo`, `Aviso`, `Fila del ranking` y la franja `Puesto` de `Resultado` |
| Objeto de la escena | `SISTEMA/Ranking mundial`: `Ranking` (lógica) y `UnityRankingService` (conexión) |
| Reglas y límites de tiempo | `Scripts/Core/RunRules.cs` y `CampaignLimits.cs`, compartidos con el servidor |
| Apodos permitidos | `Scripts/Core/Nickname.cs` |
| Tablas, permisos y módulo | `Online/Tablas`, `Online/Permisos.ac`, `Online/RankingMundial` |

- La primera vez que se juega se pide el apodo. Desde entonces cada récord se envía solo; sin conexión queda
  guardado y se envía en la siguiente visita. **Ranking** se abre en el último nivel con marca propia.
- **Dos entornos.** El juego publicado usa `production`. El editor usa `pruebas`, y la web también si se añade
  `?ranking=pruebas` a la dirección.
- **Publicar cambios de servidor.** **Window → Deployment**, elige el entorno y pulsa *Deploy*. Hazlo en los dos.
- **Si cambias un nivel**, ejecuta **Gravity Shift → Actualizar límites del ranking** y vuelve a publicar
  `RankingMundial`. Una prueba avisa si los límites no coinciden.
- **Si cambias el generador de niveles** (`LevelGenerator`), publica también el módulo: el servidor genera el mismo reto.
- **Qué se rechaza.** Tiempos más rápidos que recorrer el nivel a la velocidad máxima, retos de otro día y cualquier
  escritura que no pase por el módulo. Una marca falsa pero creíble todavía puede colarse: bórrala desde
  Leaderboards en Unity Cloud.
- **Sin conexión** se puede jugar igual; las marcas se envían la próxima vez.

## Pruebas

**Window → General → Test Runner**

- EditMode: todos los niveles y los generados tienen solución, y las reglas del ranking.
- PlayMode: un piloto automático completa los 24 niveles, 8 niveles sin fin y el reto diario con la física real. Otras
  pruebas usan los gestos con dedos simulados, compran en el vestuario y recorren el ranking con un servicio simulado. Tardan unos tres minutos y no tocan el progreso guardado.

## Publicar

- **Web**: plataforma Web, plantilla `GravityShift` (ya elegida). Incluye favicon, iconos y pantalla de carga.
- **Android / iOS**: orientación libre. Revisa el identificador `com.frmoisesfr.gravityshift` en Player Settings antes de publicar.

## Licencias

La tipografía Fredoka usa la licencia abierta OFL (`Fonts/LICENCIA-Fredoka-OFL.txt`). Los dibujos, la música y los
sonidos son originales de este proyecto.
