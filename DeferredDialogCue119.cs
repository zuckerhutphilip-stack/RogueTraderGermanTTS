using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using HarmonyLib;
using Kingmaker.Controllers.Dialog;
using Kingmaker.DialogSystem.Blueprints;
using UnityEngine;

namespace RogueTraderGermanTTS
{
    // Hold the game's actual cue until its speech is ready. All game calls
    // remain on the Unity thread. Never pause the global game clock.
    internal sealed class DeferredDialogCue119
    {
        private static DeferredDialogCue119? pending, ready;
        private static DialogCueRunner119? runner;
        [ThreadStatic] internal static bool Replaying;
        private static readonly MethodInfo PlayCue =
            AccessTools.Method(typeof(DialogController), "PlayBasicCue");
        private static readonly PropertyInfo BookPage =
            AccessTools.Property(typeof(DialogController), "PlayingBookPage");
        private readonly DialogController controller;
        private readonly BlueprintCue cue;
        private readonly string text;
        private readonly List<Segment> segments;
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private readonly Stopwatch age = Stopwatch.StartNew();
        private readonly Task<List<byte[]>> task;
        private List<byte[]>? waves;

        private DeferredDialogCue119(DialogController controller, BlueprintCue cue, string text, List<Segment> segments,
            DialogPrefetch119.Warmup? warmup)
        {
            this.controller = controller; this.cue = cue; this.text = text; this.segments = segments;
            task = Prepare(segments, cancellation.Token, warmup);
        }

        private static async Task<List<byte[]>> Prepare(List<Segment> segments, CancellationToken token,
            DialogPrefetch119.Warmup? warmup)
        {
            if (warmup != null)
            {
                using (token.Register(warmup.Cancel))
                {
                    try { return await warmup.Task.ConfigureAwait(false); }
                    catch (Exception) when (!token.IsCancellationRequested) { }
                }
            }
            var result = new List<byte[]>();
            // Start the first sentence as soon as it is ready. Playback
            // prepares subsequent sentences while this one is speaking.
            foreach (var segment in segments.GetRange(0, 1))
            {
                var speech = await TtsPlayback.FetchAsync(segment, token).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                if (speech.Audio == null || speech.Audio.Length == 0)
                    throw new InvalidOperationException(speech.Error ?? "Leere Sprachausgabe");
                result.Add(speech.Audio);
            }
            return result;
        }

        internal static List<Segment>? Build(DialogController controller, BlueprintCue cue,
            SpeechCategory category, bool commit)
        {
            if (cue?.Text == null) return null;
            try
            {
                string text = cue.DisplayText;
                if (string.IsNullOrWhiteSpace(text)) return null;
                bool narrator = cue.IsNarratorText || WorldNarration119.IsWorldCue(controller, cue);
                var unit = narrator ? null : cue.Speaker?.GetSpeaker(controller.FirstSpeaker);
                var blueprint = cue.Speaker?.SpeakerPortrait ?? unit?.Blueprint;
                string speaker = narrator ? "Erzaehler" :
                    cue.Speaker?.SpeakerPortrait?.CharacterName ?? unit?.CharacterName ?? "";
                if (string.IsNullOrWhiteSpace(speaker)) return null;
                string gender = blueprint?.Gender.ToString() == "Male" ? "male" :
                    blueprint?.Gender.ToString() == "Female" ? "female" : "unknown";
                string id = string.IsNullOrEmpty(blueprint?.AssetGuid) ? "NAME:" + speaker : "BP:" + blueprint!.AssetGuid;
                var segments = TextProcessor.Process(text, speaker, narrator);
                if (segments.Count == 0) return null;
                foreach (var segment in segments)
                {
                    segment.Category = category;
                    segment.DialogueScope = DialogPatch.Scope(category);
                    if (segment.Speaker == "Erzaehler") continue;
                    segment.Gender = gender; segment.CharacterId = id;
                    PlayerVoice.Apply(segment, unit);
                }
                NativeDialogueEmotion119.Annotate(segments, DialogPatch.Scope(category), commit);
                return SplitLongSegments(segments);
            }
            catch (Exception ex)
            {
                Main.ModEntry.Logger.Log("[DIALOG-BUILD-ERROR] " + ex);
                return null;
            }
        }

        internal static List<Segment> SplitLongSegments(List<Segment> source)
        {
            var result=new List<Segment>();
            foreach(var segment in source)
            {
                string text=segment.Text;
                // Start long dialogue lines with a complete sentence. The next
                // sentence can then be synthesized while this one is playing.
                if(text.Length>100)
                {
                    foreach(var boundary in NativeProsody119.Plan(text))
                    {
                        if(text[boundary.Start]!='.' && text[boundary.Start]!='!' && text[boundary.Start]!='?')continue;
                        int end=boundary.Start+boundary.Length;
                        if(end<12 || end>=text.Length || end>100)continue;
                        result.Add(Copy(segment,text.Substring(0,end).Trim()));
                        text=text.Substring(end).TrimStart();
                        break;
                    }
                }
                while(text.Length>220)
                {
                    int cut=0, fallback=0;
                    foreach(var boundary in NativeProsody119.Plan(text))
                    {
                        char mark=text[boundary.Start];
                        if(mark!='.' && mark!='!' && mark!='?')continue;
                        int end=boundary.Start+boundary.Length;
                        if(end>220)break;
                        if(end<text.Length)fallback=end;
                        if(end>=90 && end<text.Length){cut=end;break;}
                    }
                    if(cut==0)cut=fallback;
                    if(cut==0)break;
                    result.Add(Copy(segment,text.Substring(0,cut).Trim()));
                    text=text.Substring(cut).TrimStart();
                }
                if(text.Length>0)result.Add(Copy(segment,text));
            }
            return result;
        }

