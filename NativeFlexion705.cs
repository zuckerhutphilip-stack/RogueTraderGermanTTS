using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal sealed class NativeFlexion705 {
  readonly HashSet<(long,long,string,string,string,string)> exact=new HashSet<(long,long,string,string,string,string)>();
  internal NativeFlexion705(string path){using var f=NativePacked119.Open(path);using var r=new StreamReader(f);string? line;while((line=r.ReadLine())!=null){var a=JArray.Parse(line);exact.Add(((long)a[1]!, (long)a[2]!, (string)a[3]!, (string)a[4]!, (string)a[5]!, (string)a[6]!));}}
  // Exact lexical corroboration only. No grammatical feature inferred from an untagged pattern.
  internal bool Supports(string word,NativeGrammar119.Reading reading)=>exact.Contains((reading.Entry,reading.LemmaId,word,reading.Lemma,reading.Pos,reading.Ipa));
 }
}
