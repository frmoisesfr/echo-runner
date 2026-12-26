// Compartir retos. Se llama justo después de pulsar un botón, así que el navegador lo acepta como gesto del usuario.
mergeInto(LibraryManager.library, {
  EchoCanShare: function () { return navigator.share && /Android|iPhone|iPad|iPod/i.test(navigator.userAgent) ? 1 : 0; },
  EchoShare: function (text) { navigator.share({ text: UTF8ToString(text) }).catch(function () { }); },
  EchoOpenTab: function (url) { var u = UTF8ToString(url), w = window.open(u, '_blank'); if (w) w.opener = null; else location.href = u; },
  EchoCopy: function (text) {
    var t = UTF8ToString(text);
    function old() { var a = document.createElement('textarea'); a.value = t; a.style.cssText = 'position:fixed;opacity:0'; document.body.appendChild(a); a.select(); document.execCommand('copy'); a.remove(); }
    if (navigator.clipboard) navigator.clipboard.writeText(t).catch(old); else old();
  },
  // al recargar no se vuelve a preguntar por un reto ya contestado
  EchoClearQuery: function () { history.replaceState(null, '', location.pathname); }
});
