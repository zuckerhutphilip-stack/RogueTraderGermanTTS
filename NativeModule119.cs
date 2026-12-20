using System;
using System.IO;
using System.Runtime.InteropServices;
using System.ComponentModel;
namespace RogueTraderGermanTTS {
 // Explicit game-local native DLL loading. Do not mutate process-wide DLL search paths.
 internal sealed class NativeModule119 : IDisposable {
  IntPtr module;
  [DllImport("kernel32.dll",EntryPoint="LoadLibraryExW",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
  static extern IntPtr LoadLibraryEx(string path,IntPtr reserved,uint flags);
  [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true,SetLastError=true)]
  static extern IntPtr GetProcAddress(IntPtr m,string symbol);
  [DllImport("kernel32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
  static extern bool FreeLibrary(IntPtr m);
  internal NativeModule119(string modelPath,string library){
   if(!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)||!Environment.Is64BitProcess)throw new PlatformNotSupportedException("Windows x64");
   if(Path.GetFileName(library)!=library)throw new ArgumentException(nameof(library));
   string model=Path.GetFullPath(modelPath);
   string root=Path.GetDirectoryName(Path.GetDirectoryName(model)!)!;
   string path=Path.Combine(root,"Native",library);
   if(!File.Exists(path))throw new FileNotFoundException("Missing native dependency",path);
   module=LoadLibraryEx(path,IntPtr.Zero,0x100|0x1000);
   if(module==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
  }
  internal T Bind<T>(string name) where T:Delegate {
   if(module==IntPtr.Zero)throw new ObjectDisposedException(nameof(NativeModule119));
   IntPtr p=GetProcAddress(module,name);if(p==IntPtr.Zero)throw new EntryPointNotFoundException(name);
   return Marshal.GetDelegateForFunctionPointer<T>(p);
  }
  public void Dispose(){if(module!=IntPtr.Zero){FreeLibrary(module);module=IntPtr.Zero;}}
 }
}