        private static Segment Copy(Segment source,string text) => new Segment
        {
            Text=text, Speaker=source.Speaker, Gender=source.Gender, CharacterId=source.CharacterId,
            ProfileId=source.ProfileId, Category=source.Category, DialogueScope=source.DialogueScope,
            SpeechGroup=source.SpeechGroup, EventCategory=source.EventCategory,
            PreviewEmotion=source.PreviewEmotion, EmotionHint=source.EmotionHint,
            EmotionCandidates=source.EmotionCandidates, EmotionSource=source.EmotionSource
        };

        internal static bool TryDefer(DialogController controller, BlueprintCue cue)
        {
            if (Replaying || cue?.Text == null || controller.Dialog == null ||
                controller.DialogStopScheduled || (BookPage != null && (bool)BookPage.GetValue(controller))) return false;
            try
            {
                var category = CutsceneContext.IsActive() ? SpeechCategory.Cutscene : SpeechCategory.Dialogue;
                if (TtsSettings.EffectiveVolume(category) <= 0f) return false;
                var segments = Build(controller, cue, category, true);
                if (segments == null) return false;
                string text = cue.DisplayText;
                string speaker = segments[0].Speaker;
                if (runner == null)
                {
                    var go = new GameObject("GermanTTS-DialogPreparation");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    runner = go.AddComponent<DialogCueRunner119>();
                }
                Cancel();
                BarkAudio.StopBelow(category == SpeechCategory.Cutscene ? 400 : 300);
                var warmup = DialogPrefetch119.Take(cue, segments);
                DialogPrefetch119.Stop();
                TtsPlayback.Stop();
                pending = new DeferredDialogCue119(controller, cue, text, segments, warmup);
                Main.ModEntry.Logger.Log("[DIALOG-WAIT] " + speaker);
                return true;
            }
            catch (Exception ex)
            {
                Main.ModEntry.Logger.Log("[DIALOG-WAIT-ERROR] " + ex);
                return false;
            }
        }

        internal static bool IsWaiting(DialogController controller) =>
            pending != null && ReferenceEquals(pending.controller, controller);

        internal static bool IsPreparing => pending != null;
        internal static int PendingPriority => pending == null ? 0 :
            pending.segments[0].Category == SpeechCategory.Cutscene ? 400 : 300;

        internal static bool Take(DialogController controller, BlueprintCue cue, string text,
            out List<Segment>? segments, out List<byte[]>? waves)
        {
            segments = null; waves = null;
            if (ready == null || !ReferenceEquals(ready.controller, controller) ||
                !ReferenceEquals(ready.cue, cue) || ready.text != text) return false;
            segments = ready.segments; waves = ready.waves;
            ready = null;
            return waves != null;
        }

        private void Release(bool cancel)
        {
            if (cancel) cancellation.Cancel();
            _ = task.ContinueWith(t => { var observed = t.Exception; cancellation.Dispose(); },
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        internal static void Cancel()
        {
            var old = pending; pending = null; ready = null;
            old?.Release(true);
        }

        internal static void Tick()
        {
            var p = pending;
            if (p == null) return;
            if (p.controller.Dialog == null || p.controller.DialogStopScheduled)
            { Cancel(); return; }
            // A world interaction may already be speaking when a dialog is opened.
            int priority = p.segments[0].Category == SpeechCategory.Cutscene ? 400 : 300;
            if (!BarkAudio.CanStart(priority)) return;
            if (!p.task.IsCompleted && p.age.Elapsed.TotalSeconds < 45) return;
            pending = null;
            bool success = p.task.Status == TaskStatus.RanToCompletion;
            Main.ModEntry.Logger.Log("[DIALOG-WAIT-DONE] " + p.segments[0].Speaker + " | " +
                p.age.ElapsedMilliseconds + " ms | ready=" + success);
            if (success) { p.waves = p.task.Result; ready = p; }
            else Main.ModEntry.Logger.Log("[DIALOG-WAIT-FALLBACK] Sprachausgabe fehlgeschlagen oder Zeitlimit erreicht.");
            p.Release(!success);
            try
            {
                Replaying = true;
                PlayCue.Invoke(p.controller, new object[] { p.cue });
            }
            catch (Exception ex) { Main.ModEntry.Logger.Log("[DIALOG-WAIT-REPLAY-ERROR] " + ex); }
            finally { Replaying = false; ready = null; }
        }
    }

    public sealed class DialogCueRunner119 : MonoBehaviour
    {
        private void Update() => DeferredDialogCue119.Tick();
        private void OnDestroy() => DeferredDialogCue119.Cancel();
    }

    [HarmonyPatch(typeof(DialogController), "PlayBasicCue")]
    internal static class DelayDialogCuePatch119
    {
        private static bool Prefix(DialogController __instance, BlueprintCue cue) =>
            !DeferredDialogCue119.TryDefer(__instance, cue);
    }

    [HarmonyPatch]
    internal static class DelayDialogAnswerPatch119
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var method in typeof(DialogController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (method.Name == "SelectAnswer") yield return method;
        }
        private static bool Prefix(DialogController __instance) => !DeferredDialogCue119.IsWaiting(__instance);
    }
}
