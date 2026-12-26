// Campo de texto nativo del navegador, colocado encima del campo dibujado por Unity.
mergeInto(LibraryManager.library, {
  EchoFieldOpen: function (textPtr, max) {
    var f = document.getElementById('echo-field');
    if (!f) {
      f = document.createElement('input'); f.id = 'echo-field'; f.type = 'text'; f.autocomplete = 'off'; f.spellcheck = false;
      f.setAttribute('autocapitalize', 'off'); f.setAttribute('autocorrect', 'off'); f.setAttribute('enterkeyhint', 'done'); f.setAttribute('aria-label', 'Apodo');
      f.style.cssText = 'position:fixed;z-index:20;margin:0;padding:0 8px;border:0;outline:0;background:transparent;color:#fff;caret-color:#4debff;text-align:center;font-weight:700;font-family:system-ui,sans-serif;-webkit-user-select:text;user-select:text;touch-action:auto';
      ['keydown', 'keyup', 'keypress', 'input', 'mousedown', 'mouseup', 'touchstart', 'touchend', 'pointerdown', 'pointerup'].forEach(function (n) { f.addEventListener(n, function (e) { e.stopPropagation(); }); });
      f.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.isComposing) { e.preventDefault(); f.dataset.sent = '1'; f.blur(); } });
      f.addEventListener('blur', function () { window.scrollTo(0, 0); });
      document.body.appendChild(f);
    }
    f.maxLength = max; f.value = UTF8ToString(textPtr); f.dataset.sent = ''; f.style.display = 'block'; f.focus({ preventScroll: true });
  },
  EchoFieldPlace: function (x, y, w, h) {
    var f = document.getElementById('echo-field'), c = document.getElementById('c'); if (!f || !c) return;
    var r = c.getBoundingClientRect(), s = f.style; s.left = (r.left + x * r.width) + 'px'; s.top = (r.top + y * r.height) + 'px'; s.width = (w * r.width) + 'px'; s.height = (h * r.height) + 'px';
    s.fontSize = Math.max(16, h * r.height * .42) + 'px';   // por debajo de 16 px, Safari amplía la página
  },
  EchoFieldSent: function () { var f = document.getElementById('echo-field'); if (!f || !f.dataset.sent) return 0; f.dataset.sent = ''; return 1; },
  EchoFieldValue: function () {
    var f = document.getElementById('echo-field'), v = f ? f.value : '', n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p;
  },
  EchoFieldClose: function () { var f = document.getElementById('echo-field'); if (f) { f.blur(); f.style.display = 'none'; } }
});
