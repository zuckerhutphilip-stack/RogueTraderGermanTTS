using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal static class NativeModelEvidence119 {
  internal sealed class Result {
   internal readonly NativeSentence119.Token Token;
   internal readonly string Status;
   internal NativeGrammarIndex119.Evidence? Historical;
   internal string Features = "_";
   internal string ModelPos = "";
   internal readonly IReadOnlyList<NativeGrammar119.Reading> Compatible;
   internal Result(NativeSentence119.Token token,string status,IReadOnlyList<NativeGrammar119.Reading> compatible){Token=token;Status=status;Compatible=compatible;}
  }
  static readonly Dictionary<string,string> Pos=new Dictionary<string,string>(StringComparer.Ordinal){{"NOUN","noun"},{"VERB","verb"},{"ADJ","adj"},{"ADV","adv"},{"PROPN","name"},{"PRON","pron"},{"NUM","num"},{"AUX","verb"}};
  static readonly Dictionary<string,string[]> Features=new Dictionary<string,string[]>{{"Case",new[]{"Nom:nominative","Acc:accusative","Dat:dative","Gen:genitive"}},{"Number",new[]{"Sing:singular","Plur:plural"}},{"Person",new[]{"1:first-person","2:second-person","3:third-person"}},{"Tense",new[]{"Pres:present","Past:past"}},{"Mood",new[]{"Ind:indicative","Imp:imperative"}},{"VerbForm",new[]{"Inf:infinitive","Part:participle"}},{"Degree",new[]{"Pos:positive","Cmp:comparative","Sup:superlative"}}};
  internal static Result Compare(NativeSentence119.Token token,string lemma,string pos,string feats,IReadOnlyDictionary<long,string>? genders=null){
   var all=NativeGrammar119.Read(token,genders);
   if(all.Count==0)return new Result(token,"no_lexical_evidence",all);
   if(!Pos.TryGetValue(pos,out var p)||lemma=="_")return new Result(token,"unsupported_model_reading",all);
   var pairs=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var f in feats.Split('|')){if(f=="_")continue;var kv=f.Split('=');if(kv.Length!=2||pairs.ContainsKey(kv[0]))return new Result(token,"invalid_features",all);pairs.Add(kv[0],kv[1]);}
   var compatible=new List<NativeGrammar119.Reading>();
   foreach(var r in all) if(IsCompatible(r,token.Word,lemma,p,feats,pairs))compatible.Add(r);
   return new Result(token,compatible.Count==0?"conflict":"compatible_hypothesis",compatible.ToArray()){ModelPos=p};
  }
  // Keep the original rule order and short-circuit semantics without nested closure/iterator frames.
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
  private static bool IsCompatible(NativeGrammar119.Reading r,string word,string lemma,string p,string feats,Dictionary<string,string> pairs){
   if(NativeRest66.Allows(r,word,p,feats)&&(lemma==r.Lemma||lemma==word))return true;
   if(r.Lemma!=lemma)return false;
   if(!((r.Pos==p && p!="name" && p!="pron")||NativePosTransitions55.Allows(r,p,feats)||NativePosTransitions56.Allows(r,p,feats)||NativeNonstandalone63.Allows(r,word,p,feats)||NativeSpecial64.Allows(r,word,p,feats)||NativeRest65.Allows(r,word,p,feats)||NativePosTransitions52.Allows(r,p,feats)||NativePosTransitions53.Allows(r,p,feats)||NativePosTransitions54.Allows(r,p,feats)||(p=="adj"&&r.Pos=="verb"&&NativePosTransitions119.AdjectivalForm(r.Entry,r.LemmaId)&&NativeContextDecision119.FeatureEvidence(r,feats)=="matched")))return false;
   foreach(var g in Features){
    if(!pairs.TryGetValue(g.Key,out var value))continue;
    bool known=false, matched=false;
    var values=value.Split(',');
    foreach(var feature in g.Value){
     var x=feature.Split(':');
     if(!r.Tags.Contains(x[1]))continue;
     known=true;
     if(values.Contains(x[0])){matched=true;break;}
    }
    if(known&&!matched)return false;
   }
   return !pairs.TryGetValue("Gender",out var gender)||r.Gender==""||gender.Split(',').Contains(r.Gender=="neuter"?"Neut":r.Gender=="masculine"?"Masc":r.Gender=="feminine"?"Fem":"");
  }
  // Strict alignment: reject split/merged tokens, markup and any unconsumed text.
  internal static IReadOnlyList<Result> Analyze(string text,string conllu,NativeFormIndex119 index,IReadOnlyDictionary<long,string>? genders=null)=>AnalyzeBounded(text,conllu,index,genders,CancellationToken.None);
  internal static IReadOnlyList<Result> AnalyzeBounded(string text,string conllu,NativeFormIndex119 index,IReadOnlyDictionary<long,string>? genders,CancellationToken token){
   token.ThrowIfCancellationRequested();
   if(text.Length>10000||conllu.Length>2000000||text.Contains("[[")||text.Contains("]]"))return Array.Empty<Result>();
   var tokens=NativeSentence119.AnalyzeBounded(text,index,token);var output=new List<Result>();int cursor=0,t=0;
   foreach(var line in conllu.Split('\n')){token.ThrowIfCancellationRequested();
    var s=line.TrimEnd('\r');if(s.Length==0||s.StartsWith("#",StringComparison.Ordinal))continue;
    var c=s.Split('\t');if(c.Length!=10||!int.TryParse(c[0],out int id)||id<1||c[1].Length==0)return Array.Empty<Result>();
    while(cursor<text.Length&&char.IsWhiteSpace(text[cursor]))cursor++;
    if(cursor+c[1].Length>text.Length||string.CompareOrdinal(text,cursor,c[1],0,c[1].Length)!=0)return Array.Empty<Result>();
    int end=cursor+c[1].Length;
    if(t<tokens.Count&&tokens[t].Start<end){if(tokens[t].Start!=cursor||tokens[t].Length!=c[1].Length)return Array.Empty<Result>();var r=Compare(tokens[t++],c[2],c[3],c[5],genders);r.Features=c[5];output.Add(r);}
    cursor=end;
   }
   return t==tokens.Count&&string.IsNullOrWhiteSpace(text.Substring(cursor))?output:Array.Empty<Result>();
  }
 }
}
