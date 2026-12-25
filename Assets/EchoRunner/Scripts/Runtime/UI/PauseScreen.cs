using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class PauseScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] Button resume, retry, settings, menu;
        void Awake() { resume.onClick.AddListener(() => GameManager.Instance.Resume()); retry.onClick.AddListener(() => GameManager.Instance.Retry()); settings.onClick.AddListener(() => ui.ShowOverlay(ScreenId.Settings)); menu.onClick.AddListener(() => GameManager.Instance.GoToMenu()); }
    }
}
