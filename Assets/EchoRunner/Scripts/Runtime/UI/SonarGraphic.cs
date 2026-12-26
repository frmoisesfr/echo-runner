using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Anillos en el suelo, eco vertical y forma de onda de la escena del menú. Dibujo vectorial: nítido a cualquier resolución.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SonarGraphic : MaskableGraphic
    {
        [SerializeField, Tooltip("Centro de los anillos del suelo (0 a 1)")] Vector2 floor = new(.5f, .19f); [SerializeField, Tooltip("Centro del eco vertical (0 a 1)")] Vector2 chest = new(.5f, .37f);
        [SerializeField] int floorRings = 9, chestRings = 6; [SerializeField] float floorRadius = .43f, chestRadius = .19f, perspective = .27f, speed = .22f, line = .0022f, glow = .010f;
        const int Segments = 64, WavePoints = 90; float clock;

        void Update() { if (!Application.isPlaying) return; clock += Time.unscaledDeltaTime; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); var r = rectTransform.rect; float s = r.width; Vector2 At(Vector2 p) => new(r.xMin + p.x * r.width, r.yMin + p.y * r.height);
            // latido: una onda más intensa recorre los anillos cada pocos segundos
            float beat = Mathf.Repeat(clock * .42f, 1f) * 1.4f;
            for (int i = 0; i < floorRings; i++) { float k = Mathf.Repeat((i + clock * speed * floorRings * .35f) / floorRings, 1f); Ring(vh, At(floor), k * floorRadius * s, perspective, Fade(k) * (.55f + 1.1f * Bump(k, beat)), s); }
            for (int i = 0; i < chestRings; i++) { float k = Mathf.Repeat((i + clock * speed * chestRings * .35f) / chestRings, 1f); Ring(vh, At(chest), (.25f + .75f * k) * chestRadius * s, 1f, Fade(k) * (.45f + .8f * Bump(k, beat)), s); }
            Wave(vh, At(chest), -1f, s, beat); Wave(vh, At(chest), 1f, s, beat);
        }

        static float Fade(float k) => Mathf.Clamp01(k * 6f) * Mathf.Pow(1f - k, .8f);
        static float Bump(float k, float at) { float d = (k - at) * 6f; return Mathf.Exp(-d * d); }

        void Ring(VertexHelper vh, Vector2 c, float radius, float squash, float alpha, float s)
        {
            int b = vh.currentVertCount;
            for (int i = 0; i <= Segments; i++) { float a = i * 2f * Mathf.PI / Segments; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * squash); var n = new Vector2(Mathf.Cos(a) * squash, Mathf.Sin(a)).normalized; Cross(vh, c + dir * radius, n * Mathf.Lerp(squash, 1f, Mathf.Abs(Mathf.Cos(a))), alpha, s); }
            Strip(vh, b, Segments);
        }

        void Wave(VertexHelper vh, Vector2 c, float side, float s, float beat)
        {
            int b = vh.currentVertCount; Vector2 last = default;
            for (int i = 0; i <= WavePoints; i++)
            {
                float k = i / (float)WavePoints, env = Mathf.Sin(Mathf.Pow(1f - k, 1.6f) * Mathf.PI) * (.55f + .8f * Bump(k * 1.1f, beat - .15f));
                float y = Mathf.Sin(k * 95f - clock * 7f) * (.5f + .5f * Mathf.Sin(k * 31f + clock * 1.7f)) * env * .055f * s; var p = c + new Vector2(side * (chestRadius + k * .30f) * s, y);
                var d = i == 0 ? Vector2.right * side : (p - last).normalized; last = p; Cross(vh, p, new Vector2(-d.y, d.x), (1f - k) * .85f, s);
            }
            Strip(vh, b, WavePoints);
        }

        /// <summary>Corte transversal del trazo: halo transparente, núcleo brillante, halo transparente.</summary>
        void Cross(VertexHelper vh, Vector2 p, Vector2 n, float alpha, float s)
        {
            var full = color; full.a *= Mathf.Clamp01(alpha); var soft = full; soft.a *= .28f; var none = full; none.a = 0f; float l = line * s * .5f, g = glow * s * .5f;
            vh.AddVert(p - n * g, none, Vector4.zero); vh.AddVert(p - n * l * 1.6f, soft, Vector4.zero); vh.AddVert(p - n * l * .6f, full, Vector4.zero); vh.AddVert(p + n * l * .6f, full, Vector4.zero); vh.AddVert(p + n * l * 1.6f, soft, Vector4.zero); vh.AddVert(p + n * g, none, Vector4.zero);
        }

        static void Strip(VertexHelper vh, int b, int segments) { for (int i = 0; i < segments; i++) for (int j = 0; j < 5; j++) { int a = b + i * 6 + j; vh.AddTriangle(a, a + 1, a + 7); vh.AddTriangle(a, a + 7, a + 6); } }
    }
}
