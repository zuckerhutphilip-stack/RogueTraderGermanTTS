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

        internal static string Normalize(string text, IReadOnlyDictionary<string, string>? dictionary = null)
        {
            text = Roman.Replace(text, m =>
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
            if (dictionary != null && dictionary.Count != 0)
            {
                string alternatives = string.Join("|", dictionary.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape));
                text = Regex.Replace(text, "(?<!" + Word + ")(?:" + alternatives + ")(?!" + Word + ")", m => dictionary[m.Value]);
            }
            return text;
        }
    }
}
