using System;
using System.Linq;
using System.Collections.Generic;
namespace RogueTraderGermanTTS {
 internal static class NativeContextDecision119 {
 static readonly Dictionary<string,string> Map=new Dictionary<string,string>{{"Case=Nom","nominative"},{"Case=Acc","accusative"},{"Case=Dat","dative"},{"Case=Gen","genitive"},{"Number=Sing","singular"},{"Number=Plur","plural"},{"Person=1","first-person"},{"Person=2","second-person"},{"Person=3","third-person"},{"Tense=Pres","present"},{"Tense=Past","past"},{"Mood=Ind","indicative"},{"Mood=Imp","imperative"},{"VerbForm=Inf","infinitive"},{"VerbForm=Part","participle"},{"Degree=Pos","positive"},{"Degree=Cmp","comparative"},{"Degree=Sup","superlative"}};
 internal static string FeatureEvidence(NativeGrammar119.Reading r,string feats){var seen=new HashSet<string>();bool missing=false;if(string.IsNullOrWhiteSpace(feats)||feats=="_")return "missing";foreach(var f in feats.Split('|')){var p=f.Split('=');if(p.Length!=2||p.Any(string.IsNullOrWhiteSpace)||!seen.Add(p[0]))return "conflict";if(p[0]=="Gender"){var g=p[1]=="Neut"?"neuter":p[1]=="Masc"?"masculine":p[1]=="Fem"?"feminine":"";if(g==""||r.Gender=="")missing=true;else if(g!=r.Gender)return "conflict";continue;}if(!Map.TryGetValue(f,out var tag)){missing=true;continue;}if(r.Tags.Contains(tag))continue;var alternatives=Map.Where(x=>x.Key.StartsWith(p[0]+"=",StringComparison.Ordinal)).Select(x=>x.Value);if(alternatives.Any(r.Tags.Contains))return "conflict";missing=true;}return missing?"missing":"matched";}
 internal static string? Identity(NativeModelEvidence119.Result r){if(r.Status!="compatible_hypothesis"||r.Compatible.Count==0)return null;var ids=r.Compatible.Select(x=>$"{x.Entry}:{x.LemmaId}:{x.Pos}").Distinct().ToArray();return ids.Length==1?ids[0]:null;}
 internal static string? Attested(NativeModelEvidence119.Result r,string feats){if(r.Compatible.Any(x=>NativePosDiscrepancy119.Contains(x.Entry,x.LemmaId))||Identity(r)==null||r.Compatible.Any(x=>FeatureEvidence(x,feats)!="matched"))return null;return NativeDependency119.FormHypothesis(r);}
 // Dictionary-derived hypotheses only; never authorizes pronunciation.
 internal static NativeDynamicPronunciation.Candidate? ContextHypothesis(NativeSentence119.Token token,IEnumerable<NativeGrammar119.Reading> readings,IReadOnlyList<NativeDynamicPronunciation.Candidate> history,string model,string current,IReadOnlyList<string> previous,NativeSemantic119 semantic,System.Threading.CancellationToken cancellation){
 return semantic.Hypothesis(token,readings,history,model,current,previous,cancellation);
 }
 internal static NativeDynamicPronunciation.Candidate? Candidate(NativeModelEvidence119.Result r,string feats,string model){var ipa=Attested(r,feats);var id=Identity(r);return ipa==null||id==null||string.IsNullOrWhiteSpace(model)?null:new NativeDynamicPronunciation.Candidate(r.Token.Start,r.Token.Length,r.Token.Word,ipa,"119-attested-form",id,model,2,true);}
 }
}
