using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeSafety119 {
 [StructLayout(LayoutKind.Sequential)] struct MemoryStatus { public uint Length,Load; public ulong Total,Available,TotalPage,AvailablePage,TotalVirtual,AvailableVirtual,Extended; }
 [DllImport("kernel32.dll", SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
 internal static bool TryGetMemory(out ulong available,out ulong total)
 {
 available=0;total=0;
 if(!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))return false;
 try
 {
 var s=new MemoryStatus{Length=(uint)Marshal.SizeOf<MemoryStatus>()};
 if(!GlobalMemoryStatusEx(ref s)||s.Total==0||s.Available>s.Total)return false;
 available=s.Available;total=s.Total;return true;
 }
 catch(Exception){return false;}
 }
 internal static bool IsLow()=>!TryGetMemory(out var available,out var total)||NativeMemory119.IsLow(available,total);
 internal static bool CanApply(int level,int pending,bool low,bool enabled)=>enabled&&level>0&&pending>=0&&pending<8&&!low;
 internal static T Fallback<T>(Func<T> extended,Func<T> minimal,Func<T> original,CancellationToken token){token.ThrowIfCancellationRequested();try{return extended();}catch(OperationCanceledException){throw;}catch(Exception){token.ThrowIfCancellationRequested();try{return minimal();}catch(OperationCanceledException){throw;}catch(Exception){token.ThrowIfCancellationRequested();return original();}}}
 internal static bool VerifyRequired(string directory,IReadOnlyDictionary<string,string> expected,params string[] names){var subset=new Dictionary<string,string>();foreach(var name in names){if(!expected.TryGetValue(name,out var hash))return false;subset[name]=hash;}return Verify(directory,subset);}
 internal static void CheckSegmentMemory(bool enabled,Func<bool> low,Action onLow){if(enabled&&low())onLow();}
 internal static bool Verify(string directory,IReadOnlyDictionary<string,string> expected){try{if(expected.Count==0)return false;foreach(var e in expected){if(e.Key!=Path.GetFileName(e.Key)||e.Value.Length!=64)return false;using var f=NativePacked119.Open(Path.Combine(directory,e.Key));using var sha=SHA256.Create();if(!string.Equals(BitConverter.ToString(sha.ComputeHash(f)).Replace("-",""),e.Value,StringComparison.OrdinalIgnoreCase))return false;}return true;}catch(Exception){return false;}}
 }
 internal sealed class NativeMinimal119 {
 readonly NativeFormIndex119 index;
 internal NativeMinimal119(string directory,IReadOnlyDictionary<string,string> hashes){if(!hashes.ContainsKey("forms.idx")||!hashes.ContainsKey("forms.data")||!NativeSafety119.Verify(directory,hashes))throw new InvalidDataException();index=new NativeFormIndex119(Path.Combine(directory,"forms"));}
 internal IReadOnlyList<NativeRelations119.Hypothesis> Relations(string text,CancellationToken token){token.ThrowIfCancellationRequested();var output=new List<NativeRelations119.Hypothesis>();if(text.Length>2048)return output;var words=NativeSentence119.AnalyzeBounded(text,index,token);for(int i=1;i<words.Count;i++){token.ThrowIfCancellationRequested();var h=NativeRelations119.Subject(text,words[i-1],words[i])??NativeRelations119.Preposition(text,words[i-1],words[i]);if(h!=null)output.Add(h);}return output;}
 }
}
