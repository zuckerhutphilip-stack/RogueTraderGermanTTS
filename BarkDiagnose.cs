using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Threading;
using HarmonyLib;
using UnityEngine;
using NAudio.Wave;
using System.IO;
using Kingmaker.UI.Sound.Base;
using Kingmaker.Code.UI.MVVM.VM.Bark;

namespace RogueTraderGermanTTS
{
    // A suppressed bark still supplies the handle expected by game callers.
    internal sealed class SilentBarkHandle119 : IBarkHandle
    {
        internal static readonly SilentBarkHandle119 Instance = new SilentBarkHandle119();
        private SilentBarkHandle119() { }
        public bool IsPlayingBark() => false;
        public void InterruptBark() { }
    }

    internal static class BackgroundBarkHandles119
    {
        private static readonly HashSet<IBarkHandle> Active = new HashSet<IBarkHandle>();
        internal static void Add(IBarkHandle handle) => Active.Add(handle);
        internal static void Remove(object handle) { if(handle is IBarkHandle bark) Active.Remove(bark); }
        internal static void StopAll()
        {
            var handles = new List<IBarkHandle>(Active);
            Active.Clear();
            foreach(var handle in handles)
                try { handle.InterruptBark(); }
                catch(Exception ex) { Main.ModEntry.Logger.Log("[BARK-STOP-ERROR] " + ex); }
        }
    }

