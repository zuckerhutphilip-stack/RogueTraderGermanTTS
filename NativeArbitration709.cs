using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeArbitration709 {
 // Only exact duplicates are removed. A proposal is not an output authorization.
 // Final choice among approved alternatives takes place in Apply after static protection.
 internal static IReadOnlyList<NativeDynamicPronunciation.Candidate> Resolve(IEnumerable<NativeDynamicPronunciation.Candidate> source,CancellationToken token=default){
  var all=new List<NativeDynamicPronunciation.Candidate>();
  var seen=new HashSet<(int Start,int Length,string Word,string Ipa,string Rule,string Evidence,string Model,int Priority,bool Approved)>();
  int examined=0;
  foreach(var c in source){
   token.ThrowIfCancellationRequested();
   if(++examined>2048)throw new System.IO.InvalidDataException("Candidate limit");
   if(seen.Add((c.Start,c.Length,c.Word,c.Ipa,c.RuleId,c.EvidenceId,c.Model,c.Priority,c.Approved)))all.Add(c);
  }
  return all.AsReadOnly();
 }
 }
}
