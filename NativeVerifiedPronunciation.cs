using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace RogueTraderGermanTTS
{
    // Exact-case, single-token rules only. No application to MLS or untested models.
    internal sealed class NativeVerifiedPronunciation
    {
        private readonly Dictionary<string, string> rules;
        private readonly Regex matcher;
        internal NativeVerifiedPronunciation(IReadOnlyDictionary<string, string> approved)
        {
            rules = approved.ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
            if (rules.Count == 0) throw new InvalidDataException("Leere Testregeln");
            foreach (var pair in rules)
            {
                string prefix = "[[ipa:" + pair.Key + "|";
                if (!Regex.IsMatch(pair.Key, @"\A\p{L}+\z") || !pair.Value.StartsWith(prefix, StringComparison.Ordinal) ||
                    !pair.Value.EndsWith("]]", StringComparison.Ordinal) || pair.Value.Length <= prefix.Length + 2 ||
                    pair.Value.Substring(prefix.Length, pair.Value.Length - prefix.Length - 2).IndexOfAny(new[] {'[', ']', '|', '\r', '\n', '\0'}) >= 0)
                    throw new InvalidDataException("Ungueltige Testregel: " + pair.Key);
            }
            const string joined = @"[\p{L}\p{M}\p{N}\p{Pd}_'’]";
            string keys = string.Join("|", rules.Keys.OrderByDescending(x => x.Length).ThenBy(x => x, StringComparer.Ordinal).Select(Regex.Escape));
            matcher = new Regex("(?<!" + joined + ")(?:" + keys + ")(?!" + joined + ")", RegexOptions.CultureInvariant);
        }
        internal static NativeVerifiedPronunciation? ForModel(IReadOnlyDictionary<string, NativeVerifiedPronunciation> rules, string model)
            => rules.TryGetValue(model, out var selected) ? selected : null;
        internal bool HasMatch(string text) => matcher.IsMatch(text);
        internal string Apply(string text) => matcher.Replace(text, m => rules[m.Value]);
        internal IEnumerable<(int Start,int End,string Value)> GapSpans(string text,string left,string right)
        {
            foreach (Match m in matcher.Matches(left+text+right))
                if (m.Index >= left.Length && m.Index+m.Length <= left.Length+text.Length)
                    yield return (m.Index-left.Length,m.Index-left.Length+m.Length,rules[m.Value]);
        }
        internal string ApplyGap(string text, string left, string right)
        {
            string context = left + text + right;
            int start = left.Length, end = start + text.Length;
            var result = new System.Text.StringBuilder(text.Length);
            int offset = start;
            foreach (Match match in matcher.Matches(context))
            {
                if (match.Index < start || match.Index + match.Length > end) continue;
                result.Append(context, offset, match.Index - offset);
                result.Append(rules[match.Value]);
                offset = match.Index + match.Length;
            }
            result.Append(context, offset, end - offset);
            return result.ToString();
        }
        internal static string HashBytes(byte[] bytes)
        {
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        internal static string HashFile(string path)
        {
            using var stream = File.OpenRead(path);
            using var sha = SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }
    }
}
