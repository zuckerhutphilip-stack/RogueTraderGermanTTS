using System;
using System.Linq;
using System.Collections.Generic;
namespace RogueTraderGermanTTS {
 internal static class NativeRelations119 {
  internal sealed class Hypothesis {
   internal readonly string Rule; internal readonly IReadOnlyList<NativeGrammar119.Reading> Compatible;
   internal Hypothesis(string rule,IReadOnlyList<NativeGrammar119.Reading> compatible){Rule=rule;Compatible=compatible;}
  }
  static bool Adjacent(string text,NativeSentence119.Token a,NativeSentence119.Token b){int end=a.Start+a.Length;return end<b.Start && b.Start<=text.Length && text.Substring(end,b.Start-end).All(char.IsWhiteSpace);}
  static bool Matches(string[] tags,string[] domain,string[] allowed){var known=tags.Where(domain.Contains).ToArray();return known.Length==0||known.Any(allowed.Contains);}
  static readonly string[] Cases={"nominative","accusative","dative","genitive"}, Persons={"first-person","second-person","third-person"}, Numbers={"singular","plural"};
  // Conditional local hypotheses only. No POS or subject inference and no production authorization.
  internal static Hypothesis? Preposition(string text,NativeSentence119.Token a,NativeSentence119.Token b,IReadOnlyDictionary<long,string>? genders=null){
   if(!Adjacent(text,a,b))return null;
   string[] allowed=a.Word.ToLowerInvariant() switch {"mit" or "aus" or "bei" or "seit" or "von" or "zu"=>new[]{"dative"},"durch" or "für" or "gegen" or "ohne" or "um"=>new[]{"accusative"},"an" or "auf" or "hinter" or "in" or "neben" or "über" or "unter" or "vor" or "zwischen"=>new[]{"accusative","dative"},_=>Array.Empty<string>()};
   if(allowed.Length==0)return null;
   return new Hypothesis("conditional_preposition",NativeGrammar119.Read(b,genders).Where(r=>r.Pos=="noun"&&Matches(r.Tags,Cases,allowed)).ToArray());
  }
  internal static Hypothesis? Subject(string text,NativeSentence119.Token a,NativeSentence119.Token b){
   if(!Adjacent(text,a,b))return null;
   string[] person;string[] number;
   switch(a.Word){case "ich":case "Ich":person=new[]{"first-person"};number=new[]{"singular"};break;case "du":case "Du":person=new[]{"second-person"};number=new[]{"singular"};break;case "er":case "Er":case "es":case "Es":person=new[]{"third-person"};number=new[]{"singular"};break;case "wir":case "Wir":person=new[]{"first-person"};number=new[]{"plural"};break;case "ihr":case "Ihr":person=new[]{"second-person"};number=new[]{"plural"};break;default:return null;}
   return new Hypothesis("conditional_subject",NativeGrammar119.Read(b).Where(r=>r.Pos=="verb"&&!r.Tags.Contains("infinitive")&&!r.Tags.Contains("participle")&&Matches(r.Tags,Persons,person)&&Matches(r.Tags,Numbers,number)).ToArray());
  }
 }
}
