using System;
using System.Linq;
using System.Collections.Generic;
namespace RogueTraderGermanTTS { internal static partial class NativeValency7015 {
 internal static string? Propose(string lemma,string relation,IEnumerable<string> context){
 var terms=new HashSet<string>(context,StringComparer.OrdinalIgnoreCase);
 terms.Remove(lemma);
 var hits=Rows.Where(r=>r.Lemma==lemma&&r.Positive.Count(terms.Contains)>=2&&!r.Rival.Any(terms.Contains)).ToArray();
 if(hits.Length!=1)return null;
 var c=hits[0].Case;
 return (relation=="obj"&&(c=="Acc"||c=="Gen"))||(relation=="iobj"&&c=="Dat")?c:null;
 }
}}
