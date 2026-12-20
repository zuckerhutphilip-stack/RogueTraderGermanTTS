using System;
using System.Runtime.InteropServices;
using System.Text;
namespace RogueTraderGermanTTS {
 internal sealed class NativeDwds68 : IDisposable {
  const string Dll="dwds119"; IntPtr handle; readonly object gate=new object();
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int dwds119_abi();
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr dwds119_open(byte[] path);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern int dwds119_analyze(IntPtr h,byte[] word,byte[] output,int capacity);
  [DllImport(Dll,CallingConvention=CallingConvention.Cdecl)] static extern void dwds119_close(IntPtr h);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int Abi();
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate IntPtr Open(byte[] path);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int AnalyzeFn(IntPtr h,byte[] word,[Out] byte[] output,int capacity);
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void Close(IntPtr h);
  readonly NativeModule119? module; readonly AnalyzeFn analyze; readonly Close close;
  static byte[] Utf8(string s)=>Encoding.UTF8.GetBytes(s+"\0");
  internal NativeDwds68(string path){
   if(!System.IO.Path.IsPathRooted(path)||!System.IO.File.Exists(path))throw new ArgumentException("Dictionary path");
   try{
    Abi abi;Open open;
    if(RuntimeInformation.IsOSPlatform(OSPlatform.Windows)){
     module=new NativeModule119(path,"dwds119.dll");
     abi=module.Bind<Abi>("dwds119_abi");open=module.Bind<Open>("dwds119_open");analyze=module.Bind<AnalyzeFn>("dwds119_analyze");close=module.Bind<Close>("dwds119_close");
    }else{abi=dwds119_abi;open=dwds119_open;analyze=dwds119_analyze;close=dwds119_close;}
    if(abi()!=1)throw new InvalidOperationException("DWDS ABI");handle=open(Utf8(path));if(handle==IntPtr.Zero)throw new InvalidOperationException("DWDS open");
   }catch{module?.Dispose();throw;}
  }
  internal string[] Analyze(string word){lock(gate){if(handle==IntPtr.Zero||word.Length>128||word.IndexOf('\0')>=0)return Array.Empty<string>();var b=new byte[32768];int n=analyze(handle,Utf8(word),b,b.Length);if(n<=0||n>b.Length)return Array.Empty<string>();return new UTF8Encoding(false,true).GetString(b,0,n).Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries);}}
  public void Dispose(){lock(gate){if(handle!=IntPtr.Zero){try{close(handle);}finally{handle=IntPtr.Zero;module?.Dispose();}}}}
 }
}
