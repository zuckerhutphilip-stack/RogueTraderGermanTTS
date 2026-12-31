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
        private const string Narrator = "pocket_rafael";
        private const string PreferredNarrator = "reverb_de_male_standard";
        internal NativeVoiceAssignment(NativeVoiceData data) { this.data = data; }
        internal string Assign(string characterId, string gender = "unknown", string characterName = "", bool persist = true)
        {
            if (string.IsNullOrWhiteSpace(characterId) || characterId.Length > 256) throw new ArgumentException("Invalid character_id");
            if (gender != "male" && gender != "female" && gender != "unknown" && gender != "robot") throw new ArgumentException("Invalid gender");
            string key = characterId.Trim();
            if (key == "__narrator__")
                return data.Profiles.ContainsKey(PreferredNarrator) ? PreferredNarrator : Narrator;
            lock (gate)
            {
                if (data.Assignments.TryGetValue(key, out var selected) && data.Profiles.ContainsKey(selected)) return selected;
                if (!string.IsNullOrWhiteSpace(characterName) &&
                    data.Assignments.TryGetValue("NAME:" + characterName.Trim(), out selected) && data.Profiles.ContainsKey(selected)) return selected;
                // Unbekannte Figuren erhalten eine stabile Stimme aus Stufe 3/4.
                int Tier(string model) => model == "pocket.engine" || model == "bluetts.engine" || model == "kale.engine" ? 3 :
                    model == "scyllasband.engine" ? 4 :
                    model == "tinytts.engine" ? 1 : model == "pocketkokoro.engine" || model == "tinyvoca.engine" ? 2 : 6;
                var pool = data.Profiles.Values.Where(p => !NativeVoiceQuality119.IsRejectedProfile(p.Id) &&
                    (Tier(p.DefaultVoice.Model) == 3 || Tier(p.DefaultVoice.Model) == 4)).ToArray();
                if (pool.Length == 0) throw new InvalidOperationException("Keine Stimmen der Stufen 3/4 vorhanden.");
                var matching = pool.Where(p => TtsSettings.VoiceGender(p.Id, p.Gender) == gender).ToArray();
                if (matching.Length == 0) matching = pool.Where(p => TtsSettings.VoiceGender(p.Id, p.Gender) == "unknown").ToArray();
                if (matching.Length == 0) matching = pool;
                uint StableHash(string value) { unchecked { uint h=2166136261; foreach(char c in value) h=(h^c)*16777619; return h; } }
                string chosen = matching.OrderBy(p => Tier(p.DefaultVoice.Model)).ThenBy(p => StableHash(key + "|" + p.Id)).First().Id;
                if (!persist || data.Assignments.TryGetValue(key, out var existing) && existing == chosen) return chosen;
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
