using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal sealed class NativeGrammarIndex119 {
  sealed class Store {
   readonly string prefix; internal long Rows {get;}
   internal Store(string p,long expected){prefix=p;using var r=new BinaryReader(NativePacked119.Open(p+".idx"));if(Encoding.ASCII.GetString(r.ReadBytes(8))!="RT47IDX1")throw new InvalidDataException();int n=r.ReadInt32();if(n<0||n>1000000)throw new InvalidDataException();long offset=0;for(int i=0;i<n;i++){int len=r.ReadInt32();long at=r.ReadInt64();int packed=r.ReadInt32(),raw=r.ReadInt32(),count=r.ReadInt32();if(len<1||len>65536||at!=offset||packed<1||raw<1||count<1)throw new InvalidDataException();if(r.ReadBytes(len).Length!=len)throw new EndOfStreamException();offset+=packed;Rows+=count;}if(Rows!=expected||offset!=NativePacked119.Size(p+".data")||r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();}
   // Sparse in-memory directory: only key and byte offset; payloads remain on disk.
   readonly Dictionary<string,(long,int,int,int)> keys=new Dictionary<string,(long,int,int,int)>(StringComparer.Ordinal);
   internal void LoadKeys(){using var r=new BinaryReader(NativePacked119.Open(prefix+".idx"));r.BaseStream.Position=8;int n=r.ReadInt32();for(int i=0;i<n;i++){int len=r.ReadInt32();long at=r.ReadInt64();int packed=r.ReadInt32(),raw=r.ReadInt32(),count=r.ReadInt32();keys.Add(Encoding.UTF8.GetString(r.ReadBytes(len)),(at,packed,raw,count));}}
   internal IEnumerable<string> Keys=>keys.Keys;
   internal IEnumerable<JObject> Read(string key,CancellationToken token){if(!keys.TryGetValue(key,out var e))yield break;if(e.Item2>16777216||e.Item3>33554432)yield break;using var f=new BinaryReader(NativePacked119.Open(prefix+".data"));f.BaseStream.Position=e.Item1;var bytes=f.ReadBytes(e.Item2);if(bytes.Length!=e.Item2)throw new EndOfStreamException();using var z=NativePacked119.DecodeRecord(prefix+".data",bytes);using var r=new StreamReader(z,new UTF8Encoding(false,true));int count=0;string? line;while((line=r.ReadLine())!=null){token.ThrowIfCancellationRequested();count++;yield return JObject.Parse(line);}if(count!=e.Item4)throw new InvalidDataException();}
  }
  // Parse each immutable pattern once, instead of decompressing/parsing thousands of
  // records per token. Cache only tag-set summaries, never dialog text or new approvals.
  sealed class PatternCatalog {
   sealed class Pattern {
    internal readonly long Id; internal readonly string[][] Groups; internal readonly string Signature;
    internal Pattern(JObject p){Id=(long)p["v48id"]!;Groups=JArray.Parse((string)p["grammatik"]!).OfType<JArray>().Select(g=>g.Values<string>().Select(v=>v??throw new InvalidDataException("Null pattern tag")).ToArray()).ToArray();Signature=SignatureOf(JArray.Parse((string)p["operation"]!),JArray.Parse((string)p["flags"]!));}
   }
   internal sealed class Summary {
    internal readonly int Count; internal readonly HashSet<string> Signatures;
    internal Summary(int count,HashSet<string> signatures){Count=count;Signatures=signatures;}
   }
   readonly Dictionary<string,Pattern[]> byKey=new Dictionary<string,Pattern[]>(StringComparer.Ordinal);
   readonly Dictionary<string,Summary> cache=new Dictionary<string,Summary>(StringComparer.Ordinal);
   readonly Queue<string> order=new Queue<string>();
   internal static string SignatureOf(JArray operation,JArray flags)=>operation.ToString(Newtonsoft.Json.Formatting.None)+"\u001f"+flags.ToString(Newtonsoft.Json.Formatting.None);
   internal PatternCatalog(Store store){
    var unique=new Dictionary<long,Pattern>();
    foreach(string key in store.Keys){var list=new List<Pattern>();foreach(var p in store.Read(key,CancellationToken.None)){
     long id=(long)p["v48id"]!;if(!unique.TryGetValue(id,out var row)){row=new Pattern(p);unique.Add(id,row);}list.Add(row);
    }byKey.Add(key,list.ToArray());}
   }
   internal Summary Match(string pos,string[] tags,CancellationToken token){
    var set=new HashSet<string>(tags,StringComparer.Ordinal);string key=pos+"\u001f"+string.Join("\u001f",set.OrderBy(t=>t,StringComparer.Ordinal));
    if(cache.TryGetValue(key,out var hit))return hit;
    var seen=new HashSet<long>();var signatures=new HashSet<string>(StringComparer.Ordinal);int count=0;
    foreach(string tag in tags.Distinct())if(byKey.TryGetValue(pos+"\u001f"+tag,out var rows))foreach(var p in rows){
     token.ThrowIfCancellationRequested();if(!seen.Add(p.Id))continue;
     if(p.Groups.Any(g=>g.Length>0&&g.All(set.Contains))){count++;signatures.Add(p.Signature);}
    }
    var result=new Summary(count,signatures);if(cache.Count>=128)cache.Remove(order.Dequeue());cache.Add(key,result);order.Enqueue(key);return result;
   }
   internal static bool MatchesOperation(NativeSentence119.Token token,NativeGrammar119.Reading reading,HashSet<string> signatures){
    foreach(var row in token.Evidence){
     if(row.Count<11||(long)row[0]!=reading.Entry||(long)row[1]!=reading.LemmaId||(string?)row[4]!=reading.Pos||(string?)row[6]!=reading.Ipa||string.IsNullOrEmpty((string?)row[7]))continue;
     var edits=JArray.Parse((string)row[9]!);var operation=new JArray();bool valid=true;
     foreach(var edit in edits){if(edit is not JArray a||a.Count!=7||a[5] is not JArray||a[6] is not JArray){valid=false;break;}var kind=(string?)a[0];if(kind!="insert"&&kind!="delete"&&kind!="replace"){valid=false;break;}operation.Add(new JArray(a[0].DeepClone(),a[5].DeepClone(),a[6].DeepClone()));}
     if(valid&&signatures.Contains(SignatureOf(operation,JArray.Parse((string)row[8]!))))return true;
    }return false;
   }
  }
  readonly PatternCatalog catalog;
  readonly Store syntax,patterns,conditions;
  readonly Dictionary<long,long> syntaxIds=new Dictionary<long,long>();
  internal NativeGrammarIndex119(string root,IReadOnlyDictionary<string,string> hashes){if(!NativeSafety119.VerifyRequired(root,hashes,"syntax.idx","syntax.data","muster48.idx","muster48.data","syntax_ids.bin","bedingungen.idx","bedingungen.data"))throw new InvalidDataException("Grammar integrity");syntax=new Store(Path.Combine(root,"syntax"),668266);patterns=new Store(Path.Combine(root,"muster48"),88024); using(var r=new BinaryReader(NativePacked119.Open(Path.Combine(root,"syntax_ids.bin")))){if(Encoding.ASCII.GetString(r.ReadBytes(8))!="RT48IDS1"||r.ReadInt32()!=198611)throw new InvalidDataException();for(int i=0;i<198611;i++)syntaxIds.Add(r.ReadInt64(),r.ReadInt64());if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();}conditions=new Store(Path.Combine(root,"bedingungen"),1118);syntax.LoadKeys();patterns.LoadKeys();conditions.LoadKeys();catalog=new PatternCatalog(patterns);}
  internal sealed class Evidence {internal int Syntax,Patterns,Conditions; internal readonly Dictionary<string,int> Scores=new Dictionary<string,int>(StringComparer.Ordinal); internal readonly HashSet<string> Hypotheses=new HashSet<string>(StringComparer.Ordinal);}
  internal Evidence Inspect(NativeModelEvidence119.Result row,CancellationToken token,string particle="")=>InspectCore(row,token,particle,false);
#if POINT119_TEST_BUILD
  internal Evidence InspectLegacy(NativeModelEvidence119.Result row,CancellationToken token,string particle="")=>InspectCore(row,token,particle,true);
#endif
  Evidence InspectCore(NativeModelEvidence119.Result row,CancellationToken token,string particle,bool legacy){
   var e=new Evidence();if(row.Status!="compatible_hypothesis")return e;
   foreach(var reading in row.Compatible){token.ThrowIfCancellationRequested();
    bool transition=NativePosDiscrepancy119.Contains(reading.Entry,reading.LemmaId);
    if(transition&&(!(NativePosTransitions119.AdjectivalForm(reading.Entry,reading.LemmaId)||NativePosTransitions52.Allows(reading,row.ModelPos,row.Features)||NativePosTransitions53.Allows(reading,row.ModelPos,row.Features)||NativePosTransitions54.Allows(reading,row.ModelPos,row.Features)||NativePosTransitions55.Allows(reading,row.ModelPos,row.Features)||NativePosTransitions56.Allows(reading,row.ModelPos,row.Features)||NativeNonstandalone63.Allows(reading,row.Token.Word,row.ModelPos,row.Features)||NativeSpecial64.Allows(reading,row.Token.Word,row.ModelPos,row.Features)||NativeRest65.Allows(reading,row.Token.Word,row.ModelPos,row.Features))||(NativeContextDecision119.FeatureEvidence(reading,row.Features)!="matched"&&!NativeRest65.Allows(reading,row.Token.Word,row.ModelPos,row.Features))))continue;
    int score=NativeRest65.SuffixSupports(reading,row.Token.Word,row.Features)?1:0; var identity=$"{reading.Entry}:{reading.LemmaId}:{reading.Pos}\u001f{reading.Ipa}";
    var explicitCodes=new HashSet<string>(StringComparer.Ordinal);
    if(syntaxIds.TryGetValue(reading.LemmaId,out long line))foreach(var s in syntax.Read(reading.Lemma,token))if((string?)s["lang"]=="de"&&(string?)s["pos"]==reading.Pos&&(long?)s["line"]==line){e.Syntax++; if((string?)s["scope"]=="entry" && (string?)s["status"]=="explicit_tag")foreach(var code in JArray.Parse((string)s["codes"]!).Values<string>())if(code!=null)explicitCodes.Add(code);}
    var separability=NativeFlexionEvidence119.Separability(reading,explicitCodes,particle);
    if(separability=="conflict")continue;
    if(separability.Length>0)score=2;
    if(legacy){
    var seen=new HashSet<long>();foreach(var tag in reading.Tags.Distinct())foreach(var p in patterns.Read(reading.Pos+"\u001f"+tag,token)){if(!seen.Add((long)p["v48id"]!))continue;var groups=JArray.Parse((string)p["grammatik"]!);if(groups.OfType<JArray>().Any(g=>g.Count>0&&g.Values<string>().All(t=>reading.Tags.Contains(t)))){e.Patterns++; if(reading.Entry!=reading.LemmaId && NativeContextDecision119.FeatureEvidence(reading,row.Features)=="matched" && NativeFlexionEvidence119.Matches(row.Token,reading,p))score=Math.Max(score,1);}}
    }else{
    var summary=catalog.Match(reading.Pos,reading.Tags,token);e.Patterns+=summary.Count;
    if(score<1&&summary.Count>0&&reading.Entry!=reading.LemmaId&&NativeContextDecision119.FeatureEvidence(reading,row.Features)=="matched"&&PatternCatalog.MatchesOperation(row.Token,reading,summary.Signatures))score=1;
    }
    if(!transition)foreach(var c in conditions.Read(row.Token.Word,token)){
     if((bool?)c["production_enabled"]!=false)continue;
     if((c["possible_entries"] as JArray)?.Values<long>().Contains(reading.Entry)!=true)continue;
     var pred=c["predicate"] as JObject;if(pred==null||pred.Count==0)continue;
     if(!pred.Properties().All(p=>p.Name=="pos"?(string?)p.Value==reading.Pos:p.Name=="lemma"?(string?)p.Value==reading.Lemma:p.Name=="gender"?(string?)p.Value==reading.Gender:p.Name=="role"?(string?)p.Value=="base"?reading.Entry==reading.LemmaId:((string?)p.Value=="form"||(string?)p.Value=="inflected")&&reading.Entry!=reading.LemmaId:p.Name=="separability"?(string?)p.Value==separability&&separability.Length>0:false))continue;
     e.Conditions++;var ipa=(string?)c["ipa_nfd"];if(!string.IsNullOrEmpty(ipa)&&ipa.Normalize(NormalizationForm.FormD)==reading.Ipa.Normalize(NormalizationForm.FormD)&&NativeContextDecision119.FeatureEvidence(reading,row.Features)=="matched")e.Hypotheses.Add($"{reading.Entry}:{reading.LemmaId}:{reading.Pos}\u001f{reading.Ipa}");
    }
    if(score>0)e.Scores[identity]=Math.Max(score,e.Scores.TryGetValue(identity,out int old)?old:0);
   }return e;
  }
  internal NativeDynamicPronunciation.Candidate? Hypothesis(NativeModelEvidence119.Result row,string model){
   var e=row.Historical;if(e==null||e.Hypotheses.Count!=1||e.Conditions==0)return null;
   var selected=e.Hypotheses.Single(); if(e.Scores.Count>0 && !e.Scores.ContainsKey(selected))return null;
   var parts=selected.Split('\u001f');if(parts.Length!=2)return null;
   return new NativeDynamicPronunciation.Candidate(row.Token.Start,row.Token.Length,row.Token.Word,parts[1],"119-historical-grammar-hypothesis",parts[0],model,1,false);
  }
 }
}
