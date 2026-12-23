using System.Text;

namespace OrbitalDesk
{
    /// <summary>
    /// PICO Spatial exports UI text with a static (ASCII) font atlas, so anything shown on a
    /// panel is normalised to printable ASCII: smart punctuation is mapped, accents are
    /// stripped where possible, and other characters are dropped.
    /// </summary>
    public static class TextSanitizer
    {
        public static string ToAscii(string s)
        {
            if (string.IsNullOrEmpty(s)) return s ?? "";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s.Normalize(NormalizationForm.FormD))
            {
                if (c == '\n' || (c >= 32 && c < 127))
                {
                    sb.Append(c);
                    continue;
                }
                switch (c)
                {
                    case '\t': sb.Append("  "); break;
                    case '\u2018': case '\u2019': case '\u201A': case '\u2032': sb.Append('\''); break;
                    case '\u201C': case '\u201D': case '\u201E': case '\u2033': sb.Append('"'); break;
                    case '\u2013': case '\u2014': case '\u2212': case '\u2010': case '\u2011': sb.Append('-'); break;
                    case '\u2026': sb.Append("..."); break;
                    case '\u2022': case '\u00B7': case '\u25CF': case '\u25AA': sb.Append('-'); break;
                    case '\u2192': sb.Append("->"); break;
                    case '\u2190': sb.Append("<-"); break;
                    case '\u2713': case '\u2714': case '\u2705': sb.Append("[x]"); break;
                    case '\u00A0': case '\u2009': case '\u202F': sb.Append(' '); break;
                    case '\u00D7': sb.Append('x'); break;
                    case '\u00B0': sb.Append(" deg"); break;
                    case '\u00DF': sb.Append("ss"); break;
                    case '\u00E6': sb.Append("ae"); break;
                    case '\u00C6': sb.Append("AE"); break;
                    case '\u00F8': sb.Append('o'); break;
                    case '\u00D8': sb.Append('O'); break;
                    case '\u20AC': sb.Append("EUR"); break;
                    case '\u00A3': sb.Append("GBP"); break;
                    default:
                        // Combining accents (after FormD) and everything else are dropped.
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
