using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Victoria: estrellas una a una, objetivos, experiencia y siguiente paso.</summary>
    public class ResultScreen : UIScreen
    {
        [SerializeField] Button next, retry, menu; [SerializeField] TMP_Text title, nextLabel, xpText, rankText; [SerializeField] Image[] stars; [SerializeField] TMP_Text[] goalTexts, goalValues; [SerializeField] Image[] goalChecks; [SerializeField] Image rankFill; [SerializeField] GameObject record;
        [Header("Clasificación")] [SerializeField] UIManager ui; [SerializeField] Button ranking; [SerializeField] TMP_Text rankingLabel;
        static readonly Color On = new(1f, .82f, .35f), Off = new(1, 1, 1, .13f), Good = new(.4f, 1f, .72f);

        void Awake() { next.onClick.AddListener(() => GameManager.Instance.Next()); retry.onClick.AddListener(() => GameManager.Instance.Retry()); menu.onClick.AddListener(() => GameManager.Instance.GoToMenu(GameManager.Instance.Mode == GameMode.Campaign ? ScreenId.Levels : ScreenId.Menu)); ranking.onClick.AddListener(() => { RankingScreen.OpenAt = GameManager.Instance.LevelIndex; ui.ShowOverlay(ScreenId.Ranking); }); }

        void OnEnable() => RankingService.Changed += ShowRanking;
        void OnDisable() => RankingService.Changed -= ShowRanking;

        /// <summary>El envío termina después de abrirse la pantalla: el texto se actualiza solo.</summary>
        void ShowRanking()
        {
            string text = RankingService.State switch
            {
                SubmitState.Sending => "Enviando puntuación…",
                SubmitState.Done => $"{RankingRow.Number(RankingService.Points)} puntos · {RankingService.LevelRank}º del nivel",
                SubmitState.Rejected => "Partida no válida para la clasificación",
                SubmitState.Offline => "Sin conexión: esta partida no puntúa",
                _ => "Ver clasificación"
            };
            rankingLabel.text = text; rankingLabel.color = RankingService.State == SubmitState.Done ? RankingScreen.LeagueColor(RankingService.League) : Color.white;
        }

        static string Clock(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

        protected override void OnShow()
        {
            var r = GameManager.Instance.LastResult; title.text = r.title.ToUpperInvariant(); bool abyss = GameManager.Instance.Mode == GameMode.Endless; nextLabel.text = abyss ? "DESCENDER" : r.hasNext ? "SIGUIENTE" : "NIVELES"; record.SetActive(r.newRecord); ranking.gameObject.SetActive(!abyss); ShowRanking();
            Goal(0, "Escapar del laberinto", Clock(r.time), true); Goal(1, $"Usar {r.parPulses} pulsos o menos", r.pulses.ToString(), r.pulseStar); Goal(2, "Que no te persigan", r.detections == 0 ? "Perfecto" : r.detections + (r.detections == 1 ? " vez" : " veces"), r.stealthStar);
            bool[] earned = { true, r.pulseStar, r.stealthStar }; int shown = 0;
            for (int i = 0; i < 3; i++)
            {
                var s = stars[i]; Tween.Kill(s); s.color = Off; s.rectTransform.localScale = Vector3.one; if (i >= r.stars) continue; int k = shown++;
                Tween.Delay(s, .55f + k * .32f, () =>
                {
                    s.color = On; AudioManager.Play(Sfx.Star, 1f, 0f); HapticService.Light(); FxDirector.Pulse(.4f); Tween.To(s, .6f, t => { s.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, t); s.rectTransform.localRotation = Quaternion.Euler(0, 0, (1f - t) * 60f); }, Ease.OutBack);
                });
            }
            int xp = ProgressService.Data.xp; var a = ProgressService.Rank(Mathf.Max(0, xp - r.xp)); var b = ProgressService.Rank(xp); float from = a.name == b.name ? a.progress : 0f; rankText.text = b.name.ToUpperInvariant();
            Tween.Kill(rankFill); Tween.To(rankFill, 1.1f, t => { rankFill.fillAmount = Mathf.Lerp(from, b.progress, t); xpText.text = $"+{Mathf.RoundToInt(r.xp * t)} XP"; }, Ease.OutCubic, 1.3f); xpText.text = "+0 XP"; rankFill.fillAmount = from;
        }

        void Goal(int i, string text, string value, bool ok) { goalTexts[i].text = text; goalValues[i].text = value; goalChecks[i].color = ok ? Good : Off; goalTexts[i].color = ok ? Color.white : new Color(1, 1, 1, .55f); goalValues[i].color = ok ? Good : new Color(1, 1, 1, .55f); }
    }
}
