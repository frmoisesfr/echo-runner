using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Escena viva del menú: la criatura respira y parpadea, y las capas se desplazan con el puntero para dar profundidad.</summary>
    public class MenuScene : MonoBehaviour
    {
        [SerializeField] RectTransform room, creature, sonar, explorer; [SerializeField] RectTransform[] fog; [SerializeField, Tooltip("Halos de los ojos")] Graphic[] eyes; [SerializeField] float depth = 14f;
        [Header("Encaje en vertical")] [SerializeField, Tooltip("Alto reservado arriba para el rótulo y abajo para los botones")] float top = 520f, bottom = 872f; [SerializeField] float minSize = 1250f, maxSize = 2300f;
        Vector2 look, roomHome, creatureHome, sonarHome, explorerHome; float t;

        void Awake() { roomHome = room.anchoredPosition; creatureHome = creature.anchoredPosition; sonarHome = sonar.anchoredPosition; explorerHome = explorer.anchoredPosition; }

        /// <summary>En móviles cortos la escena encoge para que la criatura no quede tapada por el rótulo.</summary>
        void Fit()
        {
            if (!AdaptiveCanvas.Portrait) return; const float feet = .343f, figure = .47f;   // dónde están los pies y cuánto ocupa la criatura en el dibujo
             var rt = (RectTransform)transform;
            float size = Mathf.Clamp((((RectTransform)rt.parent).rect.height - top - bottom) / figure, minSize, maxSize); rt.sizeDelta = Vector2.one * size; rt.anchoredPosition = new Vector2(0f, bottom - feet * size);
        }

        void Update()
        {
            Fit();
            float dt = Time.unscaledDeltaTime; t += dt; var target = new Vector2(Mathf.Sin(t * .31f), Mathf.Sin(t * .23f + 1f)) * .45f;
            if (Mouse.current != null && Mouse.current.position.ReadValue() is var m && m.sqrMagnitude > 1f) target += new Vector2(Mathf.Clamp01(m.x / Screen.width) - .5f, Mathf.Clamp01(m.y / Screen.height) - .5f);
            if (ProgressService.Settings.reducedEffects) target = Vector2.zero; look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-3f * dt));
            room.anchoredPosition = roomHome - look * depth * .4f; creature.anchoredPosition = creatureHome - look * depth; sonar.anchoredPosition = sonarHome - look * depth * 1.6f; explorer.anchoredPosition = explorerHome - look * depth * 1.6f;
            float breath = Mathf.Sin(t * 1.25f); creature.localScale = new Vector3(1f + breath * .008f, 1f + breath * .016f, 1f); explorer.localScale = new Vector3(1f, 1f + Mathf.Sin(t * 2.3f) * .006f, 1f);
            // los ojos laten y, de vez en cuando, parpadean
            float blink = Mathf.Repeat(t, 6.1f), open = blink < .18f ? Mathf.Abs(blink - .09f) / .09f : 1f, shine = (.42f + .20f * Mathf.Sin(t * 1.7f)) * open;
            foreach (var e in eyes) { e.rectTransform.localScale = Vector3.one * (.85f + .22f * shine); var c = e.color; c.a = shine; e.color = c; }
            for (int i = 0; i < fog.Length; i++) { float w = t * (.045f + .02f * i) + i * 2.4f; fog[i].anchoredPosition = new Vector2(Mathf.Sin(w) * 130f, Mathf.Sin(w * 1.7f) * 16f); }
        }
    }
}
