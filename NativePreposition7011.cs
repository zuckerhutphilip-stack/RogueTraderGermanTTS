using System;
using System.Linq;
using System.Collections.Generic;
namespace RogueTraderGermanTTS { internal static class NativePreposition7011 {
 // Surface contractions establish case independently of literal or figurative meaning.
 internal static string? Contracted(IEnumerable<string> surfaces){var a=surfaces.ToArray();if(a.Length!=1)return null;switch(a[0].ToLowerInvariant()){case "am":case "im":case "beim":case "vom":case "zum":case "zur":return "Dat";case "ans":case "ins":case "aufs":case "durchs":case "fürs":case "ums":return "Acc";default:return null;}}
 // Restricted verb/preposition frames, including abstract complements. No general spatial inference.
 internal static string? Governed(string verb,string prep,string relation){
 if(relation!="obl:arg")return null;
 switch(verb+"|"+prep){case "warten|auf":case "hoffen|auf":case "verzichten|auf":case "achten|auf":case "denken|an":case "glauben|an":return "Acc";case "bestehen|auf":case "zweifeln|an":case "leiden|unter":case "beruhen|auf":return "Dat";default:return null;}
 }
}}
