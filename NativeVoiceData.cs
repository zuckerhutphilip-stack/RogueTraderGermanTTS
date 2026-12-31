using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeVoiceData
    {
        internal sealed class Voice
        {
            internal readonly string Model;
            internal readonly int SpeakerId;
            internal readonly int EmotionId;
            internal Voice(JObject data)
            {
                Model = RequiredString(data["model"]);
                if (Path.GetFileName(Model) != Model || !NativeVoiceWorker.Programs.ContainsKey(Model))
                    throw new InvalidDataException("Invalid model name: " + Model);
                if (data["speaker_id"]?.Type != JTokenType.Integer)
                    throw new InvalidDataException("Invalid speaker_id");
                SpeakerId = data["speaker_id"]!.Value<int>();
                if (SpeakerId < 0) throw new InvalidDataException("Negative speaker_id");
                EmotionId = data["emotion_id"]?.Value<int>() ?? 0;
                if (EmotionId < 0 || EmotionId > (Model=="tinytts.engine" ? 256 : 7)) throw new InvalidDataException("Invalid emotion_id");
            }
        }
        internal sealed class Profile
        {
            internal readonly string Id, Gender;
            internal readonly Voice DefaultVoice;
            internal readonly Dictionary<string, Voice> Emotions = new Dictionary<string, Voice>(StringComparer.Ordinal);
            internal Profile(JObject data)
            {
                Id = RequiredString(data["id"]);
                Gender = RequiredString(data["gender_hint"]);
                DefaultVoice = new Voice(data);
                if (data["emotion_variants"] is JObject variants)
                    foreach (var item in variants.Properties())
                        Emotions.Add(item.Name, new Voice((JObject)item.Value));
                else if (data["emotion_variants"] != null)
                    throw new InvalidDataException("Invalid emotion_variants: " + Id);
            }
        }
        internal readonly Dictionary<string, Profile> Profiles = new Dictionary<string, Profile>(StringComparer.Ordinal);
        internal readonly HashSet<string> Optional = new HashSet<string>(StringComparer.Ordinal);
        private void LoadOptional(string root)
        {
            foreach (var name in NativeVoiceWorker.Programs.Keys)
            {
                if (NativeSpeechBudget119.IsExcluded(name)) continue;
                string key = Path.GetFileNameWithoutExtension(name);
                string dir = Path.Combine(root, "Engines", key);
                string path = Path.Combine(dir, "profiles.json");
                if (!File.Exists(path)) continue;
                try
                {
                    string program=Path.Combine(dir,NativeVoiceWorker.Programs[name]);
                    if(key=="tinytts")
                        program=File.Exists(Path.Combine(dir,"RTTinyTTS.dll")) ? Path.Combine(dir,"RTTinyTTS.dll") :
                            Path.Combine(root,"Engines","IpaRuntime","TinyTTSIpa.exe");
                    if(key=="kale" && File.Exists(Path.Combine(dir,"RTKale.dll")))
                        program=Path.Combine(dir,"RTKale.dll");
                    if((key=="pocket" || key=="pocketkokoro") && File.Exists(Path.Combine(dir,"RTPocket.dll")))
                        program=Path.Combine(dir,"RTPocket.dll");
                    if(key=="tinyvoca" && File.Exists(Path.Combine(dir,"RTTinyVoca.dll")))
                        program=Path.Combine(dir,"RTTinyVoca.dll");
                    if(key=="bluetts" && BlueLibrary119.Available(dir))
                        program=Path.Combine(dir,"RTBlue.dll");
                    if(key=="scyllasband" && ScyllaLibrary119.Available(dir))
                        program=Path.Combine(dir,"_internal","assets","scyllasband_native.dll");
                    if(key=="reverb" && File.Exists(Path.Combine(dir,"RTReverb.dll")))
                        program=Path.Combine(dir,"RTReverb.dll");
                    if (!File.Exists(program)) throw new FileNotFoundException(name);
                    var entries = ((JArray)ReadObject(path)["profiles"]!).Cast<JObject>()
                        .Where(p=>!NativeVoiceQuality119.IsRejectedProfile(RequiredString(p["id"])))
                        .Select(p=>new Profile(p)).ToDictionary(p=>p.Id);
                    foreach (var p in entries.Values)
                    {
                        if (!p.Id.StartsWith(key+"_",StringComparison.Ordinal) || Profiles.ContainsKey(p.Id) ||
                            p.DefaultVoice.Model != name || p.Emotions.Values.Any(v=>v.Model!=name || v.SpeakerId!=p.DefaultVoice.SpeakerId))
                            throw new InvalidDataException("Invalid optional profile");
                    }
                    foreach (var p in entries.Values) { Profiles.Add(p.Id,p); Optional.Add(p.Id); }
                }
                catch (Exception ex) { Main.ModEntry?.Logger.Log("[TTS] "+key+" deaktiviert: "+ex.Message); }
            }
        }
        internal readonly Dictionary<string, string> Assignments;
        internal readonly Dictionary<string, string> Pronunciation;
        private readonly NativeTextPreparation.Prepared preparedPronunciation;
        private readonly Dictionary<string, NativeVerifiedPronunciation> verifiedPronunciation;

        internal readonly Dictionary<string, Dictionary<string, string[]>> Replacements = new Dictionary<string, Dictionary<string, string[]>>(StringComparer.Ordinal);
        internal readonly string AssignmentPath;
        private readonly Random random = new Random();
        private readonly object gate = new object();
        private static readonly HashSet<string> Categories = new HashSet<string>(
            ("StartCombatReactionSpaceCombat WinCombatReactionSpaceCombat MoveOrderSpaceCombat FireMacroCannonsSpaceCombat LanceFireSpaceCombat LaunchTorpedosSpaceCombat ShieldSectionIsDownSpaceCombat EnemyShieldSectionIsDownSpaceCombat LowHealthSpaceCombat EnemyDeathSpaceCombat LowShieldSpaceCombat Aggro Pain Death Unconscious LowHealth CriticalHit Order Selected CantDo CheckSuccess CheckFail Discovery ReactToPetDiscovery OrderMove OrderMoveExploration MomentumAction EnemyDeath PartyMemberUnconscious PsychicPhenomena PerilsOfTheWarp HealingAlly BeingHealed EnemyMassDeath ThrowingGrenade FriendlyFire UsingCombatDrug AggroQuestionHuman AggroQuestionXenos AggroQuestionChaos AggroRaceAnswer OutOfAmmo").Split(' '), StringComparer.Ordinal);
        private static string RequiredString(JToken? value)
        {
            if (value?.Type != JTokenType.String || string.IsNullOrWhiteSpace(value.Value<string>()))
                throw new InvalidDataException("Expected nonempty string");
            return value.Value<string>()!;
        }
        private static JObject ReadObject(string path) => JObject.Parse(File.ReadAllText(path));
        private static Dictionary<string, string> ReadMap(string path)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var item in ReadObject(path).Properties())
            {
                if (string.IsNullOrWhiteSpace(item.Name)) throw new InvalidDataException("Empty key: " + path);
                result.Add(item.Name, RequiredString(item.Value));
            }
            return result;
        }
        internal NativeVoiceData(string root)
        {
            root = Path.GetFullPath(root);
            var data = ReadObject(Path.Combine(root, "Sprecherprofile.json"));
            foreach (var entry in (JArray)data["profiles"]!)
            {
                if (NativeVoiceQuality119.IsRejectedProfile(RequiredString(((JObject)entry)["id"]))) continue;
                var profile = new Profile((JObject)entry);
                if (NativeSpeechBudget119.IsExcluded(profile.DefaultVoice.Model) ||
                    profile.Emotions.Values.Any(v=>NativeSpeechBudget119.IsExcluded(v.Model))) continue;
                Profiles.Add(profile.Id, profile);
                foreach (var voice in new[] { profile.DefaultVoice }.Concat(profile.Emotions.Values))
                {
                    string model = Path.Combine(root, "voices", voice.Model);
                    if (!File.Exists(model) || !File.Exists(model + ".json"))
                        throw new FileNotFoundException("Missing model or config: " + model);
                }
            }
            LoadOptional(root);
            AssignmentPath = Path.Combine(root, "Charakterstimmen.json");
            Assignments = File.Exists(AssignmentPath) ? ReadMap(AssignmentPath) : new Dictionary<string, string>(StringComparer.Ordinal);
            Pronunciation = ReadMap(Path.Combine(root, "Aussprache.json"));
            preparedPronunciation = new NativeTextPreparation.Prepared(Pronunciation);
            verifiedPronunciation = LoadVerifiedPronunciation(root);
            foreach (var group in ReadObject(Path.Combine(root, "Ersatztexte.json")).Properties())
            {
                var categories = new Dictionary<string, string[]>(StringComparer.Ordinal);
                foreach (var category in ((JObject)group.Value).Properties())
                {
                    var texts = ((JArray)category.Value).Select(RequiredString).ToArray();
                    if (texts.Length != 50 || texts.Distinct(StringComparer.Ordinal).Count() != 50)
                        throw new InvalidDataException("Invalid replacement texts: " + group.Name + "/" + category.Name);
                    categories.Add(category.Name, texts);
                }
                if (!Categories.SetEquals(categories.Keys)) throw new InvalidDataException("Invalid categories: " + group.Name);
                Replacements.Add(group.Name, categories);
            }
            if (Replacements.Count != 12 || !Replacements.ContainsKey("human_neutral"))
                throw new InvalidDataException("Invalid replacement groups");
        }
        internal Voice SelectVoice(string profileId, string? emotion = null)
        {
            var profile = Profiles[profileId];
            return emotion != null && profile.Emotions.TryGetValue(emotion, out var voice) ? voice : profile.DefaultVoice;
        }
        internal string ResolveText(string text, string group = "human_neutral", string? category = null)
        {
            text = text.Trim();
            if (text.Length != 0) return text;
            if (!Replacements.TryGetValue(group, out var categories)) categories = Replacements["human_neutral"];
            if (category == null) throw new ArgumentException("Missing event category");
            var texts = categories[category];
            lock (gate) return texts[random.Next(texts.Length)];
        }
        internal string Normalize(string text, string model, System.Collections.Generic.IEnumerable<NativeDynamicPronunciation.Candidate>? candidates = null, bool enabled = false, System.Threading.CancellationToken token = default)
             => GermanSpeechSurface119.Prepare(preparedPronunciation.NormalizeDynamic(text, model, NativeVerifiedPronunciation.ForModel(verifiedPronunciation, model),
                  candidates ?? Array.Empty<NativeDynamicPronunciation.Candidate>(), enabled, token),
                  model == "tinytts.engine");

        private static Dictionary<string, NativeVerifiedPronunciation> LoadVerifiedPronunciation(string root)
        {
            string path = Path.Combine(root, "Aussprache_117_27_001_Modelle.json");
            var disabled = new Dictionary<string, NativeVerifiedPronunciation>(StringComparer.Ordinal);
            if (!File.Exists(path)) return disabled;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                if (NativeVerifiedPronunciation.HashBytes(bytes) != "d77777e4c3a196c0577b93deb9fedbebf66319a0e8e8ad33d7c778443124808c")
                    throw new InvalidDataException("Modellregeln SHA256");
                var payload = JObject.Parse(System.Text.Encoding.UTF8.GetString(bytes));
                foreach (var item in ((JObject)payload["files"]!).Properties())
                {
                    string relative = item.Name.Replace('/', Path.DirectorySeparatorChar);
                    if (NativeVerifiedPronunciation.HashFile(Path.Combine(root, relative)) != RequiredString(item.Value))
                        throw new InvalidDataException("Zielstand SHA256: " + item.Name);
                }
                var groups = new Dictionary<string, NativeVerifiedPronunciation>(StringComparer.Ordinal);
                foreach (var group in ((JObject)payload["rulesets"]!).Properties())
                {
                    var rules = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (var item in ((JObject)group.Value).Properties())
                        rules.Add(item.Name, RequiredString(item.Value));
                    groups.Add(group.Name, new NativeVerifiedPronunciation(rules));
                }
                var modelRules = new Dictionary<string, NativeVerifiedPronunciation>(StringComparer.Ordinal);
                foreach (var item in ((JObject)payload["models"]!).Properties())
                    modelRules.Add(item.Name, groups[RequiredString(item.Value)]);
                if (modelRules.Count != 14 || groups.Count < 1)
                    throw new InvalidDataException("Modellregelanzahl");
                int assignmentCount = 0;
                foreach (var item in ((JObject)payload["models"]!).Properties())
                    assignmentCount += ((JObject)payload["rulesets"]!)[RequiredString(item.Value)]!.Count();
                Main.ModEntry?.Logger.Log($"[TTS-117] Modellregeln geladen: {modelRules.Count} Modelle / {assignmentCount} Zuordnungen");
                return modelRules;
            }
            catch (Exception ex)
            {
                Main.ModEntry?.Logger.Log("[TTS-117] Modellregeln deaktiviert: " + ex.Message);
                return disabled;
            }
        }
    }
}
