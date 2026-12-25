using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class AchievementsScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] Button close; [SerializeField] Image[] icons; [SerializeField] TMP_Text[] titles, texts;
        void Awake() => close.onClick.AddListener(() => ui.CloseOverlay());
        protected override void OnShow()
        {
            for (int i = 0; i < icons.Length; i++) { bool has = ProgressService.Has((AchievementId)i); var t = ProgressService.AchievementTexts[i]; titles[i].text = t.title; texts[i].text = i == (int)AchievementId.Collector && !has ? $"{t.text} ({ProgressService.Data.shards}/25)" : t.text; icons[i].color = has ? new Color(1f, .82f, .35f) : new Color(1, 1, 1, .16f); titles[i].color = has ? Color.white : new Color(1, 1, 1, .6f); }
        }
    }
}
