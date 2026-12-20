using System;
using System.Collections.Generic;
using System.Linq;
namespace RogueTraderGermanTTS {
 internal static class NativeJoint7010 {
  // Each candidate is one complete morphology reading, not a union of tags.
  internal static Dictionary<string,string>? Decide(IEnumerable<Dictionary<string,string>> morphology, Dictionary<string,string> a, Dictionary<string,string> b, Dictionary<string,string> syntaxA, Dictionary<string,string> syntaxB, IReadOnlyList<NativeGrammar119.Reading> lexical, Dictionary<string,string> tags) {
   if(syntaxA.Values.Contains("!conflict")||syntaxB.Values.Contains("!conflict"))return null;
   var keys=new[]{"Case","Number","Gender","Person","Tense","Mood","Degree"};
   string? Get(Dictionary<string,string> d,string k)=>d.TryGetValue(k,out var v)?v:null;
   bool Known(string? v)=>v!=null&&tags.ContainsKey(v);
   bool Confirms(NativeGrammar119.Reading e,string k,string v)=>tags.TryGetValue(v,out var tag)&&(e.Tags.Contains(tag)||(k=="Gender"&&e.Gender==tag));
   var required=new Dictionary<string,string>();
   foreach(var k in keys){var x=Get(syntaxA,k);var y=Get(syntaxB,k);if(x!=null&&y!=null&&x!=y)return null;if(Known(x)&&x==y)required[k]=x!;}
   var viable=morphology.Where(r=>required.All(h=>Get(r,h.Key)==h.Value)).SelectMany(r=>lexical.Where(e=>!string.IsNullOrWhiteSpace(e.Ipa)&&required.All(h=>Confirms(e,h.Key,h.Value))&&keys.All(k=>{var v=Get(r,k);if(!Known(v))return true;var group= k=="Case"?new[]{"Nom","Acc","Dat","Gen"}:k=="Number"?new[]{"Sing","Plur"}:k=="Gender"?new[]{"Masc","Fem","Neut"}:k=="Person"?new[]{"1","2","3"}:k=="Tense"?new[]{"Pres","Past"}:k=="Mood"?new[]{"Ind","Imp","Sub"}:new[]{"Pos","Cmp","Sup"};return !group.Any(g=>Confirms(e,k,g))||Confirms(e,k,v!); })).Select(e=>new {R=r,E=e})).ToArray();
   if(viable.Length==0)return null;
   var result=new Dictionary<string,string>(required);
   foreach(var k in keys){var x=Get(a,k);var y=Get(b,k);var values=viable.Select(z=>Get(z.R,k)).Distinct().ToArray();var v=values.Length==1?values[0]:null;
    if(Known(v)&&viable.All(z=>Confirms(z.E,k,v!))&&(Get(syntaxA,k)==null||Get(syntaxA,k)==v)&&(Get(syntaxB,k)==null||Get(syntaxB,k)==v))result[k]=v!;
    else if(x!=null&&y!=null&&x!=y&&!result.ContainsKey(k))return null;
    else if(Known(x)&&x==y&&!result.ContainsKey(k)){if(!viable.Any(z=>Get(z.R,k)==x))return null;result[k]=x!;}
   }
   if(!viable.Any(z=>result.All(h=>Get(z.R,h.Key)==h.Value && Confirms(z.E,h.Key,h.Value))))return null;
   return result;
  }
 }
}
