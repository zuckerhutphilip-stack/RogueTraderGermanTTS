using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using System.Threading;
namespace RogueTraderGermanTTS {
 internal static class NativeSentence119 {
  internal sealed class Token {
   internal readonly int Start,Length; internal readonly string Word; internal readonly IReadOnlyList<JArray> Evidence;
   internal Token(int start,string word,IReadOnlyList<JArray> evidence){Start=start;Length=word.Length;Word=word;Evidence=evidence;}
  }
  // Candidate lattice only: no inferred case, sense or pronunciation is approved.
  internal static IReadOnlyList<Token> Analyze(string text,NativeFormIndex119 index)=>AnalyzeBounded(text,index,CancellationToken.None);
  internal static IReadOnlyList<Token> AnalyzeBounded(string text,NativeFormIndex119 index,CancellationToken token){
   token.ThrowIfCancellationRequested();
   var result=new List<Token>();if(text.Length>10000)return result;
   var cache=new Dictionary<string,IReadOnlyList<JArray>>(StringComparer.Ordinal);
   int cursor=0;
   while(cursor<text.Length){
    int open=text.IndexOf("[[",cursor,StringComparison.Ordinal);int end=open<0?text.Length:open;
    string gap=text.Substring(cursor,end-cursor);if(gap.Contains("]]"))return Array.Empty<Token>();
    foreach(Match m in Regex.Matches(gap,@"[\p{L}\p{M}]+(?:[-’'][\p{L}\p{M}]+)*",RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(100))){
     token.ThrowIfCancellationRequested();if(result.Count>=2048)return Array.Empty<Token>();
     if(!cache.TryGetValue(m.Value,out var rows))cache.Add(m.Value,rows=index.LookupBounded(m.Value,token));
     result.Add(new Token(cursor+m.Index,m.Value,rows));
    }
    if(open<0)break;int close=text.IndexOf("]]",open+2,StringComparison.Ordinal);if(close<0||text.IndexOf("[[",open+2,StringComparison.Ordinal) is int nested && nested>=0 && nested<close)return Array.Empty<Token>();cursor=close+2;
   }
   return result;
  }
 }
}
