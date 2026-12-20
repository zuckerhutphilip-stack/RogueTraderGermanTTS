using System.Collections.Generic;
namespace RogueTraderGermanTTS { internal static class NativePosTransitions56 {
static readonly HashSet<(long,long,string,string)> Rules=new HashSet<(long,long,string,string)> {
(7832L,4632L,"adj","Sup"),
(41918L,1563L,"adj","Cmp"),
(70896L,17731L,"adj","Cmp"),
(176964L,8624L,"adv","Cmp"),
(433414L,331297L,"adj","Cmp"),
(433415L,17261L,"adj","Cmp"),
(433435L,180682L,"adj","Cmp"),
(433497L,167896L,"adj","Cmp"),
(433498L,30831L,"adj","Cmp"),
(433534L,20142L,"adj","Cmp"),
(433621L,389899L,"adj","Cmp"),
(433646L,51822L,"adj","Cmp"),
(433711L,46629L,"adj","Cmp"),
(433740L,389583L,"adj","Sup"),
(618120L,389503L,"adj","Sup"),
(618148L,389598L,"adj","Sup"),
(859240L,858965L,"adj","Cmp"),
(859278L,858966L,"adj","Cmp"),
(1020876L,1020694L,"adj","Cmp"),
};
internal static bool Allows(NativeGrammar119.Reading r,string pos,string feats){
if(NativeContextDecision119.FeatureEvidence(r,feats)!="matched")return false;
string d="";foreach(var f in feats.Split('|'))if(f.StartsWith("Degree="))d=f.Substring(7);
return Rules.Contains((r.Entry,r.LemmaId,pos,d));
}
}}
