using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeExtended119 {
 internal static IReadOnlyList<NativeDynamicPronunciation.Candidate> Analyze(string text,string model,string conllu,NativeFormIndex119 index,IReadOnlyDictionary<long,string>? genders,CancellationToken token,NativeGrammarIndex119? historical=null,string? secondConllu=null,NativeDwds68? morphology=null,NativeFlexion705? rest=null){
 token.ThrowIfCancellationRequested();
 if(text.Length>2048||text.Contains("[[")||text.Contains("]]"))return Array.Empty<NativeDynamicPronunciation.Candidate>();
 if(NativeDependency119.Read(text,conllu).Count==0)throw new System.IO.InvalidDataException("Invalid dependency alignment");
 var particles=NativeParticle119.Read(text,conllu);
 var rows=NativeModelEvidence119.AnalyzeBounded(text,conllu,index,genders,token);
 var blocked=NativeAgreement119.Conflicts(text,conllu,token);
 var result=new List<NativeDynamicPronunciation.Candidate>();
 foreach(var row in rows){token.ThrowIfCancellationRequested();if(blocked.Contains(row.Token.Start))continue;if(historical!=null)row.Historical=historical.Inspect(row,token,particles.TryGetValue(row.Token.Start,out var particle)?particle:"");bool restMatch=row.Compatible.Any(x=>NativeRest65.Allows(x,row.Token.Word,row.ModelPos,row.Features)||NativeRest66.Allows(x,row.Token.Word,row.ModelPos,row.Features));var candidate=restMatch?null:NativeContextDecision119.Candidate(row,row.Features,model);if(restMatch&&row.Compatible.Count==1){var x=row.Compatible[0];result.Add(new NativeDynamicPronunciation.Candidate(row.Token.Start,row.Token.Length,row.Token.Word,x.Ipa,"119-rest65-hypothesis",$"{x.Entry}:{x.LemmaId}",model,1,false));}if(candidate!=null)result.Add(candidate);else if(historical!=null){var hypothesis=historical.Hypothesis(row,model);if(hypothesis!=null)result.Add(hypothesis);}}
 if(historical!=null)result.AddRange(NativePhrase119.Analyze(text,conllu,model,blocked,token));
 if(historical!=null)result.AddRange(NativeGrammarRepair67.Analyze(text,model,conllu,blocked,token));
 if(historical!=null)result.AddRange(NativeGrammarRepair68.Analyze(text,model,conllu,index,genders,token).Where(c=>!blocked.Contains(c.Start)));
 // The unified repair path below supersedes the separate morphology consensus pass.
 if(secondConllu!=null&&morphology!=null&&NativeDependency119.Read(text,secondConllu).Count>0)result.AddRange(NativeGrammarRepair70.Analyze(text,model,conllu,secondConllu,morphology,index,genders,token,rest));
 return result; // All sources reach the shared final decision.
 }
 }
}
