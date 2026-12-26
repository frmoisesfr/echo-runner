mergeInto(LibraryManager.library, {
  // Alto visible de la página en píxeles CSS (tamaño físico aproximado).
  EchoCssHeight: function () { return window.innerHeight || 0; },
  // Margen de muescas y barras, en fracción de la pantalla: 0 izquierda, 1 derecha, 2 arriba, 3 abajo.
  EchoSafeInset: function (side) {
    var s = getComputedStyle(document.documentElement), n = ['--sal', '--sar', '--sat', '--sab'][side];
    var v = parseFloat(s.getPropertyValue(n)) || 0, t = side < 2 ? window.innerWidth : window.innerHeight;
    return t > 0 ? v / t : 0;
  }
});
