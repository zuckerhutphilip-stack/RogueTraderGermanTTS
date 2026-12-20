using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace RogueTraderGermanTTS
{
    internal static class NativeTextPreparation
    {
        private static readonly Regex Canonical = new Regex(@"\AM{0,3}(?:CM|CD|D?C{0,3})(?:XC|XL|L?X{0,3})(?:IX|IV|V?I{0,3})\z");
        private const string Word = @"[\p{L}\p{N}_]";
        private static readonly Regex Roman = new Regex(@"(?<![\p{L}\p{N}_-])([A-ZÄÖÜ][a-zäöüß]+)([ \t]+)([IVXLCDM]+)(?![\p{L}\p{N}_-])");
        private static readonly HashSet<string> SingleContext = new HashSet<string>(StringComparer.Ordinal)
        { "Aion", "Sektor", "Planet", "Kapitel", "Akt", "Deck", "Stufe", "Ebene", "Mark" };
        private static int Value(char c) => c switch
        { 'I' => 1, 'V' => 5, 'X' => 10, 'L' => 50, 'C' => 100, 'D' => 500, 'M' => 1000, _ => throw new ArgumentException("Invalid Roman numeral") };

        internal sealed class Prepared
        {
            private readonly Dictionary<string, string> rules;
            private readonly Regex? matcher;

            internal Prepared(IReadOnlyDictionary<string, string> dictionary)
            {
                rules = dictionary.ToDictionary(k => k.Key, k => k.Value, StringComparer.Ordinal);
                if (rules.Count != 0)
                {
                    string alternatives = string.Join("|", rules.Keys.OrderByDescending(k => k.Length).ThenBy(k => k, StringComparer.Ordinal).Select(Regex.Escape));
                    matcher = new Regex("(?<!" + Word + ")(?:" + alternatives + ")(?!" + Word + ")", RegexOptions.CultureInvariant);
                }
            }

            internal string NormalizeDynamic(string text, string model, NativeVerifiedPronunciation? verified,
                IEnumerable<NativeDynamicPronunciation.Candidate> candidates, bool enabled = false,
                System.Threading.CancellationToken token = default)
                => NormalizeCore(text, verified, model, candidates, enabled, token);

            internal string Normalize(string text, NativeVerifiedPronunciation? verified = null)
                => NormalizeCore(text, verified, "", Array.Empty<NativeDynamicPronunciation.Candidate>(), false, default);

            private string NormalizeCore(string text, NativeVerifiedPronunciation? verified, string model,
                IEnumerable<NativeDynamicPronunciation.Candidate> candidates, bool enabled,
                System.Threading.CancellationToken token)
            {
                // Protect explicit markers and general replacements, not the entire text.
                // Malformed marker syntax is passed through unchanged.
                var protectedSpans = new List<(int Start, int End, string Value)>();
                int cursor = 0;
                while (cursor < text.Length)
                {
                    int start = text.IndexOf("[[", cursor, StringComparison.Ordinal);
                    int stray = text.IndexOf("]]", cursor, StringComparison.Ordinal);
                    if (stray >= 0 && (start < 0 || stray < start)) return text;
                    if (start < 0) break;
                    int end = text.IndexOf("]]", start + 2, StringComparison.Ordinal);
                    int nested = text.IndexOf("[[", start + 2, StringComparison.Ordinal);
                    if (end < 0 || (nested >= 0 && nested < end)) return text;
                    end += 2;
                    protectedSpans.Add((start, end, text.Substring(start, end - start)));
                    cursor = end;
                }
                var spans = new List<(int Start, int End, string Value)>(protectedSpans);
                if (matcher != null)
                    foreach (Match match in matcher.Matches(text))
                    {
                        int end = match.Index + match.Length;
                        if (!protectedSpans.Any(p => match.Index < p.End && end > p.Start))
                            spans.Add((match.Index, end, rules[match.Value]));
                    }
                if (enabled)
                {
                    var bounded = candidates.Take(2049).ToArray();
                    if (bounded.Length > 2048) enabled = false;
                    candidates = bounded.Where(c => c.Start >= 0 && c.Length > 0 && c.Start <= text.Length-c.Length &&
                        (c.Start == 0 || !NativeDynamicPronunciation.Joined(text[c.Start-1])) &&
                        (c.Start+c.Length == text.Length || !NativeDynamicPronunciation.Joined(text[c.Start+c.Length]))).ToArray();
                }
                var result = new System.Text.StringBuilder(text.Length);
                int offset = 0;
                void Gap(int end)
                {
                    if (end <= offset) return;
                    string normalized = NormalizeRomans(text.Substring(offset, end - offset));
                    // Keep original adjacent characters for the model's token-boundary checks.
                    string left = offset == 0 ? "" : text.Substring(offset - 1, 1);
                    string right = end == text.Length ? "" : text.Substring(end, 1);
                    string baseline = verified == null ? normalized : verified.ApplyGap(normalized, left, right);
                    if (!enabled || normalized != text.Substring(offset, end - offset)) { result.Append(baseline); return; }
                    // Split model matches into protected spans; never re-run static rules on inserted IPA.
                    int local = offset;
                    var matches = verified == null ? Array.Empty<(int Start,int End,string Value)>() : verified.GapSpans(normalized, left, right).ToArray();
                    void DynamicGap(int stop)
                    {
                        if (stop <= local) return;
                        int from = local;
                        var shifted = candidates.Where(c => c.Start >= from && c.Length > 0 && c.Start <= stop - c.Length)
                            .Select(c => new NativeDynamicPronunciation.Candidate(c.Start-from,c.Length,c.Word,c.Ipa,c.RuleId,c.EvidenceId,c.Model,c.Priority,c.Approved));
                        result.Append(NativeDynamicPronunciation.Apply(text.Substring(from,stop-from),model,shifted,Array.Empty<(int,int)>(),true,token));
                    }
                    foreach (var m in matches) { DynamicGap(offset+m.Start); result.Append(m.Value); local=offset+m.End; }
                    DynamicGap(end);
                }
                foreach (var span in spans.OrderBy(p => p.Start))
                {
                    Gap(span.Start);
                    result.Append(span.Value);
                    offset = span.End;
                }
                Gap(text.Length);
                return result.ToString();
            }
        }

        private static string NormalizeRomans(string text)
        {
            return Roman.Replace(text, m =>
            {
                string name = m.Groups[1].Value, roman = m.Groups[3].Value;
                if (!Canonical.IsMatch(roman) || (roman.Length == 1 && !SingleContext.Contains(name))) return m.Value;
                int value = 0;
                for (int i = 0; i < roman.Length; i++)
                {
                    int n = Value(roman[i]);
                    value += i + 1 < roman.Length && n < Value(roman[i + 1]) ? -n : n;
                }
                return name + m.Groups[2].Value + value.ToString(CultureInfo.InvariantCulture);
            });
        }

        internal static string Normalize(string text, IReadOnlyDictionary<string, string>? dictionary = null)
            => dictionary == null ? NormalizeRomans(text) : new Prepared(dictionary).Normalize(text);
    }
}
