using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeVoiceAssignment
    {
        private readonly NativeVoiceData data;
        private readonly object gate = new object();
        private const string Narrator = "de_DE-thorsten-high";
        private static readonly Dictionary<string,string> Fixed = new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["abelard"] = "de_DE-karlsson-low",
            ["idira"] = "de_DE-lila_hokuspokus-high",
            ["heinrix"] = "de_DE-audio_book-medium",
            ["solomorne"] = "de_DE-jarvis-high",
            ["jae"] = "de_DE-eva_k-x_low",
            ["argenta"] = "de_DE-ramona-low",
            ["cassia"] = "de_DE-kerstin-medium",
            ["kibellah"] = "de_DE-lila_hokuspokus-high",
            ["pasqal"] = "dii_de-DE",
            ["yrliet"] = "de_DE-kerstin-medium",
            ["eogann"] = "de_DE-pavoque-low",
            ["marazhai"] = "miro_de-DE",
            ["ulfar"] = "de_DE-jarvis-high",
        };
        private static readonly HashSet<string> Blocked = new HashSet<string>(StringComparer.Ordinal)
        {
            "mls_000",
            "mls_001",
            "mls_004",
            "mls_006",
            "mls_007",
            "mls_010",
            "mls_011",
            "mls_012",
            "mls_013",
            "mls_020",
            "mls_021",
            "mls_023",
            "mls_024",
            "mls_026",
            "mls_032",
            "mls_033",
            "mls_034",
            "mls_053",
            "mls_061",
            "mls_066",
            "mls_069",
            "mls_071",
            "mls_078",
            "mls_079",
            "mls_087",
            "mls_090",
            "mls_100",
            "mls_112",
            "mls_117",
            "mls_118",
            "mls_119",
            "mls_122",
            "mls_130",
            "mls_132",
            "mls_133",
            "mls_138",
            "mls_144",
            "mls_151",
            "mls_160",
            "mls_162",
            "mls_164",
            "mls_166",
            "mls_168",
            "mls_169",
            "mls_172",
            "mls_174",
            "mls_176",
            "mls_179",
            "mls_193",
            "mls_196",
            "mls_201",
            "mls_215",
            "mls_216",
            "mls_226",
            "mls_227",
            "mls_230",
        };
        private static readonly HashSet<string> Reviewed = new HashSet<string>(StringComparer.Ordinal)
        {
            "mls_003",
            "mls_004",
            "mls_005",
            "mls_007",
            "mls_008",
            "mls_009",
            "mls_011",
            "mls_012",
            "mls_014",
            "mls_015",
            "mls_017",
            "mls_018",
            "mls_020",
            "mls_023",
        };
        private static readonly HashSet<string> Named = new HashSet<string>(StringComparer.Ordinal)
        {
            "abel",
            "achilleas",
            "achilleas der folterer",
            "achilleas scalander",
            "adeline",
            "admiral saarhol",
            "aishara",
            "annis",
            "antonius",
            "anver",
            "anver cutter",
            "arbitrator bryce",
            "arbitrator clayton",
            "arbitrator stein",
            "astartia werserian",
            "aurelia orsellio",
            "aurora",
            "avrilla vent",
            "bernart",
            "bogul",
            "captain walz",
            "chief kastaes",
            "claudius",
            "diodas af irramon",
            "emelina",
            "enforcer bran",
            "enforcer holt",
            "enforcer hrotko",
            "enforcer klein",
            "enforcer neema",
            "enforcer sal",
            "falco",
            "glaito",
            "halbrandt",
            "inquisitor xavier calcazar",
            "izdrig batoshski",
            "jarub",
            "juvenna von valancius",
            "kunrad voigtvir",
            "laria voigtvir",
            "lord inquisitor xavier calcazar",
            "lord secundas",
            "lucius",
            "magos gillenia zetta",
            "magos tiberius mahla",
            "meister anjelio",
            "meister herimon",
            "menas",
            "muaran",
            "nomos",
            "octaviana",
            "pilot raquel",
            "ravor",
            "regina sauerback",
            "ruban khroshovach",
            "seberian",
            "sergeant janur",
            "sergeant malgar",
            "sergeant zarkov",
            "stavros",
            "stella",
            "stella neutrona",
            "tanakia",
            "tarzus",
            "tazarra",
            "theo orselio",
            "theodora",
            "theodora von valancius",
            "torra",
            "trazyn",
            "trazyn der unendliche",
            "uralon der grausame",
            "vedka dunawski",
            "yart",
            "zarkov",
        };
        private static readonly HashSet<string> Premium = new HashSet<string>(Fixed.Values.Concat(new[] { Narrator, "de_DE-glados-high", "de_DE-glados-turret-high" }), StringComparer.Ordinal);
        internal NativeVoiceAssignment(NativeVoiceData data) { this.data = data; }
        internal string Assign(string characterId, string gender = "unknown", string characterName = "")
        {
            if (string.IsNullOrWhiteSpace(characterId) || characterId.Length > 256) throw new ArgumentException("Invalid character_id");
            if (gender != "male" && gender != "female" && gender != "unknown" && gender != "robot") throw new ArgumentException("Invalid gender");
            string key = characterId.Trim();
            if (key == "__narrator__") return Narrator;
            string name = (string.IsNullOrEmpty(characterName) ? (key.StartsWith("NAME:", StringComparison.Ordinal) ? key.Substring(5) : "") : characterName).Trim().ToLowerInvariant().Replace("ß", "ss");
            lock (gate)
            {
                Fixed.TryGetValue(name, out var fixedId);
                if (fixedId == null)
                {
                    var matches = Fixed.Where(p => Regex.IsMatch(name, @"(?<![\p{L}\p{N}_])" + Regex.Escape(p.Key) + @"(?![\p{L}\p{N}_])")).Select(p => p.Value).Distinct(StringComparer.Ordinal).ToArray();
                    if (matches.Length == 1) fixedId = matches[0];
                }
                string chosen;
                if (fixedId != null && (gender == "unknown" || data.Profiles[fixedId].Gender == gender || data.Profiles[fixedId].Gender == "robot")) chosen = fixedId;
                else
                {
                    var candidates = data.Profiles.Values.Where(p => p.Id.StartsWith("mls_", StringComparison.Ordinal) && !Blocked.Contains(p.Id) && p.Gender == gender).Select(p => p.Id).ToArray();
                    if (Named.Contains(name) && (gender == "male" || gender == "female"))
                    {
                        var premium = data.Profiles.Values.Where(p => Premium.Contains(p.Id) && p.Gender == gender).Select(p => p.Id).ToArray();
                        if (premium.Length != 0) candidates = premium;
                    }
                    if (gender == "robot") candidates = new[] { "de_DE-glados-high", "dii_de-DE", "de_DE-glados-turret-high" };
                    if (candidates.Length == 0) candidates = data.Profiles.Values.Where(p => p.Id != Narrator && p.Gender == gender && !Blocked.Contains(p.Id)).Select(p => p.Id).ToArray();
                    if (candidates.Length == 0) throw new InvalidOperationException("No matching profiles");
                    if (data.Assignments.TryGetValue(key, out var previous) && candidates.Contains(previous, StringComparer.Ordinal)) return previous;
                    var preferred = candidates.Where(Reviewed.Contains).ToArray();
                    chosen = (preferred.Length == 0 ? candidates : preferred).OrderBy(id => data.Assignments.Values.Count(v => v == id)).ThenBy(id => id, StringComparer.Ordinal).First();
                }
                if (data.Assignments.TryGetValue(key, out var existing) && existing == chosen) return chosen;
                var updated = new Dictionary<string,string>(data.Assignments, StringComparer.Ordinal) { [key] = chosen };
                string tmp = Path.ChangeExtension(data.AssignmentPath, ".tmp");
                File.WriteAllText(tmp, JsonConvert.SerializeObject(updated, Formatting.Indented), new UTF8Encoding(false));
                if (File.Exists(data.AssignmentPath)) File.Replace(tmp, data.AssignmentPath, null);
                else File.Move(tmp, data.AssignmentPath);
                data.Assignments[key] = chosen;
                return chosen;
            }
        }
    }
}
