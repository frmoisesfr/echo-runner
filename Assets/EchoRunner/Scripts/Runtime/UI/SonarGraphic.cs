using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>
    /// Anillos en el suelo, eco vertical, forma de onda y polvo de la escena del menú.
    /// Se proyectan con la misma cámara con la que se dibujó la sala, así que encajan con el suelo a cualquier resolución.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SonarGraphic : MaskableGraphic
    {
        [Header("Cámara con la que se dibujó la sala")]
        [SerializeField] Vector3 eye = new(0f, -8.4f, 2.65f); [SerializeField] Vector3 aim = new(0f, 0f, 1.44f); [SerializeField] float focal = 34.5f / 36f;
        [Header("Ondas (en metros)")]
        [SerializeField] int floorRings = 11, chestRings = 6; [SerializeField] float floorInner = .42f, floorOuter = 3.7f, chestInner = .42f, chestOuter = 1.02f, chestHeight = 1.02f, waveLength = 2.3f, waveHeight = .34f;
        [SerializeField] float speed = .10f, line = .013f, glow = .085f; [SerializeField] int dust = 46;
        const int Segments = 72, WavePoints = 150; float clock;

        void Update() { if (!Application.isPlaying) return; clock += Time.unscaledDeltaTime; SetVerticesDirty(); }

        /// <summary>Lleva un punto de la sala (x derecha, y fondo, z arriba) al rectángulo; k = unidades de pantalla por metro a esa distancia.</summary>
        Vector2 Project(Vector3 p, out float k)
        {
            var f = (aim - eye).normalized; var up = new Vector3(0f, -f.z, f.y); var d = p - eye; float depth = Mathf.Max(.1f, Vector3.Dot(d, f)); var r = rectTransform.rect; k = focal / depth * r.width;
            return new Vector2(r.center.x + d.x * k, r.center.y + Vector3.Dot(d, up) * k);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); float beat = Mathf.Repeat(clock * .36f, 1f) * 1.5f;   // un latido más intenso recorre los anillos
            for (int i = 0; i < floorRings; i++) { float k = Mathf.Repeat(i / (float)floorRings + clock * speed, 1f); Ring(vh, false, Mathf.Lerp(floorInner, floorOuter, k), Fade(k) * (.42f + 1.1f * Bump(k, beat))); }
            for (int i = 0; i < chestRings; i++) { float k = Mathf.Repeat(i / (float)chestRings + clock * speed * 1.6f, 1f); Ring(vh, true, Mathf.Lerp(chestInner, chestOuter, k), Mathf.Clamp01(k * 5f) * Mathf.Clamp01((1f - k) * 9f) * (.38f + .8f * Bump(k, beat))); }
            Wave(vh, -1f, beat); Wave(vh, 1f, beat); Dust(vh);
        }

        static float Fade(float k) => Mathf.Clamp01(k * 9f) * Mathf.Pow(1f - k, 1.1f);
        static float Bump(float k, float at) { float d = (k - at) * 5f; return Mathf.Exp(-d * d); }

        void Ring(VertexHelper vh, bool upright, float radius, float alpha)
        {
            int b = vh.currentVertCount;
            for (int i = 0; i <= Segments; i++)
            {
                float a = i * 2f * Mathf.PI / Segments, c = Mathf.Cos(a), s = Mathf.Sin(a); Vector3 At(float r) => upright ? new Vector3(c * r, .25f, chestHeight + s * r) : new Vector3(c * r, s * r, .02f);
                var p = Project(At(radius), out float k); var q = Project(At(radius + .05f), out _); var n = (q - p) / .05f;   // grosor en perspectiva: más fino al fondo
                Cross(vh, p, n, k, alpha);
            }
            Strip(vh, b, Segments);
        }

        void Wave(VertexHelper vh, float side, float beat)
        {
            int b = vh.currentVertCount; Vector2 last = default;
            for (int i = 0; i <= WavePoints; i++)
            {
                float t = i / (float)WavePoints, env = Mathf.Pow(1f - t, 1.5f) * Mathf.Clamp01(t * 14f) * (.55f + .75f * Bump(t * 1.2f, beat - .35f));
                float burst = .35f + .65f * Mathf.Abs(Mathf.Sin(t * 13f + 1.1f) * Mathf.Sin(t * 29f + clock * .9f)); float y = Mathf.Sin(t * 175f - clock * 9f) * burst * env * waveHeight;
                var p = Project(new Vector3(side * (chestOuter + t * waveLength), .25f, chestHeight + y), out float k); var d = i == 0 ? Vector2.right * side : (p - last).normalized; last = p; Cross(vh, p, new Vector2(-d.y, d.x) * k, k, Mathf.Pow(1f - t, .7f) * .95f);
            }
            Strip(vh, b, WavePoints);
        }

        void Dust(VertexHelper vh)
        {
            for (int i = 0; i < dust; i++)
            {
                float a = Hash(i, 1), h = Hash(i, 2), z = Hash(i, 3), t = clock * (.02f + .03f * Hash(i, 4));
                var p = Project(new Vector3(Mathf.Lerp(-4f, 4f, Mathf.Repeat(a + Mathf.Sin(clock * .13f + i) * .02f, 1f)), Mathf.Lerp(-5f, 3f, z), Mathf.Lerp(0f, 5.5f, Mathf.Repeat(h + t, 1f))), out float k);
                float edge = Mathf.Repeat(h + t, 1f), s = k * (.008f + .012f * Hash(i, 5)); var c = color; c.a *= Mathf.Clamp01(edge * 6f) * Mathf.Clamp01((1f - edge) * 6f) * (.18f + .30f * Mathf.Abs(Mathf.Sin(clock * .7f + i * 2.1f))); var none = c; none.a = 0f;
                int b = vh.currentVertCount; vh.AddVert(p, c, Vector4.zero); for (int j = 0; j < 8; j++) { float g = j * Mathf.PI / 4f; vh.AddVert(p + new Vector2(Mathf.Cos(g), Mathf.Sin(g)) * s, none, Vector4.zero); } for (int j = 0; j < 8; j++) vh.AddTriangle(b, b + 1 + j, b + 1 + (j + 1) % 8);
            }
        }

        static float Hash(int i, int s) => Mathf.Repeat(Mathf.Sin(i * 127.1f + s * 311.7f) * 43758.55f, 1f);

        /// <summary>Corte transversal del trazo: halo transparente, núcleo casi blanco, halo transparente. n: normal en unidades de pantalla por metro.</summary>
        void Cross(VertexHelper vh, Vector2 p, Vector2 n, float k, float alpha)
        {
            alpha = Mathf.Clamp01(alpha); var full = Color.Lerp(color, Color.white, .35f); full.a = color.a * alpha; var soft = color; soft.a *= alpha * .30f; var none = color; none.a = 0f; Vector2 l = n * line * .5f, g = n * glow * .5f;
            vh.AddVert(p - g, none, Vector4.zero); vh.AddVert(p - l * 1.8f, soft, Vector4.zero); vh.AddVert(p - l * .7f, full, Vector4.zero); vh.AddVert(p + l * .7f, full, Vector4.zero); vh.AddVert(p + l * 1.8f, soft, Vector4.zero); vh.AddVert(p + g, none, Vector4.zero);
        }

        static void Strip(VertexHelper vh, int b, int segments) { for (int i = 0; i < segments; i++) for (int j = 0; j < 5; j++) { int a = b + i * 6 + j; vh.AddTriangle(a, a + 1, a + 7); vh.AddTriangle(a, a + 7, a + 6); } }
    }
}
