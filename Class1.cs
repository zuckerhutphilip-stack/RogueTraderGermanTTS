using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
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
        internal static NativeTtsService Service = null!;
        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            ModEntry = modEntry;
            try
            {
                TtsSettings.Initialize(modEntry);
                Service = new NativeTtsService(Path.Combine(modEntry.Path, "TTS"));
                modEntry.OnUpdate = (entry, delta) =>
                {
                    Service?.MaintainAudioCache();
                    AreaSpeechWarmup119.Update();
                };
                Application.quitting += Shutdown;
                new Harmony(modEntry.Info.Id).PatchAll();
                AreaWarmOverlay119.Create();
                Service.Configure119(TtsSettings.AnalysisMode);
                modEntry.Logger.Log("GermanTTS geladen – Punkt 119 Sprachverarbeitung.");
                return true;
            }
            catch (Exception ex) { Shutdown(); modEntry.Logger.Log(ex.ToString()); return false; }
        }
        private static void Shutdown()
        {
            Application.quitting -= Shutdown;
            AreaWarmOverlay119.DestroyOverlay();
            AreaSpeechWarmup119.Stop();
            DialogPrefetch119.Stop();
            Service?.Dispose();
        }

    }

    [HarmonyPatch(typeof(Kingmaker.Game), "HandleAreaBeginUnloading")]
    internal static class ClearAreaAudioCache119
    {
        private static void Prefix()
        {
            AreaSpeechWarmup119.Stop();
            DialogPrefetch119.Stop();
            DeferredDialogCue119.Cancel();
              DeferredBarkHandle119.StopEverything();
            Main.Service?.ClearAudioCache();
        }
    }

    internal enum SpeechCategory { Dialogue, Cutscene, Ambient, Combat, Movement }

    internal static class SpeechCategories
    {
        internal static bool IsLowPriority(SpeechCategory category) => category == SpeechCategory.Ambient || category == SpeechCategory.Combat || category == SpeechCategory.Movement;

        internal static SynthesisPriority Priority(SpeechCategory category) =>
            category == SpeechCategory.Dialogue || category == SpeechCategory.Cutscene ? SynthesisPriority.High :
            category == SpeechCategory.Combat ? SynthesisPriority.Medium : SynthesisPriority.Low;
        internal static SpeechCategory Command(string category) =>
            category == "OrderMove" || category == "OrderMoveExploration" || category == "MoveOrderSpaceCombat"
                ? SpeechCategory.Movement : SpeechCategory.Combat;
    }

    public sealed class Segment
    {
        public string Speaker = "";
        internal string DialogueScope = "";
        public string Gender = "unknown";
        public string CharacterId = "";
        public string? ProfileId;
        internal string? PreviewEmotion;
        internal string? EmotionHint;
        internal string[] EmotionCandidates = Array.Empty<string>();
        internal string EmotionSource = "";
        public string Text = "";
        public string SpeechGroup = "human_neutral";
        public string EventCategory = "";
        internal SpeechCategory Category = SpeechCategory.Dialogue;
    }

    internal static class PlayerVoice
    {
        internal static void Apply(Segment segment, object? entity)
        {
            if (segment.Speaker == "Erzaehler" || !(entity is Kingmaker.EntitySystem.Entities.BaseUnitEntity unit)) return;
            if (!unit.IsMainCharacter) return;
            string gender = unit.Gender.ToString();
            if (gender == "Male") { segment.Gender = "male"; segment.ProfileId = "reverb_de_male_standard"; }
            else if (gender == "Female") { segment.Gender = "female"; segment.ProfileId = "reverb_de_female_standard"; }
            else return;
            Main.ModEntry.Logger.Log("[TTS-PLAYER] " + segment.Speaker + " | " + segment.Gender + " | " + segment.ProfileId);
        }
    }

    public static class TextProcessor
    {
        private static readonly Regex NarratorPattern = new Regex(
            @"<i>\s*<color=#3C2D0A>(.*?)</color>\s*</i>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        public static List<Segment> Process(string text, string speaker, bool isNarrator, bool log=true)
        {
            var result = new List<Segment>();
            if (string.IsNullOrWhiteSpace(text)) return result;
            if (isNarrator) { Add(result, "Erzaehler", text,log); return result; }
            int position = 0;
            foreach (Match match in NarratorPattern.Matches(text))
            {
                if (match.Index > position) Add(result, speaker, text.Substring(position, match.Index - position),log);
                Add(result, "Erzaehler", match.Groups[1].Value,log);
                position = match.Index + match.Length;
            }
            if (position < text.Length) Add(result, speaker, text.Substring(position),log);
            return result;
        }
        private static void Add(List<Segment> result, string speaker, string text,bool log)
        {
            text = Regex.Replace(text, @"<[^>]+>", "");
            text = WebUtility.HtmlDecode(text);
            text = Regex.Replace(text, @"\s+", " ").Trim().Trim('"', '\u201E', '\u201C', '\u201D').Trim();
            if (string.IsNullOrWhiteSpace(text)) return;
            if (string.IsNullOrWhiteSpace(speaker)) speaker = "Unbekannter Sprecher";
            if(log)Main.ModEntry.Logger.Log("[TTS-SEGMENT] " + speaker + ": " + text);
            result.Add(new Segment { Speaker = speaker, Text = text });
        }
    }

    public sealed class TtsResult
    {
        public byte[]? Audio;
        public string? Error;
        public string? Profile;
        internal Func<bool>? CacheResident;
    }

    public sealed class TtsPlayback : MonoBehaviour
    {
        private static TtsPlayback? instance;
        private bool priorityActive;
        internal static bool HasPrioritySpeech => instance != null && instance.priorityActive;
        internal static int ActivePriority => instance != null && instance.priorityActive ? instance.speechPriority : 0;
        private int speechPriority;
        private WaveOutEvent? output;
        private WaveFileReader? reader;
        private MemoryStream? audioStream;
        private Exception? playbackError;
        private int generation;
        private SpeechCategory playingCategory;
        private CancellationTokenSource? cancellation;
        private sealed class SpeechRequest
        {
            internal readonly ConcurrentQueue<SpeechPart119> Pieces=new ConcurrentQueue<SpeechPart119>();
            internal readonly System.Diagnostics.Stopwatch Clock=System.Diagnostics.Stopwatch.StartNew();
            internal bool BudgetLogged;
            internal Task<TtsResult> Task=null!;
        }
        private static SpeechRequest StartRequest(Segment segment,CancellationToken token)
        {
            var request=new SpeechRequest();
            try
            {
                request.Task=Main.Service.FetchTimedStreamingAsync(segment,TtsSettings.EffectiveSpeed(segment.Category),
                    SpeechCategories.Priority(segment.Category),token,(rate,pcm,pause)=>request.Pieces.Enqueue(new SpeechPart119(rate,pcm,pause)));
            }
            catch(Exception ex){request.Task=Task.FromResult(new TtsResult { Error=ex.ToString() });}
            request.Task.ContinueWith(t=>{var observed=t.Exception;},CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,TaskScheduler.Default);
            return request;
        }
        public static void Begin(List<Segment> segments, List<byte[]>? prepared = null)
        {
            if (instance == null)
            {
                var obj = new GameObject("RogueTraderGermanTTS");
                DontDestroyOnLoad(obj);
                instance = obj.AddComponent<TtsPlayback>();

            }
            instance.Cancel();
            if (segments.Count > 0)
            {
                instance.cancellation = new CancellationTokenSource();
                instance.StartCoroutine(instance.Play(segments, instance.generation, instance.cancellation.Token, prepared));
            }
        }
        public static void Stop() { if (instance != null) instance.Cancel(); }
        private void Cancel()
        {
            generation++;
            priorityActive = false;
            cancellation?.Cancel();
            cancellation?.Dispose();
            cancellation = null;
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
        private IEnumerator Play(List<Segment> segments, int ticket, CancellationToken token, List<byte[]>? prepared)
        {
            speechPriority = 0;
            foreach (var s in segments) speechPriority = Math.Max(speechPriority,
                s.Category == SpeechCategory.Dialogue ? 300 : SpeechPriority119.Of(s));
            priorityActive = segments.Exists(s => !SpeechCategories.IsLowPriority(s.Category) && TtsSettings.EffectiveVolume(s.Category) > 0f);
            if (priorityActive) BarkAudio.StopBelow(speechPriority);
            try
            {
            SpeechRequest? nextRequest = null;
            int nextIndex = -1;
            for (int index = 0; index < segments.Count; index++)
            {
                var segment = segments[index];
                if (TtsSettings.EffectiveVolume(segment.Category) <= 0f) continue;
                var request = prepared != null && index < prepared.Count
                    ? new SpeechRequest { Task = Task.FromResult(new TtsResult { Audio = prepared[index] }) }
                    : nextIndex == index && nextRequest != null ? nextRequest : StartRequest(segment, token);
                var task=request.Task;
                nextRequest = null;
                nextIndex = -1;
                while (!task.IsCompleted && request.Pieces.IsEmpty)
                {
                    if(!request.BudgetLogged && request.Clock.Elapsed.TotalSeconds>=NativeSpeechTiming119.StartupBudgetSeconds)
                    {
                        request.BudgetLogged=true;
                        Main.ModEntry.Logger.Log("[TTS-START-BUDGET] First audio not ready after 2 seconds: "+segment.Speaker);
                    }
                    yield return null;
                }
                if (ticket != generation || task.IsCanceled) yield break;
                if(!request.Pieces.IsEmpty)
                {
                    for(int following=index+1;following<segments.Count;following++)
                    {
                        if(TtsSettings.EffectiveVolume(segments[following].Category)<=0f)continue;
                        nextIndex=following;
                        nextRequest=StartRequest(segments[following],token);
                        break;
                    }
                    yield return PlayStream(request,segment,ticket);
                    if(ticket!=generation)yield break;
                    continue;
                }
                if (task.IsFaulted) { Main.ModEntry.Logger.Log("[TTS-ERROR] " + task.Exception); yield break; }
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
                    playingCategory = segment.Category; output.Volume = TtsSettings.EffectiveVolume(playingCategory);
                    output.Play();
                    started = true;
                    Main.ModEntry.Logger.Log("[TTS-PLAY] " + segment.Speaker + " | " + result.Profile);
                }
                catch (Exception ex) { Main.ModEntry.Logger.Log("[TTS-AUDIO-ERROR] " + ex); }
                if (!started) { ReleaseClip(); yield break; }
                // Prepare one following segment while the current clip is playing.
                for (int following = index + 1; following < segments.Count; following++)
                {
                    if(prepared != null && following < prepared.Count)continue;
                    if (TtsSettings.EffectiveVolume(segments[following].Category) <= 0f) continue;
                    nextIndex = following;
                    nextRequest = StartRequest(segments[following], token);
                    break;
                }
                yield return null;
                while (output != null && output.PlaybackState == PlaybackState.Playing && ticket == generation) yield return null;
                var error = System.Threading.Interlocked.Exchange(ref playbackError, null);
                if (error != null) Main.ModEntry.Logger.Log("[TTS-AUDIO-ERROR] " + error);
                ReleaseClip();
            }
            }
            finally { if (ticket == generation) priorityActive = false; }
        }
        private IEnumerator PlayStream(SpeechRequest request,Segment segment,int ticket)
        {
            if(!request.Pieces.TryDequeue(out var first))yield break;
            var buffer=new NativeTimedWaveProvider119(first,request.Pieces,()=>request.Task.IsCompleted);
            try
            {
                playbackError=null;
                output=new WaveOutEvent { DeviceNumber=-1, DesiredLatency=100 };
                output.PlaybackStopped+=(sender,args)=>{
                    if(args.Exception!=null)System.Threading.Interlocked.Exchange(ref playbackError,args.Exception);
                };
                output.Init(buffer);
                playingCategory=segment.Category;
                output.Volume=TtsSettings.EffectiveVolume(playingCategory);
                output.Play();
            }
            catch(Exception ex)
            {
                Main.ModEntry.Logger.Log("[TTS-AUDIO-ERROR] "+ex);
                ReleaseClip();
                yield break;
            }
            while(ticket==generation && !buffer.Drained)
            {
                if(output==null || output.PlaybackState!=PlaybackState.Playing)break;
                yield return null;
            }
            if(buffer.MissingSeconds>0)
                Main.ModEntry.Logger.Log("[TTS-STREAM-GAP] Audio unavailable seconds="+buffer.MissingSeconds.ToString("F2",System.Globalization.CultureInfo.InvariantCulture));
            // WaveOut may still have the final device buffer queued.
            var drain=System.Diagnostics.Stopwatch.StartNew();
            while(ticket==generation && drain.ElapsedMilliseconds<200)yield return null;
            if(request.Task.IsFaulted)Main.ModEntry.Logger.Log("[TTS-ERROR] "+request.Task.Exception);
            else if(request.Task.Status==TaskStatus.RanToCompletion && request.Task.Result.Error!=null)
                Main.ModEntry.Logger.Log("[TTS-ERROR] "+request.Task.Result.Error);
            var error=System.Threading.Interlocked.Exchange(ref playbackError,null);
            if(error!=null)Main.ModEntry.Logger.Log("[TTS-AUDIO-ERROR] "+error);
            ReleaseClip();
        }
        internal static Task<TtsResult> FetchAsync(Segment segment, CancellationToken token)
        {
            try { return Main.Service.FetchAsync(segment, TtsSettings.EffectiveSpeed(segment.Category), SpeechCategories.Priority(segment.Category), token); }
            catch (Exception ex) { return Task.FromResult(new TtsResult { Error = ex.ToString() }); }
        }
        private void Update() { if (output != null) output.Volume = TtsSettings.EffectiveVolume(playingCategory); }
        private void OnDestroy() { Cancel(); }

    }

    [HarmonyPatch(typeof(DialogController), "PlayBasicCue")]
    public static class DialogPatch
    {
        private static long epoch;
        internal static string Scope(SpeechCategory category) => category == SpeechCategory.Dialogue
            ? "dialog:" + System.Threading.Interlocked.Read(ref epoch) : "";
        internal static void ResetScope() { System.Threading.Interlocked.Increment(ref epoch); NativeDialogueEmotion119.Reset(); }
        public static void Postfix(DialogController __instance, BlueprintCue cue)
        {
            try
            {
                if (cue == null || cue.Text == null || !ReferenceEquals(__instance.CurrentCue, cue)) return;
                DialogPrefetch119.Stop();
                DialogSpeechGuard119.Track(__instance);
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
                if (DeferredDialogCue119.Take(__instance, cue, text, out var ready, out var waves))
                {
                    TtsPlayback.Begin(ready!, waves);
                    if (ready!.Count > 0 && ready[0].Category == SpeechCategory.Dialogue)
                        DialogPrefetch119.Start(__instance, cue);
                    return;
                }
                bool narrator = cue.IsNarratorText || WorldNarration119.IsWorldCue(__instance, cue);
                var segments = TextProcessor.Process(text, narrator ? "Erzaehler" : speaker, narrator);
                var category = CutsceneContext.IsActive() ? SpeechCategory.Cutscene : SpeechCategory.Dialogue;
                foreach (var segment in segments)
                {
                    segment.Category = category;
                    segment.DialogueScope = category == SpeechCategory.Dialogue ? "dialog:" + System.Threading.Interlocked.Read(ref epoch) : "";
                    if (segment.Speaker == "Erzaehler") continue;
                    segment.Gender = gender;
                    segment.CharacterId = characterId;
                    PlayerVoice.Apply(segment, __instance.CurrentSpeaker);
                }
                NativeDialogueEmotion119.Annotate(segments, category == SpeechCategory.Dialogue ? "dialog:" + System.Threading.Interlocked.Read(ref epoch) : "");
                TtsPlayback.Begin(segments);
                if(category==SpeechCategory.Dialogue)
                    DialogPrefetch119.Start(__instance,cue);
                Main.ModEntry.Logger.Log("============================");
            }
            catch (Exception ex) { Main.ModEntry.Logger.Log("Dialogfehler: " + ex); }
        }
    }
    [HarmonyPatch(typeof(DialogController), "StopDialog", new Type[] { typeof(bool) })]
    public static class StopDialogPatch
    {
        public static void Prefix() { DeferredDialogCue119.Cancel(); DialogPrefetch119.Stop(); DialogPatch.ResetScope(); TtsPlayback.Stop(); }
        public static void Postfix(DialogController __instance) { DialogSpeechGuard119.ForgetIfClosed(__instance); }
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
