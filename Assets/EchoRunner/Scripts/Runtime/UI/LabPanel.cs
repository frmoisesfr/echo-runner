using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Laboratorio de eco: demostración interactiva de la mecánica con controles en vivo.</summary>
    public class LabPanel : MonoBehaviour
    {
        [SerializeField] Slider radius, speed, memory; [SerializeField] TMP_Text radiusValue, speedValue, memoryValue; [SerializeField] SwitchToggle light_, enemies;

        void Awake()
        {
            radius.onValueChanged.AddListener(_ => Apply()); speed.onValueChanged.AddListener(_ => Apply()); memory.onValueChanged.AddListener(_ => Apply());
            light_.Changed += v => { var w = EchoWaveSystem.Instance; float a = w.Ambient.a, b = v ? .35f : 0f; Tween.Kill(this); Tween.To(this, .5f, t => w.Ambient = new Color(.5f, .7f, 1f, Mathf.Lerp(a, b, t))); }; enemies.Changed += SetEnemies;
        }

        void OnEnable() { radius.SetValueWithoutNotify(1f); speed.SetValueWithoutNotify(1f); memory.SetValueWithoutNotify(4f); light_.Set(false); enemies.Set(true); Apply(); }
        void OnDisable() { if (EchoWaveSystem.Instance) { Tween.Kill(this); EchoWaveSystem.Instance.Ambient = Color.clear; } }

        void Apply()
        {
            var gm = GameManager.Instance; if (!gm) return; gm.Pulse.RadiusScale = radius.value; gm.Pulse.SpeedScale = speed.value; gm.Player.MemorySeconds = memory.value;
            radiusValue.text = $"{gm.Pulse.Config.tap.radius * radius.value:0.0} m"; speedValue.text = $"{gm.Pulse.Config.tap.speed * speed.value:0} m/s"; memoryValue.text = $"{memory.value:0.0} s";
        }

        void SetEnemies(bool on) { var l = LevelManager.Instance.Current; if (!l) return; foreach (var e in l.Enemies) { e.gameObject.SetActive(on); if (on) e.Initialize(GameManager.Instance.Player, l.Navigator, 1f, 1f); } }
    }
}
