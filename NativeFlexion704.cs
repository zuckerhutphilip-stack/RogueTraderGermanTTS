using System;
using System.Collections.Generic;
using System.Linq;
namespace RogueTraderGermanTTS {
 internal static partial class NativeFlexion704 {
  sealed class Group { internal readonly string Pos; internal readonly string[] Tags; internal readonly int Count; internal Group(string p,string[] t,int c){Pos=p;Tags=t;Count=c;} }
  // Positive corroboration only: a pattern is not proof of a particular lexical form.
  internal static bool Supports(NativeGrammar119.Reading r,IEnumerable<string> required){
   var tags=new HashSet<string>(r.Tags,StringComparer.Ordinal);
   if(!string.IsNullOrEmpty(r.Gender))tags.Add(r.Gender);
   var need=required.ToArray();
   if(need.Length==0||!need.All(tags.Contains)||r.Entry==r.LemmaId)return false;
   return Groups.Any(g=>g.Pos==r.Pos&&g.Count>0&&g.Tags.All(tags.Contains)&&need.All(g.Tags.Contains));
  }
 }
}
