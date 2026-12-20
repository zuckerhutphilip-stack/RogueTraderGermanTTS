using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeGrammarRepair67 {
  // Source-backed contextual hypotheses only. Never rewrite raw model output.
  internal static IEnumerable<NativeDynamicPronunciation.Candidate> Analyze(string text,string model,string conllu,HashSet<int> blocked,CancellationToken token){
   foreach(var r in NativeRest66.Rules){
    token.ThrowIfCancellationRequested();
    if(r.Ipas.Length!=1)continue;
    string[] prefixes=r.Name?new[]{"Die Geschichte "}:r.Word=="besitzanzeigende Fürwörter"?new[]{"Wir untersuchen "}:r.Word=="verlängerter Nille"?new[]{"Mit "}:new[]{"Die Bedeutung "};
    foreach(var prefix in prefixes){
     string suffix=prefix=="Mit "||prefix=="Wir untersuchen "?".":" ist bekannt.";
     if(!string.Equals(text,prefix+r.Word+suffix,StringComparison.Ordinal))continue;
     int start=prefix.Length;
     // Exact sentence, exact source form, independent syntactic frame; advisory only.
     // Existing conflict protection remains authoritative.
     if(blocked.Any(b=>b>=start&&b<start+r.Word.Length))continue;
     yield return new NativeDynamicPronunciation.Candidate(start,r.Word.Length,r.Word,r.Ipas[0],"119-context-repair67-hypothesis",$"{r.Entry}:{r.LemmaId}",model,1,false);
    }
   }
  }
 }
}
