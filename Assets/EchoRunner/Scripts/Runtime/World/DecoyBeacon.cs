using System.Collections;
using UnityEngine;

namespace EchoRunner
{
    public class DecoyBeacon : MonoBehaviour
    {
        [SerializeField] Transform visual;
        [SerializeField] Color waveColor = new(.75f, 1f, .45f);

        public void Launch(Vector2 target, PlayerConfig cfg) => StartCoroutine(Run(target, cfg));

        IEnumerator Run(Vector2 target, PlayerConfig cfg)
        {
            Vector2 from = transform.position; float time = .12f + Vector2.Distance(from, target) * .06f;
            for (float t = 0; t < 1f; t += Time.deltaTime / time)
            {
                transform.position = Vector2.Lerp(from, target, t);
                visual.localScale = Vector3.one * (1f + Mathf.Sin(t * Mathf.PI) * .8f); visual.Rotate(0, 0, 900f * Time.deltaTime);
                yield return null;
            }
            transform.position = target; visual.localScale = Vector3.one;
            for (int i = 0; i < cfg.decoyPings; i++)
            {
                yield return new WaitForSeconds(i == 0 ? .25f : cfg.decoyInterval);
                EchoWaveSystem.Instance.Emit(new EchoWave { origin = target, radius = 3.2f, speed = 8f, memory = 2.2f, intensity = .8f, width = .14f, color = waveColor, kind = EchoKind.Decoy, noiseRadius = cfg.decoyNoise, source = this });
                AudioManager.PlayAt(Sfx.DecoyPing, target);
                VfxManager.Ring(target, 1f, .4f, waveColor);
                Tween.Kill(visual); Tween.To(visual, .4f, t => visual.localScale = Vector3.one * Mathf.LerpUnclamped(1.6f, 1f, t), Ease.OutBack, 0f, false);
            }
            yield return new WaitForSeconds(.5f);
            Tween.To(visual, .3f, t => visual.localScale = Vector3.one * (1f - t), Ease.InQuad, 0f, false, () => Destroy(gameObject));
        }
    }
}
