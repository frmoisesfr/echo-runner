# Echo Runner

Juego de puzles, exploración y sigilo en un laberinto a oscuras. Cada pulso sonoro revela el camino durante unos segundos, pero también alerta a los enemigos.

**[Jugar en el navegador](https://frmoisesfr.github.io/echo-runner/)** · Juego desarrollado por frMoisesfr

![Logotipo](Assets/EchoRunner/Art/Branding/Logo_Horizontal.png)

## Abrir el proyecto
Unity 6000.7.0f1 con URP. Abre `Assets/EchoRunner/Scenes/EchoRunner.unity` y pulsa Play. La guía para editarlo está en [Assets/EchoRunner/LEEME.md](Assets/EchoRunner/LEEME.md).

## Versión web
La página publicada sale de la rama `gh-pages`, que contiene una copia de `Builds/WebGL`: para actualizarla, sustituye allí los archivos por la compilación nueva.

Para probarla en local necesita un servidor web, no se abre con doble clic:

```bash
python3 -m http.server 8080 --directory Builds/WebGL
```

Después abre http://localhost:8080.

## Clasificación
Hay una tabla global y una por nivel, con temporadas semanales y ligas de oro, plata y bronce. También guarda los récords históricos y los campeones de cada semana, y permite retar a un amigo con un enlace. Se entra de forma anónima, sin registro: el juego envía a Unity el apodo elegido y los datos de cada partida de campaña. Al borrar los datos del navegador se pierde esa identidad.

## Créditos
Tipografía Exo 2, licencia SIL Open Font License (`Assets/EchoRunner/Fonts/Exo2-OFL.txt`).
