using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace RogueTraderGermanTTS {
 internal sealed class TinyVocaLibrary119 : VoiceLibrary119 {
  delegate IntPtr Open([MarshalAs(UnmanagedType.LPWStr)] string dir);
  delegate int Run(IntPtr ctx,[MarshalAs(UnmanagedType.LPUTF8Str)] string text,int speaker,int emotion,out IntPtr data);
  readonly Run run;
  internal TinyVocaLibrary119(string directory) {
   try {
    Attach(Path.Combine(directory,"onnxruntime.dll"));
                Attach(Path.Combine(directory,"RTTinyVoca.dll"));
    close=Bind<Release>("tiny_close");
    run=Bind<Run>("tiny_run");
    context=Bind<Open>("tiny_open")(Path.GetFullPath(directory));
    if(context==IntPtr.Zero) throw new IOException("TinyVoca model load failed");
   } catch { Dispose(); throw; }
  }
  internal float[] Speak(string text,int speaker,int emotion,CancellationToken token) {
   token.ThrowIfCancellationRequested();
   int n=run(context,text,speaker,emotion,out var ptr);
   token.ThrowIfCancellationRequested();
   if(n<=0 || n>24000*90 || ptr==IntPtr.Zero) throw new IOException("TinyVoca output");
   var samples=new float[n]; Marshal.Copy(ptr,samples,0,n);return samples;
  }
 }
}
