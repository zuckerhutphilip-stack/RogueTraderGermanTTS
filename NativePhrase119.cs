using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static partial class NativePhrase119 {
  sealed class Rule {
   internal readonly string Word,Lemma,Case,Number,Ipa; internal readonly int Changed; internal readonly long Entry,LemmaId;
   internal Rule(string w,string l,int i,string c,string n,string ipa,long e,long j){Word=w;Lemma=l;Changed=i;Case=c;Number=n;Ipa=ipa;Entry=e;LemmaId=j;}
  }
  static readonly Lazy<Dictionary<string,Rule[]>> Index=new Lazy<Dictionary<string,Rule[]>>(()=>Load().Concat(LoadExtended()).GroupBy(r=>r.Word.Split(' ')[0],StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToArray(),StringComparer.Ordinal));
  sealed class VerbRule { internal readonly string Word,Lemma,Mode,Ipa; internal readonly long Entry,LemmaId; internal VerbRule(string w,string l,string m,string ipa,long e,long j){Word=w;Lemma=l;Mode=m;Ipa=ipa;Entry=e;LemmaId=j;} }
  static readonly Lazy<Dictionary<string,VerbRule[]>> VerbIndex=new Lazy<Dictionary<string,VerbRule[]>>(()=>LoadVerbRules().GroupBy(r=>r.Word.Split(' ')[0],StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToArray(),StringComparer.Ordinal));
  sealed class SpanRule60 { internal readonly string Word,Ipa,Anchor,Lemma,Pos,Features; internal readonly long Entry,LemmaId; internal SpanRule60(string w,string ipa,string a,string l,string p,string f,long e,long j){Word=w;Ipa=ipa;Anchor=a;Lemma=l;Pos=p;Features=f;Entry=e;LemmaId=j;} }
  static readonly Lazy<SpanRule60[]> SpanRules60=new Lazy<SpanRule60[]>(()=>LoadSpan60().ToArray());
  sealed class Evidence61 {
   internal readonly string Word,Lemma,Status,Id; internal readonly string[] Variants; internal readonly string[][] Anchors;
   internal Evidence61(string w,string l,string[] v,string[][] a,string s,string id){Word=w;Lemma=l;Variants=v;Anchors=a;Status=s;Id=id;}
  }
  static readonly Lazy<Dictionary<char,Evidence61[]>> Index61=new Lazy<Dictionary<char,Evidence61[]>>(()=>Load61().Where(r=>r.Word.Length>0).GroupBy(r=>r.Word[0]).ToDictionary(g=>g.Key,g=>g.ToArray()));
  static readonly Lazy<Dictionary<char,Evidence61[]>> Index62=new Lazy<Dictionary<char,Evidence61[]>>(()=>Load62().Where(r=>r.Word.Length>0).GroupBy(r=>r.Word[0]).ToDictionary(g=>g.Key,g=>g.ToArray()));
  sealed class Part {internal string[] Fields=Array.Empty<string>();internal int Start,Sentence;}
  internal static IEnumerable<NativeDynamicPronunciation.Candidate> Analyze(string text,string conllu,string model,HashSet<int> blocked,CancellationToken token){
   var parts=new List<Part>();int cursor=0,sentence=0;
   foreach(var line in conllu.Split('\n')){token.ThrowIfCancellationRequested();var s=line.TrimEnd('\r');if(s.Length==0){sentence++;continue;}if(s.StartsWith("#"))continue;var f=s.Split('\t');if(f.Length!=10||f[1].Length==0)yield break;while(cursor<text.Length&&char.IsWhiteSpace(text[cursor]))cursor++;if(cursor+f[1].Length>text.Length||string.CompareOrdinal(text,cursor,f[1],0,f[1].Length)!=0)yield break;parts.Add(new Part{Fields=f,Start=cursor,Sentence=sentence});cursor+=f[1].Length;}
   if(!string.IsNullOrWhiteSpace(text.Substring(cursor)))yield break;
   var index=Index.Value;
   for(int i=0;i<parts.Count;i++){token.ThrowIfCancellationRequested();index.TryGetValue(parts[i].Fields[1],out var rules);
    var matches=new List<NativeDynamicPronunciation.Candidate>();
    foreach(var r in rules??Array.Empty<Rule>()){token.ThrowIfCancellationRequested();var w=r.Word.Split(' ');var l=r.Lemma.Split(' ');if(i+w.Length>parts.Count)continue;int start=parts[i].Start,end=parts[i+w.Length-1].Start+w[w.Length-1].Length;if(end>text.Length||end-start!=r.Word.Length||string.CompareOrdinal(text,start,r.Word,0,r.Word.Length)!=0)continue;
     bool ok=true;for(int j=0;j<w.Length;j++){var p=parts[i+j];if(p.Sentence!=parts[i].Sentence||p.Fields[1]!=w[j]||p.Fields[2]!=l[j]||blocked.Contains(p.Start)){ok=false;break;}}
     if(!ok)continue;
     string ca=r.Case=="nominative"?"Nom":r.Case=="accusative"?"Acc":r.Case=="dative"?"Dat":"Gen";string nu=r.Number=="singular"?"Sing":"Plur";
     var span=parts.Skip(i).Take(w.Length).ToArray();
     var ids=new HashSet<string>(span.Select(p=>p.Fields[0]),StringComparer.Ordinal);
     var heads=span.Where(p=>!ids.Contains(p.Fields[6])).ToArray();if(ids.Count!=w.Length||heads.Length!=1)continue;
     // Verify connectivity even if malformed input contains a disconnected cycle.
     var reached=new HashSet<string>(StringComparer.Ordinal){heads[0].Fields[0]};
     for(int pass=0;pass<w.Length;pass++)foreach(var p in span)if(reached.Contains(p.Fields[6]))reached.Add(p.Fields[0]);
     if(reached.Count!=w.Length)continue;
     bool FeaturesMatch(string[] f){var fs=f[5].Split('|');return fs.Count(x=>x.StartsWith("Case="))==1&&fs.Count(x=>x.StartsWith("Number="))==1&&fs.Contains("Case="+ca)&&fs.Contains("Number="+nu);}
     if(r.Changed>=0){var changed=span[r.Changed].Fields;if((changed[3]!="NOUN"&&changed[3]!="PROPN")||!FeaturesMatch(changed))continue;}
     else {
      var head=heads[0].Fields;if((head[3]!="NOUN"&&head[3]!="PROPN")||!FeaturesMatch(head))continue;
      for(int j=0;j<w.Length;j++){if(w[j]==l[j])continue;var f=span[j].Fields;
       if(!new[]{"NOUN","PROPN","ADJ","DET","PRON","NUM"}.Contains(f[3])||!FeaturesMatch(f)){ok=false;break;}}
      if(!ok)continue;
     }
     matches.Add(new NativeDynamicPronunciation.Candidate(start,r.Word.Length,r.Word,r.Ipa,"119-phrase-hypothesis",$"{r.Entry}:{r.LemmaId}",model,1,false));
    }
    if(VerbIndex.Value.TryGetValue(parts[i].Fields[1],out var verbs))foreach(var r in verbs){
     token.ThrowIfCancellationRequested();var w=r.Word.Split(' ');if(i+w.Length>parts.Count)continue;
     var span=parts.Skip(i).Take(w.Length).ToArray();int start=span[0].Start,end=span[w.Length-1].Start+w[w.Length-1].Length;
     if(end-start!=r.Word.Length||end>text.Length||string.CompareOrdinal(text,start,r.Word,0,r.Word.Length)!=0)continue;
     if(span.Any(p=>p.Sentence!=span[0].Sentence||blocked.Contains(p.Start)))continue;
     if(!span.Select(p=>p.Fields[2]).OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(r.Lemma.Split(' ').OrderBy(x=>x,StringComparer.Ordinal)))continue;
     var ids=new HashSet<string>(span.Select(p=>p.Fields[0]),StringComparer.Ordinal);var heads=span.Where(p=>!ids.Contains(p.Fields[6])).ToArray();
     if(ids.Count!=w.Length||heads.Length!=1||heads[0].Fields[3]!="VERB")continue;
     var reached=new HashSet<string>(StringComparer.Ordinal){heads[0].Fields[0]};for(int pass=0;pass<w.Length;pass++)foreach(var p in span)if(reached.Contains(p.Fields[6]))reached.Add(p.Fields[0]);if(reached.Count!=w.Length)continue;
     var fs=heads[0].Fields[5].Split('|');string form=r.Mode.StartsWith("Part",StringComparison.Ordinal)?"Part":"Fin";string tense=r.Mode=="PartPres"?"Pres":r.Mode=="PartPast"?"Past":r.Mode;
     if(fs.Count(x=>x.StartsWith("VerbForm="))!=1||fs.Count(x=>x.StartsWith("Tense="))!=1||!fs.Contains("VerbForm="+form)||!fs.Contains("Tense="+tense))continue;
     matches.Add(new NativeDynamicPronunciation.Candidate(start,r.Word.Length,r.Word,r.Ipa,"119-phrase-verb-hypothesis",$"{r.Entry}:{r.LemmaId}",model,1,false));
    }
    foreach(var r in SpanRules60.Value){
     token.ThrowIfCancellationRequested();int start=parts[i].Start,end=start+r.Word.Length;
     if(end>text.Length||string.CompareOrdinal(text,start,r.Word,0,r.Word.Length)!=0)continue;
     var span=parts.Skip(i).TakeWhile(p=>p.Start<end).ToArray();if(span.Length<2||span[span.Length-1].Start+span[span.Length-1].Fields[1].Length!=end||span.Any(p=>p.Sentence!=parts[i].Sentence||blocked.Contains(p.Start)))continue;
     var ids=new HashSet<string>(span.Select(p=>p.Fields[0]),StringComparer.Ordinal);var heads=span.Where(p=>!ids.Contains(p.Fields[6])).ToArray();if(ids.Count!=span.Length||heads.Length!=1)continue;
     var reached=new HashSet<string>(StringComparer.Ordinal){heads[0].Fields[0]};for(int pass=0;pass<span.Length;pass++)foreach(var p in span)if(reached.Contains(p.Fields[6]))reached.Add(p.Fields[0]);if(reached.Count!=span.Length)continue;
     var anchors=span.Where(p=>p.Fields[1]==r.Anchor&&p.Fields[2]==r.Lemma&&p.Fields[3]==r.Pos).ToArray();if(anchors.Length!=1)continue;
     var fs=anchors[0].Fields[5].Split('|');if(!r.Features.Split('|').All(f=>fs.Contains(f)&&fs.Count(v=>v.StartsWith(f.Split('=')[0]+"=",StringComparison.Ordinal))==1))continue;
     matches.Add(new NativeDynamicPronunciation.Candidate(start,r.Word.Length,r.Word,r.Ipa,"119-phrase-span60-hypothesis",$"{r.Entry}:{r.LemmaId}",model,1,false));
    }
    int start61=parts[i].Start;
    if(start61<text.Length&&Index61.Value.TryGetValue(text[start61],out var evidence61))foreach(var r in evidence61){
     token.ThrowIfCancellationRequested();int end=start61+r.Word.Length;
     if(end>text.Length||string.CompareOrdinal(text,start61,r.Word,0,r.Word.Length)!=0)continue;
     var span=parts.Skip(i).TakeWhile(p=>p.Start<end).ToArray();
     if(span.Length<2||span[span.Length-1].Start+span[span.Length-1].Fields[1].Length!=end||span.Any(p=>p.Sentence!=parts[i].Sentence||blocked.Contains(p.Start)))continue;
     // Preserve ambiguity: never select an IPA from a variant set, and suppress competing phrase hypotheses for this exact span.
     if(r.Variants.Length!=1){matches.RemoveAll(c=>c.Start==start61&&c.Length==r.Word.Length);continue;}
     if(r.Status!="conditional_unique")continue;
     var ids=new HashSet<string>(span.Select(p=>p.Fields[0]),StringComparer.Ordinal);var heads=span.Where(p=>!ids.Contains(p.Fields[6])).ToArray();if(ids.Count!=span.Length||heads.Length!=1)continue;
     var reached=new HashSet<string>(StringComparer.Ordinal){heads[0].Fields[0]};for(int pass=0;pass<span.Length;pass++)foreach(var p in span)if(reached.Contains(p.Fields[6]))reached.Add(p.Fields[0]);if(reached.Count!=span.Length)continue;
     bool supported=false,conflict=false;
     foreach(var a in r.Anchors){var found=span.Where(p=>p.Fields[1]==a[0]&&p.Fields[2]==a[1]&&a[2].Split('|').Contains(p.Fields[3])).ToArray();if(found.Length!=1)continue;var fs=found[0].Fields[5].Split('|');var req=a[3].Split('|');if(req.Any(f=>fs.Any(v=>v.StartsWith(f.Split('=')[0]+"=",StringComparison.Ordinal)&&v!=f)))conflict=true;if(req.All(f=>fs.Contains(f)))supported=true;}
     if(supported&&!conflict)matches.Add(new NativeDynamicPronunciation.Candidate(start61,r.Word.Length,r.Word,r.Variants[0],"119-phrase-evidence61-hypothesis",r.Id,model,1,false));
    }
    // V62: source-backed exact spans are advisory, not approved pronunciation.
    if(start61<text.Length&&Index62.Value.TryGetValue(text[start61],out var evidence62))foreach(var r in evidence62){
     token.ThrowIfCancellationRequested();int end=start61+r.Word.Length;
     if(end>text.Length||string.CompareOrdinal(text,start61,r.Word,0,r.Word.Length)!=0)continue;
     var span=parts.Skip(i).TakeWhile(p=>p.Start<end).ToArray();
     if(span.Length<2||span[span.Length-1].Start+span[span.Length-1].Fields[1].Length!=end||span.Any(p=>p.Sentence!=parts[i].Sentence||blocked.Contains(p.Start)))continue;
     if(r.Variants.Length!=1){matches.RemoveAll(c=>c.Start==start61&&c.Length==r.Word.Length);continue;}
     if(r.Status!="conditional_source_anchor" && r.Status!="conditional_exact_source_only")continue;
     var ids=new HashSet<string>(span.Select(p=>p.Fields[0]),StringComparer.Ordinal);var heads=span.Where(p=>!ids.Contains(p.Fields[6])).ToArray();if(ids.Count!=span.Length||heads.Length!=1)continue;
     var reached=new HashSet<string>(StringComparer.Ordinal){heads[0].Fields[0]};for(int pass=0;pass<span.Length;pass++)foreach(var p in span)if(reached.Contains(p.Fields[6]))reached.Add(p.Fields[0]);if(reached.Count!=span.Length)continue;
     bool supported=false,conflict=false;
     foreach(var a in r.Anchors){var found=span.Where(p=>p.Fields[1]==a[0]&&p.Fields[2]==a[1]&&p.Fields[3]==a[2]).ToArray();if(found.Length!=1)continue;var fs=found[0].Fields[5].Split('|');var req=a[3].Split('|');if(req.Any(f=>fs.Any(v=>v.StartsWith(f.Split('=')[0]+"=",StringComparison.Ordinal)&&v!=f)))conflict=true;if(req.All(f=>fs.Contains(f)))supported=true;}
     if(r.Status=="conditional_exact_source_only")supported=NativePhraseRest65.Supports(r.Id,span.Select(p=>p.Fields).ToArray());
     if(supported&&!conflict)matches.Add(new NativeDynamicPronunciation.Candidate(start61,r.Word.Length,r.Word,r.Variants[0],"119-phrase-evidence62-hypothesis",r.Id,model,1,false));
    }
    if(start61<text.Length&&Index62.Value.TryGetValue(text[start61],out var ambiguous62))foreach(var r in ambiguous62)if(r.Variants.Length!=1&&start61+r.Word.Length<=text.Length&&string.CompareOrdinal(text,start61,r.Word,0,r.Word.Length)==0)matches.RemoveAll(c=>c.Start==start61&&c.Length==r.Word.Length);
    // A later matching rule must not reintroduce a suppressed ambiguous span.
    if(start61<text.Length&&Index61.Value.TryGetValue(text[start61],out var ambiguous61))foreach(var r in ambiguous61)if(r.Variants.Length!=1&&start61+r.Word.Length<=text.Length&&string.CompareOrdinal(text,start61,r.Word,0,r.Word.Length)==0)matches.RemoveAll(c=>c.Start==start61&&c.Length==r.Word.Length);
    foreach(var r in NativeRest66.Rules.Where(x=>x.Word.Contains(" "))){
     int end=start61+r.Word.Length;if(end>text.Length||string.CompareOrdinal(text,start61,r.Word,0,r.Word.Length)!=0)continue;
     var span=parts.Skip(i).TakeWhile(p=>p.Start<end).ToArray();if(span.Length<2||span.Last().Start+span.Last().Fields[1].Length!=end||span.Any(p=>p.Sentence!=parts[i].Sentence||blocked.Contains(p.Start)))continue;
     var ids=new HashSet<string>(span.Select(p=>p.Fields[0]));var heads=span.Where(p=>!ids.Contains(p.Fields[6])).ToArray();if(ids.Count!=span.Length||heads.Length!=1)continue;
     var reached=new HashSet<string>{heads[0].Fields[0]};for(int pass=0;pass<span.Length;pass++)foreach(var p in span)if(reached.Contains(p.Fields[6]))reached.Add(p.Fields[0]);if(reached.Count!=span.Length)continue;
     var h=span.Last().Fields;if(h[1]!=r.Head||h[2]!=r.HeadLemma||!(h[3]=="NOUN"||h[3]=="PROPN")||!NativeRest66.Features(h[5],r.Cases,r.Number))continue;
     if(r.Ipas.Length!=1){matches.RemoveAll(c=>c.Start==start61&&c.Length==r.Word.Length);continue;}
     if(span.Any(p=>p.Fields[3]=="ADJ"&&p.Fields[5].Split('|').Any(f=>f.StartsWith("Number=")&&f!="Number="+r.Number)))continue;
     matches.Add(new NativeDynamicPronunciation.Candidate(start61,r.Word.Length,r.Word,r.Ipas[0],"119-rest66-hypothesis",$"{r.Entry}:{r.LemmaId}",model,1,false));
    }
    foreach(var g in matches.GroupBy(c=>(c.Start,c.Length)))if(g.Select(c=>(c.EvidenceId,c.Ipa)).Distinct().Count()==1)yield return g.First();
   }
  }
 }
}
