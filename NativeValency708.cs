using System.Linq;
namespace RogueTraderGermanTTS { internal static class NativeValency708 {
 static readonly (string Lemma,string Case,string Evidence)[] Rows={
("annehmen","Gen","14800:4"),
("bedürfen","Acc","27907:2"),
("erinnern","Gen","36949:2"),
("zeihen","Gen","119451:1"),
("zulaufen","Dat","789739:4"),
("zulaufen","Dat","789739:6"),
("anspüren","Dat","828696:1"),
("anriechen","Dat","828745:2"),
("erdienen","Dat","974800:1"),
};
 internal static bool Supports(string lemma,string relation,string? observed)=> observed!=null && ((relation=="obj"&&(observed=="Acc"||observed=="Gen"))||(relation=="iobj"&&observed=="Dat")) && Rows.Any(r=>r.Lemma==lemma&&r.Case==observed);
}}
