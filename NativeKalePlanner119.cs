using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // German frontend runs in-process. The native context owns its model data.
    internal sealed class NativeKalePlanner119 : VoiceLibrary119
    {
        delegate IntPtr Open([MarshalAs(UnmanagedType.LPWStr)] string directory);
        delegate IntPtr Run(IntPtr context,[MarshalAs(UnmanagedType.LPUTF8Str)] string text);
        readonly Run run;
        readonly object gate=new object();
        internal NativeKalePlanner119(string directory)
        {
            try
            {
                Attach(Path.Combine(Directory.GetParent(directory)!.FullName,"RTKalePlanner.dll"));
                close=Bind<Release>("kp_close");
                run=Bind<Run>("kp_plan");
                context=Bind<Open>("kp_open")(Path.GetFullPath(directory));
                if(context==IntPtr.Zero) throw new IOException("Deutscher Kale-Planer konnte nicht geladen werden.");
            }
            catch { Dispose(); throw; }
        }
        internal string Plan(string text,CancellationToken token)
        {
            lock(gate)
            {
                token.ThrowIfCancellationRequested();
                if(context==IntPtr.Zero) throw new ObjectDisposedException(nameof(NativeKalePlanner119));
                IntPtr ptr=run(context,text);
                token.ThrowIfCancellationRequested();
                if(ptr==IntPtr.Zero) throw new IOException("Kale-Aussprache konnte nicht erzeugt werden.");
                string? ids=Marshal.PtrToStringAnsi(ptr);
                if(string.IsNullOrEmpty(ids) || ids!.Length>2200)
                    throw new IOException("Ungültige Kale-Aussprache.");
                foreach(char c in ids) if(c!=',' && (c<'0'||c>'9'))
                    throw new IOException("Ungültige Kale-Aussprache.");
                return "#ids:"+ids;
            }
        }
        public override void Dispose() { lock(gate) base.Dispose(); }
    }
}