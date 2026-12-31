using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Kingmaker.Controllers.Dialog;
using Kingmaker.DialogSystem;
using Kingmaker.DialogSystem.Blueprints;

namespace RogueTraderGermanTTS
{
    // Warm likely next cues while the current line is visible. Never select
    // answers or evaluate game conditions here.
    internal static class DialogPrefetch119
    {
        private static readonly List<Warmup> Active = new List<Warmup>();

        internal sealed class Warmup
        {
            internal readonly BlueprintCue Cue;
            internal readonly List<Segment> Segments;
            private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
            private volatile bool selected;
            internal readonly Task<List<byte[]>> Task;
            internal Warmup(BlueprintCue cue,List<Segment> segments)
            {
                Cue=cue; Segments=segments;
                Task=Run();
                _=Task.ContinueWith(t=>{var observed=t.Exception; cancellation.Dispose();},
                    CancellationToken.None,TaskContinuationOptions.ExecuteSynchronously,TaskScheduler.Default);
            }
            internal void Select() => selected=true;
            internal void Cancel()
            {
                try { cancellation.Cancel(); } catch(ObjectDisposedException) {}
            }
            private async Task<List<byte[]>> Run()
            {
                var waves=new List<byte[]>();
                foreach(var segment in Segments.Take(1))
                {
                    cancellation.Token.ThrowIfCancellationRequested();
                    var result=selected
                        ? await Main.Service.FetchAsync(segment,TtsSettings.EffectiveSpeed(segment.Category),
                            SynthesisPriority.High,cancellation.Token).ConfigureAwait(false)
                        : await Main.Service.WarmDialogueAsync(segment,TtsSettings.EffectiveSpeed(segment.Category),
                            cancellation.Token).ConfigureAwait(false);
                    if(result.Audio==null || result.Audio.Length==0)
                        throw new InvalidOperationException(result.Error??"Leere Sprachausgabe");
                    waves.Add(result.Audio);
                }
                return waves;
            }
        }

        internal static void Stop()
        {
            foreach(var entry in Active) entry.Cancel();
            Active.Clear();
        }

        private static bool Same(List<Segment> a,List<Segment> b)
        {
            if(a.Count!=b.Count)return false;
            for(int i=0;i<a.Count;i++)
            {
                var x=a[i]; var y=b[i];
                if(x.Text!=y.Text || x.Speaker!=y.Speaker || x.CharacterId!=y.CharacterId ||
                    x.Gender!=y.Gender || x.ProfileId!=y.ProfileId || x.Category!=y.Category ||
                    x.DialogueScope!=y.DialogueScope || x.EmotionHint!=y.EmotionHint ||
                    !x.EmotionCandidates.SequenceEqual(y.EmotionCandidates))return false;
            }
            return true;
        }

        internal static Warmup? Take(BlueprintCue cue,List<Segment> segments)
        {
            foreach(var entry in Active)
            {
                if(!ReferenceEquals(entry.Cue,cue) || !Same(entry.Segments,segments))continue;
                Active.Remove(entry);
                entry.Select();
                Main.ModEntry.Logger.Log("[DIALOG-WARM-HIT] " + segments[0].Speaker + " | " +
                    (entry.Task.Status == TaskStatus.RanToCompletion ? "fertig" : "noch nicht fertig"));
                return entry;
            }
            return null;
        }

        internal static void Start(DialogController controller,BlueprintCue current)
        {
            Stop();
            if(controller.Dialog==null)return;
            var seen=new HashSet<string>(StringComparer.Ordinal);
            int inspected=0;
            void Visit(BlueprintCueBase? item,int depth)
            {
                if(item==null || depth>2 || inspected>=16 || Active.Count>=3)return;
                if(string.IsNullOrEmpty(item.AssetGuid) || !seen.Add(item.AssetGuid))return;
                inspected++;
                if(item is BlueprintCueSequence sequence)
                {
                    if(sequence.Cues!=null)
                        foreach(var reference in sequence.Cues)
                        {
                            if(Active.Count>=3 || inspected>=16)break;
                            try { Visit(reference?.Get(),depth+1); } catch(Exception) {}
                        }
                    return;
                }
                if(!(item is BlueprintCue cue) || ReferenceEquals(cue,current))return;
                var segments=DeferredDialogCue119.Build(controller,cue,SpeechCategory.Dialogue,false);
                if(segments==null || segments.Count>8 || segments.Sum(s=>s.Text.Length)>5000)return;
                Active.Add(new Warmup(cue,segments));
            }
            void VisitSelection(CueSelection? selection)
            {
                if(selection?.Cues==null)return;
                foreach(var reference in selection.Cues)
                {
                    if(Active.Count>=3 || inspected>=16)break;
                    try { Visit(reference?.Get(),0); } catch(Exception) {}
                }
            }
            try
            {
                VisitSelection(current.Continue);
                if(current.Answers!=null)
                    foreach(var reference in current.Answers)
                    {
                        if(Active.Count>=3 || inspected>=16)break;
                        try
                        {
                            var answer=reference?.Get();
                            if(answer is BlueprintAnswer single)VisitSelection(single.NextCue);
                            else if(answer is BlueprintAnswersList list && list.Answers!=null)
                                foreach(var child in list.Answers)
                                {
                                    if(Active.Count>=3 || inspected>=16)break;
                                    try { if(child?.Get() is BlueprintAnswer nested)VisitSelection(nested.NextCue); }
                                    catch(Exception) {}
                                }
                        }
                        catch(Exception) {}
                    }
            }
            catch(Exception) { Stop(); }
        }
    }
}
