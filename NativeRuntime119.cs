using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 // One bounded LRU for history and context-independent analysis.
 internal sealed class NativeHistory119 {
  const long Budget=32L*1024*1024; const int MaxTexts=100;
  const long ScopeReserve=4096;
  sealed class Entry {
   internal readonly string Text; internal readonly LinkedListNode<string> Node;
   internal readonly Dictionary<(string Model,int Level),IReadOnlyList<NativeDynamicPronunciation.Candidate>> Analyses
       = new Dictionary<(string,int),IReadOnlyList<NativeDynamicPronunciation.Candidate>>();
   internal long Cost,Spoken;
   internal Entry(string text,LinkedListNode<string> node){Text=text;Node=node;Cost=1024+2L*text.Length;}
  }
  readonly Dictionary<string,Entry> entries=new Dictionary<string,Entry>(StringComparer.Ordinal);
  readonly LinkedList<string> lru=new LinkedList<string>();
  string scope="";long bytes,sequence;
  internal int Count=>entries.Values.Count(e=>e.Spoken>0);
  internal int TotalEntries=>entries.Count;
  internal long EstimatedBytes=>bytes+(scope.Length>0?ScopeReserve:0);
  internal void BeginScope(string key){
   if(key.Length>1024)key="";
   if(key==scope)return;
   entries.Clear();lru.Clear();bytes=0;sequence=0;scope=key;
  }
  void Touch(Entry e){lru.Remove(e.Node);lru.AddLast(e.Node);}
  bool MakeRoom(long extra,string? keep,bool adding){
   long cap=Budget-ScopeReserve;
   if(extra<0||extra>cap)return false;
   while(bytes+extra>cap||(adding&&entries.Count>=MaxTexts)){
    var node=lru.First;
    if(node!=null&&node.Value==keep)node=node.Next;
    if(node==null)return false;
    var e=entries[node.Value];bytes-=e.Cost;entries.Remove(e.Text);lru.Remove(node);
   }
   return true;
  }
  Entry? GetOrCreate(string text){
   if(scope.Length==0||text.Length==0||text.Length>10000)return null;
   if(entries.TryGetValue(text,out var existing)){Touch(existing);return existing;}
   long cost=1024+2L*text.Length;
   if(!MakeRoom(cost,null,true))return null;
   var e=new Entry(text,lru.AddLast(text));entries.Add(text,e);bytes+=e.Cost;return e;
  }
  internal bool TryReuse(string key,string text,string model,int level,out IReadOnlyList<NativeDynamicPronunciation.Candidate> result){
   BeginScope(key);
   if(scope.Length!=0&&entries.TryGetValue(text,out var e)&&e.Analyses.TryGetValue((model,level),out var cached)){Touch(e);result=cached;return true;}
   result=Array.Empty<NativeDynamicPronunciation.Candidate>();return false;
  }
  internal void Remember(string key,string text,string model,int level,IReadOnlyList<NativeDynamicPronunciation.Candidate> candidates){
   BeginScope(key);
   if(scope.Length==0||text.Length>2048||model.Length>256||level<1||level>3||candidates.Count>2048)return;
   if(entries.TryGetValue(text,out var old)&&old.Analyses.ContainsKey((model,level)))return;
   long cost=1024+2L*model.Length;
   foreach(var c in candidates){
    cost+=512+2L*(c.Word.Length+(long)c.Ipa.Length+c.RuleId.Length+c.EvidenceId.Length+c.Model.Length);
    if(cost>Budget-ScopeReserve)return;
   }
   long baseCost=entries.TryGetValue(text,out var current)?current.Cost:1024+2L*text.Length;
   if(baseCost+cost>Budget-ScopeReserve)return;
   var e=GetOrCreate(text);if(e==null||!MakeRoom(cost,text,false))return;
   e.Analyses.Add((model,level),Array.AsReadOnly(candidates.ToArray()));e.Cost+=cost;bytes+=cost;Touch(e);
  }
  internal void Add(string key,string text){BeginScope(key);var e=GetOrCreate(text);if(e!=null)e.Spoken=++sequence;}
  static HashSet<string> Terms(string text){return new HashSet<string>(System.Text.RegularExpressions.Regex.Matches(text,@"[\p{L}\p{M}]+").Cast<System.Text.RegularExpressions.Match>().Select(m=>m.Value).Where(w=>w.Length>=4),StringComparer.OrdinalIgnoreCase);}
  internal string[] Relevant(string text){var words=Terms(text);return entries.Values.Where(e=>e.Spoken>0&&!string.Equals(e.Text,text,StringComparison.Ordinal)).Select(e=>new {Entry=e,Score=Terms(e.Text).Count(words.Contains)}).Where(x=>x.Score>0).OrderByDescending(x=>x.Score).ThenByDescending(x=>x.Entry.Spoken).Take(10).Select(x=>x.Entry.Text).ToArray();}
  internal NativeDynamicPronunciation.Candidate[] RelevantEvidence(string key,string text,string model,int level){
   BeginScope(key);if(scope.Length==0)return Array.Empty<NativeDynamicPronunciation.Candidate>();
   return Relevant(text).SelectMany(t=>entries[t].Analyses.TryGetValue((model,level),out var rows)?rows:Array.Empty<NativeDynamicPronunciation.Candidate>()).Where(c=>c.Approved&&c.RuleId=="119-attested-form").ToArray();
  }
 }
 internal static class NativeRuntime119 {
 internal static NativeDynamicPronunciation.Candidate? Select(NativeSentence119.Token word,IEnumerable<NativeGrammar119.Reading> readings,string model){var rows=readings.ToArray();if(rows.Length==0||rows.Any(r=>r.Tags.Length==0||string.IsNullOrWhiteSpace(r.Ipa)))return null;var ids=rows.Select(r=>(r.Entry,r.LemmaId,r.Pos,r.Ipa)).Distinct().ToArray();if(ids.Length!=1)return null;var id=ids[0];return new NativeDynamicPronunciation.Candidate(word.Start,word.Length,word.Word,id.Ipa,"119-attested-form",$"{id.Entry}:{id.LemmaId}:{id.Pos}",model,2,true);}
 internal static IReadOnlyList<NativeGrammar119.Reading> Filter(IEnumerable<NativeGrammar119.Reading> readings,string[] allowed,string[] domain){var all=readings.ToArray();var kept=all.Where(r=>!r.Tags.Any(domain.Contains)||r.Tags.Any(allowed.Contains)).ToArray();return kept.Length==0?all:kept;}
 // A clause-final possible particle is not sufficient evidence to select a compound lemma.
 // Abstain from isolated verb overrides until a dependency-backed reading is available.
 internal static bool PossibleDetachedParticle(string text,IReadOnlyList<NativeSentence119.Token> words,int i){
  var particles=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"ab","an","auf","aus","bei","ein","fest","fort","her","hin","los","mit","nach","um","über","unter","vor","weg","weiter","zu","zurück","zusammen"};
  for(int j=i+1;j<words.Count&&j<=i+12;j++){
   int end=words[j-1].Start+words[j-1].Length;
   if(!text.Substring(end,words[j].Start-end).All(char.IsWhiteSpace))return false;
   if(!particles.Contains(words[j].Word))continue;
   int stop=words[j].Start+words[j].Length;
   while(stop<text.Length&&char.IsWhiteSpace(text[stop]))stop++;
   if(stop==text.Length||".!?;,:".Contains(text[stop]))return true;
  }return false;
 }
 internal static IReadOnlyList<NativeDynamicPronunciation.Candidate> Minimal(string text,string model,NativeFormIndex119 index,CancellationToken token){var result=new List<NativeDynamicPronunciation.Candidate>();if(text.Length>2048||text.Contains("[[")||text.Contains("]]"))return result;var words=NativeSentence119.AnalyzeBounded(text,index,token);for(int i=0;i<words.Count;i++){token.ThrowIfCancellationRequested();var w=words[i];var rows=NativeGrammar119.Read(w);if(i>0){var a=words[i-1];int end=a.Start+a.Length;if(end<w.Start&&text.Substring(end,w.Start-end).All(char.IsWhiteSpace)){var prep=NativeRelations119.Preposition(text,a,w);var subj=NativeRelations119.Subject(text,a,w);if(prep!=null&&rows.All(r=>r.Pos=="noun")){var p=a.Word.ToLowerInvariant();string[] allowed=p=="mit"||p=="aus"||p=="bei"||p=="seit"||p=="von"||p=="zu"?new[]{"dative"}:p=="durch"||p=="für"||p=="gegen"||p=="ohne"||p=="um"?new[]{"accusative"}:new[]{"dative","accusative"};rows=Filter(rows,allowed,new[]{"nominative","accusative","dative","genitive"});}else if(subj!=null&&rows.All(r=>r.Pos=="verb")){var p=a.Word.ToLowerInvariant();rows=Filter(rows,new[]{p=="ich"||p=="wir"?"first-person":p=="du"||p=="ihr"?"second-person":"third-person"},new[]{"first-person","second-person","third-person"});rows=Filter(rows,new[]{p=="wir"||p=="ihr"?"plural":"singular"},new[]{"singular","plural"});}}}if(rows.Any(r=>r.Pos=="verb")&&PossibleDetachedParticle(text,words,i))continue;var c=Select(w,rows,model);if(c!=null)result.Add(c);}return result;}
 }
}
