# Arte 3D de Echo Runner

Los modelos se construyen por código en Blender 5.3 y se guardan como imágenes. Ejemplos, desde esta carpeta:

```
PYTHONPATH=$PWD blender -b --factory-startup --python-use-system-env -P hero.py -- prueba.png
PYTHONPATH=$PWD blender -b --factory-startup --python-use-system-env -P sheet.py -- hero salida/f
PYTHONPATH=$PWD blender -b --factory-startup --python-use-system-env -P room.py -- salida/r4 2048 200 csp
```

- `hero.py`: explorador. `beasts.py`: acechador, centinela y cazador. `room.py`: sala del inicio.
- `sheet.py` dibuja las 72 imágenes de un personaje (`hero`, `brute`, `sentinel`, `hunter`) y `pack.py` las une en una hoja.
- `tex.py` e `items3d.py`: paredes, suelo y objetos. `tiles3.py` monta las 47 piezas de pared.
- `menuimg.py` prepara las capas del inicio.

Tras montar las hojas, los colores finales se ajustan antes de copiarlas a `Assets`; revisa las rutas de cada script antes de usarlo.
