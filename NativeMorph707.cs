using System.Collections.Generic;
using System.Linq;
namespace RogueTraderGermanTTS { internal static class NativeMorph707 {
 internal static bool PosMatches(string tag,string pos)=> (tag=="V"&&(pos=="VERB"||pos=="AUX"))||(tag=="NN"&&pos=="NOUN")||(tag=="NE"&&pos=="PROPN")||(tag=="ADJ"&&pos=="ADJ");
 internal static bool PosMatchesLexical(string tag,string pos)=> (tag=="verb"&&(pos=="VERB"||pos=="AUX"))||(tag=="noun"&&pos=="NOUN")||(tag=="name"&&pos=="PROPN")||(tag=="adj"&&pos=="ADJ");
 internal static bool Confirms(NativeGrammar119.Reading r,Dictionary<string,string> features){
 var tags=new Dictionary<string,string>{{"Nom","nominative"},{"Acc","accusative"},{"Dat","dative"},{"Gen","genitive"},{"Sing","singular"},{"Plur","plural"},{"Masc","masculine"},{"Fem","feminine"},{"Neut","neuter"},{"1","first-person"},{"2","second-person"},{"3","third-person"},{"Pres","present"},{"Past","past"},{"Ind","indicative"},{"Imp","imperative"},{"Sub","subjunctive"},{"Pos","positive"},{"Cmp","comparative"},{"Sup","superlative"}};
 return features.All(f=>tags.TryGetValue(f.Value,out var tag)&&(r.Tags.Contains(tag)||(f.Key=="Gender"&&r.Gender==tag)));
 }
}}
