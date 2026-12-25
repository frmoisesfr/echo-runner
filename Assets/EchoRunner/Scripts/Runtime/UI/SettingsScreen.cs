using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class SettingsScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] Slider music, sfx; [SerializeField] SwitchToggle vibration, reduced, left; [SerializeField] Button close, reset; [SerializeField] TMP_Text resetLabel; bool armed;

        void Awake()
        {
            music.onValueChanged.AddListener(v => ProgressService.Settings.music = v); sfx.onValueChanged.AddListener(v => ProgressService.Settings.sfx = v); vibration.Changed += v => ProgressService.Settings.vibration = v; reduced.Changed += v => ProgressService.Settings.reducedEffects = v; left.Changed += v => ProgressService.Settings.leftHanded = v;
            close.onClick.AddListener(() => ui.CloseOverlay()); reset.onClick.AddListener(ResetProgress);
        }

        protected override void OnShow() { var s = ProgressService.Settings; music.SetValueWithoutNotify(s.music); sfx.SetValueWithoutNotify(s.sfx); vibration.Set(s.vibration); reduced.Set(s.reducedEffects); left.Set(s.leftHanded); armed = false; resetLabel.text = "BORRAR PROGRESO"; reset.gameObject.SetActive(GameManager.Instance.State == GameState.Menu); }
        protected override void OnHide() => ProgressService.Save();

        void ResetProgress()
        {
            if (!armed) { armed = true; resetLabel.text = "¿SEGURO? TOCA OTRA VEZ"; Tween.Delay(resetLabel, 3f, () => { armed = false; resetLabel.text = "BORRAR PROGRESO"; }); return; }
            Tween.Kill(resetLabel); ProgressService.ResetAll(); ui.CloseOverlay(); GameManager.Instance.GoToMenu();
        }
    }
}
