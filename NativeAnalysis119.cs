using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal sealed class NativeAnalysis119 {
  internal readonly Dictionary<string,List<string>> Forms = new Dictionary<string,List<string>>(StringComparer.Ordinal);
  internal readonly Dictionary<string,JObject> Context = new Dictionary<string,JObject>(StringComparer.Ordinal);
  internal void LoadForms(string path) {
   using var f=NativePacked119.Open(path); using var r=new StreamReader(f);
   string? line; while((line=r.ReadLine())!=null){var a=JArray.Parse(line); string w=(string)a[2]!; if(!Forms.TryGetValue(w,out var l)) Forms[w]=l=new List<string>(); l.Add(line);}
  }
  internal IReadOnlyList<JArray> Lookup(string word) => Forms.TryGetValue(word,out var l)?l.Select(JArray.Parse).ToArray():Array.Empty<JArray>();
  internal void LoadContext(string path) {
   using var f=NativePacked119.Open(path); using var r=new StreamReader(f);
   string? line; while((line=r.ReadLine())!=null){var a=JArray.Parse(line);Context.Add((string)a[0]!,JObject.Parse((string)a[1]!));}
  }
  internal string? ContextHypothesis(string word,string pos,string separability){
   if(!Context.TryGetValue(word,out var p))return null;
   var hits=(p["conditions"] as JArray ?? new JArray()).Where(x=>(string?)x["predicate"]?["pos"]==pos && (string?)x["predicate"]?["separability"]==separability && x["predicate"] is JObject o && o.Count==2).Select(x=>(string?)x["ipa_nfd"]).Distinct().ToArray();
   return hits.Length==1?hits[0]:null;
  }
  internal static IEnumerable<(int Start,int Length,string Kind)> Punctuation(string text){
   foreach(Match m in Regex.Matches(text,@"\[\[.*?\]\]|\.{3,}|…+|[!?]+|[—–]",RegexOptions.Singleline,TimeSpan.FromMilliseconds(100))){
    if(m.Value.StartsWith("[[",StringComparison.Ordinal))continue;
    string kind=m.Value[0]=='.'||m.Value[0]=='…' ? (Regex.IsMatch(text.Substring(m.Index+m.Length), @"^[\s!?]*$")?"ellipsis_terminal":"ellipsis_internal") : m.Value[0]=='?'||m.Value[0]=='!'?"sentence_punctuation":"dash";
    yield return (m.Index,m.Length,kind);
   }
  }
 }
}
