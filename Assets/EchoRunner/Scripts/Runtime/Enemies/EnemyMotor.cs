using System.Collections.Generic;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Recorre la ruta que calcula GridNavigator. No sabe nada de decisiones.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyMotor : MonoBehaviour
    {
        const float Arrive = .06f;
        Rigidbody2D body; GridNavigator navigator; readonly List<Vector2> path = new(64); int index; float speed; Vector2 position;

        public Vector2 Position => position;
        public Vector2 Facing { get; private set; } = Vector2.up;
        public float CurrentSpeed { get; private set; }
        public bool HasPath => index < path.Count;

        void Awake() { body = GetComponent<Rigidbody2D>(); position = transform.position; }

        public void Initialize(GridNavigator nav) { navigator = nav; position = transform.position; body.position = position; Stop(); }

        /// <summary>Calcula una ruta. Devuelve false si el destino es inalcanzable (por ejemplo, tras una puerta).</summary>
        public bool MoveTo(Vector2 target, float newSpeed)
        {
            speed = newSpeed;
            if (!navigator.FindPath(position, target, path)) { Stop(); return false; }
            // el primer nodo es la celda actual: saltarlo evita que retroceda al recalcular
            index = path.Count > 1 && Vector2.Dot(path[1] - path[0], position - path[0]) >= -.001f ? 1 : 0;
            return true;
        }

        public void Stop() { path.Clear(); index = 0; CurrentSpeed = 0f; }

        public void FaceTowards(Vector2 p) { var d = p - position; if (d.sqrMagnitude > .0001f) Facing = d.normalized; }
        public void Face(Vector2 dir) => Facing = dir;

        public void Tick(float dt)
        {
            float left = speed * dt; Vector2 before = position;
            while (left > 0f && index < path.Count)
            {
                Vector2 to = path[index] - position; float d = to.magnitude;
                if (d <= Arrive) { index++; continue; }
                float m = Mathf.Min(left, d); position += to / d * m; left -= m; Facing = to / d;
            }
            CurrentSpeed = (position - before).magnitude / dt;
            body.MovePosition(position);
        }
    }
}
