using System;
using System.Linq;
using System.Collections.Generic;
namespace RogueTraderGermanTTS { internal static partial class NativeValency709 {
 // Sense-linked relations propose a reading; joint morphology and lexical checks are mandatory.
 internal static string? Corroborate(string lemma,string relation,IEnumerable<string> context,string? observed){
 var terms=new HashSet<string>(context,StringComparer.OrdinalIgnoreCase);terms.Remove(lemma);
 var hits=Rows.Where(r=>r.Lemma==lemma&&r.Terms.Count(terms.Contains)>=2).ToArray();
 if(hits.Length!=1)return null;
 var proposed=hits[0].Case; return (relation=="obj"&&(proposed=="Acc"||proposed=="Gen"))||(relation=="iobj"&&proposed=="Dat")?proposed:null;
 }
}}
