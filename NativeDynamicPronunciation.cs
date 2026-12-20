using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // Pure, offline decision core. No production rules or automatic activation.
    internal static class NativeDynamicPronunciation
    {
        internal sealed class Candidate
        {
            internal readonly int Start, Length, Priority;
            internal readonly string Word, Ipa, RuleId, EvidenceId, Model;
            internal readonly bool Approved;
            internal Candidate(int start, int length, string word, string ipa, string ruleId,
                string evidenceId, string model, int priority, bool approved)
            { Start = start; Length = length; Word = word; Ipa = ipa; RuleId = ruleId;
              EvidenceId = evidenceId; Model = model; Priority = priority; Approved = approved; }
        }
        // Protected ranges must include ALL explicit and static matches, in original UTF-16 offsets.
        // Caller must supply a complete protection map before enabling this core.
        internal static string Apply(string text, string model, IEnumerable<Candidate> candidates,
            IReadOnlyList<(int Start, int End)> protectedRanges, bool enabled = false,
            CancellationToken token = default)
        {
            if (!enabled || text.Length == 0 || text.Length > 10000) return text;
            // Preserve explicit markers in original offsets; reject malformed syntax.
            var ranges = protectedRanges.ToList();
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
                ranges.Add((start, end + 2)); cursor = end + 2;
            }
            try
            {
                foreach (var p in protectedRanges)
                    if (p.Start < 0 || p.End <= p.Start || p.End > text.Length) return text;
                var valid = new List<Candidate>();
                int count = 0;
                foreach (var c in candidates)
                {
                    token.ThrowIfCancellationRequested();
                    if (++count > 2048) return text;
                    if (!c.Approved || c.Model != model || c.Priority < 1 || c.Priority > 2 ||
                        string.IsNullOrWhiteSpace(c.RuleId) || string.IsNullOrWhiteSpace(c.EvidenceId) ||
                        c.Start < 0 || c.Length <= 0 || c.Start > text.Length - c.Length ||
                        c.Word.Length != c.Length || string.CompareOrdinal(text, c.Start, c.Word, 0, c.Length) != 0 ||
                        !c.Word.All(char.IsLetter) || string.IsNullOrWhiteSpace(c.Ipa) || c.Ipa.Length > 256 ||
                        c.Ipa.Any(ch => char.IsControl(ch) || ch == '[' || ch == ']' || ch == '|')) continue;
                    int end = c.Start + c.Length;
                    if ((c.Start > 0 && Joined(text[c.Start - 1])) || (end < text.Length && Joined(text[end]))) continue;
                    if (ranges.Any(p => c.Start < p.End && end > p.Start)) continue;
                    valid.Add(c);
                }
                // Any overlapping distinct span is ambiguous; reject both, even at different priorities.
                var accepted = new List<Candidate>();
                foreach (var g in valid.GroupBy(c => (c.Start, c.Length)))
                {
                    token.ThrowIfCancellationRequested();
                    if (valid.Any(c => (c.Start != g.Key.Start || c.Length != g.Key.Length) &&
                        c.Start < g.Key.Start + g.Key.Length && c.Start + c.Length > g.Key.Start)) continue;
                    int priority = g.Min(c => c.Priority);
                    var best = g.Where(c => c.Priority == priority).ToArray();
                    if (best.Select(c => c.Ipa).Distinct(StringComparer.Ordinal).Count() == 1) accepted.Add(best[0]);
                }
                var result = new StringBuilder(text.Length);
                int offset = 0;
                foreach (var c in accepted.OrderBy(c => c.Start))
                {
                    result.Append(text, offset, c.Start - offset);
                    result.Append("[[ipa:").Append(c.Word).Append('|').Append(c.Ipa).Append("]]");
                    offset = c.Start + c.Length;
                }
                result.Append(text, offset, text.Length - offset);
                return result.ToString();
            }
            catch (OperationCanceledException) { throw; }
            catch (ArgumentException) { return text; }
            catch (InvalidOperationException) { return text; }
        }
        internal static bool Joined(char ch) => char.IsLetterOrDigit(ch) || char.IsSurrogate(ch) ||
            ch == '_' || ch == '\'' || ch == '’' || char.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.DashPunctuation ||
            char.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.NonSpacingMark ||
            char.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.SpacingCombiningMark ||
            char.GetUnicodeCategory(ch) == System.Globalization.UnicodeCategory.EnclosingMark;
    }
}
