using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace RogueTraderGermanTTS {
 internal static class NativeProsody119 {
  static readonly HashSet<string> Abbreviations=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"Dr","Prof","Hr","Fr","bzw","usw","ca","ggf","vgl","Nr","Abb","Abs","Art","Kap","St","Mio","Mrd","bspw","evtl","inkl","zzgl","sog","etc","dipl","Ing","Jh","Jan","Feb","Mär","Apr","Juni","Juli","Aug","Sept","Okt","Nov","Dez"};
  static bool Closing(char c)=>c=='"'||c=='”'||c=='“'||c=='»'||c=='«'||c=='’'||c==')'||c==']';
  internal static bool Terminal(string text,int end)=>text.Substring(end).All(c=>char.IsWhiteSpace(c)||Closing(c)||c=='!'||c=='?');
  static bool DotAbbreviation(string t,int at){
   int a=at;while(a>0&&char.IsLetter(t[a-1]))a--;var word=t.Substring(a,at-a);
   return word.Length==1||Abbreviations.Contains(word)||(at>0&&at+1<t.Length&&char.IsDigit(t[at-1])&&char.IsDigit(t[at+1]));
  }
  internal static IReadOnlyList<(int Start,int Length,int Milliseconds)> Plan(string text){
   var result=new List<(int,int,int)>();if(text.Length==0||text.Length>10000||text.IndexOf('\0')>=0||text.IndexOf('<')>=0||text.IndexOf('>')>=0||text.IndexOf('{')>=0||text.IndexOf('}')>=0)return result;
   for(int i=0;i<text.Length;){
    if(i+1<text.Length&&text[i]== '['&&text[i+1]=='['){int end=text.IndexOf("]]",i+2,StringComparison.Ordinal);int nested=text.IndexOf("[[",i+2,StringComparison.Ordinal);if(end<0||nested>=0&&nested<end)return Array.Empty<(int,int,int)>();i=end+2;continue;}
    if(i+1<text.Length&&text[i]==']'&&text[i+1]==']')return Array.Empty<(int,int,int)>();
    int start=i,ms=0;char c=text[i++];
    if(c=='.'||c=='…'){
     while(i<text.Length&&(text[i]=='.'||text[i]=='…'))i++;
     if(c=='…'||i-start>=3){while(i<text.Length&&(text[i]=='!'||text[i]=='?'))i++;ms=Terminal(text,i)?500:350;if(text[i-1]=='!'||text[i-1]=='?')ms=250;}
     else if(i-start==1&&!DotAbbreviation(text,start)&&(i==text.Length||char.IsWhiteSpace(text[i])||Closing(text[i])))ms=240;
    }else if(c=='!'||c=='?'){while(i<text.Length&&(text[i]=='!'||text[i]=='?'))i++;if(i==text.Length||char.IsWhiteSpace(text[i])||Closing(text[i]))ms=i-start>1?310:240;}
    else if(c==','||c==';'||c==':'){
     // No pause inside numbers, time strings, URLs or joined tokens.
     if(i<text.Length&&(char.IsWhiteSpace(text[i])||Closing(text[i]))&&start>0&&!char.IsWhiteSpace(text[start-1]))ms=c==','?150:c==';'?230:210;
    }else if(c=='–'||c=='—'||c=='-'){
     if(start>0&&i<text.Length&&char.IsWhiteSpace(text[start-1])&&char.IsWhiteSpace(text[i]))ms=250;
    }else if(c=='\r'||c=='\n'){
     int lines=c=='\n'||c=='\r'&&(i==text.Length||text[i]!='\n')?1:0;while(i<text.Length&&char.IsWhiteSpace(text[i])){char line=text[i++];if(line=='\n'||line=='\r'&&(i==text.Length||text[i]!='\n'))lines++;}if(lines>=2)ms=420;else if(lines==1)ms=200;
    }else if(c==')'||c=='»'||c=='”'||c=='“'||c=='«'){
     if(start>0&&i<text.Length&&char.IsWhiteSpace(text[i])&&!char.IsWhiteSpace(text[start-1]))ms=150;
    }
    if(ms>0){
     while(i<text.Length&&Closing(text[i])&&!(i+1<text.Length&&text[i]==']'&&text[i+1]==']'))i++;
     // Do not create a second boundary for adjacent punctuation.
     if(i<text.Length&&",.;:!?…".Contains(text[i]))continue;
     result.Add((start,i-start,ms));
    }
   }
   // A period immediately followed by a paragraph is one boundary, not two.
   var merged=new List<(int Start,int Length,int Milliseconds)>();
   foreach(var p in result){
    if(merged.Count>0){var q=merged[merged.Count-1];int end=q.Start+q.Length;
     if(p.Item1>=end&&text.Substring(end,p.Item1-end).All(char.IsWhiteSpace)){
      merged[merged.Count-1]=(q.Start,p.Item1+p.Item2-q.Start,Math.Max(q.Milliseconds,p.Item3));continue;
     }
    }
    merged.Add(p);
   }
   return merged;
  }
  internal static int Words(string text)=>Regex.Matches(text,@"\[\[.*?\]\]|[\p{L}\p{N}]+",RegexOptions.Singleline,TimeSpan.FromMilliseconds(50)).Count;
 }
}
