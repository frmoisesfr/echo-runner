using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EchoRunner
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, OutCubic, InCubic, InOutCubic, OutBack, OutElastic, OutExpo }

    /// <summary>Animador ligero sin dependencias. Cada tween pertenece a un objeto y muere con él.</summary>
    public static class Tween
    {
        class Item { public Object owner; public Action<float> update; public Action done; public float time, duration, delay; public Ease ease; public bool unscaled, dead; }

        static readonly List<Item> items = new();
        static Runner runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { items.Clear(); runner = null; }

        public static void To(Object owner, float duration, Action<float> update, Ease ease = Ease.OutCubic, float delay = 0f, bool unscaled = true, Action done = null)
        {
            if (!owner) return;
            if (!runner)
            {
                var go = new GameObject("[Tween]") { hideFlags = HideFlags.HideInHierarchy };
                Object.DontDestroyOnLoad(go);
                runner = go.AddComponent<Runner>();
            }
            items.Add(new Item { owner = owner, update = update, done = done, duration = Mathf.Max(duration, 0.0001f), delay = delay, ease = ease, unscaled = unscaled });
            if (delay <= 0f) update?.Invoke(0f);
        }

        public static void Delay(Object owner, float seconds, Action done, bool unscaled = true) => To(owner, 0.0001f, null, Ease.Linear, seconds, unscaled, done);

        /// <summary>Cancela los tweens de un objeto sin llamar a su final.</summary>
        public static void Kill(Object owner)
        {
            for (int i = 0; i < items.Count; i++) if (ReferenceEquals(items[i].owner, owner)) items[i].dead = true;
        }

        public static float Evaluate(Ease e, float t)
        {
            t = Mathf.Clamp01(t);
            switch (e)
            {
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1f - (1f - t) * (1f - t);
                case Ease.InOutQuad: return t < .5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;
                case Ease.InCubic: return t * t * t;
                case Ease.OutCubic: return 1f - Mathf.Pow(1f - t, 3f);
                case Ease.InOutCubic: return t < .5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
                case Ease.OutBack: { const float c = 1.70158f; float u = t - 1f; return 1f + (c + 1f) * u * u * u + c * u * u; }
                case Ease.OutElastic: return t <= 0f ? 0f : t >= 1f ? 1f : Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - .75f) * (2f * Mathf.PI / 3f)) + 1f;
                case Ease.OutExpo: return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t);
                default: return t;
            }
        }

        class Runner : MonoBehaviour
        {
            void Update()
            {
                // Los tweens creados durante el recorrido se procesan en el siguiente fotograma.
                int count = items.Count;
                float dt = Mathf.Min(Time.deltaTime, .05f), udt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                for (int i = 0; i < count; i++)
                {
                    var it = items[i];
                    if (it.dead) continue;
                    if (!it.owner) { it.dead = true; continue; }
                    float step = it.unscaled ? udt : dt;
                    if (it.delay > 0f) { it.delay -= step; if (it.delay > 0f) continue; step = -it.delay; }
                    it.time += step;
                    float t = Mathf.Clamp01(it.time / it.duration);
                    try
                    {
                        it.update?.Invoke(Evaluate(it.ease, t));
                        if (t >= 1f && !it.dead) { it.dead = true; it.done?.Invoke(); }
                    }
                    catch (Exception e) { it.dead = true; Debug.LogException(e); }
                }
                items.RemoveAll(IsDead);
            }
            static readonly Predicate<Item> IsDead = x => x.dead;
        }
    }
}
