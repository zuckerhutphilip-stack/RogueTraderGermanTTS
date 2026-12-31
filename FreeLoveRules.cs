using System;
using System.Collections.Generic;

namespace RogueTraderGermanTTS
{
    internal enum FreeLoveGender { Unknown, Male, Female }

    internal static class FreeLoveRules
    {
        // IDs of the game's individual PcMale/PcFemale conditions in the
        // Cassia and Heinrix romance conversations. Other gender checks
        // retain their original meaning.
        private static readonly HashSet<string> CassiaMaleChecks = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "a3caa15ba5774d3ca3f1df3c6fdd7f72",
            "ff4edc43bf6f499e87c6aff6c1d1d13e",
            "1ad1e9a9a3174e02accc1628dafa5add",
            "dd5b2eb064fe4405994caa941c71b688",
            "8be4fcf2a36c4a1d81aa9eaee11271d4",
            "9733c499042d40e080c2c7f19a0d3bdc",
            "24c3a57f517949f1a7d1dee395413603"
        };
        private static readonly HashSet<string> HeinrixFemaleChecks = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "baa12a4e58a2472e9a8316f38530d3ca",
            "cc66527191604bd2b1e30ca977561aa7",
            "669633a60e0042cbb11da4c6ac122127",
            "187202c344e14e6ab98aa3bb186e88dd"
        };

        internal static bool IsRomanceCheck(string? elementName, FreeLoveGender required, FreeLoveGender player)
        {
            if (string.IsNullOrEmpty(elementName)) return false;
            int separator = elementName!.LastIndexOf('$');
            if (separator < 0 || !Guid.TryParse(elementName.Substring(separator + 1), out Guid id)) return false;
            string key = id.ToString("N");
            return (required == FreeLoveGender.Male && player == FreeLoveGender.Female && CassiaMaleChecks.Contains(key))
                || (required == FreeLoveGender.Female && player == FreeLoveGender.Male && HeinrixFemaleChecks.Contains(key));
        }

        internal static string Rewrite(string? blueprintId, string text, FreeLoveGender player)
        {
            if (string.IsNullOrEmpty(blueprintId) || string.IsNullOrEmpty(text)) return text;
            // These passages use a fixed gender in the German localization.
            // The game's {mf|...|...} templates already use the actual player.
            if (player == FreeLoveGender.Male && string.Equals(blueprintId, "d6ddb14975de4fbbb34a3aaa1e300d0b", StringComparison.OrdinalIgnoreCase))
                return text.Replace("Qualitäten anderer Frauen", "Qualitäten anderer Männer");
            if (player == FreeLoveGender.Female && string.Equals(blueprintId, "c3641afb60904d0ab65ba492b225bd6a", StringComparison.OrdinalIgnoreCase))
                return text.Replace("meinen geliebten Gatten", "meine geliebte Gattin");
            return text;
        }
    }
}
