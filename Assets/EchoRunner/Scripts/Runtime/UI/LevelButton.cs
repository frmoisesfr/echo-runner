using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class LevelButton : MonoBehaviour
    {
        [SerializeField] Button button; [SerializeField] TMP_Text number, title; [SerializeField] Image line; [SerializeField] Image[] stars; [SerializeField] GameObject lockIcon, starRow; [SerializeField] CanvasGroup group; [SerializeField] Color starOn = new(1f, .82f, .35f), starOff = new(1, 1, 1, .16f); int index;
        void Awake() => button.onClick.AddListener(() => GameManager.Instance.PlayLevel(index));

        public void Bind(int i, LevelDefinition def, float delay)
        {
            index = i; bool open = ProgressService.IsUnlocked(i); int s = ProgressService.Stars(i); button.interactable = open; number.text = (i + 1).ToString(); number.gameObject.SetActive(open); lockIcon.SetActive(!open); starRow.SetActive(open);
            title.text = open ? def.title : "Bloqueado"; line.color = open ? def.waveColor : new Color(1, 1, 1, .14f); number.color = open ? Color.Lerp(def.waveColor, Color.white, .5f) : Color.gray; for (int k = 0; k < 3; k++) stars[k].color = k < s ? starOn : starOff;
            Tween.Kill(group); group.alpha = 0f; Tween.To(group, .35f, t => { group.alpha = Mathf.Clamp01(t); transform.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1f, t); }, Ease.OutBack, delay);
        }
    }
}
