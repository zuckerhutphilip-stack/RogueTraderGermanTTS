using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeAgreement119 {
  sealed class Node {
   internal int Start, Head; internal string Pos="", Relation=""; internal Dictionary<string,string> Features=new Dictionary<string,string>();
  }
  static bool Conflict(Node a,Node b,string feature) => a.Features.TryGetValue(feature,out var x)&&b.Features.TryGetValue(feature,out var y)&&!x.Split(',').Intersect(y.Split(',')).Any();
  // Called only after strict dependency alignment and tree validation.
  internal static HashSet<int> Conflicts(string text,string conllu,CancellationToken token){
   var blocked=new HashSet<int>();var nodes=new List<Node>();int cursor=0;
   void Flush(){
    foreach(var n in nodes){token.ThrowIfCancellationRequested();if(n.Head==0)continue;var h=nodes[n.Head-1];
     bool nominal=h.Pos=="NOUN"||h.Pos=="PROPN";
     bool modifier=nominal&&((n.Relation=="det"&&n.Pos=="DET")||(n.Relation=="amod"&&n.Pos=="ADJ"));
     bool subject=n.Relation=="nsubj"&&(h.Pos=="VERB"||h.Pos=="AUX")&&n.Pos=="PRON"&&h.Features.TryGetValue("VerbForm",out var vf)&&vf=="Fin"&&!nodes.Any(c=>c.Relation=="conj"&&c.Head==nodes.IndexOf(n)+1);
     if((modifier&&(Conflict(n,h,"Case")||Conflict(n,h,"Number")||(!n.Features.TryGetValue("Number",out var num)||num=="Sing")&&Conflict(n,h,"Gender")))||(subject&&(Conflict(n,h,"Number")||Conflict(n,h,"Person")))){blocked.Add(n.Start);blocked.Add(h.Start);}
    }nodes.Clear();
   }
   foreach(var line in conllu.Split('\n')){token.ThrowIfCancellationRequested();var s=line.TrimEnd('\r');if(s.Length==0){Flush();continue;}if(s.StartsWith("#"))continue;var c=s.Split('\t');while(cursor<text.Length&&char.IsWhiteSpace(text[cursor]))cursor++;var n=new Node{Start=cursor,Head=int.Parse(c[6]),Pos=c[3],Relation=c[7]};foreach(var f in c[5].Split('|')){var p=f.Split('=');if(p.Length==2&&!n.Features.ContainsKey(p[0]))n.Features.Add(p[0],p[1]);}nodes.Add(n);cursor+=c[1].Length;}
   Flush();return blocked;
  }
 }
}
