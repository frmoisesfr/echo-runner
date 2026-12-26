using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class MenuScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] Button play, levels, abyss, lab, settings, achievements, ranking; [SerializeField] TMP_Text playLabel, rankName, rankInfo, abyssInfo; [SerializeField] Image rankFill;

        void Awake()
        {
            play.onClick.AddListener(() => GameManager.Instance.PlayLevel(ProgressService.NextLevel(LevelManager.Instance.Catalog.Count))); levels.onClick.AddListener(() => ui.Show(ScreenId.Levels));
            abyss.onClick.AddListener(() => GameManager.Instance.PlayAbyss()); lab.onClick.AddListener(() => GameManager.Instance.PlayLab());
            settings.onClick.AddListener(() => ui.ShowOverlay(ScreenId.Settings)); achievements.onClick.AddListener(() => ui.ShowOverlay(ScreenId.Achievements)); ranking.onClick.AddListener(() => ui.ShowOverlay(ScreenId.Ranking));
        }

        protected override void OnShow()
        {
            int stars = ProgressService.TotalStars; playLabel.text = stars == 0 ? "JUGAR" : "CONTINUAR"; var r = ProgressService.Rank(ProgressService.Data.xp);
            rankName.text = r.name.ToUpperInvariant(); rankInfo.text = r.missing > 0 ? $"{ProgressService.Data.xp} XP · faltan {r.missing}" : $"{ProgressService.Data.xp} XP";
            abyssInfo.text = ProgressService.Data.abyssBest > 0 ? $"ABISMO · {ProgressService.Data.abyssBest}" : "ABISMO"; Tween.Kill(rankFill); Tween.To(rankFill, 1f, t => rankFill.fillAmount = r.progress * t, Ease.OutCubic, .5f);
        }
    }
}
