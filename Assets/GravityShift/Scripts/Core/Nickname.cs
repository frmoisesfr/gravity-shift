using System;
using System.Globalization;
using System.Text;

namespace GravityShift.Core
{
    /// <summary>Apodos del ranking: qué se admite, cómo se muestran y propuestas al azar.</summary>
    public static class Nickname
    {
        public const int Min = 3, Max = 12;

        static readonly string[] First = { "Robo", "Turbo", "Mega", "Astro", "Nano", "Giro", "Cosmo", "Pixel", "Super", "Luna", "Rayo", "Nova" };
        static readonly string[] Second = { "Pop", "Flip", "Zas", "Bit", "Gato", "Tuerca", "Muelle", "Pez", "Kiwi", "Trueno", "Salto", "Panda" };

        // Filtro básico. Se compara sin acentos, sin separadores y con los números leídos como letras.
        static readonly string[] Blocked =
        {
            "puta", "puto", "mierd", "polla", "cono_", "coño", "joder", "follar", "cabron", "marica", "maricon", "zorra", "verga", "pendej",
            "culero", "gilipoll", "subnormal", "violador", "nazi", "hitler", "fuck", "shit", "bitch", "cunt", "nigg", "fagg", "porn",
            "whore", "slut", "rapist", "penis", "vagina", "dick_", "sexo"
        };

        /// <summary>Quita lo que no se puede usar y recorta.</summary>
        public static string Clean(string text)
        {
            var b = new StringBuilder();
            foreach (char c in text ?? "")
                if (b.Length < Max && (c == '_' || c < 0x180 && char.IsLetterOrDigit(c))) b.Append(c);
            return b.ToString();
        }

        public static bool Allowed(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length < Min || name.Length > Max || Clean(name) != name) return false;
            string plain = Plain(name), marked = plain + "_";
            foreach (string word in Blocked)
            {
                // Con «_» final la palabra solo se bloquea si el apodo termina en ella.
                bool ending = word.EndsWith("_", StringComparison.Ordinal);
                if (ending ? marked.EndsWith(word, StringComparison.Ordinal) : plain.Contains(Plain(word))) return false;
            }
            return true;
        }

        static string Plain(string text)
        {
            var b = new StringBuilder();
            foreach (char c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == '_') continue;
                int leet = "013457".IndexOf(c);
                b.Append(leet < 0 ? c : "oieast"[leet]);
            }
            return b.ToString();
        }

        /// <summary>Unity añade «#1234» a los nombres. Se oculta, y también los apodos que no pasan el filtro.</summary>
        public static string Display(string full)
        {
            if (string.IsNullOrEmpty(full)) return "Robot";
            int hash = full.LastIndexOf('#');
            string name = hash > 0 ? full.Substring(0, hash) : full;
            return Allowed(name) ? name : "Robot" + (hash > 0 ? Clean(full.Substring(hash + 1)) : "");
        }

        public static string Suggest(int seed)
        {
            var rng = new Rng(unchecked((uint)seed));
            string name = First[rng.Range(0, First.Length)] + Second[rng.Range(0, Second.Length)];
            string number = rng.Range(10, 100).ToString();
            return name.Length + number.Length <= Max ? name + number : name;
        }
    }
}
