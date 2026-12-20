using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal sealed class NativeFormIndex119 {
  readonly Dictionary<string,(long Offset,int Count,int Packed,int Raw)> index=new Dictionary<string,(long,int,int,int)>(StringComparer.Ordinal);
  readonly string data;
  internal int Words=>index.Count;
  internal long Rows {get;}
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  internal NativeFormIndex119(string prefix){
   data=prefix+".data"; using var dataFile=File.OpenRead(data); long size=dataFile.Length;
   using var r=new BinaryReader(File.OpenRead(prefix+".idx"));
   if(Encoding.ASCII.GetString(r.ReadBytes(8))!="RT119I04")throw new InvalidDataException();
   int n=r.ReadInt32();if(n<0||n>2000000)throw new InvalidDataException();
   long previous=0;
   for(int i=0;i<n;i++){int len=r.ReadInt32();long offset=r.ReadInt64();int count=r.ReadInt32();int packed=r.ReadInt32();int raw=r.ReadInt32();if(len<1||len>65536||offset!=previous||packed<1||raw<1||raw>67108864||packed>67108864||offset>size-packed||count<1||count>100000)throw new InvalidDataException();var bytes=r.ReadBytes(len);if(bytes.Length!=len)throw new EndOfStreamException();index.Add(Utf8.GetString(bytes),(offset,count,packed,raw));Rows+=count;previous=offset+packed;}
   if(previous!=size||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
  }
  internal IReadOnlyList<JArray> Lookup(string word)=>LookupBounded(word,CancellationToken.None);
  internal IReadOnlyList<JArray> LookupBounded(string word,CancellationToken token){
   token.ThrowIfCancellationRequested();
   if(!index.TryGetValue(word,out var e))return Array.Empty<JArray>();
   using var f=new BinaryReader(File.OpenRead(data));f.BaseStream.Position=e.Offset;var packed=f.ReadBytes(e.Packed);if(packed.Length!=e.Packed)throw new EndOfStreamException();
   using var z=new DeflateStream(new MemoryStream(packed),CompressionMode.Decompress);var raw=new byte[e.Raw];int pos=0;while(pos<raw.Length){token.ThrowIfCancellationRequested();int n=z.Read(raw,pos,Math.Min(65536,raw.Length-pos));if(n==0)throw new EndOfStreamException();pos+=n;}if(z.ReadByte()!=-1)throw new InvalidDataException();using var r=new BinaryReader(new MemoryStream(raw));
   var result=new List<JArray>(e.Count);
   for(int i=0;i<e.Count;i++){token.ThrowIfCancellationRequested();int n=r.ReadInt32();if(n<1||n>16777216)throw new InvalidDataException();var bytes=r.ReadBytes(n);if(bytes.Length!=n)throw new EndOfStreamException();var a=JArray.Parse(Utf8.GetString(bytes));if((string?)a[2]!=word)throw new InvalidDataException();result.Add(a);}
   if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();return result;
  }
 }
}
