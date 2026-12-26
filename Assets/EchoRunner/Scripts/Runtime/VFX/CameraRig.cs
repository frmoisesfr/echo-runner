using UnityEngine;

namespace EchoRunner
{
    /// <summary>Cámara adaptable: garantiza un campo de visión justo en vertical, horizontal, tablet o ultrapanorámico.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : SceneSingleton<CameraRig>
    {
        enum View { Follow, Overview, Attract }
        [SerializeField, Tooltip("Ancho mínimo visible (en celdas) en vertical")] float minWidth = 8.4f; [SerializeField, Tooltip("Alto mínimo visible en horizontal")] float minHeight = 9.6f;
        [SerializeField] float smoothTime = .16f, lookAhead = .9f;
        Camera cam; Transform target; View view; Bounds bounds; Vector3 velocity, basePosition; float size, sizeVelocity, blend = .4f, shakeAmount, shakeUntil, shakeTime, punch; Vector2 ahead;
        public Camera Camera => cam;

        protected override void Awake() { base.Awake(); cam = GetComponent<Camera>(); basePosition = transform.position; size = cam.orthographicSize; }

        float FollowSize => Mathf.Max(minHeight / 2f, Mathf.Min(minWidth / 2f / cam.aspect, minHeight));
        float FitSize(float margin) => Mathf.Max(bounds.size.y / 2f + margin, (bounds.size.x / 2f + margin) / (cam.aspect * (Wide ? 1f - Side : 1f)));
        // en horizontal la vista previa deja a la izquierda una franja para el título
        const float Side = .22f; bool Wide => cam.aspect > 1.2f; Vector2 OverviewCenter(float s) => (Vector2)bounds.center + (Wide ? Vector2.left * (s * cam.aspect * Side) : Vector2.zero);

        public void Follow(Transform t, float blendTime) { target = t; view = View.Follow; blend = blendTime * .35f; velocity = Vector3.zero; }
        public void Overview(Bounds b) { bounds = b; view = View.Overview; target = null; Snap(OverviewCenter(FitSize(1f) * 1.12f), FitSize(1f) * 1.12f); blend = .45f; }
        public void Attract(Bounds b) { bounds = b; view = View.Attract; target = null; Snap(b.center, FollowSize); }
        void Snap(Vector2 p, float s) { basePosition = new Vector3(p.x, p.y, -10f); size = s; velocity = Vector3.zero; sizeVelocity = 0f; transform.position = basePosition; cam.orthographicSize = size; }

        public Vector2 Viewport(Vector2 world) => cam.WorldToViewportPoint(world);
        public void Shake(float amount, float time) { if (ProgressService.Settings.reducedEffects) return; shakeAmount = Mathf.Max(amount, Time.unscaledTime < shakeUntil ? shakeAmount : 0f); shakeTime = time; shakeUntil = Time.unscaledTime + time; }
        /// <summary>Golpe de zoom: positivo aleja, negativo acerca.</summary>
        public void Punch(float amount, float time) { Tween.Kill(this); Tween.To(this, time, t => punch = amount * Mathf.Sin(t * Mathf.PI), Ease.OutQuad); }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime; Vector3 goal; float goalSize; float smooth = smoothTime;
            switch (view)
            {
                case View.Overview: goalSize = FitSize(1f); goal = OverviewCenter(goalSize); smooth = .4f; break;
                case View.Attract: float t = Time.time * .12f; goal = bounds.center + new Vector3(Mathf.Sin(t) * bounds.extents.x * .35f, Mathf.Cos(t * .8f) * bounds.extents.y * .35f); goalSize = FollowSize * 1.05f; smooth = 1.2f; break;
                default:
                    var p = GameManager.Instance.Player; ahead = Vector2.Lerp(ahead, p.IsMoving ? Vector2.Scale(p.Facing, new Vector2(cam.aspect > 1.2f ? 1.7f : 1f, 1f)) * lookAhead : Vector2.zero, 1f - Mathf.Exp(-2.5f * dt));
                    goal = target.position + (Vector3)ahead; goalSize = FollowSize; blend = Mathf.MoveTowards(blend, smoothTime, dt * .4f); smooth = blend; break;
            }
            goal.z = -10f;
            if (dt > 0f) { basePosition = Vector3.SmoothDamp(basePosition, goal, ref velocity, smooth, Mathf.Infinity, dt); size = Mathf.SmoothDamp(size, goalSize, ref sizeVelocity, view == View.Follow ? .3f : smooth, Mathf.Infinity, dt); }
            Vector3 shake = Vector3.zero;
            if (Time.unscaledTime < shakeUntil) { float k = (shakeUntil - Time.unscaledTime) / shakeTime * shakeAmount, s = Time.unscaledTime * 38f; shake = new Vector3((Mathf.PerlinNoise(s, 0) - .5f) * 2f * k, (Mathf.PerlinNoise(0, s) - .5f) * 2f * k, 0f); }
            transform.position = basePosition + shake; cam.orthographicSize = size * (1f + punch);
        }
    }
}
