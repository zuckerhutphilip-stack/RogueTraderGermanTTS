using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // One persistent, isolated native runtime per cached model. No shell or user supplied executable names.
    internal sealed class NativeVoiceWorker : IDisposable
    {
        internal static readonly Dictionary<string,string> Programs = new Dictionary<string,string>(StringComparer.Ordinal)
        {
            ["bluetts.engine"]="bluetts-addon.exe",
            ["scyllasband.engine"]="scyllasband-addon.exe",
            ["tinyvoca.engine"]="TinyVoca.exe",
            ["tinytts.engine"]="TinyTTS.exe",
            ["kale.engine"]="Kale.exe",
            ["reverb.engine"]="Reverb.exe",
            ["pocket.engine"]="PocketVoice.exe",
            ["pocketkokoro.engine"]="PocketVoice.exe"
        };
        private readonly Process process=null!;
        private readonly ReverbLibrary119? reverb;
        private readonly TinyVocaLibrary119? tiny;
        private readonly PocketLibrary119? pocket;
        private readonly IpaLibrary119? ipa;
        private readonly KaleLibrary119? kale;
        private readonly BinaryWriter input=null!;
        private readonly BinaryReader output=null!;
        private readonly string modelKey;
        private readonly bool adjustSpeed;
        private readonly bool safeBoundaries;
        private readonly bool gpuVoice, phonemeInput;
        private readonly int chunkSize;
        private readonly bool timedStreaming;
        private readonly NativeKalePlanner119? kalePlanner;
        private bool StreamsAudio => timedStreaming;
        internal static bool UsesGpu(string model) => model=="reverb.engine";
        internal NativeVoiceWorker(string root, string model, bool forceCpu=false)
        {
            string key=Path.GetFileNameWithoutExtension(model);
            modelKey=key;
            safeBoundaries=true;
            phonemeInput=key=="tinytts";
            gpuVoice=UsesGpu(model);
            chunkSize=key=="reverb"?240:key=="pocketkokoro"?100:key=="tinyvoca"?240:gpuVoice?64:160;
            adjustSpeed=gpuVoice || key=="tinytts" || key=="tinyvoca" || key=="pocket" || key=="pocketkokoro" || key=="kale";
            string directory=Path.Combine(root,"Engines",key);
            timedStreaming=false;
            if(key=="kale")
            {
                kalePlanner=new NativeKalePlanner119(Path.Combine(directory,"planner"));
                try { kale=new KaleLibrary119(directory); }
                catch { kalePlanner.Dispose(); throw; }
                return;
            }
            string? ipaDll=key=="tinytts"?"RTTinyTTS.dll":null;
            if(ipaDll!=null && File.Exists(Path.Combine(directory,ipaDll)))
            {
                ipa=new IpaLibrary119(directory,ipaDll);
                return;
            }
            if((key=="pocket" || key=="pocketkokoro") && File.Exists(Path.Combine(directory,"RTPocket.dll")))
            {
                pocket=new PocketLibrary119(directory);
                return;
            }
            if(key=="tinyvoca" && File.Exists(Path.Combine(directory,"RTTinyVoca.dll")))
            {
                tiny=new TinyVocaLibrary119(directory);
                return;
            }
            if(key=="reverb" && File.Exists(Path.Combine(directory,"RTReverb.dll")))
            {
                reverb=new ReverbLibrary119(directory);
                return;
            }
            var startInfo=new ProcessStartInfo {
                FileName=phonemeInput ? Path.Combine(root,"Engines","IpaRuntime","TinyTTSIpa.exe") :
                    Path.Combine(directory,Programs[model]), Arguments=key,
                WorkingDirectory=directory, UseShellExecute=false, CreateNoWindow=true,
                RedirectStandardInput=true, RedirectStandardOutput=true
            };
            process=Process.Start(startInfo) ?? throw new IOException("Cannot start voice engine");
            input=new BinaryWriter(process.StandardInput.BaseStream);
            output=new BinaryReader(process.StandardOutput.BaseStream);
        }
        private void Stop()
        {
            if(reverb!=null || tiny!=null || pocket!=null || ipa!=null || kale!=null)return;
            try { if(!process.HasExited) process.Kill(); } catch(InvalidOperationException) {}
            catch(System.ComponentModel.Win32Exception) {}
        }
        // External text frontends do not understand inline pronunciation markup.
        // Keep the written word and all ordinary text normalization, without speaking markup.
        private static readonly Regex PronunciationMarkup=new Regex(
            @"\[\[ipa:([^|\]]+)\|[^\]]*\]\]|\[\[en-gb:([^\]]*)\]\]",RegexOptions.CultureInvariant);
        internal static string ExternalText(string text,bool phonemes=false)
        {
            string plain=PronunciationMarkup.Replace(text,m=>
            {
                if(!m.Groups[1].Success)return m.Groups[2].Value;
                string word=m.Groups[1].Value;
                if(phonemes)
                {
                    int bar=m.Value.IndexOf('|');
                    string ipa=m.Value.Substring(bar+1,m.Value.Length-bar-3);
                    if(Regex.IsMatch(word,@"\A\p{L}+\z") && Regex.IsMatch(ipa,@"\A[^\s{}\[\]|,.?!;:]+\z"))
                        return "{{"+ipa+"}}";
                }
                return word;
            });
            if(plain.IndexOf("[[",StringComparison.Ordinal)>=0 || plain.IndexOf("]]",StringComparison.Ordinal)>=0)
                throw new InvalidDataException("Unbekannte Aussprachemarkierung");
            return plain;
        }
        private SpeechAudio119? SynthesizeKale(string text,int speaker,int emotion,float speed,Action? check,CancellationToken token)
        {
            if(kalePlanner==null || text.Length==0)return null;
            var boundaries=NativeProsody119.Plan(text);
            var requests=new List<(string Payload,int Pause)>();
            int start=0;
            foreach(var boundary in boundaries)
            {
                int end=boundary.Start+boundary.Length;
                if(end<=start)continue;
                if(!AddRequests(end,end<text.Length?boundary.Milliseconds:0))return null;
            }
            if(start<text.Length && !AddRequests(text.Length,0))return null;
            if(requests.Count==0)return null;

            bool AddRequests(int end,int pause)
            {
                while(start<end)
                {
                    int next=end;
                    if(next-start>240)
                        next=NativeSpeechTiming119.SafeEnd(text,start,start+240,boundaries);
                    if(next<=start || next>end)return false;
                    string clause=text.Substring(start,next-start).Trim();
                    start=next;
                    if(clause.Length==0)continue;
                    string? payload=kalePlanner.Plan(clause,token);
                    if(payload==null)return false;
                    requests.Add((payload,next==end?pause:0));
                }
                return true;
            }

            var samples=new List<float>();
            int rate=0;
            using var cancel=token.Register(Stop);
            using var timer=new Timer(_=>Stop(),null,Timeout.Infinite,Timeout.Infinite);
            foreach(var request in requests)
            {
                token.ThrowIfCancellationRequested();
                float[] pcm;
                if(kale!=null)
                {
                    pcm=kale.Speak(request.Payload,speaker,token);
                    if(rate!=0 && rate!=24000 || samples.Count+pcm.Length>24000*600)
                        throw new InvalidDataException("Invalid Kale audio");
                    rate=24000;
                }
                else
                {
                    byte[] bytes=Encoding.UTF8.GetBytes(request.Payload);
                    timer.Change(30000,Timeout.Infinite);
                    input.Write(speaker);input.Write(emotion);input.Write(speed);
                    input.Write(bytes.Length);input.Write(bytes);input.Flush();
                    int hz=output.ReadInt32(),n=output.ReadInt32();
                    if(hz<8000 || hz>48000 || (rate!=0 && rate!=hz) || n<=0 || n>90*hz || samples.Count+n>hz*600)
                        throw new InvalidDataException("Invalid Kale audio header");
                    rate=hz;
                    byte[] raw=output.ReadBytes(n*4);
                    if(raw.Length!=n*4)throw new EndOfStreamException();
                    timer.Change(Timeout.Infinite,Timeout.Infinite);
                    pcm=new float[n];Buffer.BlockCopy(raw,0,pcm,0,raw.Length);
                }
                foreach(float v in pcm)if(float.IsNaN(v)||float.IsInfinity(v))throw new InvalidDataException("Invalid Kale audio");
                pcm=NativeAudioRepair119.TrimKaleEdges(pcm,rate,token);
                if(speed!=1f)pcm=NativeVoiceTempo.Stretch(pcm,rate,speed);
                samples.AddRange(pcm);
                if(request.Pause>0)
                    samples.AddRange(new float[Math.Max(0,rate*(request.Pause-20)/1000)]);
                check?.Invoke();
            }
            token.ThrowIfCancellationRequested();
            return new SpeechAudio119(samples.ToArray(),rate);
        }

        internal SpeechAudio119 Synthesize(string text,int speaker,int emotion,float speed,Action? check,CancellationToken token,
            Action<SpeechAudio119>? onChunk=null)
        {
            text=ExternalText(text,phonemeInput);
            if(kalePlanner!=null)
            {
                var planned=SynthesizeKale(text,speaker,emotion,speed,check,token);
                if(planned!=null)return planned;
            }
            // German eSpeak reads "Chaos" with /ʃ/. Its "Kaos" spelling
            // produces the intended initial /k/ for the TinyVoca frontend.
            if(modelKey=="tinyvoca")
            {
                text=Regex.Replace(text,@"(?<![\p{L}\p{N}_])Chaos(?![\p{L}\p{N}_])","Kaos",RegexOptions.CultureInvariant);
                // eSpeak otherwise shortens the rounded vowel in this inflection.
                text=Regex.Replace(text,@"(?<![\p{L}\p{N}_])düsteren(?![\p{L}\p{N}_])","dühsteren",RegexOptions.CultureInvariant);
            }
            if(modelKey=="kale")
            {
                // The German eSpeak frontend uses these pronunciation
                // corrections for the tested Warhammer words.
                text=Regex.Replace(text,@"(?<![\p{L}\p{N}_])Chaos(?![\p{L}\p{N}_])","Kaos",RegexOptions.CultureInvariant);
                text=Regex.Replace(text,@"(?<![\p{L}\p{N}_])düsteren(?![\p{L}\p{N}_])","dühsteren",RegexOptions.CultureInvariant);
                text=Regex.Replace(text,@"(?<![\p{L}\p{N}_])Warp(?![\p{L}\p{N}_])","Worp",RegexOptions.CultureInvariant);
            }
            var boundaries=StreamsAudio || safeBoundaries
                ?NativeProsody119.Plan(text):Array.Empty<(int Start,int Length,int Milliseconds)>();
            var samples=new List<float>();
            int rate=0;
            using var cancel=token.Register(Stop);
            using var timer=new Timer(_=>Stop(),null,Timeout.Infinite,Timeout.Infinite);
            for(int start=0;start<text.Length;)
            {
                token.ThrowIfCancellationRequested();
                // Keep sentence boundaries when splitting long speech.
                int end=Math.Min(start+chunkSize,text.Length);
                bool firstClause=false;
                if(modelKey=="pocketkokoro" && end<text.Length)
                {
                    end=NativeSpeechTiming119.PocketEnd(text,start,end,boundaries);
                    firstClause=true;
                }
                if(modelKey=="reverb" && end<text.Length)
                {
                    int sentenceEnd=0;
                    foreach(var boundary in boundaries)
                    {
                        int at=boundary.Start+boundary.Length;
                        if(at<=start)continue;
                        if(at>end)break;
                        string mark=text.Substring(boundary.Start,boundary.Length);
                        if(at>=start+12 && mark.IndexOfAny(new[]{'.','!','?'})>=0)
                            sentenceEnd=at;
                    }
                    if(sentenceEnd>start){end=sentenceEnd;firstClause=true;}
                }
                if(end<text.Length)
                {
                    if(!firstClause)
                    {
                        if(safeBoundaries)end=NativeSpeechTiming119.SafeEnd(text,start,end,boundaries);
                        else if(timedStreaming)end=NativeSpeechTiming119.PreferBoundary(text,start,end,boundaries);
                        else
                        {
                            int split=text.LastIndexOfAny(new[]{'.','?','!',';',','},end-1,end-start);
                            if(split<start+Math.Min(40,chunkSize/2)) split=text.LastIndexOf(' ',end-1,end-start);
                            if(split>start)end=split+1;
                        }
                    }
                    if(char.IsHighSurrogate(text[end-1]))end--;
                }
                // Keep an IPA token intact at a chunk boundary.
                if(phonemeInput && end<text.Length)
                {
                    int open=text.LastIndexOf("{{",end-1,end-start,StringComparison.Ordinal);
                    if(open>=start)
                    {
                        int close=text.IndexOf("}}",open+2,StringComparison.Ordinal);
                        if(close>=end)end=open>start?open:close+2;
                    }
                }
                string chunk=text.Substring(start,end-start).Trim();
                int pauseAfter=timedStreaming?NativeSpeechTiming119.PauseAfter(text,start,end,boundaries):0;
                start=end;
                if(chunk.Length==0)continue;
                float[] pcm;
                if(kale!=null)
                {
                    pcm=kale.Speak(chunk,speaker,token);
                    if((rate!=0 && rate!=24000) || samples.Count+pcm.Length>24000*600)
                        throw new InvalidDataException("Invalid Kale audio");
                    rate=24000;
                }
                else if(ipa!=null)
                {
                    pcm=ipa.Speak(chunk,speaker,emotion,speed,out int nativeRate,token);
                    if((rate!=0 && rate!=nativeRate) || samples.Count+pcm.Length>nativeRate*600)
                        throw new InvalidDataException("Invalid IPA audio");
                    rate=nativeRate;
                }
                else if(pocket!=null)
                {
                    pcm=pocket.Speak(chunk,speaker,token);
                    if((rate!=0 && rate!=24000) || samples.Count+pcm.Length>24000*600)
                        throw new InvalidDataException("Invalid Pocket audio");
                    rate=24000;
                }
                else if(tiny!=null)
                {
                    pcm=tiny.Speak(chunk,speaker,emotion,token);
                    if((rate!=0 && rate!=24000) || samples.Count+pcm.Length>24000*600)
                        throw new InvalidDataException("Invalid TinyVoca audio");
                    rate=24000;
                }
                else if(reverb!=null)
                {
                    pcm=reverb.Speak(speaker,chunk,out int nativeRate);
                    token.ThrowIfCancellationRequested();
                    if((rate!=0 && rate!=nativeRate) || samples.Count+pcm.Length>nativeRate*600)
                        throw new InvalidDataException("Invalid Reverb audio");
                    rate=nativeRate;
                }
                else
                {
                byte[] bytes=Encoding.UTF8.GetBytes(chunk);
                timer.Change(gpuVoice?90000:30000,Timeout.Infinite);
                input.Write(speaker);
                input.Write(emotion);
                input.Write(speed);
                input.Write(bytes.Length);
                input.Write(bytes);
                input.Flush();
                int hz=output.ReadInt32(),n=output.ReadInt32();
                if(hz<8000 || hz>48000 || (rate!=0 && rate!=hz) || n<=0 || n>90*hz || samples.Count+n>hz*600)
                    throw new InvalidDataException("Invalid voice engine audio header");
                rate=hz;
                var raw=output.ReadBytes(n*4);
                if(raw.Length!=n*4)throw new EndOfStreamException();
                timer.Change(Timeout.Infinite,Timeout.Infinite);
                pcm=new float[n];
                Buffer.BlockCopy(raw,0,pcm,0,raw.Length);
                }
                foreach(float sample in pcm)
                    if(float.IsNaN(sample)||float.IsInfinity(sample))throw new InvalidDataException("Invalid PCM");
                if(modelKey=="reverb")
                    pcm=NativeAudioRepair119.TrimSeparatedLeadingBreath(pcm,rate,token);
                var part=adjustSpeed && speed!=1f ? NativeVoiceTempo.Stretch(pcm,rate,speed) : pcm;
                if(StreamsAudio)
                {
                    // Use the same per-part gain for streamed and exported WAV audio.
                    float peak=0;
                    foreach(float sample in part)peak=Math.Max(peak,Math.Abs(sample));
                    if(peak>0)
                    {
                        float gain=0.95f/peak;
                        for(int i=0;i<part.Length;i++)part[i]*=gain;
                    }
                }
                samples.AddRange(part);
                if(StreamsAudio)onChunk?.Invoke(new SpeechAudio119(part,rate,true,pauseAfter));
                check?.Invoke();
            }
            token.ThrowIfCancellationRequested();
            return new SpeechAudio119(samples.ToArray(),rate,StreamsAudio);
        }
        public void Dispose()
        {
            if(tiny!=null){tiny.Dispose();return;}
            if(pocket!=null){pocket.Dispose();return;}
            if(ipa!=null){ipa.Dispose();return;}
            if(kale!=null){kale.Dispose();return;}
            if(reverb!=null){reverb.Dispose();return;}
            kalePlanner?.Dispose();
            try { input.Dispose(); } catch(IOException) {}
            if(!process.WaitForExit(500))Stop();
            output.Dispose();
            process.Dispose();
        }
    }
}
