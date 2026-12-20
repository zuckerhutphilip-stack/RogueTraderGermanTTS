using System; using System.Collections.Generic; using System.Linq;
namespace RogueTraderGermanTTS {
 internal static class NativeDependency119 {
 internal static IReadOnlyList<(string Word,string Head,string Relation)> Read(string text,string conllu){
 var output=new List<(string,string,string)>(); var rows=new List<string[]>(); int cursor=0;
 bool Flush(){if(rows.Count==0)return true; if(rows.Count(r=>r[6]=="0")!=1)return false; for(int i=0;i<rows.Count;i++){var r=rows[i]; if(!int.TryParse(r[6],out int h)||h<0||h>rows.Count||h==i+1||(h==0)!=(r[7]=="root"))return false; var seen=new HashSet<int>();int p=i+1;while(p!=0){if(p<1||p>rows.Count||!seen.Add(p)||!int.TryParse(rows[p-1][6],out p))return false;} output.Add((r[1],h==0?"":rows[h-1][1],r[7]));} rows.Clear();return true;}
 foreach(var line in conllu.Split('\n')){var s=line.TrimEnd('\r');if(s.Length==0){if(!Flush())return Array.Empty<(string,string,string)>();continue;}if(s.StartsWith("#"))continue;var r=s.Split('\t');if(r.Length!=10||r[0]!=(rows.Count+1).ToString()||r[1].Length==0)return Array.Empty<(string,string,string)>();while(cursor<text.Length&&char.IsWhiteSpace(text[cursor]))cursor++;if(cursor+r[1].Length>text.Length||string.CompareOrdinal(text,cursor,r[1],0,r[1].Length)!=0)return Array.Empty<(string,string,string)>();cursor+=r[1].Length;rows.Add(r);}
 return Flush()&&string.IsNullOrWhiteSpace(text.Substring(cursor))?output:Array.Empty<(string,string,string)>(); }
 internal static string? FormHypothesis(NativeModelEvidence119.Result r){if(r.Status!="compatible_hypothesis"||r.Compatible.Count==0)return null;var ids=r.Compatible.Select(x=>(x.Entry,x.LemmaId,x.Pos,x.Ipa)).Distinct().ToArray();return ids.Length==1&&!string.IsNullOrWhiteSpace(ids[0].Ipa)?ids[0].Ipa:null;}
 }
}
