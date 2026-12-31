using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Kingmaker.Code.UI.MVVM.VM.Bark;
using UnityEngine;

namespace RogueTraderGermanTTS
{
    // Keep the game handle alive without creating its visual bark until audio exists.
    internal sealed class DeferredBarkHandle119 : IBarkHandle
    {
        private static readonly List<DeferredBarkHandle119> Handles=new List<DeferredBarkHandle119>();
        private static DeferredBarkRunner119? runner;
        private readonly MethodBase method;
        private readonly object[] args;
        private readonly List<Segment> segments;
        private readonly bool cutscene;
        private readonly bool worldNarration;
        private readonly object? owner,wrapper;
        private readonly bool? combatAtRequest, movingAtRequest;
        private readonly CancellationTokenSource cancellation=new CancellationTokenSource();
        private readonly Stopwatch age=Stopwatch.StartNew();
        private readonly List<Task<TtsResult>> tasks=new List<Task<TtsResult>>();
        private IBarkHandle? live;
        private bool stopped, released;

        private static bool IsEssential(Segment segment) => segment.Category == SpeechCategory.Cutscene ||
            (segment.Category == SpeechCategory.Dialogue && segment.Speaker == "Erzaehler");

        private DeferredBarkHandle119(MethodBase method,object[] args,List<Segment> segments,object? owner,object? wrapper)
        {
            this.method=method;this.args=(object[])args.Clone();this.segments=segments;
            cutscene=IsEssential(segments[0]);
            worldNarration=segments[0].Category == SpeechCategory.Dialogue && segments[0].Speaker == "Erzaehler";
            this.owner=owner;this.wrapper=wrapper;
            combatAtRequest=ReadCombat(owner,wrapper!=null);
            movingAtRequest=ReadMoving(owner,wrapper!=null);
        }
        private static bool? ReadMoving(object? unit,bool manager=false)
        {
            try
            {
                if(manager)unit=UnitAsksDiagnose.Read(unit,"Unit");
                if(UnitAsksDiagnose.Read(unit,"IsMoving") is bool direct)return direct;
                var agent=UnitAsksDiagnose.Read(unit,"MovementAgent");
                return UnitAsksDiagnose.Read(agent,"IsMoving") is bool value?value:(bool?)null;
            }
            catch(Exception) { return null; }
        }
        private static bool? ReadCombat(object? unit,bool manager=false)
        {
            try
            {
                if(manager)unit=UnitAsksDiagnose.Read(unit,"Unit");
                if(UnitAsksDiagnose.Read(unit,"IsInCombat") is bool direct)return direct;
                var state=UnitAsksDiagnose.Read(unit,"CombatState");
                return UnitAsksDiagnose.Read(state,"IsInCombat") is bool value?value:(bool?)null;
            }
            catch(Exception) { return null; }
        }
        internal static IBarkHandle Schedule(MethodBase method,object[] args,List<Segment> segments,object? owner,object? wrapper)
        {
            if(segments.Count==0 || TtsSettings.EffectiveVolume(segments[0].Category)<=0)
                return SilentBarkHandle119.Instance;
            bool cutscene=IsEssential(segments[0]);
            if(!cutscene && (Handles.Count>=12 || !BarkAudio.CanStartBackground(segments[0].Category) ||
                NativeSafety119.IsLow()))return SilentBarkHandle119.Instance;
            if(runner==null)
            {
                var go=new GameObject("GermanTTS-BackgroundPreparation");
                UnityEngine.Object.DontDestroyOnLoad(go);
                runner=go.AddComponent<DeferredBarkRunner119>();
            }
            var handle=new DeferredBarkHandle119(method,args,segments,owner,wrapper);
            try
            {
                foreach(var segment in segments)
                    handle.tasks.Add(cutscene
                        ? Main.Service.FetchAsync(segment,TtsSettings.EffectiveSpeed(segment.Category),SynthesisPriority.High,handle.cancellation.Token)
                        : Main.Service.BackgroundAsync(segment,TtsSettings.EffectiveSpeed(segment.Category),handle.cancellation.Token));
                Handles.Add(handle);
                return handle;
            }
            catch(Exception)
            {
                handle.InterruptBark();handle.Release();
                return SilentBarkHandle119.Instance;
            }
        }
        internal static void CancelOwner(object owner)
        {
            foreach(var h in Handles)
                if(ReferenceEquals(h.owner,owner))h.InterruptBark();
        }
        internal static void StopAll()
        {
            foreach(var h in Handles)if(!h.cutscene)h.InterruptBark();
        }
        internal static void StopEverything()
        {
            foreach(var h in Handles)h.InterruptBark();
        }
        public bool IsPlayingBark() => !stopped && (live==null || live.IsPlayingBark());
        public void InterruptBark()
        {
            if(stopped)return;
            stopped=true;
            if(!released)cancellation.Cancel();
            if(live!=null)
            {
                BarkAudio.End(live);
                try { live.InterruptBark(); } catch(Exception) {}
            }
        }
        private bool Valid()
        {
            if(stopped || (!cutscene && !BarkAudio.CanStartBackground(segments[0].Category)))return false;
            var category=segments[0].Category;
            if(category==SpeechCategory.Ambient && TtsSettings.AmbientSpeechFrequency==0 ||
               category==SpeechCategory.Combat && (!TtsSettings.Commands || TtsSettings.CombatSpeechFrequency==0) ||
               category==SpeechCategory.Movement && (!TtsSettings.Commands || TtsSettings.MovementSpeechFrequency==0))return false;
            try
            {
                if(owner is UnityEngine.Object unity && !unity)return false;
                if(wrapper!=null && (owner==null ||
                    !ReferenceEquals(UnitAsksDiagnose.Read(owner,"m_CurrentlyActiveBark"),wrapper)))return false;
                object? unit=wrapper!=null?UnitAsksDiagnose.Read(owner,"Unit"):owner;
                if(category==SpeechCategory.Combat && combatAtRequest==true && ReadCombat(unit)==false)return false;
                if(category==SpeechCategory.Movement && movingAtRequest==true && ReadMoving(unit)==false)return false;
                if(unit is UnityEngine.Object obj && !obj)return false;
                if(UnitAsksDiagnose.Read(unit,"IsDisposed") is bool disposed && disposed)return false;
                if(UnitAsksDiagnose.Read(unit,"IsDead") is bool dead && dead)return false;
                if(UnitAsksDiagnose.Read(unit,"IsInGame") is bool inGame && !inGame)return false;
                return true;
            }
            catch(Exception) { return false; }
        }
        private void Release()
        {
            if(released)return;
            released=true;
            _=Task.WhenAll(tasks).ContinueWith(t=>{
                var observed=t.Exception;
                cancellation.Dispose();
            },CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
        }
        private void UpdateHandle()
        {
            if(live!=null)
            {
                if(!live.IsPlayingBark())stopped=true;
                return;
            }
            if(!Valid()){InterruptBark();return;}
            // Optional speech is never queued past its useful lifetime.
            if(!cutscene && age.Elapsed.TotalSeconds>2)
            {
                if(tasks.TrueForAll(t=>t.IsCompleted))stopped=true;
                else if(age.Elapsed.TotalSeconds>15)InterruptBark();
                return;
            }
            int priority=SpeechPriority119.Of(segments[0]);
            if(!BarkAudio.CanStart(priority))return;
            if(worldNarration)
            {
                // World interactions must not overlap a dialog or another interaction.
                // Preserve request order even though Tick visits handles in reverse.
                if(DeferredDialogCue119.IsPreparing)return;
                int position=Handles.IndexOf(this);
                for(int i=0;i<position;i++)
                    if(Handles[i].worldNarration && !Handles[i].stopped)return;
            }
            if(cutscene && age.Elapsed.TotalSeconds>45 && tasks.Exists(t=>!t.IsCompleted))
            {
                if(worldNarration) { InterruptBark(); return; }
                ReplayOriginal(); return;
            }
            foreach(var task in tasks)if(!task.IsCompleted)return;
            var waves=new List<byte[]>();
            foreach(var task in tasks)
            {
                if(task.IsCanceled || task.IsFaulted || task.Result.Audio==null)
                { if(cutscene && !worldNarration)ReplayOriginal(); else InterruptBark();return; }
                waves.Add(task.Result.Audio);
            }
            // Replay only the visual game bark. Its original voice is muted.
            try
            {
                BarkDiagnose.Replaying=true;BarkDiagnose.Mute=true;
                live=method.Invoke(null,args) as IBarkHandle;
            }
            catch(Exception) { stopped=true; }
            finally { BarkDiagnose.Replaying=false;BarkDiagnose.Mute=false;Release(); }
            if(live==null){stopped=true;return;}
            BarkAudio.Begin(live,segments,waves);
        }
        private void ReplayOriginal()
        {
            // Preserve the game's own speech and visual if synthesis fails.
            Main.ModEntry.Logger.Log("[CUTSCENE-WAIT-FALLBACK] Originalausgabe wird fortgesetzt.");
            try
            {
                BarkDiagnose.Replaying=true; BarkDiagnose.Mute=false;
                live=method.Invoke(null,args) as IBarkHandle;
            }
            catch(Exception ex) { Main.ModEntry.Logger.Log("[CUTSCENE-WAIT-ERROR] "+ex); }
            finally { BarkDiagnose.Replaying=false; cancellation.Cancel(); Release(); }
            if(live==null)stopped=true;
        }
        internal static void Tick()
        {
            for(int i=Handles.Count-1;i>=0;i--)
            {
                var h=Handles[i];
                try { h.UpdateHandle(); } catch(Exception) { h.InterruptBark(); }
                if(!h.stopped)continue;
                h.Release();BackgroundBarkHandles119.Remove(h);Handles.RemoveAt(i);
            }
        }
    }

    public sealed class DeferredBarkRunner119 : MonoBehaviour
    {
        private void Update() => DeferredBarkHandle119.Tick();
        private void OnDestroy() => DeferredBarkHandle119.StopEverything();
    }
}
