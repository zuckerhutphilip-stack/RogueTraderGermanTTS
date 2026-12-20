using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Text.RegularExpressions;
namespace RogueTraderGermanTTS {
 internal static class NativeMorphConsensus691 {
  static readonly Dictionary<string,string> Tags=new Dictionary<string,string>{{"Nom","Case=Nom"},{"Acc","Case=Acc"},{"Dat","Case=Dat"},{"Gen","Case=Gen"},{"Sg","Number=Sing"},{"Pl","Number=Plur"},{"Masc","Gender=Masc"},{"Fem","Gender=Fem"},{"Neut","Gender=Neut"},{"1","Person=1"},{"2","Person=2"},{"3","Person=3"},{"Past","Tense=Past"},{"Pres","Tense=Pres"},{"Ind","Mood=Ind"},{"Imp","Mood=Imp"},{"Subj","Mood=Sub"},{"Pos","Degree=Pos"},{"Comp","Degree=Cmp"},{"Sup","Degree=Sup"}};
  static readonly Dictionary<string,string> Pos=new Dictionary<string,string>{{"NN","NOUN"},{"NE","PROPN"},{"ADJ","ADJ"},{"V","VERB"}};
  static Dictionary<int,string[]> Align(string text,string conllu){var result=new Dictionary<int,string[]>();int p=0;foreach(var line in conllu.Split('\n')){var s=line.TrimEnd('\r');if(s.Length==0||s.StartsWith("#"))continue;var r=s.Split('\t');if(r.Length!=10||!int.TryParse(r[0],out int id)||id<1||r[1].Length==0)return new Dictionary<int,string[]>();while(p<text.Length&&char.IsWhiteSpace(text[p]))p++;if(p+r[1].Length>text.Length||string.CompareOrdinal(text,p,r[1],0,r[1].Length)!=0)return new Dictionary<int,string[]>();result.Add(p,r);p+=r[1].Length;}return string.IsNullOrWhiteSpace(text.Substring(p))?result:new Dictionary<int,string[]>();}
  static Dictionary<string,string> Feats(string s)=>s.Split('|').Select(x=>x.Split('=')).Where(x=>x.Length==2).GroupBy(x=>x[0]).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.First()[1]);
  internal static IEnumerable<NativeDynamicPronunciation.Candidate> Analyze(string text,string voice,string hdt,string gsd,NativeDwds68 dwds,NativeFormIndex119 index,IReadOnlyDictionary<long,string>? genders,CancellationToken ct){
   if(text.Length>2048)yield break;var a=Align(text,hdt);var b=Align(text,gsd);if(a.Count==0||b.Count==0)yield break;
   foreach(var t in NativeSentence119.AnalyzeBounded(text,index,ct)){ct.ThrowIfCancellationRequested();if(!a.TryGetValue(t.Start,out var x)||!b.TryGetValue(t.Start,out var y)||x[1]!=t.Word||y[1]!=t.Word||x[2]!=y[2]||x[3]!=y[3])continue;
    var readings=new List<Dictionary<string,string>>();foreach(var raw in dwds.Analyze(t.Word)){var clean=raw.Replace("<~>","").Replace("<SEP>","");int cut=clean.IndexOf('<');if(cut<1||clean.Substring(0,cut)!=x[2])continue;var tags=Regex.Matches(clean.Substring(cut),"<([^<>]+)>").Cast<Match>().Select(m=>m.Groups[1].Value.TrimStart('+')).ToArray();if(!tags.Any(z=>NativeMorph707.PosMatches(z,x[3])))continue;readings.Add(Feats(string.Join("|",tags.Where(Tags.ContainsKey).Select(z=>Tags[z]))));}
    if(readings.Count==0)continue;var fx=Feats(x[5]);var fy=Feats(y[5]);var corrected=new Dictionary<string,string>();bool conflict=false;foreach(var k in Tags.Values.Select(z=>z.Split('=')[0]).Distinct()){fx.TryGetValue(k,out var u);fy.TryGetValue(k,out var v);var vals=readings.Select(r=>r.TryGetValue(k,out var q)?q:null).Distinct().ToArray();if(vals.Length==1&&vals[0]!=null&&(u==vals[0]||v==vals[0]))corrected[k]=vals[0]!;else if(u!=null&&v!=null&&u==v&&vals.Contains(u))corrected[k]=u;else if(u!=null&&v!=null&&u!=v)conflict=true;}
    if(conflict||!readings.Any(r=>corrected.All(z=>r.TryGetValue(z.Key,out var value)&&value==z.Value))||corrected.Count==0||!corrected.Any(p=>!fx.TryGetValue(p.Key,out var q)||q!=p.Value||!fy.TryGetValue(p.Key,out var r)||r!=p.Value))continue;
    var match=NativeModelEvidence119.Compare(t,x[2],x[3],string.Join("|",corrected.Select(p=>p.Key+"="+p.Value)),genders).Compatible; if(match.Count!=1||!NativeMorph707.Confirms(match[0],corrected)||string.IsNullOrWhiteSpace(match[0].Ipa))continue;var m=match[0];yield return new NativeDynamicPronunciation.Candidate(t.Start,t.Length,t.Word,m.Ipa,"119-morph-consensus691-hypothesis",$"{m.Entry}:{m.LemmaId}",voice,1,false);
   }
  }
 }
}
