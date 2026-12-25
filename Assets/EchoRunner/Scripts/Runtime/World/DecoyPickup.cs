using UnityEngine;

namespace EchoRunner
{
    public class DecoyPickup : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sprite; [SerializeField] Transform visual; bool taken;
        void Update()
        {
            visual.Rotate(0, 0, 40f * Time.deltaTime); if (taken) return;
            var p = GameManager.Instance ? GameManager.Instance.Player : null; float near = p ? Mathf.InverseLerp(2.2f, .8f, Vector2.Distance(p.Position, transform.position)) : 0f;
            var c = sprite.color; c.a = near * .5f; sprite.color = c;
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.CompareTag("Player")) return; taken = true;
            AudioManager.Play(Sfx.DecoyPing); VfxManager.Ring(transform.position, 1.3f, .4f, sprite.color); GameManager.Instance.DecoyCollected();
            Tween.To(this, .3f, t => visual.localScale = Vector3.one * (1f - t), Ease.InQuad, 0f, false, () => gameObject.SetActive(false));
        }
    }
}
