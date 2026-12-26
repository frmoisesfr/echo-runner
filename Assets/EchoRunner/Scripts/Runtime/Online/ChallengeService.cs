using System;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>
    /// Retos entre amigos: un enlace con nivel, puntos y apodo. No pasa por el servidor, así que solo sirve de objetivo:
    /// la puntuación de quien juega se valida igual que siempre.
    /// </summary>
    public static class ChallengeService
    {
        public struct Challenge { public int level, points; public string name; }
        const string PublicUrl = "https://frmoisesfr.github.io/echo-runner/"; public const int MaxPoints = 10000; public const string Anonymous = "Un amigo";

        /// <summary>Reto recibido por enlace y todavía sin contestar.</summary>
        public static Challenge? Pending;
        /// <summary>Reto aceptado: sigue activo hasta superarlo o cerrar el juego.</summary>
        public static Challenge? Active;
        /// <summary>Ya superado: se retira al empezar la siguiente partida.</summary>
        public static bool Beaten;
        /// <summary>Marca propia que se va a compartir.</summary>
        public static Challenge Outgoing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init() { Active = null; Beaten = false; Pending = Parse(Application.absoluteURL); if (Pending.HasValue) WebShare.ClearQuery(); }

        public static Challenge? For(int level) => Active.HasValue && Active.Value.level == level ? Active : null;

        /// <summary>Formato: ?reto=nivel-puntos-apodo, con el nivel desde 1.</summary>
        public static string Query(Challenge c) => $"?reto={c.level + 1}-{c.points}" + (string.IsNullOrEmpty(c.name) ? "" : "-" + Uri.EscapeDataString(c.name));

        public static string Link(Challenge c)
        {
            string page = Application.absoluteURL; int cut = page.IndexOfAny(new[] { '?', '#' }); if (cut >= 0) page = page.Substring(0, cut);
            return (page.StartsWith("http") ? page : PublicUrl) + Query(c);
        }

        /// <summary>El enlace puede venir manipulado: lo que no encaja se descarta, y un apodo no permitido no se enseña.</summary>
        public static Challenge? Parse(string url)
        {
            int q = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?'); if (q < 0) return null;
            foreach (var pair in url.Substring(q + 1).Split('#')[0].Split('&'))
            {
                if (!pair.StartsWith("reto=")) continue; var p = pair.Substring(5).Split(new[] { '-' }, 3);
                if (p.Length < 2 || !int.TryParse(p[0], out int level) || !int.TryParse(p[1], out int points) || level < 1 || level > 99 || points < 1 || points > MaxPoints) return null;
                string name = p.Length > 2 ? Uri.UnescapeDataString(p[2]) : ""; return new Challenge { level = level - 1, points = points, name = Nickname.Problem(name) == null ? name : Anonymous };
            }
            return null;
        }
    }
}
