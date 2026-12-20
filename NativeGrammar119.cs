using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal static class NativeGrammar119 {
  internal sealed class Reading {
   internal readonly string Lemma,Pos,Gender,Ipa; internal readonly string[] Tags; internal readonly long Entry,LemmaId;
   internal Reading(JArray row,string gender,string[] tags){Entry=(long)row[0]!;LemmaId=(long)row[1]!;Lemma=(string)row[3]!;Pos=(string)row[4]!;Ipa=(string)row[6]!;var formGender=tags.Where(t=>t=="masculine"||t=="feminine"||t=="neuter").Distinct().ToArray();Gender=Pos=="adj"?(formGender.Length==1?formGender[0]:""):gender;Tags=tags;}
  }
  internal static Dictionary<long,string> LoadGender(string path){
   var map=new Dictionary<long,string>();using var f=System.IO.File.OpenRead(path);using var r=new System.IO.StreamReader(f);string? line;
   while((line=r.ReadLine())!=null){var a=JArray.Parse(line);long id=(long)a[0]!;var g=(JArray)a[1]!;string v=g.Count==1?(string)g[0]!:"";if(map.TryGetValue(id,out var old)&&old!=v)v="";map[id]=v;}return map;
  }
  internal static IReadOnlyList<Reading> Read(NativeSentence119.Token token,IReadOnlyDictionary<long,string>? genderMap=null){
   var result=new List<Reading>();
   foreach(var row in token.Evidence){
    var source=row.Count>10?JObject.Parse((string)row[10]!):new JObject();
    var genders=(source["lemma_tags"] as JArray ?? new JArray()).Values<string>().Where(x=>x=="masculine"||x=="feminine"||x=="neuter").Distinct().ToArray();
    string gender=genders.Length==1?genders[0]!:"";if(genderMap!=null&&genderMap.TryGetValue((long)row[1]!,out var known))gender=known;
    var groups=JArray.Parse((string)row[5]!);
    foreach(var group in groups){
     if(group["shared_tags"] is not JObject tags)continue;
     foreach(var p in tags.Properties())if(p.Value is JArray a)result.Add(new Reading(row,gender,a.Values<string>().Where(x=>x!=null).Select(x=>x!).Distinct().ToArray()));
    }
   }
   return result;
  }
  // Conditional compatibility, not a POS decision. Never authorizes pronunciation.
  internal static IReadOnlyList<Reading> ArticleHypotheses(string text,NativeSentence119.Token article,NativeSentence119.Token noun,IReadOnlyDictionary<long,string>? genderMap=null){
   var readings=Read(noun,genderMap);int end=article.Start+article.Length;
   if(end>=noun.Start||!text.Substring(end,noun.Start-end).All(char.IsWhiteSpace))return readings;
   string a=article.Word.ToLowerInvariant();
   string[] allowed=a switch {"der"=>new[]{"nominative:masculine","genitive:feminine","dative:feminine","genitive:plural"},"die"=>new[]{"nominative:feminine","accusative:feminine","nominative:plural","accusative:plural"},"das"=>new[]{"nominative:neuter","accusative:neuter"},"den"=>new[]{"accusative:masculine","dative:plural"},"dem"=>new[]{"dative:masculine","dative:neuter"},"des"=>new[]{"genitive:masculine","genitive:neuter"},_=>Array.Empty<string>()};
   if(allowed.Length==0)return readings;
   var filtered=readings.Where(r=>r.Pos!="noun"||allowed.Any(pair=>{var p=pair.Split(':');var cases=r.Tags.Where(t=>t=="nominative"||t=="accusative"||t=="dative"||t=="genitive").ToArray();if(cases.Length>0&&!cases.Contains(p[0]))return false;bool plural=r.Tags.Contains("plural"),singular=r.Tags.Contains("singular");return p[1]=="plural"?!singular:!plural&&(r.Gender==""||r.Gender==p[1]);})).ToArray();
   return filtered.Length==0?readings:filtered;
  }
 }
}
