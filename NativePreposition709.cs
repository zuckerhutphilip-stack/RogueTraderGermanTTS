using System;
using System.Collections.Generic;
using System.Linq;
namespace RogueTraderGermanTTS { internal static class NativePreposition709 {
 static readonly HashSet<string> TimeUnits=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"Sekunde","Minute","Stunde","Tag","Woche","Monat","Jahr","Jahrzehnt","Jahrhundert"};
 static readonly HashSet<string> TemporalHeads=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"beginnen","enden","stattfinden","geschehen","erfolgen","starten"};
 // Temporal readings propose a case for joint verification. Abstract and ambiguous constructions abstain.
 internal static string? Temporal(string prep,string noun,string verb,string relation,string? observed,bool numeric){
 if(relation!="obl"||!TimeUnits.Contains(noun)||!TemporalHeads.Contains(verb)||!numeric)return null;
 if((prep=="in"||prep=="vor"))return "Dat";
 return null;
 }
}}
