using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeGrammarRepair70 {
  static readonly Dictionary<string,string> Verbs=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){{"helfen","Dat"},{"danken","Dat"},{"folgen","Dat"},{"vertrauen","Dat"},{"begegnen","Dat"},{"ähneln","Dat"},{"gehorchen","Dat"},{"sehen","Acc"},{"besuchen","Acc"},{"benötigen","Acc"},{"lieben","Acc"},{"kennen","Acc"}};
  static readonly HashSet<string> DativeExtra=new HashSet<string>{"antworten","zustimmen","widersprechen","zuhören","zusehen","beistehen","beitreten","ausweichen","entkommen","entgegnen","entgegenkommen","nachgeben","nachlaufen","nachfolgen","nachtrauern","schmeicheln","drohen","gratulieren","verzeihen","misstrauen","dienen","schaden","nützen","gelingen","misslingen","gefallen","missfallen","fehlen","gleichen","weichen","trotzen","winken"};
  static readonly HashSet<string> AccExtra=new HashSet<string>{"betrachten","beobachten","bewundern","befragen","begrüßen","begleiten","beschreiben","besichtigen","besitzen","behalten","erkennen","erreichen","erwarten","erwähnen","entdecken","finden","holen","kaufen","lesen","öffnen","schließen","suchen","verlieren","vermissen","verstehen","zerstören","prüfen","untersuchen","reparieren","retten","tragen","wählen"};
  static readonly HashSet<string> GenExtra=new HashSet<string>{"gedenken","entbehren"};
  static readonly HashSet<string> DatPrep=new HashSet<string>{"mit","bei","aus","von","zu","seit","gegenüber","außer","nach","samt","mitsamt","entgegen","entsprechend","gemäß"};
  static readonly HashSet<string> AccPrep=new HashSet<string>{"durch","für","ohne","gegen","um","wider"};
  static readonly HashSet<string> GenPrep=new HashSet<string>{"angesichts","anlässlich","infolge","mittels","seitens","zwecks","ungeachtet","unbeschadet"};
  static readonly HashSet<string> Wechsel=new HashSet<string>{"an","auf","hinter","in","neben","über","unter","vor","zwischen"};
  static readonly HashSet<string> Location=new HashSet<string>{"liegen","stehen","sitzen","wohnen","ruhen","verweilen","bleiben"};
  static readonly HashSet<string> Placement=new HashSet<string>{"legen","stellen","setzen","stecken","hängen"};
  static readonly Dictionary<string,string> Tags=new Dictionary<string,string>{{"Nom","nominative"},{"Acc","accusative"},{"Dat","dative"},{"Gen","genitive"},{"Sing","singular"},{"Plur","plural"},{"Masc","masculine"},{"Fem","feminine"},{"Neut","neuter"},{"1","first-person"},{"2","second-person"},{"3","third-person"},{"Pres","present"},{"Past","past"},{"Ind","indicative"},{"Imp","imperative"},{"Sub","subjunctive"},{"Pos","positive"},{"Cmp","comparative"},{"Sup","superlative"}};
  static readonly Dictionary<string,string> Morph=new Dictionary<string,string>{{"Nom","Case=Nom"},{"Acc","Case=Acc"},{"Dat","Case=Dat"},{"Gen","Case=Gen"},{"Sg","Number=Sing"},{"Pl","Number=Plur"},{"Masc","Gender=Masc"},{"Fem","Gender=Fem"},{"Neut","Gender=Neut"},{"1","Person=1"},{"2","Person=2"},{"3","Person=3"},{"Pres","Tense=Pres"},{"Past","Tense=Past"},{"Ind","Mood=Ind"},{"Imp","Mood=Imp"},{"Subj","Mood=Sub"},{"Pos","Degree=Pos"},{"Comp","Degree=Cmp"},{"Sup","Degree=Sup"}};
  sealed class Row {internal string[] C=Array.Empty<string>(); internal int Start; internal int Sentence;}
  static List<Row> Parse(string text,string conllu){var list=new List<Row>();int p=0,s=0;foreach(var line in conllu.Split('\n')){var l=line.TrimEnd('\r');if(l.Length==0){s++;continue;}if(l.StartsWith("#"))continue;var c=l.Split('\t');if(c.Length!=10||!int.TryParse(c[0],out int id)||id<1)return new List<Row>();while(p<text.Length&&char.IsWhiteSpace(text[p]))p++;if(c[1].Length==0||p+c[1].Length>text.Length||string.CompareOrdinal(text,p,c[1],0,c[1].Length)!=0)return new List<Row>();list.Add(new Row{C=c,Start=p,Sentence=s});p+=c[1].Length;}return string.IsNullOrWhiteSpace(text.Substring(p))?list:new List<Row>();}
  static Dictionary<string,string> Features(string s)=>s.Split('|').Select(x=>x.Split('=')).Where(x=>x.Length==2&&!x[1].Contains(",")).GroupBy(x=>x[0]).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.First()[1]);
  static string? Get(Dictionary<string,string> f,string k)=>f.TryGetValue(k,out var v)?v:null;
  static Dictionary<string,string> Infer(Row r,List<Row> all){var f=Features(r.C[5]);var hints=new Dictionary<string,HashSet<string>>();void Add(string k,string? v){if(v==null||!Tags.ContainsKey(v))return;if(!hints.TryGetValue(k,out var set))hints[k]=set=new HashSet<string>();set.Add(v);}
   var local=all.Where(x=>x.Sentence==r.Sentence).ToArray();var head=local.FirstOrDefault(x=>x.C[0]==r.C[6]);var children=local.Where(x=>x.C[6]==r.C[0]).ToArray();
   if(head!=null&&(head.C[3]=="VERB"||head.C[3]=="AUX")&&!children.Any(x=>x.C[7]=="case")){
    if((r.C[7]=="obj"||r.C[7]=="iobj")&&Verbs.TryGetValue(head.C[2],out var v)&&((v=="Dat"&&r.C[7]=="iobj")||(v=="Acc"&&r.C[7]=="obj")))Add("Case",v);
    if(r.C[7]=="iobj"&&DativeExtra.Contains(head.C[2]))Add("Case","Dat");
    if(r.C[7]=="obj"&&AccExtra.Contains(head.C[2]))Add("Case","Acc");
    if(r.C[7]=="obj"&&GenExtra.Contains(head.C[2]))Add("Case","Gen");
    // Model observations are not independent syntactic constraints.
    Add("Case",NativeValency7015.Propose(head.C[2],r.C[7],local.Where(z=>z!=r&&z!=head&&(z.C[6]==head.C[0]||z.C[6]==r.C[0])&&(z.C[3]=="NOUN"||z.C[3]=="VERB"||z.C[3]=="ADJ"||z.C[3]=="ADV")).Select(z=>z.C[2])));
    // Transitivity corroborates an already observed accusative; never infers it alone.
    // Transitivity alone cannot establish case.
    if(r.C[7]=="nsubj")Add("Case","Nom");}
   var preps=children.Where(x=>x.C[7]=="case").ToArray();if(preps.Length==1&&preps[0].C[3]=="ADP"){if(DatPrep.Contains(preps[0].C[2]))Add("Case","Dat");if(AccPrep.Contains(preps[0].C[2]))Add("Case","Acc");if(GenPrep.Contains(preps[0].C[2]))Add("Case","Gen");}
   if(preps.Length==1&&preps[0].C[3]=="ADP")Add("Case",NativePreposition7011.Contracted(preps.Select(z=>z.C[1])));
   if(head!=null&&preps.Length==1&&preps[0].C[3]=="ADP")Add("Case",NativePreposition709.Temporal(preps[0].C[2],r.C[2],head.C[2],r.C[7],Get(f,"Case"),children.Any(z=>z.C[7]=="nummod"&&z.C[3]=="NUM")));
   if(head!=null&&(r.C[7]=="obl"||r.C[7]=="obl:arg")&&children.Count(x=>x.C[7]=="case")==1&&children.Any(x=>x.C[7]=="case"&&Wechsel.Contains(x.C[2]))){// Spatial verb alone cannot distinguish abstract or governed complements.
    Add("Case",NativePreposition7011.Contracted(children.Where(z=>z.C[7]=="case").Select(z=>z.C[1])));
    Add("Case",NativePreposition7011.Governed(head.C[2],preps[0].C[2],r.C[7]));}
   // Agreement is derived separately from independent lexical readings.
   if((r.C[3]=="VERB"||r.C[3]=="AUX")&&Get(f,"VerbForm")=="Fin"){var subjects=children.Where(x=>x.C[7]=="nsubj").ToArray();if(subjects.Length==1&&!local.Any(x=>x.C[6]==subjects[0].C[0]&&x.C[7]=="conj")){if(subjects[0].C[3]=="NOUN"||subjects[0].C[3]=="PROPN")Add("Person","3");}}
   return hints.ToDictionary(x=>x.Key,x=>x.Value.Count==1?x.Value.Single():"!conflict");}
  // Only relations shared by both parses may propagate independently attested features.
  static Dictionary<string,string> Agreement(Row r,Row other,List<Row> a,List<Row> b,Dictionary<int,NativeSentence119.Token> tokens,IReadOnlyDictionary<long,string>? genders){
   var result=new Dictionary<string,string>();
   Row? Head(Row z,List<Row> rows)=>rows.FirstOrDefault(w=>w.Sentence==z.Sentence&&w.C[0]==z.C[6]);
   bool Same(Row x,Row y)=>x.Start==y.Start&&x.C[1]==y.C[1]&&x.C[2]==y.C[2]&&x.C[3]==y.C[3]&&x.C[7]==y.C[7];
   void Add(string k,string v){if(result.TryGetValue(k,out var old)&&old!=v)result[k]="!conflict";else result[k]=v;}
   void Evidence(Row x,Row y,string[] keys){if(!Same(x,y)||!tokens.TryGetValue(x.Start,out var t)||t.Word!=x.C[1])return;
    var readings=NativeGrammar119.Read(t,genders).Where(e=>e.Lemma==x.C[2]&&NativeMorph707.PosMatchesLexical(e.Pos,x.C[3])).ToArray();if(readings.Length==0)return;
    foreach(var k in keys){var values=k=="Case"?new[]{"Nom","Acc","Dat","Gen"}:k=="Number"?new[]{"Sing","Plur"}:new[]{"Masc","Fem","Neut"};
     var sets=readings.Select(e=>values.Where(v=>e.Tags.Contains(Tags[v])||(k=="Gender"&&e.Gender==Tags[v])).ToArray()).ToArray();
     if(sets.All(z=>z.Length==1)&&sets.Select(z=>z[0]).Distinct().Count()==1)Add(k,sets[0][0]);}
   }
   if(!Same(r,other))return result;
   if(r.C[3]=="ADJ"&&r.C[7]=="amod"){var h=Head(r,a);var j=Head(other,b);if(h!=null&&j!=null&&(h.C[3]=="NOUN"||h.C[3]=="PROPN"))Evidence(h,j,new[]{"Case","Number","Gender"});}
   if(r.C[3]=="NOUN"||r.C[3]=="PROPN")foreach(var x in a.Where(z=>z.Sentence==r.Sentence&&z.C[6]==r.C[0]&&z.C[7]=="amod"&&z.C[3]=="ADJ")){var y=b.FirstOrDefault(z=>z.Sentence==other.Sentence&&z.C[6]==other.C[0]&&Same(x,z));if(y!=null)Evidence(x,y,new[]{"Case","Number"});}
   // Article alternatives are intersected with independently attested noun readings, not model tags.
   Row? n=r.C[3]=="ADJ"&&r.C[7]=="amod"?Head(r,a):r.C[3]=="NOUN"||r.C[3]=="PROPN"?r:null;
   Row? m=other.C[3]=="ADJ"&&other.C[7]=="amod"?Head(other,b):other.C[3]=="NOUN"||other.C[3]=="PROPN"?other:null;
   if(n!=null&&m!=null&&Same(n,m)&&tokens.TryGetValue(n.Start,out var nt)&&nt.Word==n.C[1]){
    Row[] Dets(Row z,List<Row> rows)=>rows.Where(w=>w.Sentence==z.Sentence&&w.C[6]==z.C[0]&&w.C[7]=="det"&&w.C[3]=="DET").ToArray();
    var da=Dets(n,a);var db=Dets(m,b);
    if(da.Length==1&&db.Length==1&&Same(da[0],db[0])){
     var nr=NativeGrammar119.Read(nt,genders).Where(e=>e.Lemma==n.C[2]&&NativeMorph707.PosMatchesLexical(e.Pos,n.C[3])).ToArray();
     var ar=NativeArticle7013.Read(da[0].C[1],da[0].C[2]);
     if(ar.Length==0&&da[0].C[2]=="euer")ar=NativeArticle7013.Read(da[0].C[1].Replace("euer","eur"),"euer");
     var viable=ar.Where(d=>nr.Any(e=>d.All(h=>e.Tags.Contains(Tags[h.Value])||(h.Key=="Gender"&&e.Gender==Tags[h.Value])))).ToArray();
     if(viable.Length>0)foreach(var k in new[]{"Case","Number","Gender"}){var vs=viable.Select(d=>Get(d,k)).Distinct().ToArray();if(vs.Length==1&&vs[0]!=null)Add(k,vs[0]!);}
    }
   }
   if((r.C[3]=="VERB"||r.C[3]=="AUX")&&Get(Features(r.C[5]),"VerbForm")=="Fin"&&Get(Features(other.C[5]),"VerbForm")=="Fin"){
    Row[] Subjects(Row z,List<Row> rows)=>rows.Where(w=>w.Sentence==z.Sentence&&w.C[6]==z.C[0]&&w.C[7]=="nsubj").ToArray();var x=Subjects(r,a);var y=Subjects(other,b);
    if(x.Length==1&&y.Length==1&&Same(x[0],y[0])&&(x[0].C[3]=="NOUN"||x[0].C[3]=="PROPN")&&!a.Any(z=>z.Sentence==x[0].Sentence&&z.C[6]==x[0].C[0]&&z.C[7]=="conj")&&!b.Any(z=>z.Sentence==y[0].Sentence&&z.C[6]==y[0].C[0]&&z.C[7]=="conj"))Evidence(x[0],y[0],new[]{"Number"});}
   return result;
  }
  internal static IEnumerable<NativeDynamicPronunciation.Candidate> Analyze(string text,string voice,string first,string second,NativeDwds68 dwds,NativeFormIndex119 index,IReadOnlyDictionary<long,string>? genders,CancellationToken ct,NativeFlexion705? rest=null){var a=Parse(text,first);var b=Parse(text,second);if(a.Count==0||b.Count==0)yield break;var by=b.ToDictionary(x=>x.Start);var tokens=NativeSentence119.AnalyzeBounded(text,index,ct).ToDictionary(z=>z.Start);foreach(var t in tokens.Values){ct.ThrowIfCancellationRequested();var x=a.FirstOrDefault(z=>z.Start==t.Start);if(x==null||!by.TryGetValue(t.Start,out var y)||x.C[1]!=t.Word||y.C[1]!=t.Word||x.C[2]!=y.C[2]||x.C[3]!=y.C[3])continue;var p=Infer(x,a);var q=Infer(y,b);foreach(var h in Agreement(x,y,a,b,tokens,genders)){foreach(var d in new[]{p,q}){if(d.TryGetValue(h.Key,out var old)&&old!=h.Value)d[h.Key]="!conflict";else d[h.Key]=h.Value;}}if(p.Values.Contains("!conflict")||q.Values.Contains("!conflict"))continue;var fx=Features(x.C[5]);var fy=Features(y.C[5]);var agreed=p.Where(z=>q.TryGetValue(z.Key,out var v)&&v==z.Value).ToDictionary(z=>z.Key,z=>z.Value);
   var readings=new List<Dictionary<string,string>>();foreach(var raw in dwds.Analyze(t.Word)){var clean=raw.Replace("<~>","").Replace("<SEP>","");int cut=clean.IndexOf('<');if(cut<1||clean.Substring(0,cut)!=x.C[2])continue;var tags=Regex.Matches(clean.Substring(cut),"<([^<>]+)>").Cast<Match>().Select(m=>m.Groups[1].Value.TrimStart('+')).ToArray();if(!tags.Any(z=>NativeMorph707.PosMatches(z,x.C[3])))continue;readings.Add(Features(string.Join("|",tags.Where(Morph.ContainsKey).Select(z=>Morph[z]))));}if(readings.Count==0)continue;
   if(x.C[3]=="ADJ"&&x.C[7]=="amod"&&y.C[7]=="amod"){
    string? Kind(Row r,List<Row> all){var det=all.Where(z=>z.Sentence==r.Sentence&&z.C[6]==r.C[6]&&z.C[7]=="det").ToArray();if(det.Length==1)return NativeDeclension701.ArticleKind(det[0].C[2]); if(det.Length!=0)return null; var noun=all.FirstOrDefault(z=>z.Sentence==r.Sentence&&z.C[0]==r.C[6]); if(noun==null||noun.C[3]!="NOUN"||all.Any(z=>z.Sentence==r.Sentence&&z.C[6]==noun.C[0]&&(z.C[3]=="DET"||z.C[3]=="NUM"||z.C[3]=="PRON")))return null; return "strong";}
    var kind=Kind(x,a);if(kind!=null&&kind==Kind(y,b))readings=readings.Where(r=>NativeDeclension701.Adjective(t.Word,x.C[2],kind,Get(r,"Case"),Get(r,"Number"),Get(r,"Gender"))!=false || NativeGrammar119.Read(t,genders).Any(e=>e.Pos=="adj"&&e.Lemma==x.C[2]&&NativeFlexion704.Supports(e,r.Values.Where(Tags.ContainsKey).Select(v=>Tags[v])))).ToList();
   }
   // Noun inflection is checked against exact lexical evidence below, not a fixed list of weak nouns.
   if(readings.Count==0)continue;
   var lexical=NativeGrammar119.Read(t,genders).Where(e=>e.Lemma==x.C[2]&&NativeMorph707.PosMatchesLexical(e.Pos,x.C[3])).ToArray();
   var decision=NativeJoint7010.Decide(readings,fx,fy,p,q,lexical,Tags);if(decision==null)continue;agreed=decision;
   if(fx.Any(z=>fy.TryGetValue(z.Key,out var other)&&other!=z.Value&&!agreed.ContainsKey(z.Key)))continue;
   var changed=agreed.Where(z=>Get(fx,z.Key)!=z.Value||Get(fy,z.Key)!=z.Value).ToArray();if(changed.Length==0)continue;var merged=fx.Where(z=>Get(fy,z.Key)==z.Value).ToDictionary(z=>z.Key,z=>z.Value);foreach(var z in agreed)merged[z.Key]=z.Value;
   var matches=lexical.Where(r=>agreed.All(z=>r.Tags.Contains(Tags[z.Value])||(z.Key=="Gender"&&r.Gender==Tags[z.Value]))).ToArray();if(matches.Length!=1||string.IsNullOrWhiteSpace(matches[0].Ipa))continue;var m=matches[0];
   bool historical=NativeFlexion704.Supports(m,agreed.Values.Select(v=>Tags[v]));
   bool lexicalRest=rest!=null&&rest.Supports(t.Word,m);
   yield return new NativeDynamicPronunciation.Candidate(t.Start,t.Length,t.Word,m.Ipa,historical?"119-flexion704-hypothesis":lexicalRest?"119-flexion705-lexical-hypothesis":"119-grammar70-hypothesis",$"{m.Entry}:{m.LemmaId}",voice,1,false);
  }}
 }
}
