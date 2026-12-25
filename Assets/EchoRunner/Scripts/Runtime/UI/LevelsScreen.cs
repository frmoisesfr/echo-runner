using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class LevelsScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] LevelButton buttonPrefab; [SerializeField] RectTransform grid; [SerializeField] Button back; [SerializeField] TMP_Text total;
        LevelButton[] items;
        void Awake() => back.onClick.AddListener(() => ui.Show(ScreenId.Menu));

        protected override void OnShow()
        {
            var cat = LevelManager.Instance.Catalog;
            if (items == null) { items = new LevelButton[cat.Count]; for (int i = 0; i < items.Length; i++) items[i] = Instantiate(buttonPrefab, grid); }
            total.text = $"{ProgressService.TotalStars} / {cat.Count * 3}"; for (int i = 0; i < items.Length; i++) items[i].Bind(i, cat.levels[i], .1f + i * .035f);
        }
    }
}
