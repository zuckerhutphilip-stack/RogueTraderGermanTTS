using System;
using System.IO;
using System.IO.Compression;
using System.Text;
namespace RogueTraderGermanTTS {
 internal sealed class NativePacked119 : Stream {
  readonly FileStream f; readonly bool numeric; readonly long length; readonly int block; readonly long[] offsets; long pos; int cached=-1; byte[] buffer=Array.Empty<byte>();
  NativePacked119(FileStream file) {
   f=file; using var r=new BinaryReader(f,Encoding.UTF8,true);
   var magic=Encoding.ASCII.GetString(r.ReadBytes(8)); numeric=magic=="RT119N02"; if(magic!="RT119Z01"&&magic!="RT119R02"&&!numeric)throw new InvalidDataException();
   length=r.ReadInt64(); block=r.ReadInt32(); int n=r.ReadInt32();
   if(length<0||block!=262144||n!=(length+block-1)/block)throw new InvalidDataException();
   offsets=new long[n+1]; for(int i=0;i<=n;i++)offsets[i]=r.ReadInt64();
   if(offsets[0]!=f.Position||offsets[n]!=f.Length)throw new InvalidDataException();
   for(int i=0;i<n;i++)if(offsets[i+1]<=offsets[i]||offsets[i+1]-offsets[i]>(numeric?block*2+1024:block+1024))throw new InvalidDataException();
  }
  internal static Stream Open(string path){var f=File.OpenRead(path);try{var b=new byte[8];int n=f.Read(b,0,8);f.Position=0;return n==8&&(Encoding.ASCII.GetString(b)=="RT119Z01"||Encoding.ASCII.GetString(b)=="RT119R02"||Encoding.ASCII.GetString(b)=="RT119N02")?new NativePacked119(f):(Stream)f;}catch{f.Dispose();throw;}}
  internal static Stream DecodeRecord(string path,byte[] bytes){using var f=File.OpenRead(path);var b=new byte[8];bool raw=f.Read(b,0,8)==8&&Encoding.ASCII.GetString(b)=="RT119R02";return raw?(Stream)new MemoryStream(bytes):new DeflateStream(new MemoryStream(bytes),CompressionMode.Decompress);}
  internal static long Size(string path){using var s=Open(path);return s.Length;}
  void Load(int i){if(cached==i)return;f.Position=offsets[i];int n=(int)(offsets[i+1]-offsets[i]);var p=new byte[n];int k=0;while(k<n){int x=f.Read(p,k,n-k);if(x==0)throw new EndOfStreamException();k+=x;}var b=new byte[(int)Math.Min(block,length-(long)i*block)];using var z=new DeflateStream(new MemoryStream(p),CompressionMode.Decompress);if(numeric){long prev=0;for(int j=0;j<b.Length/4;j++){ulong v=0;int shift=0;while(true){int x=z.ReadByte();if(x<0||shift>35)throw new InvalidDataException();v|=(ulong)(x&127)<<shift;if(x<128)break;shift+=7;}prev=checked(prev+((v&1)==0?(long)(v>>1):-(long)(v>>1)-1));if(prev<0||prev>uint.MaxValue)throw new InvalidDataException();for(int t=0;t<4;t++)b[j*4+t]=(byte)(prev>>(8*t));}for(int j=b.Length/4*4;j<b.Length;j++){int x=z.ReadByte();if(x<0)throw new EndOfStreamException();b[j]=(byte)x;}k=b.Length;}else k=0;while(k<b.Length){int x=z.Read(b,k,b.Length-k);if(x==0)throw new EndOfStreamException();k+=x;}if(z.ReadByte()!=-1)throw new InvalidDataException();buffer=b;cached=i;}
  public override int Read(byte[] b,int offset,int count){if(b==null)throw new ArgumentNullException();if(offset<0||count<0||offset>b.Length-count)throw new ArgumentOutOfRangeException();int total=0;while(count>0&&pos<length){Load((int)(pos/block));int at=(int)(pos%block);int n=Math.Min(count,buffer.Length-at);Buffer.BlockCopy(buffer,at,b,offset,n);pos+=n;offset+=n;count-=n;total+=n;}return total;}
  public override long Seek(long offset,SeekOrigin origin){long p=checked(offset+(origin==SeekOrigin.Begin?0:origin==SeekOrigin.Current?pos:origin==SeekOrigin.End?length:throw new ArgumentException()));if(p<0)throw new IOException();return pos=p;}
  public override long Position{get=>pos;set=>Seek(value,SeekOrigin.Begin);} public override long Length=>length; public override bool CanRead=>true;public override bool CanSeek=>true;public override bool CanWrite=>false;public override void Flush(){}public override void SetLength(long v)=>throw new NotSupportedException();public override void Write(byte[] b,int o,int c)=>throw new NotSupportedException();protected override void Dispose(bool disposing){if(disposing)f.Dispose();base.Dispose(disposing);}
 }
}
