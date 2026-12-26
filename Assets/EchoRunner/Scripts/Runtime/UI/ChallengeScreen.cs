using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Reto entre amigos. Si hay uno recibido, permite aceptarlo; si no, comparte la marca propia.</summary>
    public class ChallengeScreen : UIScreen
    {
        [SerializeField] UIManager ui; [SerializeField] TMP_Text title, points, body; [SerializeField] GameObject incoming, outgoing;
        [SerializeField] Button accept, reject, whatsapp, copy, more, close; [SerializeField] TMP_Text copyLabel;
        ChallengeService.Challenge challenge;

        void Awake()
        {
            accept.onClick.AddListener(() => { ChallengeService.Active = challenge; ChallengeService.Beaten = false; ChallengeService.Pending = null; ui.CloseOverlay(); GameManager.Instance.PlayLevel(challenge.level); });
            reject.onClick.AddListener(() => { ChallengeService.Pending = null; ui.CloseOverlay(); });
            whatsapp.onClick.AddListener(() => WebShare.Open("https://wa.me/?text=" + Uri.EscapeDataString(Message)));
            copy.onClick.AddListener(() => { WebShare.Copy(Message); copyLabel.text = "¡COPIADO!"; }); more.onClick.AddListener(() => WebShare.Native(Message)); close.onClick.AddListener(() => ui.CloseOverlay());
        }

        string LevelName => $"{challenge.level + 1} · {LevelManager.Instance.Catalog.levels[challenge.level].title}";
        string Message => $"He hecho {RankingRow.Number(challenge.points)} puntos en el nivel {LevelName} de Echo Runner. ¿Me superas? {ChallengeService.Link(challenge)}";

        protected override void OnShow()
        {
            bool received = ChallengeService.Pending.HasValue; challenge = received ? ChallengeService.Pending.Value : ChallengeService.Outgoing; incoming.SetActive(received); outgoing.SetActive(!received);
            title.text = received ? $"{challenge.name.ToUpperInvariant()} TE RETA" : "RETA A UN AMIGO"; points.text = RankingRow.Number(challenge.points);
            body.text = received ? $"Supera estos puntos en el nivel\n{LevelName}" : $"Tu mejor marca de la semana en\n{LevelName}\nEl enlace abre este mismo nivel."; copyLabel.text = "COPIAR"; more.gameObject.SetActive(WebShare.HasNative);
        }
    }
}
