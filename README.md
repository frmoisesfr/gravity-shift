# Gravity Shift

Un pequeño robot invierte la gravedad para caminar por el techo, esquivar obstáculos y recoger cristales de energía.
Juego 2D hecho con Unity 6000.7.0f1 (URP) para web y móvil. Desarrollado por frMoisesfr.

- 24 niveles en seis mundos, modo sin fin con niveles procedurales y reto diario.
- Ranking mundial por nivel y del reto diario: solo hace falta un apodo.
- Vestuario con trajes, gorros, ojos, estelas y mejoras que se consiguen jugando.
- En el móvil: desliza a la izquierda para moverte y toca a la derecha para cambiar la gravedad.
- Se adapta a móvil vertical y horizontal, tableta y escritorio.

## Jugar

**[Juega en el navegador](https://frmoisesfr.github.io/gravity-shift/)**

La página se actualiza sola al subir a `main` una compilación nueva en `Builds/WebGL`.

Para probarla en tu ordenador hace falta un servidor web, no se abre con doble clic:

```bash
python3 -m http.server 8000 --directory Builds/WebGL
```

Después abre <http://localhost:8000>.

## Abrir el proyecto

Ábrelo con Unity 6000.7.0f1, carga `Assets/GravityShift/Scenes/GravityShift.unity` y pulsa Play.
La guía para el equipo está en [`Assets/GravityShift/LEEME.md`](Assets/GravityShift/LEEME.md).
