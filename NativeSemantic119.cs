using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal sealed class NativeSemantic119 {
 sealed class Profile { internal long Id; internal string Pos="", Ipa=""; internal HashSet<string> Indirect=new HashSet<string>(StringComparer.OrdinalIgnoreCase); internal HashSet<string> Bridges=new HashSet<string>(StringComparer.Ordinal); internal HashSet<string> Related=new HashSet<string>(StringComparer.OrdinalIgnoreCase); internal HashSet<string> Terms=new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
 readonly NativeFormIndex119 forms;
 readonly Dictionary<string,Profile[]> entries=new Dictionary<string,Profile[]>(StringComparer.Ordinal);
 static readonly Regex Words=new Regex(@"[\p{L}\p{M}]+",RegexOptions.CultureInvariant);
 static HashSet<string> Terms(string text)=>new HashSet<string>(Words.Matches(text).Cast<Match>().Select(m=>m.Value.Normalize()).Where(w=>w.Length>=4),StringComparer.OrdinalIgnoreCase);
 internal NativeSemantic119(string path,string relationsPath,NativeFormIndex119 forms,CancellationToken token){
 this.forms=forms;
 using var f=NativePacked119.Open(path);using var r=new StreamReader(f);string? line;int count=0;long chars=0;
 while((line=r.ReadLine())!=null){token.ThrowIfCancellationRequested();chars+=line.Length;if(++count>100000||chars>16000000)throw new InvalidDataException("Context size");var row=JArray.Parse(line);var word=(string)row[0]!;var obj=JObject.Parse((string)row[1]!);if((string?)obj["status"]!="disjoint_ipa_contrast")continue;
 var profiles=new List<Profile>();foreach(var p in (JArray)obj["profiles"]!){var item=new Profile{Id=(long)p["id"]!,Pos=(string)p["pos"]!,Ipa=(string?)p["singleton_ipa"]??""};foreach(var sense in (JArray)p["senses"]!)foreach(var gloss in (JArray)sense["glosses"]!)item.Terms.UnionWith(Expand((string)gloss!,token));item.Terms.Remove(word);profiles.Add(item);}
 if(profiles.Count>1)entries.Add(word,profiles.ToArray());
 }
 // Retain only relations belonging to the exact dictionary entry. Relations
 // without verified sense alignment are supporting evidence, never primary evidence.
 var byId=entries.Values.SelectMany(x=>x).ToLookup(x=>x.Id);
 using var rf=NativePacked119.Open(relationsPath);using var rr=new StreamReader(rf);
 while((line=rr.ReadLine())!=null){token.ThrowIfCancellationRequested();var row=JArray.Parse(line);if((string?)row[1]!="de")continue;var id=(long)row[0]!;
 foreach(var profile in byId[id]){if(profile.Pos!=(string?)row[3]||!entries.TryGetValue((string)row[2]!,out var owners)||!owners.Contains(profile))continue;foreach(var rel in (JArray)row[4]!){var kind=(string?)rel[0];if(kind!="synonyms"&&kind!="hypernyms"&&kind!="hyponyms"&&kind!="coordinate_terms")continue;var word=(string?)rel[1];if(string.IsNullOrWhiteSpace(word))continue;profile.Related.UnionWith(Expand(word!,token));if(kind=="synonyms"&&Words.IsMatch(word!)&&Words.Match(word!).Value==word&&word!.Length>=4)profile.Bridges.Add(word.Normalize());}profile.Related.Remove((string)row[2]!);}}

 // Second hop: only an explicit synonym bridge with exactly one German
 // dictionary entry in the relation stream. Never chain antonyms or co-hyponyms.
 var bridges=new Dictionary<string,List<Profile>>(StringComparer.Ordinal);
 foreach(var profile in entries.Values.SelectMany(x=>x))foreach(var bridge in profile.Bridges.OrderBy(x=>x,StringComparer.Ordinal).Take(64)){
 if(!bridges.TryGetValue(bridge,out var list)){list=new List<Profile>();bridges.Add(bridge,list);}list.Add(profile);}
 var seen=new Dictionary<string,long>(StringComparer.Ordinal);var ambiguous=new HashSet<string>(StringComparer.Ordinal);
 var edges=new Dictionary<string,HashSet<string>>(StringComparer.Ordinal);
 using var bf=NativePacked119.Open(relationsPath);using var br=new StreamReader(bf);
 while((line=br.ReadLine())!=null){token.ThrowIfCancellationRequested();var row=JArray.Parse(line);if((string?)row[1]!="de")continue;var bridge=((string)row[2]!).Normalize();if(!bridges.ContainsKey(bridge)||ambiguous.Contains(bridge))continue;
 var id=(long)row[0]!;if(seen.TryGetValue(bridge,out var old)&&old!=id){ambiguous.Add(bridge);edges.Remove(bridge);continue;}seen[bridge]=id;
 if(!edges.TryGetValue(bridge,out var targets)){targets=new HashSet<string>(StringComparer.OrdinalIgnoreCase);edges.Add(bridge,targets);}
 foreach(var rel in (JArray)row[4]!){var kind=(string?)rel[0];if(kind!="synonyms"&&kind!="hypernyms"&&kind!="hyponyms")continue;var target=(string?)rel[1];if(string.IsNullOrWhiteSpace(target))continue;foreach(var term in Expand(target!,token)){if(targets.Count>=128)break;targets.Add(term);}}
 }
 foreach(var pair in bridges){token.ThrowIfCancellationRequested();if(ambiguous.Contains(pair.Key)||!edges.TryGetValue(pair.Key,out var targets))continue;
 // A relation stream can omit entries without relations. Require an independent
 // unambiguous lemma identity from the existing form index as well.
 var identities=forms.Lookup(pair.Key).Select(r=>(string?)r[1]).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToArray();
 if(identities.Length!=1||!seen.TryGetValue(pair.Key,out var bridgeId)||identities[0]!=bridgeId.ToString(System.Globalization.CultureInfo.InvariantCulture))continue;
 foreach(var profile in pair.Value)foreach(var term in targets.OrderBy(x=>x,StringComparer.Ordinal)){if(profile.Indirect.Count>=256)break;if(!profile.Terms.Contains(term)&&!profile.Related.Contains(term)&&!profile.Bridges.Contains(term))profile.Indirect.Add(term);}}
 foreach(var entry in entries)foreach(var profile in entry.Value)profile.Indirect.Remove(entry.Key);

 }
 // Expand only uniquely attested lemma spellings; never guess stems or choose among homographs.
 HashSet<string> Expand(string text,CancellationToken cancellation){
 var terms=Terms(text);var expanded=new HashSet<string>(terms,StringComparer.OrdinalIgnoreCase);
 foreach(var word in terms.Take(256)){
 cancellation.ThrowIfCancellationRequested();
 var rows=forms.Lookup(word);if(rows.Count==0)continue;
 var lemmas=rows.Select(r=>(string?)r[3]).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToArray();
 if(lemmas.Length==1&&lemmas[0]!.Length>=4){expanded.Remove(word);expanded.Add(lemmas[0]!.Normalize());}
 }
 return expanded;
 }
 internal NativeDynamicPronunciation.Candidate? Hypothesis(NativeSentence119.Token token,IEnumerable<NativeGrammar119.Reading> readings,IReadOnlyList<NativeDynamicPronunciation.Candidate> history,string model,string current,IReadOnlyList<string> previous,CancellationToken cancellation){
 if(!entries.TryGetValue(token.Word,out var profiles)||token.Start<0||token.Length<1||token.Start>current.Length-token.Length)return null;
 int left=token.Start,right=token.Start+token.Length;while(left>0&&".!?;:\n\r".IndexOf(current[left-1])<0)left--;while(right<current.Length&&".!?;:\n\r".IndexOf(current[right])<0)right++;
 var local=Expand(current.Substring(left,right-left),cancellation);local.Remove(token.Word);var prior=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var text in previous)prior.UnionWith(Expand(text,cancellation));prior.Remove(token.Word);
 // Only terms unique to one dictionary entry are discriminating evidence.
 var hits=profiles.Select(p=>new { P=p, Unique=p.Terms.Where(t=>!profiles.Any(q=>q!=p&&q.Terms.Contains(t))).ToArray() }).ToArray();
 var matches=hits.Where(h=>h.Unique.Count(local.Contains)>=2 && (
 h.Unique.Any(prior.Contains) ||
 h.P.Related.Any(t=>prior.Contains(t)&&!profiles.Any(q=>q!=h.P&&(q.Related.Contains(t)||q.Terms.Contains(t)||q.Indirect.Contains(t)))) ||
 (h.P.Related.Any(local.Contains)&&h.P.Indirect.Count(t=>prior.Contains(t)&&!profiles.Any(q=>q!=h.P&&(q.Terms.Contains(t)||q.Related.Contains(t)||q.Indirect.Contains(t))))>=2)
 )).ToArray();if(matches.Length!=1)return null;var chosen=matches[0].P;
 if(hits.Any(h=>h.P!=chosen&&(h.Unique.Any(local.Contains)||h.Unique.Any(prior.Contains)||h.P.Related.Any(t=>local.Contains(t)||prior.Contains(t))||h.P.Indirect.Count(t=>local.Contains(t)||prior.Contains(t))>=2))||chosen.Ipa.Length==0)return null;
 var rows=readings.Where(r=>r.LemmaId==chosen.Id&&r.Pos==chosen.Pos).ToArray();if(rows.Length==0||rows.Any(r=>r.Tags.Length==0||string.IsNullOrWhiteSpace(r.Ipa)||r.Ipa.Normalize(System.Text.NormalizationForm.FormD)!=chosen.Ipa.Normalize(System.Text.NormalizationForm.FormD)))return null;
 var ids=rows.Select(r=>$"{r.Entry}:{r.LemmaId}:{r.Pos}").Distinct().ToArray();if(ids.Length!=1)return null;
 var evidence=history.Where(c=>c.Approved&&c.Model==model&&c.Word==token.Word).Select(c=>c.EvidenceId).Distinct().ToArray();if(evidence.Length!=1||evidence[0]!=ids[0])return null;
 return new NativeDynamicPronunciation.Candidate(token.Start,token.Length,token.Word,rows[0].Ipa,"119-semantic-dictionary-hypothesis",ids[0],model,1,false);
 }
 }
}
