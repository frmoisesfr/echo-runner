using UnityEngine;

namespace EchoRunner
{
    /// <summary>Personaje visto desde arriba en ángulo: elige el dibujo según la dirección (8) y el paso (quieto + 8). La hoja va por filas: norte, noroeste, oeste…</summary>
    public class DirectionalSprite : MonoBehaviour
    {
        public const int Directions = 8, Steps = 8, Columns = Steps + 1;
        const float ViewPitch = 42f * Mathf.Deg2Rad, UnitsPerModel = 192f / 110f / 2.6f;   // la misma cámara con la que se dibujaron las hojas

        [SerializeField] SpriteRenderer target; [SerializeField, Tooltip("72 dibujos: 8 filas de dirección por 9 columnas")] Sprite[] frames;
        public SpriteRenderer Renderer => target; public int Direction { get; private set; }

        /// <summary>angle: grados desde el norte, en sentido antihorario. phase: radianes del paso.</summary>
        public void Show(float angle, float phase, bool moving)
        {
            // margen de 6 grados: no parpadea entre dos dibujos al apuntar justo a la frontera
            if (Mathf.Abs(Mathf.DeltaAngle(angle, Direction * 45f)) > 28.5f) Direction = (int)Mathf.Repeat(Mathf.Round(angle / 45f), Directions);
            int step = moving ? 1 + (int)Mathf.Repeat(phase / (2f * Mathf.PI) * Steps, Steps) : 0; int i = Direction * Columns + step; if (i < frames.Length) target.sprite = frames[i];
        }

        /// <summary>Lleva un punto del modelo (x derecha, y arriba, z delante) a su sitio sobre el dibujo.</summary>
        public Vector2 Project(Vector3 p)
        {
            float a = Direction * 45f * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), x = c * p.x - s * p.z, z = s * p.x + c * p.z;
            return new Vector2(x, p.y * Mathf.Cos(ViewPitch) + z * Mathf.Sin(ViewPitch)) * UnitsPerModel;
        }

        /// <summary>Verdadero si algo que mira hacia ese lado del modelo queda de cara a la cámara.</summary>
        public bool FacesCamera(Vector3 normal) { float a = Direction * 45f * Mathf.Deg2Rad; return Mathf.Sin(a) * normal.x + Mathf.Cos(a) * normal.z < .3f * new Vector2(normal.x, normal.z).magnitude; }
    }
}
