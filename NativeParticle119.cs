using System;
using System.Collections.Generic;
namespace RogueTraderGermanTTS {
 internal static class NativeParticle119 {
 // Called only after strict dependency alignment. IDs are local to each sentence.
 internal static Dictionary<int,string> Read(string text,string conllu){
 var result=new Dictionary<int,string>();var rows=new List<(string[] C,int Start)>();int cursor=0;
 void Flush(){var ambiguous=new HashSet<int>();foreach(var row in rows){var c=row.C;if(c[7]!="compound:prt"||!int.TryParse(c[6],out int head)||head<1||head>rows.Count)continue;var h=rows[head-1];if(h.C[3]!="VERB")continue;if(result.ContainsKey(h.Start)){result.Remove(h.Start);ambiguous.Add(h.Start);}else if(!ambiguous.Contains(h.Start))result.Add(h.Start,c[1]);}rows.Clear();}
 foreach(var line in conllu.Split('\n')){var s=line.TrimEnd('\r');if(s.Length==0){Flush();continue;}if(s.StartsWith("#",StringComparison.Ordinal))continue;var c=s.Split('\t');if(c.Length!=10)return new Dictionary<int,string>();while(cursor<text.Length&&char.IsWhiteSpace(text[cursor]))cursor++;if(cursor+c[1].Length>text.Length||string.CompareOrdinal(text,cursor,c[1],0,c[1].Length)!=0)return new Dictionary<int,string>();rows.Add((c,cursor));cursor+=c[1].Length;}Flush();return result;
 }
 }
}
