using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace RogueTraderGermanTTS
{
    // Local Subtitld add-ons use a JSON-lines protocol and write PCM WAV files.
    internal sealed class NativeSubtitldWorker : IDisposable
    {
        private readonly Process process=null!;
        private readonly StreamWriter input=null!;
        private readonly StreamReader output=null!;
        private readonly string[] voices;
        private readonly bool naturalPhrases;
        private readonly string temp=null!;
        private readonly ScyllaLibrary119? native;
        private readonly BlueLibrary119? blue;
        private IntPtr job;
        private int sequence;
        private bool disposed;

        internal static bool IsModel(string model) =>
            model=="bluetts.engine" || model=="scyllasband.engine";

        [StructLayout(LayoutKind.Sequential)] private struct Basic
        {
            public long ProcessTime,JobTime;
            public uint Flags;
            public UIntPtr MinWorkingSet,MaxWorkingSet;
            public uint ActiveProcesses;
            public UIntPtr Affinity;
            public uint Priority,Scheduling;
        }
        [StructLayout(LayoutKind.Sequential)] private struct Counters
        {
            public ulong ReadOps,WriteOps,OtherOps,ReadBytes,WriteBytes,OtherBytes;
        }
        [StructLayout(LayoutKind.Sequential)] private struct Extended
        {
            public Basic Basic;
            public Counters Io;
            public UIntPtr ProcessMemory,JobMemory,PeakProcessMemory,PeakJobMemory;
        }
        [DllImport("kernel32.dll",SetLastError=true)] private static extern IntPtr CreateJobObject(IntPtr a,IntPtr name);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool SetInformationJobObject(IntPtr job,int type,IntPtr data,uint size);
        [DllImport("kernel32.dll",SetLastError=true)] private static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);

        internal NativeSubtitldWorker(string root,string model)
        {
            if(!IsModel(model))throw new ArgumentException("Unknown add-on");
            string key=Path.GetFileNameWithoutExtension(model);
            naturalPhrases=key!="scyllasband";
            string dir=Path.Combine(root,"Engines",key);
            voices=JObject.Parse(File.ReadAllText(Path.Combine(dir,"voices.json")))["voices"]!
                .Select(x=>x.Value<string>() ?? throw new InvalidDataException("Voice ID")).ToArray();
            if(voices.Length==0)throw new InvalidDataException("Empty voice list");
            if(key=="scyllasband" && ScyllaLibrary119.Available(dir))
            {
                string models=Path.Combine(dir,"Models","scyllasband");
                string compact=Path.Combine(dir,"bundle");
                var bundles=File.Exists(Path.Combine(compact,"manifest.json"))?new[]{compact}:Directory.GetDirectories(models).Select(p=>Path.Combine(p,"litert"))
                    .Where(p=>File.Exists(Path.Combine(p,"manifest.json"))).ToArray();
                if(bundles.Length!=1) throw new InvalidDataException("Expected one Scylla bundle");
                native=new ScyllaLibrary119(dir,bundles[0]);
                return;
            }
            if(key=="bluetts" && BlueLibrary119.Available(dir))
            {
                blue=new BlueLibrary119(dir);
                return;
            }
            if (!File.Exists(Path.Combine(dir, "_internal", "base_library.zip")))
                throw new FileNotFoundException("Die ursprüngliche Laufzeitbibliothek fehlt. Bitte das vollständige native Sprachpaket verwenden.");
            temp=Path.Combine(Path.GetTempPath(),"RogueTraderGermanTTS",Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            var info=new ProcessStartInfo {
                FileName=Path.Combine(dir,key+"-addon.exe"), WorkingDirectory=dir,
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            info.EnvironmentVariables["SUBTITLD_MODELS_DIR"]=Path.Combine(dir,"Models");
            info.EnvironmentVariables["SUBTITLD_TEMP_DIR"]=temp;
            info.EnvironmentVariables["HF_HUB_OFFLINE"]="1";
            info.EnvironmentVariables["TRANSFORMERS_OFFLINE"]="1";
            info.EnvironmentVariables["OMP_NUM_THREADS"]="2";
            process=new Process {StartInfo=info};
            try
            {
                if(!process.Start())throw new IOException("Cannot start add-on");
                job=CreateJobObject(IntPtr.Zero,IntPtr.Zero);
                if(job==IntPtr.Zero)throw new IOException("Cannot create add-on job");
                var data=new Extended {Basic=new Basic {Flags=0x2000}};
                int size=Marshal.SizeOf<Extended>();IntPtr ptr=Marshal.AllocHGlobal(size);
                try {
                    Marshal.StructureToPtr(data,ptr,false);
                    if(!SetInformationJobObject(job,9,ptr,(uint)size) || !AssignProcessToJobObject(job,process.Handle))
                        throw new IOException("Cannot assign add-on job");
                } finally {Marshal.FreeHGlobal(ptr);}
                process.ErrorDataReceived+=(s,e)=>{};
                process.BeginErrorReadLine();
                input=new StreamWriter(process.StandardInput.BaseStream,new UTF8Encoding(false)) {AutoFlush=true,NewLine="\n"};
                output=new StreamReader(process.StandardOutput.BaseStream,Encoding.UTF8);
                var hello=ReadFrame(default,90000);
                if(hello.Value<string>("type")!="hello")throw new InvalidDataException("Add-on handshake");
                var available=hello["capabilities"]?[0]?["voices"]?.Select(x=>x.Value<string>("id")).ToArray()
                    ?? throw new InvalidDataException("Missing add-on voices");
                if(voices.Any(v=>!available.Contains(v)))throw new InvalidDataException("Add-on voice mismatch");
                Send(new JObject {["type"]="ready",["host"]="RogueTraderGermanTTS"});
            }
            catch {Stop();process.Dispose();Cleanup();throw;}
        }
        private void Send(JObject frame)=>input.WriteLine(frame.ToString(Formatting.None));
        private JObject ReadFrame(CancellationToken token,int timeout)
        {
            var pending=output.ReadLineAsync();
            var watch=Stopwatch.StartNew();
            while(!pending.IsCompleted)
            {
                if(token.IsCancellationRequested || watch.ElapsedMilliseconds>timeout)
                {Stop();token.ThrowIfCancellationRequested();throw new TimeoutException("Add-on response timed out");}
                Thread.Sleep(20);
            }
            string line=pending.GetAwaiter().GetResult() ?? throw new EndOfStreamException("Add-on stopped");
            return JObject.Parse(line);
        }
        private void Stop()
        {
            IntPtr handle=Interlocked.Exchange(ref job,IntPtr.Zero);
            if(handle!=IntPtr.Zero)CloseHandle(handle);
            try {if(!process.HasExited)process.Kill();} catch(InvalidOperationException) {}
            catch(System.ComponentModel.Win32Exception) {}
        }
        private void Cleanup()
        {
            try {if(Directory.Exists(temp))Directory.Delete(temp,true);} catch(IOException) {}
            catch(UnauthorizedAccessException) {}
        }
        private static SpeechAudio119 ReadWave(string path)
        {
            using var r=new BinaryReader(File.OpenRead(path));
            string Tag()=>Encoding.ASCII.GetString(r.ReadBytes(4));
            if(Tag()!="RIFF")throw new InvalidDataException("RIFF");
            r.ReadUInt32();if(Tag()!="WAVE")throw new InvalidDataException("WAVE");
            int format=0,channels=0,rate=0,bits=0;byte[]? pcm=null;
            while(r.BaseStream.Position+8<=r.BaseStream.Length)
            {
                string tag=Tag();uint length=r.ReadUInt32();
                long end=r.BaseStream.Position+length+(length&1);
                if(end>r.BaseStream.Length || length>48000*2*600*4)throw new InvalidDataException("WAV length");
                if(tag=="fmt ")
                {
                    if(length<16)throw new InvalidDataException("WAV format");
                    format=r.ReadUInt16();channels=r.ReadUInt16();rate=r.ReadInt32();
                    r.ReadUInt32();r.ReadUInt16();bits=r.ReadUInt16();
                }
                else if(tag=="data")pcm=r.ReadBytes(checked((int)length));
                r.BaseStream.Position=end;
            }
            if(format!=1 || bits!=16 || channels<1 || channels>2 || rate<8000 || rate>48000 ||
                pcm==null || pcm.Length==0 || pcm.Length%(channels*2)!=0)
                throw new InvalidDataException("Expected PCM16 WAV");
            var samples=new float[pcm.Length/(channels*2)];
            for(int i=0;i<samples.Length;i++)
                for(int c=0;c<channels;c++)samples[i]+=BitConverter.ToInt16(pcm,(i*channels+c)*2)/(32768f*channels);
            return new SpeechAudio119(samples,rate);
        }
        private static int NaturalEnd(string text,int start,
            IReadOnlyList<(int Start,int Length,int Milliseconds)> boundaries)
        {
            // A complete short sentence can be delivered immediately.
            foreach(var p in boundaries)
            {
                int end=p.Start+p.Length;
                if(end<=start+15)continue;
                if(end>start+110)break;
                if(end<text.Length && (text[p.Start]=='.' || text[p.Start]=='!' || text[p.Start]=='?'))
                    return end;
            }
            if(text.Length-start<=160)return text.Length;
            int preferred=0;
            foreach(var p in boundaries)
            {
                int end=p.Start+p.Length;
                if(end<=start+47)continue;
                if(end<=start+120){preferred=end;continue;}
                if(preferred>start)return preferred;
                if(end<=start+200)return end;
                break;
            }
            if(preferred>start)return preferred;
            // With no punctuation, keep a word and its preceding article
            // or preposition together where possible.
            int cut=NativeSpeechTiming119.SafeEnd(text,start,Math.Min(start+160,text.Length),
                Array.Empty<(int Start,int Length,int Milliseconds)>());
            for(int tries=0;tries<3;tries++)
            {
                int right=cut;while(right>start && char.IsWhiteSpace(text[right-1]))right--;
                int left=right;while(left>start && !char.IsWhiteSpace(text[left-1]))left--;
                string word=text.Substring(left,right-left);
                if(left<start+70 || !ShortLink(word))break;
                cut=left;
            }
            return cut;
        }

        private static bool ShortLink(string word)
        {
            switch(word.ToLowerInvariant())
            {
                case "der": case "die": case "das": case "des": case "dem": case "den":
                case "ein": case "eine": case "einen": case "einem": case "einer":
                case "auf": case "in": case "von": case "mit": case "zu": case "vor":
                case "für": case "über": case "und": case "oder": case "im": case "am":
                    return true;
                default:return false;
            }
        }

        internal SpeechAudio119 Synthesize(string text,int speaker,int emotion,float speed,Action? check,
            CancellationToken token,Action<SpeechAudio119>? onChunk)
        {
            if(speaker<0 || speaker>=voices.Length || emotion!=0)throw new ArgumentOutOfRangeException(nameof(speaker));
            text=NativeVoiceWorker.ExternalText(text);
            var boundaries=NativeProsody119.Plan(text);
            var all=new List<float>();int rate=0;
            using var cancel=native==null && blue==null?token.Register(Stop):default;
            for(int start=0;start<text.Length;)
            {
                token.ThrowIfCancellationRequested();
                int end;
                if(naturalPhrases)end=NaturalEnd(text,start,boundaries);
                else
                {
                    end=Math.Min(start+80,text.Length);
                    if(end<text.Length)end=NativeSpeechTiming119.SafeEnd(text,start,end,boundaries);
                }
                if(end<=start)throw new InvalidDataException("Invalid speech boundary");
                int pause=NativeSpeechTiming119.PauseAfter(text,start,end,boundaries);
                string part=text.Substring(start,end-start).Trim();start=end;
                if(part.Length==0)continue;
                if(native!=null || blue!=null)
                {
                    var pcm=blue!=null?blue.Speak(part,voices[speaker],token):native!.Speak(part,voices[speaker],token);
                    if(pcm.Length==0)continue;
                    rate=blue!=null?44100:24000;
                    var adjusted=speed==1f?pcm:NativeVoiceTempo.Stretch(pcm,rate,speed);
                    if(all.Count+adjusted.Length>rate*600)throw new InvalidDataException("Audio too long");
                    all.AddRange(adjusted);
                    onChunk?.Invoke(new SpeechAudio119(adjusted,rate,false,pause));
                    check?.Invoke();
                    continue;
                }
                string path=Path.Combine(temp,Guid.NewGuid().ToString("N")+".wav");
                string id="case-"+(++sequence);
                try
                {
                    Send(new JObject {["id"]=id,["type"]="tts.synthesize",["params"]=new JObject {
                        ["text"]=part,["voice"]=voices[speaker],["language"]="de",["seed"]=5,["output_path"]=path}});
                    var watch=Stopwatch.StartNew();
                    while(true)
                    {
                        if(watch.ElapsedMilliseconds>=90000)throw new TimeoutException();
                        var frame=ReadFrame(token,Math.Max(1,90000-(int)watch.ElapsedMilliseconds));
                        if(frame.Value<string>("id")!=id)continue;
                        string? type=frame.Value<string>("type");
                        if(type=="error")throw new InvalidDataException("Add-on synthesis failed");
                        if(type=="result")break;
                        if(watch.ElapsedMilliseconds>=90000)throw new TimeoutException();
                    }
                    var audio=ReadWave(path);
                    if(rate!=0 && rate!=audio.SampleRate)throw new InvalidDataException("Sample rate changed");
                    rate=audio.SampleRate;
                    var samples=speed==1f?audio.Samples:NativeVoiceTempo.Stretch(audio.Samples,rate,speed);
                    if(all.Count+samples.Length>rate*600)throw new InvalidDataException("Audio too long");
                    all.AddRange(samples);
                    onChunk?.Invoke(new SpeechAudio119(samples,rate,false,pause));
                    check?.Invoke();
                }
                finally {if(File.Exists(path))File.Delete(path);}
            }
            token.ThrowIfCancellationRequested();
            return new SpeechAudio119(all.ToArray(),rate);
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(blue!=null){blue.Dispose();return;}
            if(native!=null){native.Dispose();return;}
            try {if(!process.HasExited)Send(new JObject {["type"]="shutdown"});}
            catch(IOException) {}
            finally {Stop();try {input.Dispose();} catch(IOException) {} output.Dispose();process.Dispose();Cleanup();}
        }
    }
}

