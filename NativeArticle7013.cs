using System;
using System.Collections.Generic;
using System.Linq;
namespace RogueTraderGermanTTS { internal static class NativeArticle7013 {
 // Complete regular definite/indefinite article paradigms; retain syncretic alternatives.
 internal static Dictionary<string,string>[] Read(string word,string lemma){
 var forms=lemma=="der"?new[]{"der die das die","den die das die","dem der dem den","des der des der"}:lemma=="ein"?new[]{"ein eine ein -","einen eine ein -","einem einer einem -","eines einer eines -"}:null;
 if(forms==null){
 var stem=lemma.ToLowerInvariant();
 if(new[]{"kein","mein","dein","sein","ihr","unser","euer"}.Contains(stem)){
 var inflected=stem=="euer"?"eur":stem;
 forms=new[]{stem+" "+inflected+"e "+stem+" "+inflected+"e",inflected+"en "+inflected+"e "+stem+" "+inflected+"e",inflected+"em "+inflected+"er "+inflected+"em "+inflected+"en",inflected+"es "+inflected+"er "+inflected+"es "+inflected+"er"};
 }else if(new[]{"dieser","jener","jeder","welcher"}.Contains(stem)){
 stem=stem.Substring(0,stem.Length-2);var plural=lemma!="jeder";
 forms=new[]{stem+"er "+stem+"e "+stem+"es "+(plural?stem+"e":"-"),stem+"en "+stem+"e "+stem+"es "+(plural?stem+"e":"-"),stem+"em "+stem+"er "+stem+"em "+(plural?stem+"en":"-"),stem+"es "+stem+"er "+stem+"es "+(plural?stem+"er":"-")};
 }}
 if(forms==null)return Array.Empty<Dictionary<string,string>>();
 var result=new List<Dictionary<string,string>>();var cases=new[]{"Nom","Acc","Dat","Gen"};var genders=new[]{"Masc","Fem","Neut"};
 for(int c=0;c<4;c++){var row=forms[c].Split(' ');for(int g=0;g<4;g++)if(row[g]!="-"&&string.Equals(row[g],word,StringComparison.OrdinalIgnoreCase)){var d=new Dictionary<string,string>{{"Case",cases[c]},{"Number",g==3?"Plur":"Sing"}};if(g<3)d["Gender"]=genders[g];result.Add(d);}}
 return result.ToArray();
 }
}}
