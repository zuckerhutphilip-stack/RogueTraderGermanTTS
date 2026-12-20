using System;
using System.Collections.Generic;
using System.Linq;
namespace RogueTraderGermanTTS {
 internal static class NativeDeclension701 {
 // Rows: Nom, Acc, Dat, Gen; columns: masculine, feminine, neuter, plural.
 static readonly string[][] Strong={new[]{"er","e","es","e"},new[]{"en","e","es","e"},new[]{"em","er","em","en"},new[]{"en","er","en","er"}};
 static readonly string[][] Weak={new[]{"e","e","e","en"},new[]{"en","e","e","en"},new[]{"en","en","en","en"},new[]{"en","en","en","en"}};
 static readonly string[][] Mixed={new[]{"er","e","es","en"},new[]{"en","e","es","en"},new[]{"en","en","en","en"},new[]{"en","en","en","en"}};
 internal static bool? Adjective(string word,string lemma,string kind,string? kase,string? number,string? gender){
 int i=Array.IndexOf(new[]{"Nom","Acc","Dat","Gen"},kase);int j=number=="Plur"?3:number=="Sing"?Array.IndexOf(new[]{"Masc","Fem","Neut"},gender):-1;
 if(i<0||j<0||string.IsNullOrEmpty(lemma))return null;
 var table=kind=="strong"?Strong:kind=="weak"?Weak:kind=="mixed"?Mixed:null;if(table==null)return null;
 // Only regular, transparent stems; irregular stem alternations remain undecided.
 if(!word.StartsWith(lemma,StringComparison.OrdinalIgnoreCase)){ var stems=new Dictionary<string,string>{{"hoch","hoh"},{"dunkel","dunkl"},{"teuer","teur"},{"sauer","saur"},{"edel","edl"}}; if(!stems.TryGetValue(lemma,out var stem)||!word.StartsWith(stem,StringComparison.OrdinalIgnoreCase))return null;lemma=stem;}
 return word.Substring(lemma.Length).Equals(table[i][j],StringComparison.OrdinalIgnoreCase);
 }
 internal static string? ArticleKind(string lemma){if(new[]{"der","dieser","jener","jeder","welcher"}.Contains(lemma))return "weak";if(new[]{"ein","kein","mein","dein","sein","ihr","unser","euer"}.Contains(lemma))return "mixed";return null;}
 internal static bool? WeakNoun(string word,string lemma,string? kase,string? number,string? gender){
 if(number!="Sing"||gender!="Masc"||!new[]{"Junge","Zeuge","Bote","Hase","Löwe","Affe","Kunde","Kollege","Experte","Student","Soldat","Präsident","Mensch","Held","Bär"}.Contains(lemma))return null;
 if(kase=="Nom")return word==lemma;if(kase!="Acc"&&kase!="Dat"&&kase!="Gen")return null;
 return word==lemma+(lemma.EndsWith("e",StringComparison.Ordinal)?"n":"en");
 }
 }
}
