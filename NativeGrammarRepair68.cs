using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeGrammarRepair68 {
  // Advisory pass: only propose a changed reading when lexical evidence explicitly supports it.
  static readonly Dictionary<string,string> CaseByPrep=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"mit","Dat"},{"bei","Dat"},{"aus","Dat"},{"von","Dat"},{"zu","Dat"},{"seit","Dat"},{"gegenüber","Dat"},{"durch","Acc"},{"für","Acc"},{"ohne","Acc"},{"gegen","Acc"},{"um","Acc"}};
  static readonly Dictionary<string,string> Tags=new Dictionary<string,string>{{"Nom","nominative"},{"Acc","accusative"},{"Dat","dative"},{"Gen","genitive"},{"Sing","singular"},{"Plur","plural"},{"Masc","masculine"},{"Fem","feminine"},{"Neut","neuter"},{"1","first-person"},{"2","second-person"},{"3","third-person"}};
  static Dictionary<string,string> Features(string s){var d=new Dictionary<string,string>();foreach(var f in s.Split('|')){var p=f.Split('=');if(p.Length==2&&!d.ContainsKey(p[0]))d.Add(p[0],p[1]);}return d;}
  internal static IEnumerable<NativeDynamicPronunciation.Candidate> Analyze(string text,string model,string conllu,NativeFormIndex119 index,IReadOnlyDictionary<long,string>? genders,CancellationToken token){
   if(NativeDependency119.Read(text,conllu).Count==0)yield break;
   var lex=NativeSentence119.AnalyzeBounded(text,index,token).ToDictionary(t=>t.Start);int cursor=0;
   var sentences=conllu.Replace("\r","").Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries);
   foreach(var sentence in sentences){var rows=sentence.Split('\n').Where(l=>l.Length>0&&!l.StartsWith("#")).Select(l=>l.Split('\t')).ToArray();if(rows.Length==0)continue;var starts=new int[rows.Length];for(int i=0;i<rows.Length;i++){while(cursor<text.Length&&char.IsWhiteSpace(text[cursor]))cursor++;starts[i]=cursor;cursor+=rows[i][1].Length;}
    for(int i=0;i<rows.Length;i++){token.ThrowIfCancellationRequested();var r=rows[i];if(!lex.TryGetValue(starts[i],out var t)||t.Word!=r[1])continue;var f=Features(r[5]);var proposed=new Dictionary<string,HashSet<string>>();
     void Add(string k,string v){if(v.Contains(",")||!Tags.ContainsKey(v))return;if(!proposed.TryGetValue(k,out var set))proposed[k]=set=new HashSet<string>();set.Add(v);}
     if(r[3]=="NOUN"||r[3]=="PROPN"||r[3]=="PRON")foreach(var c in rows.Where(c=>c[6]==r[0]&&c[7]=="case"&&c[3]=="ADP")){if(CaseByPrep.TryGetValue(c[1],out var v))Add("Case",v);}
     if(r[3]=="ADJ"||r[3]=="DET"){int h=int.Parse(r[6])-1;if(h>=0&&h<rows.Length&&(r[7]=="amod"||r[7]=="det")&&(rows[h][3]=="NOUN"||rows[h][3]=="PROPN")){foreach(var k in new[]{"Case","Number","Gender"})if(Features(rows[h][5]).TryGetValue(k,out var v))Add(k,v);}}
     if((r[3]=="VERB"||r[3]=="AUX")&&f.TryGetValue("VerbForm",out var vf)&&vf=="Fin"){var subjects=rows.Where(c=>c[6]==r[0]&&c[7]=="nsubj"&&!rows.Any(q=>q[6]==c[0]&&q[7]=="conj")).ToArray();if(subjects.Length==1){var sf=Features(subjects[0][5]);foreach(var k in new[]{"Number","Person"})if(sf.TryGetValue(k,out var v))Add(k,v);}}
     if(proposed.Count==0||proposed.Any(p=>p.Value.Count!=1))continue;var changed=proposed.Where(p=>!f.TryGetValue(p.Key,out var old)||old!=p.Value.Single()).ToArray();if(changed.Length==0)continue;
     foreach(var p in changed)f[p.Key]=p.Value.Single();string feats=string.Join("|",f.Select(p=>p.Key+"="+p.Value));var result=NativeModelEvidence119.Compare(t,r[2],r[3],feats,genders);
     var matches=result.Compatible.Where(x=>changed.All(p=>x.Tags.Contains(Tags[p.Value.Single()])||(p.Key=="Gender"&&x.Gender==Tags[p.Value.Single()]))).ToArray();if(matches.Length!=1||string.IsNullOrWhiteSpace(matches[0].Ipa))continue;var m=matches[0];yield return new NativeDynamicPronunciation.Candidate(t.Start,t.Length,t.Word,m.Ipa,"119-grammar-repair68-hypothesis",$"{m.Entry}:{m.LemmaId}",model,1,false);
    }
   }
  }
 }
}
