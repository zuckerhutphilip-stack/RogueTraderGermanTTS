using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HarmonyLib;
using UnityModManagerNet;
using Kingmaker.Controllers.Dialog;
using Kingmaker.DialogSystem.Blueprints;
using UnityEngine;
using NAudio.Wave;

namespace RogueTraderGermanTTS
{
    public static class Main
    {
        public static UnityModManager.ModEntry ModEntry = null!;
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            try
            {
                TtsSettings.Initialize(modEntry);
                new Harmony(modEntry.Info.Id).PatchAll();
                modEntry.Logger.Log("GermanTTS 0.9.0 geladen!");
                TtsServerStartup.Start();
                return true;
            }
            catch (Exception ex) { modEntry.Logger.Log(ex.ToString()); return false; }
        }
    }

    public sealed class Segment
    {
        public string Speaker = "";
        public string Gender = "unknown";
        public string CharacterId = "";
        public string? ProfileId;
        public string Text = "";
        public string SpeechGroup = "human_neutral";
        public string EventCategory = "";
    }

    internal static class PlayerVoice
    {
        internal static void Apply(Segment segment, object? entity)
        {
            if (segment.Speaker == "Erzaehler" || !(entity is Kingmaker.EntitySystem.Entities.BaseUnitEntity unit)) return;
            if (!unit.IsMainCharacter) return;
            string gender = unit.Gender.ToString();
            if (gender == "Male") { segment.Gender = "male"; segment.ProfileId = "de_DE-thorsten-high"; }
            else if (gender == "Female") { segment.Gender = "female"; segment.ProfileId = "de_DE-lila_hokuspokus-high"; }
            else return;
            Main.ModEntry.Logger.Log("[TTS-PLAYER] " + segment.Speaker + " | " + segment.Gender + " | " + segment.ProfileId);
        }
    }

    public static class TextProcessor
    {
        private static readonly Regex NarratorPattern = new Regex(
            @"<i>\s*<color=#3C2D0A>(.*?)</color>\s*</i>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        public static List<Segment> Process(string text, string speaker, bool isNarrator)
        {
            var result = new List<Segment>();
            if (string.IsNullOrWhiteSpace(text)) return result;
            if (isNarrator) { Add(result, "Erzaehler", text); return result; }
            int position = 0;
            foreach (Match match in NarratorPattern.Matches(text))
            {
                if (match.Index > position) Add(result, speaker, text.Substring(position, match.Index - position));
                Add(result, "Erzaehler", match.Groups[1].Value);
                position = match.Index + match.Length;
            }
            if (position < text.Length) Add(result, speaker, text.Substring(position));
            return result;
        }
        private static void Add(List<Segment> result, string speaker, string text)
        {
            text = Regex.Replace(text, @"<[^>]+>", "");
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"\s+", " ").Trim().Trim('"', '„', '“', '”').Trim();
            if (string.IsNullOrWhiteSpace(text)) return;
            if (string.IsNullOrWhiteSpace(speaker)) speaker = "Unbekannter Sprecher";
            Main.ModEntry.Logger.Log("[TTS-SEGMENT] " + speaker + ": " + text);
            result.Add(new Segment { Speaker = speaker, Text = text });
        }
    }

    [DataContract]
    public sealed class TtsRequest
    {
        [DataMember(Name = "speed")] public double Speed = 1.0;
        [DataMember(Name = "text")] public string Text = "";
        [DataMember(Name = "character_id")] public string Character = "";
        [DataMember(Name = "speech_group")] public string SpeechGroup = "human_neutral";
        [DataMember(Name = "event_category")] public string EventCategory = "";
        [DataMember(Name = "character_name")] public string CharacterName = "";
        [DataMember(Name = "profile_id", EmitDefaultValue = false)] public string? ProfileId;
        [DataMember(Name = "gender")] public string Gender = "unknown";
    }

    public sealed class TtsResult
    {
        public byte[]? Audio;
        public string? Error;
        public string? Profile;
    }

    public sealed class TtsPlayback : MonoBehaviour
    {
        private static TtsPlayback? instance;
        private WaveOutEvent? output;
        private WaveFileReader? reader;
        private MemoryStream? audioStream;
        private Exception? playbackError;
        private int generation;
        public static void Begin(List<Segment> segments)
        {
            if (instance == null)
            {
                var obj = new GameObject("RogueTraderGermanTTS");
                DontDestroyOnLoad(obj);
                instance = obj.AddComponent<TtsPlayback>();

            }
            instance.Cancel();
            if (segments.Count > 0) instance.StartCoroutine(instance.Play(segments, instance.generation));
        }
        public static void Stop() { if (instance != null) instance.Cancel(); }
        private void Cancel()
        {
            generation++;
            StopAllCoroutines();
            ReleaseClip();
        }
        private void ReleaseClip()
        {
            var player = output;
            output = null;
            try { player?.Dispose(); }
            finally
            {
                reader?.Dispose();
                reader = null;
                audioStream?.Dispose();
                audioStream = null;
            }
        }
        private IEnumerator Play(List<Segment> segments, int ticket)
        {
            foreach (var segment in segments)
            {
                var task = Task.Run(() => Fetch(segment));
                while (!task.IsCompleted) yield return null;
                if (ticket != generation) yield break;
                var result = task.Result;
                if (result.Error != null || result.Audio == null)
                {
                    Main.ModEntry.Logger.Log("[TTS-ERROR] " + result.Error);
                    yield break;
                }
                bool started = false;
                try
                {
                    audioStream = new MemoryStream(result.Audio, false);
                    reader = new WaveFileReader(audioStream);
                    if (reader.Length == 0) throw new InvalidDataException("Empty WAV");
                    playbackError = null;
                    output = new WaveOutEvent { DeviceNumber = -1, DesiredLatency = 100 };
                    output.PlaybackStopped += (sender, args) =>
                    {
                        if (args.Exception != null)
                            System.Threading.Interlocked.Exchange(ref playbackError, args.Exception);
                    };
                    output.Init(reader);
                    output.Volume = TtsSettings.Volume;
                    output.Play();
                    started = true;
                    Main.ModEntry.Logger.Log("[TTS-PLAY] " + segment.Speaker + " | " + result.Profile);
                }
                catch (Exception ex) { Main.ModEntry.Logger.Log("[TTS-AUDIO-ERROR] " + ex); }
                if (!started) { ReleaseClip(); yield break; }
                yield return null;
                while (output != null && output.PlaybackState == PlaybackState.Playing && ticket == generation) yield return null;
                var error = System.Threading.Interlocked.Exchange(ref playbackError, null);
                if (error != null) Main.ModEntry.Logger.Log("[TTS-AUDIO-ERROR] " + error);
                ReleaseClip();
            }
        }
        internal static TtsResult Fetch(Segment segment)
        {
            try
            {
                TtsServerStartup.EnsureReady();
                var payload = new TtsRequest
                {
                    Text = segment.Text,
                    Speed = TtsSettings.SpeedFactor,
                    Character = segment.Speaker == "Erzaehler" ? "__narrator__" : segment.CharacterId
                };
                payload.CharacterName = segment.Speaker;
                payload.Gender = segment.Gender;
                payload.ProfileId = segment.Speaker == "Erzaehler" ? null : segment.ProfileId;
                payload.SpeechGroup = segment.SpeechGroup;
                payload.EventCategory = segment.EventCategory;
                byte[] body;
                using (var buffer = new MemoryStream())
                {
                    new DataContractJsonSerializer(typeof(TtsRequest)).WriteObject(buffer, payload);
                    body = buffer.ToArray();
                }
                var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:8765/synthesize");
                request.Proxy = null;
                request.Method = "POST";
                request.ContentType = "application/json; charset=utf-8";
                request.Timeout = 60000;
                request.ReadWriteTimeout = 60000;
                request.ContentLength = body.Length;
                using (var stream = request.GetRequestStream()) stream.Write(body, 0, body.Length);
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var stream = response.GetResponseStream())
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    return new TtsResult { Audio = buffer.ToArray(), Profile = response.Headers["X-TTS-Profile"] };
                }
            }
            catch (Exception ex) { return new TtsResult { Error = ex.ToString() }; }
        }
        private void Update() { if (output != null) output.Volume = TtsSettings.Volume; }
        private void OnDestroy() { Cancel(); }

    }

    [HarmonyPatch(typeof(DialogController), "PlayBasicCue")]
    public static class DialogPatch
    {
        public static void Postfix(DialogController __instance, BlueprintCue cue)
        {
            try
            {
                if (cue == null || cue.Text == null || !ReferenceEquals(__instance.CurrentCue, cue)) return;
                string speaker = __instance.CurrentSpeakerName;
                string text = cue.DisplayText;
                string voice = cue.Text.GetVoiceOverSound();
                Main.ModEntry.Logger.Log("========== DIALOG ==========");
                Main.ModEntry.Logger.Log("Sprecher: " + speaker);
                Main.ModEntry.Logger.Log("Text: " + text);
                Main.ModEntry.Logger.Log("Text-ID: " + cue.Text.Key);
                Main.ModEntry.Logger.Log("Erzaehler: " + cue.IsNarratorText);
                Main.ModEntry.Logger.Log("Originalvertonung: " + (string.IsNullOrEmpty(voice) ? "Nein" : voice));
                var blueprint = __instance.CurrentSpeakerBlueprint;
                string gender = "unknown";
                string characterId = "NAME:" + speaker;
                if (blueprint != null)
                {
                    string value = blueprint.Gender.ToString();
                    if (value == "Male") gender = "male";
                    else if (value == "Female") gender = "female";
                    if (!string.IsNullOrEmpty(blueprint.AssetGuid)) characterId = "BP:" + blueprint.AssetGuid;
                }
                Main.ModEntry.Logger.Log("[TTS-GENDER] " + speaker + " | " + gender + " | " + characterId);
                var segments = TextProcessor.Process(text, speaker, cue.IsNarratorText);
                foreach (var segment in segments)
                {
                    if (segment.Speaker == "Erzaehler") continue;
                    segment.Gender = gender;
                    segment.CharacterId = characterId;
                    PlayerVoice.Apply(segment, __instance.CurrentSpeaker);
                }
                TtsPlayback.Begin(segments);
                Main.ModEntry.Logger.Log("============================");
            }
            catch (Exception ex) { Main.ModEntry.Logger.Log("Dialogfehler: " + ex); }
        }
    }
    [HarmonyPatch(typeof(DialogController), "StopDialog", new Type[] { typeof(bool) })]
    public static class StopDialogPatch
    {
        public static void Prefix() { TtsPlayback.Stop(); }
    }

    [HarmonyPatch]
    public static class OriginalDialogVoicePatch
    {
        static MethodBase TargetMethod()
        {
            var type = AccessTools.TypeByName("Kingmaker.Code.UI.MVVM.VM.Dialog.Dialog.DialogVM");
            return AccessTools.Method(type, "HandleOnCueShow", new[] { typeof(CueShowData) });
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            var voiceType = AccessTools.TypeByName("Kingmaker.UI.Sound.VoiceOverPlayer");
            var original = AccessTools.Method(voiceType, "PlayVoiceOver", new[] { typeof(Kingmaker.Localization.LocalizedString), typeof(GameObject) });
            int count = 0;
            if (original != null)
            {
                foreach (var code in codes)
                    if (code.Calls(original)) count++;
            }
            if (count != 1)
            {
                Main.ModEntry.Logger.Log("[TTS-VO] Originalaufruf nicht eindeutig: " + count + "; unveraendert.");
                return codes;
            }
            var result = new List<CodeInstruction>();
            foreach (var code in codes)
            {
                if (code.Calls(original))
                {
                    code.opcode = OpCodes.Pop;
                    code.operand = null;
                    result.Add(code);
                    result.Add(new CodeInstruction(OpCodes.Pop));
                    result.Add(new CodeInstruction(OpCodes.Ldnull));
                }
                else result.Add(code);
            }
            Main.ModEntry.Logger.Log("[TTS-VO] Originalvertonung in DialogVM deaktiviert.");
            return result;
        }
    }
}
