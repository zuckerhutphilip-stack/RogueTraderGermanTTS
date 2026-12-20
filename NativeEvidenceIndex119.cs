using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Linq;
using System.Globalization;
namespace RogueTraderGermanTTS {
 // Only references to original evidence, never automatic production approval.
 internal sealed class NativeEvidenceIndex119 : IDisposable {
  internal static readonly string[] Files={"evidence119.rows","evidence119.ridx","evidence119.keys","evidence119.refs","evidence119.meta.json"};
  internal sealed class Match {
   internal readonly int Start,Length,Total;
   internal readonly string Key;
   internal readonly IReadOnlyList<int> RecordIds;
   internal bool Approved=>false;
   internal Match(int start,int length,string key,int total,int[] ids){Start=start;Length=length;Key=key;Total=total;RecordIds=Array.AsReadOnly(ids);}
  }
  readonly BinaryReader rows,ridx,keys,refs;
  readonly int recordCount,keyCount;
  static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
  bool disposed;
  static BinaryReader Open(string path)=>new BinaryReader(new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read),Utf8);
  static int Header(BinaryReader r,string magic,int max,int width){
   if(Encoding.ASCII.GetString(r.ReadBytes(8))!=magic)throw new InvalidDataException("Evidence version");
   int count=r.ReadInt32();
   if(count<0||count>max||r.BaseStream.Length!=12L+(long)count*width)throw new InvalidDataException("Evidence index size");
   return count;
  }
  internal NativeEvidenceIndex119(string root,IReadOnlyDictionary<string,string> hashes){
   if(!NativeSafety119.VerifyRequired(root,hashes,Files))throw new InvalidDataException("Evidence integrity");
   var opened=new List<BinaryReader>();
   try{
    BinaryReader Get(string name){var b=Open(Path.Combine(root,name));opened.Add(b);return b;}
    rows=Get(Files[0]);ridx=Get(Files[1]);keys=Get(Files[2]);refs=Get(Files[3]);
    recordCount=Header(ridx,"RT119ER1",5_000_000,16);keyCount=Header(keys,"RT119EK1",5_000_000,44);
    if(refs.BaseStream.Length%4!=0)throw new InvalidDataException("Evidence refs alignment");
   }catch{foreach(var r in opened)r.Dispose();throw;}
  }
  internal int Records=>recordCount;
  static int Compare(byte[] a,byte[] b){for(int i=0;i<32;i++){int cmp=a[i].CompareTo(b[i]);if(cmp!=0)return cmp;}return 0;}
  internal Match Lookup(string key,int start,int length,int limit,CancellationToken token){
   token.ThrowIfCancellationRequested();if(disposed)throw new ObjectDisposedException(nameof(NativeEvidenceIndex119));
   if(key.Length>10000||start<0||length<0||limit<1||limit>64)throw new ArgumentOutOfRangeException();
   byte[] digest;using(var sha=SHA256.Create())digest=sha.ComputeHash(Utf8.GetBytes(key));
   int lo=0,hi=keyCount-1;
   while(lo<=hi){
    token.ThrowIfCancellationRequested();
    int mid=lo+(hi-lo)/2;keys.BaseStream.Position=12L+44L*mid;
    var current=keys.ReadBytes(32);if(current.Length!=32)throw new EndOfStreamException();
    int cmp=Compare(current,digest);if(cmp<0){lo=mid+1;continue;}if(cmp>0){hi=mid-1;continue;}
    long off=keys.ReadInt64();int count=keys.ReadInt32();
    if(count<=0||off<0||off%4!=0||off>refs.BaseStream.Length-4L*count)throw new InvalidDataException("Evidence ref bounds");
    refs.BaseStream.Position=off;var ids=new int[Math.Min(limit,count)];
    for(int i=0;i<ids.Length;i++){ids[i]=refs.ReadInt32();if(ids[i]<0||ids[i]>=recordCount)throw new InvalidDataException("Evidence record ID");}
    return new Match(start,length,key,count,ids);
   }
   return new Match(start,length,key,0,Array.Empty<int>());
  }
  // Development evidence or on-demand inspection only; no persistent payload cache.
  internal string ReadRecord(int id,CancellationToken token){
   token.ThrowIfCancellationRequested();if(disposed)throw new ObjectDisposedException(nameof(NativeEvidenceIndex119));
   if(id<0||id>=recordCount)throw new ArgumentOutOfRangeException(nameof(id));
   ridx.BaseStream.Position=12L+id*16L;long offset=ridx.ReadInt64();int packed=ridx.ReadInt32(),raw=ridx.ReadInt32();
   if(offset<0||packed<=0||raw<=0||packed>2_100_000||raw>2_000_000||offset>rows.BaseStream.Length-packed)throw new InvalidDataException("Evidence row bounds");
   rows.BaseStream.Position=offset;byte[] compressed=rows.ReadBytes(packed);if(compressed.Length!=packed)throw new EndOfStreamException();
   using var z=new DeflateStream(new MemoryStream(compressed),CompressionMode.Decompress);
   byte[] output=new byte[raw];int p=0;while(p<raw){token.ThrowIfCancellationRequested();int n=z.Read(output,p,raw-p);if(n==0)throw new EndOfStreamException();p+=n;}
   if(z.ReadByte()!=-1)throw new InvalidDataException("Evidence row overflow");
   return Utf8.GetString(output);
  }
  // Only original token spans and exact linked entry IDs. No lemma inference, no score promotion.
  internal IReadOnlyList<Match> Collect(string text,IReadOnlyList<NativeSentence119.Token> words,Func<bool> budget,CancellationToken token){
   var output=new List<Match>();int refsUsed=0;
   bool Hit(string key,int start,int length){
    token.ThrowIfCancellationRequested();if(!budget()||output.Count>=64||refsUsed>=128)return false;
    var m=Lookup(key,start,length,Math.Min(8,128-refsUsed),token);
    if(m.Total>0){output.Add(m);refsUsed+=m.RecordIds.Count;}return true;
   }
   if(!Hit("surface:"+text,0,text.Length))return output.AsReadOnly();
   foreach(var word in words){
    if(!Hit("word:"+word.Word,word.Start,word.Length))break;
    foreach(long entry in word.Evidence.Select(row=>(long)row[0]!).Distinct().Take(32))
     if(!Hit("entry:"+entry.ToString(CultureInfo.InvariantCulture),word.Start,word.Length))return output.AsReadOnly();
   }
   return output.AsReadOnly();
  }
  public void Dispose(){if(disposed)return;disposed=true;refs.Dispose();keys.Dispose();ridx.Dispose();rows.Dispose();}
 }
}
