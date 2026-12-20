using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
namespace RogueTraderGermanTTS {
 internal static class NativeFlexionEvidence119 {
 // Match the exact historical operation, not a guessed pronunciation transformation.
 internal static bool Matches(NativeSentence119.Token token,NativeGrammar119.Reading reading,JObject pattern){
  foreach(var row in token.Evidence){
   if(row.Count<11||(long)row[0]!=reading.Entry||(long)row[1]!=reading.LemmaId||(string?)row[4]!=reading.Pos||(string?)row[6]!=reading.Ipa)continue;
   if(string.IsNullOrEmpty((string?)row[7]))continue;
   var edits=JArray.Parse((string)row[9]!);var operation=new JArray();bool valid=true;
   foreach(var edit in edits){if(edit is not JArray a||a.Count!=7||a[5] is not JArray||a[6] is not JArray){valid=false;break;}var kind=(string?)a[0];if(kind!="insert"&&kind!="delete"&&kind!="replace"){valid=false;break;}operation.Add(new JArray(a[0].DeepClone(),a[5].DeepClone(),a[6].DeepClone()));}
   if(valid&&JToken.DeepEquals(operation,JArray.Parse((string)pattern["operation"]!))&&JToken.DeepEquals(JArray.Parse((string)row[8]!),JArray.Parse((string)pattern["flags"]!)))return true;
  }return false;
 }
 internal static string Separability(NativeGrammar119.Reading reading,IEnumerable<string> explicitCodes,string particle){
  if(reading.Pos!="verb")return "";
  var tags=reading.Tags.Concat(explicitCodes).ToArray();bool sep=tags.Contains("separable"),ins=tags.Contains("inseparable")||tags.Contains("inseparable_prefix");
  if(sep&&ins||ins&&particle.Length>0)return "conflict";
  if(ins)return "inseparable";
  if(sep&&particle.Length>0&&reading.Lemma.StartsWith(particle,StringComparison.Ordinal))return "separable";
  return "";
 }
 }
}
