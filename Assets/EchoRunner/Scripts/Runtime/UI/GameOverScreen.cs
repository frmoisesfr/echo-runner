using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class GameOverScreen : UIScreen
    {
        [SerializeField] Button retry, menu; [SerializeField] TMP_Text tip;
        static readonly string[] Tips =
        {
            "Inclina el joystick a medias para caminar en sigilo: los enemigos no oirán tus pasos.", "Un pulso cargado enseña el doble de terreno, pero también se oye el doble de lejos.", "Los enemigos van al lugar del sonido, no hacia ti. Emite un pulso y cambia de camino.",
            "Un muro entre tú y un enemigo le impide sentir tus pasos.", "Lanza un señuelo en dirección contraria y cruza mientras investigan.", "La vista previa del principio es tu mejor mapa: busca primero el camino al portal.", "Los cazadores dormidos no se mueven si no haces ruido cerca."
        };
        void Awake() { retry.onClick.AddListener(() => GameManager.Instance.Retry()); menu.onClick.AddListener(() => GameManager.Instance.GoToMenu()); }
        protected override void OnShow() => tip.text = Tips[Random.Range(0, Tips.Length)];
    }
}
