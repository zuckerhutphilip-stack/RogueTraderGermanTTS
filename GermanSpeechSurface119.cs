using System.Text;
using System.Text.RegularExpressions;

namespace RogueTraderGermanTTS
{
    // Applied only to speech input, never to the game's displayed text.
    internal static class GermanSpeechSurface119
    {
        private static readonly Regex Vox = new Regex(@"(?<![\p{L}\p{N}_])Vox(?![\p{L}\p{N}_])", RegexOptions.CultureInvariant);
        private static readonly Regex Dash = new Regex(@"(?<=\S)[ \t]+[–—-][ \t]+(?=\S)", RegexOptions.CultureInvariant);
        private static readonly Regex LeadingDash = new Regex(@"\A[ \t]+[–—-][ \t]+(?=\S)", RegexOptions.CultureInvariant);

        internal static string Prepare(string text, bool ipa = false)
        {
            var result = new StringBuilder(text.Length);
            int position = 0;
            while (position < text.Length)
            {
                int square = text.IndexOf("[[", position, System.StringComparison.Ordinal);
                int curly = text.IndexOf("{{", position, System.StringComparison.Ordinal);
                int start = square < 0 ? curly : curly < 0 ? square : System.Math.Min(square, curly);
                if (start < 0) { result.Append(Plain(text.Substring(position), position > 0, ipa)); break; }
                result.Append(Plain(text.Substring(position, start - position), position > 0, ipa));
                string close = start == square ? "]]" : "}}";
                int end = text.IndexOf(close, start + 2, System.StringComparison.Ordinal);
                if (end < 0) { result.Append(text.Substring(start)); break; }
                end += 2;
                result.Append(text.Substring(start, end - start));
                position = end;
            }
            return result.ToString();
        }

        private static string Plain(string text, bool followsMarker, bool ipa)
        {
            text = Vox.Replace(text, ipa ? "[[ipa:Woks|vɔks]]" : "Woks");
            if (followsMarker) text = LeadingDash.Replace(text, ", ");
            return Dash.Replace(text, m => m.Index > 0 && ",;:!?".IndexOf(text[m.Index - 1]) >= 0 ? " " : ", ");
        }
    }
}
