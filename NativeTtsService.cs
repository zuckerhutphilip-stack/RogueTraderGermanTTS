using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeTtsService : IDisposable
    {
        private readonly NativeVoiceData data;
        internal readonly string[] OptionalProfiles;
        internal readonly string[] TinyStyles;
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
        private readonly AdaptiveAudioCache119<(string Model,int Speaker,int Emotion,string Profile,string Text,float Speed,bool Prosody)> prepared
            =new AdaptiveAudioCache119<(string,int,int,string,string,float,bool)>();
        internal void MaintainAudioCache() => prepared.Maintain();
        internal void ClearAudioCache() => prepared.Clear();
        internal long AudioCacheLimit => prepared.LimitBytes;
        internal long AudioCacheUsed => prepared.UsedBytes;
        internal Task<TtsResult> PrefetchAsync(Segment segment,float speed,CancellationToken token)
            => FetchCoreAsync(segment,speed,SynthesisPriority.Low,token,null,true);
        // Use the same rendering path as the eventual dialogue. The caller
        // owns the result and can reuse an in-flight render when selected.
        internal Task<TtsResult> WarmDialogueAsync(Segment segment,float speed,CancellationToken token)
            => FetchCoreAsync(segment,speed,SynthesisPriority.Low,token,null,false,false,true);
        internal Task<TtsResult> BackgroundAsync(Segment segment,float speed,CancellationToken token)
            => FetchCoreAsync(segment,speed,SynthesisPriority.Low,token,null,true,true);

        internal NativeTtsService(string root)
        {
            runtimeRoot=Path.GetFullPath(root);
            linguistics119 = new NativeLinguisticEngine119(Path.Combine(root,"119"));
            data = new NativeVoiceData(root);
            OptionalProfiles = data.Optional.OrderBy(id=>id,StringComparer.Ordinal).ToArray();
            var tiny = data.Profiles.Values.FirstOrDefault(p=>p.DefaultVoice.Model=="tinytts.engine");
            TinyStyles = new[]{"neutral"}.Concat(tiny?.Emotions.Keys.OrderBy(k=>k,StringComparer.Ordinal).ToArray() ?? Array.Empty<string>()).ToArray();
            assignment = new NativeVoiceAssignment(data);
            models = new NativeModelManager(root);
            queue = new NativeSynthesisQueue();
            startup = new NativeStartup119(queue,(yieldRequested,token)=>
                linguistics119.Prepare(()=>queue.Pending,NativeSafety119.IsLow,line=>NativeProductionLog119.Write(runtimeRoot,line),token,yieldRequested),
                line=>NativeProductionLog119.Write(runtimeRoot,line));
        }

        internal Task<TtsResult> FetchAsync(Segment segment, float speed,
            SynthesisPriority priority, CancellationToken token = default)
            => FetchCoreAsync(segment,speed,priority,token,null);
        internal Task<TtsResult> FetchStreamingAsync(Segment segment,float speed,
            SynthesisPriority priority,CancellationToken token,Action<int,byte[]> onChunk)
            => FetchCoreAsync(segment,speed,priority,token,(rate,pcm,_)=>onChunk(rate,pcm));
        internal Task<TtsResult> FetchTimedStreamingAsync(Segment segment,float speed,
            SynthesisPriority priority,CancellationToken token,Action<int,byte[],int> onChunk)
            => FetchCoreAsync(segment,speed,priority,token,onChunk);
        private Task<TtsResult> FetchCoreAsync(Segment segment,float speed,
            SynthesisPriority priority,CancellationToken token,Action<int,byte[],int>? onChunk,bool speculative=false,bool persistAssignment=false,bool warmDialogue=false)
        {
            if(priority==SynthesisPriority.High&&!speculative)
            {
                DialogPrefetch119.Stop();
                AreaSpeechWarmup119.YieldToSpeech();
            }
            long cacheGeneration=prepared.Generation;
            // Capture the request before handing it to the worker.
            string name = segment.Speaker, gender = segment.Gender;
            string character = segment.CharacterId, text = segment.Text;
            string group = segment.SpeechGroup, category = segment.EventCategory;
            string? explicitProfile = segment.ProfileId;
            string? previewEmotion = segment.PreviewEmotion;
            string? emotionHint = segment.EmotionHint;
            string emotionSource = segment.EmotionSource;
            string narrator = TtsSettings.Narrator;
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
                    string profile = name == "Erzaehler" ? (data.Optional.Contains(narrator) ? narrator : assignment.Assign("__narrator__")) :
                        explicitProfile!=null && data.Profiles.ContainsKey(explicitProfile) ? explicitProfile : assignment.Assign(character, gender, name,(!speculative&&!warmDialogue)||persistAssignment);
                    string? inferred = name == "Erzaehler" || previewEmotion != null ? null :
                        emotionHint ?? NativeDialogueEmotion119.FromSpeech(text);
                    string? selectedEmotion = previewEmotion ?? (name == "Erzaehler" ? null :
                        segment.EmotionCandidates.Length>0
                            ? NativeDialogueEmotion119.Select(segment.EmotionCandidates,data.Profiles[profile].Emotions.Keys)
                            : NativeDialogueEmotion119.Select(inferred,data.Profiles[profile].Emotions.Keys));
                    var voice = data.SelectVoice(profile,selectedEmotion);
                    if(speculative&&!persistAssignment&&!models.CanPrefetch(voice.Model))
                        return new TtsResult {Error="Hintergrundvorbereitung wegen Ressourcenbedarf übersprungen."};
                    if(log && previewEmotion==null && selectedEmotion!=null)
                        NativeProductionLog119.Write(runtimeRoot,"DIALOGUE_EXPRESSION "+selectedEmotion+" source="+
                            (emotionSource.Length>0?emotionSource:"Direkte Rede"));
                    string original=resolved;
                    bool enabled=startup.MayUse(snapshot);
                    var analyzeClock=Stopwatch.StartNew();
                    var decision=linguistics119.Analyze(resolved,voice.Model,scope,requestedMode,
                        ()=>queue.Pending,NativeSafety119.IsLow,enabled,token,speculative);
                    long analysisMs=analyzeClock.ElapsedMilliseconds;
                    if(!speculative&&decision.Status=="analysis_failure_original")startup.MarkRuntimeFailure();
                    // Preserve historical corrections; only approved candidates may modify output.
                    bool apply=decision.CanApply&&startup.MayUse(snapshot)&&
                        linguistics119.CanApply(requestedMode,()=>queue.Pending,NativeSafety119.IsLow,enabled);
                    string? baseline=log?data.Normalize(original,voice.Model,token:token):null;
                    try {
                        resolved=!apply&&baseline!=null?baseline:data.Normalize(resolved,voice.Model,decision.Candidates,apply,token);
                    } catch(OperationCanceledException){throw;} catch(Exception){apply=false;resolved=data.Normalize(original,voice.Model,token:token);}
                    token.ThrowIfCancellationRequested();
                    if(apply&&!startup.MayUse(snapshot)){apply=false;resolved=baseline??data.Normalize(original,voice.Model,token:token);}
                    var preparedKey=(voice.Model,voice.SpeakerId,voice.EmotionId,profile,resolved,speed,
                        apply&&startup.MayProsody(snapshot,voice.Model));
                    if(prepared.TryGet(preparedKey,out var cached) && cached!=null)
                    {
                        if(log)NativeProductionLog119.Write(runtimeRoot,"AUDIO_CACHE_HIT model="+voice.Model);
                        return new TtsResult {Audio=cached,Profile=profile,
                            CacheResident=warmDialogue?()=>prepared.Contains(preparedKey):null};
                    }
                    var synthClock=Stopwatch.StartNew();
                    bool fallbackUsed=false;
                    bool streamed=false;
                    var delivered=new List<float>();
                    int deliveredRate=0;
                    SpeechAudio119 Repair(SpeechAudio119 a,string part)
                    {
                        try { return NativeAudioRepair119.Apply(a,voice.Model,profile,part,voice.EmotionId,token); }
                        catch(OperationCanceledException) { throw; }
                        catch(Exception ex) {
                            NativeProductionLog119.Write(runtimeRoot,"AUDIO_REPAIR_BYPASS "+ex.GetType().Name);
                            return a;
                        }
                    }
                    bool combinedRendering=false;
                    SpeechAudio119 Synthesize(string value){
                        token.ThrowIfCancellationRequested();
                        // Prosody can synthesize fragments and insert pauses after synthesis.
                        // Only stream when the final render is guaranteed to be the original audio.
                        bool streamSafe=!combinedRendering && (!ProsodyAllowed() || NativeProsody119.Plan(resolved).Count==0);
                        Action<SpeechAudio119>? deliver=NativeSubtitldWorker.IsModel(voice.Model) && onChunk!=null && streamSafe ? a=>{
                            var repaired=Repair(a,value);
                            if(deliveredRate!=0 && deliveredRate!=repaired.SampleRate)throw new InvalidDataException("Sample rate changed");
                            deliveredRate=repaired.SampleRate;
                            delivered.AddRange(repaired.Samples);
                            var pcm=EncodePcm(repaired.Samples,1f);
                            streamed=true;
                            onChunk(repaired.SampleRate,pcm,repaired.PauseAfterMs);
                        } : null;
                        return models.Synthesize(voice.Model,value,voice.SpeakerId,speed,enabled&&!speculative?(Action)(()=>linguistics119.ObserveSegment(()=>queue.Pending,NativeSafety119.IsLow)):null,voice.EmotionId,token,deliver);
                    }
                    bool ProsodyAllowed()=>apply&&startup.MayProsody(snapshot,voice.Model)&&linguistics119.CanApply(requestedMode,()=>queue.Pending,NativeSafety119.IsLow,enabled);
                    NativeSpeechProsody119.Result prosodyResult;
                    try {
                        if (voice.Model=="tinytts.engine" && ProsodyAllowed())
                        {
                            combinedRendering=true;
                            try
                            {
                                prosodyResult=NativeCombinedSpeech119.Render(resolved,voice.Model,speed,Synthesize,token);
                            }
                            catch(OperationCanceledException) { throw; }
                            catch(Exception ex)
                            {
                                NativeProductionLog119.Write(runtimeRoot,"COMBINED_SPEECH_FALLBACK "+ex.GetType().Name);
                                prosodyResult=NativeSpeechProsody119.Render(resolved,false,speed,Synthesize,()=>false,token);
                            }
                            finally { combinedRendering=false; }
                        }
                        else prosodyResult=NativeSpeechProsody119.Render(resolved,false,speed,Synthesize,ProsodyAllowed,token);
                    } catch(Exception ex) when (data.Optional.Contains(profile) && previewEmotion==null && !streamed && !token.IsCancellationRequested) {
                        NativeProductionLog119.Write(runtimeRoot,"VOICE_FALLBACK "+voice.Model+" "+ex.GetType().Name);
                        fallbackUsed=true;
                        profile="pocket_rafael";
                        voice=data.SelectVoice(profile);
                        resolved=data.Normalize(original,voice.Model,token:token);
                        apply=false;
                        prosodyResult=NativeSpeechProsody119.Render(resolved,false,speed,Synthesize,()=>false,token);
                    }
                    var audio=prosodyResult.Audio;
                    if(streamed && deliveredRate>0)
                        audio=new SpeechAudio119(delivered.ToArray(),deliveredRate,true);
                    else audio=Repair(audio,resolved);
                    long synthMs=synthClock.ElapsedMilliseconds;
                    token.ThrowIfCancellationRequested();
                    if(log){
                        string changed=baseline!=null&&baseline!=resolved?"1":"0";
                        var line=$"SPEECH mode={requestedMode} level={linguistics119.Level} model={voice.Model} category={speechCategory} chars={original.Length} status={decision.Status} evidence={decision.EvidenceStatus} groups={decision.Evidence.Count} candidates={decision.Candidates.Count} approved={decision.Candidates.Count(c=>c.Approved)} allowed={(apply?1:0)} changed={changed} analysis_ms={analysisMs} synth_ms={synthMs} sample_rate={audio.SampleRate} pause_intents={decision.Prosody.Count} added_samples={prosodyResult.AddedSamples} splits={prosodyResult.Splits} rendered_intents={prosodyResult.Intentions} native_intents={prosodyResult.NativeIntentions} prosody={prosodyResult.Status} pending={queue.Pending} speed={speed.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                        NativeProductionLog119.Write(runtimeRoot,line);
                    }
                    var wave=EncodeWave(audio);
                    token.ThrowIfCancellationRequested();
                    if(!fallbackUsed)prepared.Store(preparedKey,wave,cacheGeneration);
                    return new TtsResult { Audio = wave, Profile = profile,
                        CacheResident=warmDialogue && !fallbackUsed ? ()=>prepared.Contains(preparedKey) : null };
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

        private static byte[] EncodePcm(float[] samples,float gain)
        {
            var pcm=new short[samples.Length];
            for(int i=0;i<samples.Length;i++)
                pcm[i]=(short)Math.Round(Math.Max(-1f,Math.Min(1f,samples[i]*gain))*32767f);
            var bytes=new byte[checked(pcm.Length*2)];
            Buffer.BlockCopy(pcm,0,bytes,0,bytes.Length);
            return bytes;
        }

        private static byte[] EncodeWave(SpeechAudio119 audio)
        {
            int size = checked(audio.Samples.Length * 2);
            float peak = 0;
            foreach (float sample in audio.Samples) peak = Math.Max(peak, Math.Abs(sample));
            float gain = audio.IsNormalized ? 1f : peak > 0 ? 0.95f / peak : 1f;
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
            prepared.Clear();
            startup.Dispose();
            linguistics119.Dispose();
            models.Dispose();
        }
    }
}
