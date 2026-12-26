using System.Text.RegularExpressions;

namespace EchoRunner
{
    /// <summary>Reglas del apodo público.</summary>
    public static class Nickname
    {
        public const int Min = 3, Max = 12; public const string Default = "Eco";
        static readonly Regex Allowed = new(@"^[A-Za-z0-9À-ÖØ-öø-ÿ_\-]+$");
        static readonly string[] Blocked = { "puta", "puto", "mierda", "gilipollas", "cabron", "maricon", "zorra", "nazi", "hitler", "fuck", "shit", "bitch", "nigger", "faggot", "cunt" };

        /// <summary>Devuelve null si vale, o la explicación para el jugador.</summary>
        public static string Problem(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length < Min) return $"Usa al menos {Min} caracteres";
            if (name.Length > Max) return $"Usa {Max} caracteres como máximo";
            if (!Allowed.IsMatch(name)) return "Solo letras, números, guion y guion bajo";
            string plain = Plain(name); foreach (var b in Blocked) if (plain.Contains(b)) return "Elige otro apodo";
            return null;
        }

        static string Plain(string s)
        {
            var sb = new System.Text.StringBuilder(); foreach (char c in s.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)) if (c >= 'a' && c <= 'z') sb.Append(c); else if (c == '0') sb.Append('o'); else if (c == '1') sb.Append('i'); else if (c == '3') sb.Append('e'); else if (c == '4') sb.Append('a');
            return sb.ToString();
        }

        /// <summary>El servicio añade "#1234" para distinguir apodos iguales. Solo se enseña en quien no ha elegido apodo.</summary>
        public static string Display(string full)
        {
            if (string.IsNullOrEmpty(full)) return Default; int i = full.LastIndexOf('#'); if (i <= 0) return full;
            string name = full.Substring(0, i); return name == Default ? Default + " " + full.Substring(i + 1) : name;
        }
    }
}
