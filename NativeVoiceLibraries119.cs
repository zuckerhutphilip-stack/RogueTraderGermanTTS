using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // All lifetime and synthesis calls are serialized by NativeModelManager.
    internal abstract class VoiceLibrary119 : IDisposable
    {
        [DllImport("kernel32.dll", EntryPoint="LoadLibraryExW", CharSet=CharSet.Unicode, ExactSpelling=true,SetLastError=true)]
        static extern IntPtr Load(string path,IntPtr reserved,uint flags);
        [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Ansi)]
        static extern IntPtr GetProcAddress(IntPtr library,string name);
        [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr library);
        readonly Stack<IntPtr> libraries=new Stack<IntPtr>();
        protected IntPtr context;
        protected delegate void Release(IntPtr handle);
        protected Release close=null!;
        protected void Attach(string path)
        {
            var h=Load(Path.GetFullPath(path),IntPtr.Zero,0x1100);
            if(h==IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            libraries.Push(h);
        }
        protected IntPtr Export(string name)
        {
            var ptr=GetProcAddress(libraries.Peek(),name);
            if(ptr==IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return ptr;
        }
        protected T Bind<T>(string name) where T:Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(Export(name));
        public virtual void Dispose()
        {
            if(context!=IntPtr.Zero) { close(context); context=IntPtr.Zero; }
            while(libraries.Count>0) FreeLibrary(libraries.Pop());
        }
    }

    internal sealed class KaleLibrary119 : VoiceLibrary119
    {
        delegate IntPtr Open([MarshalAs(UnmanagedType.LPWStr)] string directory);
        delegate int Run(IntPtr ctx,[MarshalAs(UnmanagedType.LPUTF8Str)] string text,int speaker,out IntPtr data);
        readonly Run run;
        internal KaleLibrary119(string directory)
        {
            try {
                Attach(Path.Combine(directory,"onnxruntime.dll"));
                Attach(Path.Combine(directory,"RTKale.dll"));
                close=Bind<Release>("kale_close");
                run=Bind<Run>("kale_run");
                context=Bind<Open>("kale_open")(Path.GetFullPath(directory));
                if(context==IntPtr.Zero) throw new IOException("Kale-Modell konnte nicht geladen werden.");
            } catch { Dispose(); throw; }
        }
        internal float[] Speak(string text,int speaker,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            int n=run(context,text,speaker,out var ptr);
            token.ThrowIfCancellationRequested();
            if(n<=0 || n>24000*90 || ptr==IntPtr.Zero) throw new IOException("Kale-Audio fehlt.");
            var samples=new float[n];
            Marshal.Copy(ptr,samples,0,n);
            return samples;
        }
    }

    internal sealed class IpaLibrary119 : VoiceLibrary119
    {
        delegate IntPtr Open([MarshalAs(UnmanagedType.LPWStr)] string directory);
        delegate int Run(IntPtr ctx,[MarshalAs(UnmanagedType.LPUTF8Str)] string text,int speaker,
                         int emotion,float speed,out IntPtr data,out int rate);
        readonly Run run;
        internal IpaLibrary119(string directory,string library)
        {
            try {
                Attach(Path.Combine(directory,"onnxruntime.dll"));
                Attach(Path.Combine(directory,library));
                close=Bind<Release>("ipa_close");
                run=Bind<Run>("ipa_run");
                context=Bind<Open>("ipa_open")(Path.GetFullPath(directory));
                if(context==IntPtr.Zero) throw new IOException("Sprachmodell konnte nicht geladen werden.");
            } catch { Dispose(); throw; }
        }
        internal float[] Speak(string text,int speaker,int emotion,float speed,out int rate,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            int n=run(context,text,speaker,emotion,speed,out var ptr,out rate);
            token.ThrowIfCancellationRequested();
            if(rate<8000 || rate>48000 || n<=0 || n>rate*90 || ptr==IntPtr.Zero)
                throw new IOException("Sprachmodell lieferte keine gültigen Audiodaten.");
            var samples=new float[n];
            Marshal.Copy(ptr,samples,0,n);
            return samples;
        }
    }

    internal sealed class PocketLibrary119 : VoiceLibrary119
    {
        delegate IntPtr Open([MarshalAs(UnmanagedType.LPWStr)] string directory);
        delegate int Run(IntPtr ctx,[MarshalAs(UnmanagedType.LPUTF8Str)] string text,int speaker,out IntPtr data);
        readonly Run run;
        internal PocketLibrary119(string directory)
        {
            try {
                Attach(Path.Combine(directory,"onnxruntime.dll"));
                Attach(Path.Combine(directory,"RTPocket.dll"));
                close=Bind<Release>("pocket_close");
                run=Bind<Run>("pocket_run");
                context=Bind<Open>("pocket_open")(Path.GetFullPath(directory));
                if(context==IntPtr.Zero) throw new IOException("Pocket-Modell konnte nicht geladen werden.");
            } catch { Dispose(); throw; }
        }
        internal float[] Speak(string text,int speaker,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            int n=run(context,text,speaker,out var ptr);
            token.ThrowIfCancellationRequested();
            if(n<=0 || n>24000*90 || ptr==IntPtr.Zero) throw new IOException("Pocket-Audio fehlt.");
            var samples=new float[n];
            Marshal.Copy(ptr,samples,0,n);
            return samples;
        }
    }

    internal sealed class ReverbLibrary119 : VoiceLibrary119
    {
        delegate IntPtr Open([MarshalAs(UnmanagedType.LPUTF8Str)]string path);
        delegate int Run(IntPtr ctx,int speaker,[MarshalAs(UnmanagedType.LPUTF8Str)]string text,out IntPtr pcm,out int rate);
        readonly Run run;
        internal ReverbLibrary119(string directory)
        {
            try {
                Attach(Path.Combine(directory,"RTReverb.dll"));
                close=Bind<Release>("rt_close");
                run=Bind<Run>("rt_speak");
                context=Bind<Open>("rt_open")(Path.GetFullPath(Path.Combine(directory,"model.gguf")));
                if(context==IntPtr.Zero) throw new IOException("Reverb model load failed");
            } catch { Dispose(); throw; }
        }
        internal float[] Speak(int speaker,string text,out int hz)
        {
            if(context==IntPtr.Zero) throw new ObjectDisposedException("Reverb");
            int n=run(context,speaker,text,out var data,out hz);
            if(hz<8000 || hz>48000 || n<=0 || n>90*hz || data==IntPtr.Zero)
                throw new InvalidDataException("Reverb output");
            var samples=new float[n];
            Marshal.Copy(data,samples,0,n);
            return samples;
        }
    }

    internal sealed class ScyllaLibrary119 : VoiceLibrary119
    {
        // Scylla's Band C ABI 3.x, Windows x64.
        [StructLayout(LayoutKind.Sequential)] struct Options {
            [MarshalAs(UnmanagedType.LPUTF8Str)] public string Bundle;
            public int Threads,Accelerator;
        }
        [StructLayout(LayoutKind.Sequential)] struct Request {
            public IntPtr Text,Voice,Language,Delivery;
            public float Speed;
            public int Steps,Sampler;
            public ulong Seed;
            public int HasSeed;
            public float Temperature;
            public int Normalize;
        }
        [StructLayout(LayoutKind.Sequential)] struct Event {
            public int Type,Index,Count;
            public IntPtr Id,Metadata,Samples;
            public long Length;
            public int Rate;
        }
        delegate IntPtr Version();
        delegate int Open(ref Options options,out IntPtr handle);
        delegate void Init(out Request request);
        delegate int Callback(ref Event ev,IntPtr user);
        delegate int Stream(IntPtr ctx,ref Request request,Callback callback,IntPtr user);
        readonly Init init;
        readonly Stream stream;
        readonly Release cancel;
        internal static bool Available(string dir) =>
            File.Exists(Path.Combine(dir,"_internal","assets","scyllasband_native.dll")) &&
            File.Exists(Path.Combine(dir,"_internal","assets","libLiteRt.dll"));
        internal ScyllaLibrary119(string dir,string bundle)
        {
            try {
                string assets=Path.Combine(dir,"_internal","assets");
                Attach(Path.Combine(assets,"libLiteRt.dll"));
                Attach(Path.Combine(assets,"scyllasband_native.dll"));
                var version=Marshal.PtrToStringAnsi(Bind<Version>("scyllasband_version")());
                if(IntPtr.Size!=8 || version?.StartsWith("3.",StringComparison.Ordinal)!=true)
                    throw new InvalidDataException("Scylla ABI");
                close=Bind<Release>("scyllasband_runtime_destroy");
                cancel=Bind<Release>("scyllasband_cancel");
                init=Bind<Init>("scyllasband_request_init");
                stream=Bind<Stream>("scyllasband_synthesize_stream");
                var options=new Options{Bundle=Path.GetFullPath(bundle)};
                if(Bind<Open>("scyllasband_runtime_create")(ref options,out var handle)!=0 || handle==IntPtr.Zero)
                    throw new IOException("Scylla model load failed");
                context=handle;
            } catch { Dispose(); throw; }
        }
        internal float[] Speak(string text,string voice,CancellationToken token)
        {
            if(context==IntPtr.Zero) throw new ObjectDisposedException("Scylla");
            token.ThrowIfCancellationRequested();
            var samples=new List<float>();
            Exception? error=null;
            int Receive(ref Event ev,IntPtr user)
            {
                try {
                    if(token.IsCancellationRequested || error!=null) return 1;
                    if(ev.Type!=3 || ev.Length==0) return 0;
                    if(ev.Rate!=24000 || ev.Length<0 || ev.Length>24000*90-samples.Count || ev.Samples==IntPtr.Zero)
                        throw new InvalidDataException("Invalid Scylla chunk");
                    var part=new float[(int)ev.Length];
                    Marshal.Copy(ev.Samples,part,0,part.Length);
                    foreach(float x in part) {
                        if(float.IsNaN(x)||float.IsInfinity(x)) throw new InvalidDataException("Invalid Scylla sample");
                        samples.Add((int)(Math.Max(-1f,Math.Min(1f,x))*32767.0)/32768f);
                    }
                    return 0;
                } catch(Exception ex) { error=ex; return 1; }
            }
            init(out var r);
            var fields=new IntPtr[4];
            try {
                int i=0;
                foreach(string s in new[]{text,voice,"de",""}) fields[i++]=Marshal.StringToCoTaskMemUTF8(s);
                r.Text=fields[0]; r.Voice=fields[1]; r.Language=fields[2]; r.Delivery=fields[3];
                r.Seed=5; r.HasSeed=1;
                using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(90000);
                using var registration=limit.Token.Register(()=>cancel(context));
                limit.Token.ThrowIfCancellationRequested();
                int status=stream(context,ref r,Receive,IntPtr.Zero);
                token.ThrowIfCancellationRequested();
                if(limit.IsCancellationRequested) throw new TimeoutException("Scylla");
                if(error!=null) throw error;
                if(status!=0 || samples.Count==0) throw new IOException("Scylla synthesis failed: "+status);
                return samples.ToArray();
            } finally { foreach(var p in fields) if(p!=IntPtr.Zero) Marshal.FreeCoTaskMem(p); }
        }
    }
}
