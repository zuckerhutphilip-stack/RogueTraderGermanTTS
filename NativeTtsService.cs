using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeTtsService : IDisposable
    {
        private readonly NativeVoiceData data;
        private readonly string runtimeRoot;
        private readonly NativeStartup119 startup;
        internal string Status119 => startup.Status;
        internal bool Failed119 => startup.Failed;
        internal void Configure119(int mode) => startup.Configure(mode);
        internal void Retry119() => startup.Retry();
        private readonly NativeLinguisticEngine119 linguistics119;
        private readonly NativeVoiceAssignment assignment;
        private readonly NativeModelManager models;
        private readonly NativeSynthesisQueue queue;

        internal NativeTtsService(string root)
        {
            runtimeRoot=Path.GetFullPath(root);
            linguistics119 = new NativeLinguisticEngine119(Path.Combine(root,"119"));
            data = new NativeVoiceData(root);
            assignment = new NativeVoiceAssignment(data);
            models = new NativeModelManager(root);
            queue = new NativeSynthesisQueue();
            startup = new NativeStartup119(queue,(yieldRequested,token)=>
                linguistics119.Prepare(()=>queue.Pending,NativeSafety119.IsLow,line=>NativeProductionLog119.Write(runtimeRoot,line),token,yieldRequested),
                line=>NativeProductionLog119.Write(runtimeRoot,line));
        }

        internal Task<TtsResult> FetchAsync(Segment segment, float speed,
            SynthesisPriority priority, CancellationToken token = default)
        {
            // Capture the request before handing it to the worker.
            string name = segment.Speaker, gender = segment.Gender;
            string character = segment.CharacterId, text = segment.Text;
            string group = segment.SpeechGroup, category = segment.EventCategory;
            string? explicitProfile = segment.ProfileId;
            string scope = segment.DialogueScope;
            var snapshot=startup.Capture();
            int requestedMode=snapshot.Mode;
            bool log=TtsSettings.Diagnostics;
            var speechCategory=segment.Category;
            var request=queue.Enqueue(() =>
            {
                try
                {
                    token.ThrowIfCancellationRequested();
                    string resolved = data.ResolveText(text, group, category);
                    if (resolved.Length == 0 || resolved.Length > 10000)
                        throw new ArgumentException("Invalid text length");
                    string profile = name == "Erzaehler" ? assignment.Assign("__narrator__") :
                        explicitProfile ?? assignment.Assign(character, gender, name);
                    var voice = data.SelectVoice(profile);
                    string original=resolved;
                    bool enabled=startup.MayUse(snapshot);
                    var analyzeClock=Stopwatch.StartNew();
                    var decision=linguistics119.Analyze(resolved,voice.Model,scope,requestedMode,
                        ()=>queue.Pending,NativeSafety119.IsLow,enabled,token);
                    long analysisMs=analyzeClock.ElapsedMilliseconds;
                    if(decision.Status=="analysis_failure_original")startup.MarkRuntimeFailure();
                    // Preserve historical corrections; only approved candidates may modify output.
                    bool apply=decision.CanApply&&startup.MayUse(snapshot)&&
                        linguistics119.CanApply(requestedMode,()=>queue.Pending,NativeSafety119.IsLow,enabled);
                    string? baseline=log?data.Normalize(original,voice.Model,token:token):null;
                    try {
                        resolved=!apply&&baseline!=null?baseline:data.Normalize(resolved,voice.Model,decision.Candidates,apply,token);
                    } catch(OperationCanceledException){throw;} catch(Exception){apply=false;resolved=data.Normalize(original,voice.Model,token:token);}
                    token.ThrowIfCancellationRequested();
                    if(apply&&!startup.MayUse(snapshot)){apply=false;resolved=baseline??data.Normalize(original,voice.Model,token:token);}
                    var synthClock=Stopwatch.StartNew();
                    NativePiper.Audio Synthesize(string value){
                        token.ThrowIfCancellationRequested();
                        return models.Synthesize(voice.Model,value,voice.SpeakerId,speed,enabled?(Action)(()=>linguistics119.ObserveSegment(()=>queue.Pending,NativeSafety119.IsLow)):null);
                    }
                    bool ProsodyAllowed()=>apply&&startup.MayProsody(snapshot,voice.Model)&&linguistics119.CanApply(requestedMode,()=>queue.Pending,NativeSafety119.IsLow,enabled);
                    var prosodyResult=NativeSpeechProsody119.Render(resolved,voice.Model=="de_DE-mls-medium.onnx",speed,Synthesize,ProsodyAllowed,token);
                    var audio=prosodyResult.Audio;
                    long synthMs=synthClock.ElapsedMilliseconds;
                    token.ThrowIfCancellationRequested();
                    if(log){
                        string changed=baseline!=null&&baseline!=resolved?"1":"0";
                        var line=$"SPEECH mode={requestedMode} level={linguistics119.Level} model={voice.Model} category={speechCategory} chars={original.Length} status={decision.Status} evidence={decision.EvidenceStatus} groups={decision.Evidence.Count} candidates={decision.Candidates.Count} approved={decision.Candidates.Count(c=>c.Approved)} allowed={(apply?1:0)} changed={changed} analysis_ms={analysisMs} synth_ms={synthMs} sample_rate={audio.SampleRate} pause_intents={decision.Prosody.Count} added_samples={prosodyResult.AddedSamples} splits={prosodyResult.Splits} rendered_intents={prosodyResult.Intentions} native_intents={prosodyResult.NativeIntentions} prosody={prosodyResult.Status} pending={queue.Pending} speed={speed.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                        NativeProductionLog119.Write(runtimeRoot,line);
                    }
                    return new TtsResult { Audio = EncodeWave(audio), Profile = profile };
                }
                catch (Exception ex) {
                    if(!(ex is OperationCanceledException))NativeProductionLog119.Write(runtimeRoot,"SPEECH_ERROR "+ex.GetType().Name);
                    return new TtsResult { Error = ex.ToString() };
                }
            }, priority, token);
            // Enqueue speech before a deferred low-priority preparation.
            startup.Schedule();
            return request;
        }

        private static byte[] EncodeWave(NativePiper.Audio audio)
        {
            int size = checked(audio.Samples.Length * 2);
            float peak = 0;
            foreach (float sample in audio.Samples) peak = Math.Max(peak, Math.Abs(sample));
            float gain = peak > 0 ? 0.95f / peak : 1f;
            using (var stream = new MemoryStream(checked(size + 44)))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(0x46464952); writer.Write(checked(size + 36));
                writer.Write(0x45564157); writer.Write(0x20746D66);
                writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(audio.SampleRate); writer.Write(checked(audio.SampleRate * 2));
                writer.Write((short)2); writer.Write((short)16);
                writer.Write(0x61746164); writer.Write(size);
                foreach (float sample in audio.Samples)
                    writer.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, sample * gain)) * 32767f));
                writer.Flush();
                return stream.ToArray();
            }
        }

        public void Dispose()
        {
            startup.Stop();
            queue.Dispose();
            startup.Dispose();
            linguistics119.Dispose();
            models.Dispose();
        }
    }
}
