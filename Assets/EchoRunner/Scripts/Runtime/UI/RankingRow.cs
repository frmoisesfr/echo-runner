using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Una fila de la clasificación.</summary>
    public class RankingRow : MonoBehaviour
    {
        [SerializeField] TMP_Text rank, player, score; [SerializeField] Image league, background;
        static readonly NumberFormatInfo Format = new() { NumberGroupSeparator = ".", NumberDecimalDigits = 0 };
        public static string Number(int n) => n.ToString("N0", Format);

        public void Set(RankRow r, bool champion = false)
        {
            rank.text = (champion ? "T" : "") + r.rank; player.text = r.name; score.text = Number(r.score); league.color = RankingScreen.LeagueColor(r.league);
            rank.color = champion || r.rank <= 3 ? RankingScreen.Gold : new Color(.62f, .74f, .86f); background.color = r.mine ? new Color(.22f, .80f, .95f, .22f) : new Color(1f, 1f, 1f, .045f);
        }
    }
}
