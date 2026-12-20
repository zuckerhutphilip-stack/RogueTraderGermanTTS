using System;
using System.Runtime.InteropServices;
using System.IO;
namespace RogueTraderGermanTTS {
 internal sealed class NativeUDPipe119 : IDisposable {
  const string Lib="udpipe119";
  [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr rt119_load([MarshalAs(UnmanagedType.LPUTF8Str)]string path);
  [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr rt119_process(IntPtr model,[MarshalAs(UnmanagedType.LPUTF8Str)]string text);
  [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void rt119_delete(IntPtr model);
  [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void rt119_free(IntPtr ptr);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Load([MarshalAs(UnmanagedType.LPUTF8Str)]string path);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Process(IntPtr model,[MarshalAs(UnmanagedType.LPUTF8Str)]string text);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Release(IntPtr ptr);
  readonly object gate=new object(); IntPtr model;
  readonly NativeModule119? module; readonly Process process; readonly Release delete,free;
  internal NativeUDPipe119(string path){
   if(string.IsNullOrWhiteSpace(path)||path.IndexOf('\0')>=0)throw new ArgumentException("Invalid model path",nameof(path));
   path=Path.GetFullPath(path);if(!File.Exists(path))throw new FileNotFoundException("UDPipe model",path);
   try{
    Load load;
    if(RuntimeInformation.IsOSPlatform(OSPlatform.Windows)){
     module=new NativeModule119(path,"udpipe119.dll");
     load=module.Bind<Load>("rt119_load");process=module.Bind<Process>("rt119_process");delete=module.Bind<Release>("rt119_delete");free=module.Bind<Release>("rt119_free");
    }else{load=rt119_load;process=rt119_process;delete=rt119_delete;free=rt119_free;} // existing Linux test bridge
    model=load(path);if(model==IntPtr.Zero)throw new InvalidOperationException("UDPipe model load failed");
   }catch{module?.Dispose();throw;}
  }
  internal string Analyze(string text){lock(gate){if(model==IntPtr.Zero)throw new ObjectDisposedException(nameof(NativeUDPipe119));if(text==null||text.Length>2048||text.IndexOf('\0')>=0)throw new ArgumentException("Invalid analysis input",nameof(text));var ptr=process(model,text);if(ptr==IntPtr.Zero)throw new InvalidOperationException("UDPipe processing failed");try{return Marshal.PtrToStringUTF8(ptr)??throw new InvalidOperationException("Invalid result");}finally{free(ptr);}}}
  public void Dispose(){lock(gate){if(model!=IntPtr.Zero){try{delete(model);}finally{model=IntPtr.Zero;module?.Dispose();}}}}
 }
}