    [HarmonyPatch]
    public static class BarkDiagnose
    {
        [ThreadStatic] internal static int Depth;
        [ThreadStatic] internal static bool Mute;
        [ThreadStatic] internal static bool Replaying;
        internal sealed class State { public List<Segment> Segments = new List<Segment>(); public bool Entered; public bool Outer; }
        static IEnumerable<MethodBase> TargetMethods()
        {
            var t = AccessTools.TypeByName("Kingmaker.Code.UI.MVVM.VM.Bark.BarkPlayer");
            foreach(var m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                if(m.Name == "Bark" || m.Name == "BarkSubtitle" || m.Name == "BarkExploration") yield return m;
        }
        static object? Read(object? obj, string name)
        {
            if(obj == null) return null;
            for(var t = obj.GetType(); t != null; t = t.BaseType)
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                foreach(var p in t.GetProperties(flags)) if(p.Name == name && p.GetIndexParameters().Length == 0)
                    try { var v = p.GetValue(obj); if(v != null) return v; } catch { }
                var f = t.GetField(name, flags); if(f != null) try { return f.GetValue(obj); } catch { }
            }
            return null;
        }
        static string Str(object? obj) => obj?.ToString() ?? "";
        static string Local(object? obj) => obj is string s ? s : Str(Read(obj,"Text"));
        static bool Prefix(MethodBase __originalMethod, object[] __args, ref IBarkHandle __result, out State __state)
        {
            __state = new State();
            __state.Outer = Depth == 0; Depth++; __state.Entered = true;
            if(Replaying)return true;
            if(UnitAsksDiagnose.InsideAsk && UnitAsksDiagnose.SuppressBarkVisual)
            {
                __result=SilentBarkHandle119.Instance;
                return false;
            }
            if(__state.Outer && UnitAsksDiagnose.InsideAsk && UnitAsksDiagnose.DeferredSegment!=null)
            {
                if(UnitAsksDiagnose.DeferredStarted)
                { __result=SilentBarkHandle119.Instance; return false; }
                UnitAsksDiagnose.DeferredStarted=true;
                var segment=UnitAsksDiagnose.DeferredSegment;
                __result=DeferredBarkHandle119.Schedule(__originalMethod,__args,new List<Segment>{segment},
                    UnitAsksDiagnose.DeferredOwner,UnitAsksDiagnose.DeferredWrapper);
                if(__result is SilentBarkHandle119 && segment.Category==SpeechCategory.Cutscene)
                { UnitAsksDiagnose.DeferredStarted=false; return true; }
                return false;
            }
            if(!__state.Outer || UnitAsksDiagnose.InsideAsk) return true;
            bool cutscene = CutsceneContext.IsActive();
            if(!TtsSettings.Cutscenes && cutscene) return true;
            Mute = false;
            try {
                object? entity = null; string text = "", name = "";
                var ps = __originalMethod.GetParameters();
                for(int i=0;i<ps.Length;i++) {
                    if(ps[i].Name == "entity") entity = __args[i];
                    if(ps[i].Name == "text") text = Local(__args[i]);
                    if(ps[i].Name == "speakerName" || ps[i].Name == "overrideName") { var n = Local(__args[i]); if(n.Length>0) name=n; }
                }
                if(string.IsNullOrWhiteSpace(text)) return true;
                bool worldNarration=WorldNarration119.IsWorldBark(entity,name.Length>0);
                bool interactionSpeech=WorldNarration119.IsInteractionBark(entity);
                if(worldNarration) name="Erzaehler";
                if(name.Length==0) name=Str(Read(entity,"Name"));
                if(name.Length==0) name="Unbekannter Sprecher";
                if(!cutscene && !worldNarration && !interactionSpeech && (DialogSpeechGuard119.IsOpen || BarkAudio.HasPrioritySpeech || TtsPlayback.HasPrioritySpeech ||
                    !AmbientSpeechGate119.Accept(TtsSettings.AmbientSpeechFrequency)))
                {
                    // Skip the bark itself, including its show/hide events and original voice.
                    __result=SilentBarkHandle119.Instance;
                    return false;
                }
                var bp=Read(entity,"Blueprint"); var id=Str(Read(bp,"AssetGuid"));
                var g=Str(Read(entity,"Gender") ?? Read(bp,"Gender"));
                var gender=g=="Male"?"male":g=="Female"?"female":"unknown";
                __state.Segments=TextProcessor.Process(text,name,worldNarration);
                foreach(var s in __state.Segments) {
                    s.Category = cutscene ? SpeechCategory.Cutscene : (worldNarration || interactionSpeech) ? SpeechCategory.Dialogue : SpeechCategory.Ambient;
                    if(s.Speaker=="Erzaehler") continue;
                    s.CharacterId=id.Length>0?"BP:"+id:"NAME:"+name; s.Gender=gender; PlayerVoice.Apply(s, entity);
                }
                Mute=__state.Segments.Count>0;
                Main.ModEntry.Logger.Log("[BARK-TTS] "+name+" | "+gender+" | BP:"+id+" | interaction="+interactionSpeech+" | "+__originalMethod.Name+" | "+text);
                if(__state.Segments.Count>0)
                {
                    __result=DeferredBarkHandle119.Schedule(__originalMethod,__args,__state.Segments,entity,null);
                    __state.Segments=new List<Segment>();
                    Mute=false;
                    if(cutscene && __result is SilentBarkHandle119 && !worldNarration) return true;
                    return false;
                }
            } catch(Exception ex) { Mute=false; __state.Segments.Clear(); Main.ModEntry.Logger.Log("[BARK-TTS-ERROR] "+ex); }
            return true;
        }
        static void Postfix(object __result, State __state)
        {
            if(Replaying)return;
            if(__result is DeferredBarkHandle119 deferred && !UnitAsksDiagnose.InsideAsk &&
                __state.Outer && __state.Segments.Count>0 && __state.Segments[0].Category==SpeechCategory.Ambient)
                BackgroundBarkHandles119.Add(deferred);
            if(UnitAsksDiagnose.InsideAsk && UnitAsksDiagnose.TrackBackgroundBark && __result is IBarkHandle backgroundHandle)
                BackgroundBarkHandles119.Add(backgroundHandle);
            if(__state.Outer && __result is IBarkHandle handle && __state.Segments.Count>0 &&
                __state.Segments[0].Category==SpeechCategory.Ambient) BackgroundBarkHandles119.Add(handle);
            if(__state.Outer && __result != null && __state.Segments.Count>0) try { BarkAudio.Begin(__result,__state.Segments); } catch(Exception ex) { Main.ModEntry.Logger.Log("[BARK-TTS-ERROR] "+ex); }
        }
        static Exception? Finalizer(Exception? __exception, State __state)
        {
            if(__state != null && __state.Entered) { Depth=Math.Max(0,Depth-1); if(__state.Outer) Mute=false; }
            return __exception;
        }
    }
    [HarmonyPatch]
    public static class BarkVoiceMute
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            var t=AccessTools.TypeByName("Kingmaker.UI.Sound.VoiceOverPlayer");
            foreach(var m in t.GetMethods(BindingFlags.Public|BindingFlags.Static)) if(m.Name=="PlayVoiceOver" && m.ReturnType==typeof(VoiceOverStatus)) yield return m;
        }
        static bool Prefix(ref VoiceOverStatus __result)
        {
            if(!BarkDiagnose.Mute) return true;
            __result=null!; return false;
        }
    }
    [HarmonyPatch]
    public static class BarkInterruptDiagnose
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach(var n in new[]{"BarkHandle","SubtitleBarkHandle"}) yield return AccessTools.Method(AccessTools.TypeByName("Kingmaker.Code.UI.MVVM.VM.Bark."+n),"InterruptBark");
        }
        static void Prefix(object __instance) { BackgroundBarkHandles119.Remove(__instance); BarkAudio.TraceInterrupt(__instance); BarkAudio.End(__instance); }
    }
    [HarmonyPatch]
    public static class BarkDurationFix
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach(var n in new[]{"BarkHandle","SubtitleBarkHandle"})
            {
                var t=AccessTools.TypeByName("Kingmaker.Code.UI.MVVM.VM.Bark."+n);
                yield return AccessTools.Method(t,"IsPlayingBark");
                foreach(var m in t.GetMethods(BindingFlags.Instance|BindingFlags.NonPublic)) if(m.Name.EndsWith(".Tick",StringComparison.Ordinal) && m.GetParameters().Length==1) yield return m;
            }
        }
        static void Prefix(object __instance) { BarkAudio.ProtectDuration(__instance); }
    }
    public sealed class BarkAudio : MonoBehaviour
    {
        static readonly Dictionary<object,BarkAudio> Active=new Dictionary<object,BarkAudio>();
        static string Remaining(object h) => AccessTools.Field(h.GetType(), "m_RemainingTime")?.GetValue(h)?.ToString() ?? "n/a";
        public static void TraceInterrupt(object h) { if(Active.TryGetValue(h,out var a)) Main.ModEntry.Logger.Log("[BARK-DIAG-INTERRUPT] id="+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(h)+" remaining="+Remaining(h)+" position="+a.reader?.CurrentTime+" total="+a.reader?.TotalTime+" stack="+Environment.StackTrace); }
        public static void ProtectDuration(object h)
        {
            if(!Active.TryGetValue(h,out var a) || !a.protectDuration) return;
            var f=AccessTools.Field(h.GetType(),"m_RemainingTime");
            if(f==null || !(f.GetValue(h) is float remaining)) return;
            float needed=1f;
            if(a.reader!=null) needed=Math.Max(needed,(float)(a.reader.TotalTime-a.reader.CurrentTime).TotalSeconds+0.25f);
            if(remaining<needed) f.SetValue(h,needed);
        }
        bool protectDuration;
        private SpeechCategory playingCategory;
        private SpeechCategory requestedCategory;
        internal static bool HasPrioritySpeech { get { foreach(var a in Active.Values) if(!SpeechCategories.IsLowPriority(a.requestedCategory) && TtsSettings.EffectiveVolume(a.requestedCategory)>0f) return true; return false; } }
        private int requestedPriority;
        internal static bool CanStart(int priority)
        {
            if(DeferredDialogCue119.PendingPriority>priority)return false;
            if(TtsPlayback.ActivePriority >= priority) return false;
            foreach(var a in Active.Values)
                if(a.requestedPriority >= priority && TtsSettings.EffectiveVolume(a.requestedCategory)>0f) return false;
            return true;
        }
        internal static void StopBelow(int priority)
        {
            var handles=new List<object>();
            foreach(var pair in Active) if(pair.Value.requestedPriority<priority) handles.Add(pair.Key);
            foreach(var h in handles)
            {
                Main.ModEntry.Logger.Log("[SPEECH-PREEMPT] bark priority below " + priority);
                End(h);
                if(h is IBarkHandle bark) try { bark.InterruptBark(); } catch(Exception) { }
            }
        }
        internal static bool CanStartBackground(SpeechCategory category) =>
            TtsSettings.EffectiveVolume(category)>0f && !DialogSpeechGuard119.IsOpen &&
            !HasPrioritySpeech && !TtsPlayback.HasPrioritySpeech && Active.Count<3;
        readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        object? handle; WaveOutEvent? output; WaveFileReader? reader; MemoryStream? stream;
        public static void Begin(object h,List<Segment> segments,List<byte[]>? prepared=null)
        {
            if(segments.Count==0) return;
            var category=segments[0].Category;
            if(TtsSettings.EffectiveVolume(category)<=0f) return;
            int priority=SpeechPriority119.Of(segments[0]);
            if(!CanStart(priority)) return;
            if(TtsPlayback.ActivePriority>0 && TtsPlayback.ActivePriority<priority) TtsPlayback.Stop();
            StopBelow(priority);
            if(SpeechCategories.IsLowPriority(category)) { if(DialogSpeechGuard119.IsOpen || HasPrioritySpeech || TtsPlayback.HasPrioritySpeech) return; }
            else StopLowPriority();
            if(Active.ContainsKey(h)) return;
            if(Active.Count>=3) return;
            var go=new GameObject("GermanTTS-Bark"); DontDestroyOnLoad(go);
            var a=go.AddComponent<BarkAudio>(); a.handle=h; a.requestedCategory=category; a.requestedPriority=priority; a.protectDuration=h.GetType().FullName=="Kingmaker.Code.UI.MVVM.VM.Bark.BarkHandle" || h.GetType().FullName=="Kingmaker.Code.UI.MVVM.VM.Bark.SubtitleBarkHandle"; Active.Add(h,a); Main.ModEntry.Logger.Log("[BARK-DIAG-BEGIN] id="+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(h)+" priority="+priority+" remaining="+Remaining(h)); a.StartCoroutine(a.Play(segments,prepared));
        }
        internal static void StopLowPriority() { DeferredBarkHandle119.StopAll(); NativeBackgroundCommands119.StopAll(); BackgroundBarkHandles119.StopAll(); var handles=new List<object>(); foreach(var pair in Active) if(SpeechCategories.IsLowPriority(pair.Value.requestedCategory)) handles.Add(pair.Key); foreach(var h in handles) End(h); }
        public static void End(object h) { if(Active.TryGetValue(h,out var a)) { Active.Remove(h); a.cancellation.Cancel(); a.StopAllCoroutines(); a.Release(); Destroy(a.gameObject); } }
        void Release() { try { output?.Dispose(); } catch {} output=null; try { reader?.Dispose(); stream?.Dispose(); } catch {} reader=null; stream=null; }
        IEnumerator Play(List<Segment> segments,List<byte[]>? prepared)
        {
            int index=0;
            foreach(var s in segments) {
                byte[]? ready=prepared!=null && index<prepared.Count?prepared[index]:null;
                index++;
                if (TtsSettings.EffectiveVolume(s.Category) <= 0f) continue;
                var watch=System.Diagnostics.Stopwatch.StartNew();
                TtsResult r;
                if(ready!=null)r=new TtsResult {Audio=ready};
                else {
                    var task=TtsPlayback.FetchAsync(s,cancellation.Token); while(!task.IsCompleted) yield return null;
                    if(task.IsCanceled) break;
                    if(task.IsFaulted) { Main.ModEntry.Logger.Log("[BARK-TTS-ERROR] "+task.Exception); break; }
                    r=task.Result;
                }
                if(r.Audio==null) { Main.ModEntry.Logger.Log("[BARK-TTS-ERROR] "+r.Error); break; }
                bool started=false;
                try { stream=new MemoryStream(r.Audio,false); reader=new WaveFileReader(stream); output=new WaveOutEvent{DeviceNumber=-1,DesiredLatency=100}; output.Init(reader); playingCategory = s.Category; output.Volume=TtsSettings.EffectiveVolume(playingCategory); ProtectDuration(handle!); output.Play(); started=true; Main.ModEntry.Logger.Log("[BARK-DIAG-PLAY] id="+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(handle!)+" fetch_ms="+watch.ElapsedMilliseconds+" duration="+reader.TotalTime+" remaining="+Remaining(handle!)); Main.ModEntry.Logger.Log("[BARK-PLAY] "+s.Speaker+" | "+r.Profile); } catch(Exception ex) { Main.ModEntry.Logger.Log("[BARK-TTS-ERROR] "+ex); }
                if(!started) break;
                yield return null; while(output!=null && output.PlaybackState==PlaybackState.Playing) yield return null; Main.ModEntry.Logger.Log("[BARK-DIAG-END] id="+System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(handle!)+" position="+reader?.CurrentTime+" total="+reader?.TotalTime); Release();
            }
            if(handle!=null) End(handle);
        }
        void Update() { if(output!=null) output.Volume=TtsSettings.EffectiveVolume(playingCategory); }
        void OnDestroy() { cancellation.Cancel(); cancellation.Dispose(); Release(); if(handle!=null && Active.TryGetValue(handle,out var a) && ReferenceEquals(a,this)) Active.Remove(handle); }
    }
}
