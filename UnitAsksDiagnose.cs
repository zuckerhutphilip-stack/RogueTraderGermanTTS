using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RogueTraderGermanTTS
{
    internal static class NativeBackgroundCommands119
    {
        private static readonly Dictionary<object,object> Active = new Dictionary<object,object>();
        internal static void Track(object manager,object wrapper)
        {
            if(Active.Count>128)
            {
                var stale=new List<object>();
                foreach(var pair in Active)
                    if(!ReferenceEquals(UnitAsksDiagnose.Read(pair.Key,"m_CurrentlyActiveBark"),pair.Value)) stale.Add(pair.Key);
                foreach(var key in stale) Active.Remove(key);
            }
            Active[manager]=wrapper;
        }
        internal static void StopAll()
        {
            var entries=new List<KeyValuePair<object,object>>(Active); Active.Clear();
            foreach(var pair in entries) try
            {
                if(ReferenceEquals(UnitAsksDiagnose.Read(pair.Key,"m_CurrentlyActiveBark"),pair.Value))
                    AccessTools.Method(pair.Key.GetType(),"DiscardCurrentActiveBark")?.Invoke(pair.Key,null);
            }
            catch(Exception ex) { Main.ModEntry.Logger.Log("[COMBAT-BARK-STOP] "+ex); }
        }
    }
    [HarmonyPatch]
    public static class UnitAsksDiagnose
    {
        [ThreadStatic] internal static bool Suppress;
        [ThreadStatic] internal static bool InsideAsk;
        [ThreadStatic] internal static bool SuppressBarkVisual;
        [ThreadStatic] internal static bool TrackBackgroundBark;
        [ThreadStatic] internal static Segment? DeferredSegment;
        [ThreadStatic] internal static object? DeferredOwner, DeferredWrapper;
        [ThreadStatic] internal static bool DeferredStarted;
        internal sealed class State { public bool Previous; public bool PreviousInside; public bool PreviousVisual; public bool PreviousTrack; public bool PreviousDeferred; public Segment? PreviousSegment; public object? PreviousOwner, PreviousWrapper; public Segment? Segment; public object? NativeBackgroundWrapper; }
        static MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName("Kingmaker.Visual.Sound.UnitBarksManager"), "Play");
        internal static object? Read(object? obj,string name)
        {
            if(obj==null) return null;
            for(var t=obj.GetType();t!=null;t=t.BaseType) {
                const BindingFlags f=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
                var field=t.GetField(name,f); if(field!=null) return field.GetValue(obj);
                foreach(var p in t.GetProperties(f)) if(p.Name==name && p.GetIndexParameters().Length==0) return p.GetValue(obj);
            }
            return null;
        }
        static string S(object? o)=>o?.ToString()??"";
        static bool Has(string s,params string[] words) { foreach(var w in words) if(s.Contains(w)) return true; return false; }
        static string Group(string name,string hint)
        {
            string s=(name+" "+hint).ToLowerInvariant();
            if(Has(s,"servitor")) return "servitor";
            if(Has(s,"necron")) return "necron";
            if(Has(s,"drukhari","marazhai")) return "drukhari";
            if(Has(s,"eldar","aeldari","yrliet")) return "eldar";
            if(Has(s,"chaos","heretic","cultist","daemon","demon","ketzer")) return "chaos";
            if(Has(s,"spacemarine","space marine","astartes","ulfar")) return "space_marine";
            if(Has(s,"ork_","ork ","orcs") || s.Trim()=="ork") return "ork";
            if(Has(s,"argenta","missionar","prediger","preacher","fanatic")) return "human_fanatic";
            if(Has(s,"cassia","noble","aristocrat","adlig")) return "human_aristocratic";
            if(Has(s,"smuggler","pirate","bandit","schmuggler","pirat","jae")) return "human_criminal";
            if(Has(s,"abelard","soldier","officer","guard","soldat","offizier","gardist")) return "human_military";
            return "human_neutral";
        }
        static void Prefix(object __instance,object[] __args,out State __state)
        {
            __state=new State{Previous=Suppress,PreviousInside=InsideAsk,PreviousVisual=SuppressBarkVisual,PreviousTrack=TrackBackgroundBark,
                PreviousDeferred=DeferredStarted,PreviousSegment=DeferredSegment,PreviousOwner=DeferredOwner,PreviousWrapper=DeferredWrapper};
            DeferredStarted=false; DeferredSegment=null; DeferredOwner=null; DeferredWrapper=null;
            InsideAsk=true;
            try {
                var wrapper=__args[0]; var entry=__args[1]; var unit=Read(__instance,"Unit");
                DeferredBarkHandle119.CancelOwner(__instance);
                string ev=S(Read(entry,"AkEvent")); string text=S(Read(Read(Read(entry,"Text"),"String"),"Text"));
                string category="";
                foreach(var f in __instance.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance)) {
                    var v=f.GetValue(__instance);
                    if(ReferenceEquals(v,wrapper)) { category=f.Name; break; }
                    if(f.Name=="PartyMemberUnconsciousPersonalized" && v is Array a) foreach(var item in a) if(ReferenceEquals(item,wrapper)) category="PartyMemberUnconscious";
                }
                string lower=ev.ToLowerInvariant();
                if(string.IsNullOrWhiteSpace(text) && (Has(lower,"deathgrunt","paingrunt","_prone_fall_") || lower.EndsWith("_pain_play") || lower.EndsWith("_deathgrunt_play"))) return;
                if(string.IsNullOrWhiteSpace(text) && Has(lower,"_lomo_","_microidle_","_variantidle_","_spec_melee_","_prone_die_")) return;
                if(category.Length==0 && string.IsNullOrWhiteSpace(text)) { Main.ModEntry.Logger.Log("[ASK-UNKNOWN] "+ev); return; }
                if(string.IsNullOrWhiteSpace(text) && ev.Length==0) return;
                bool cutscene=CutsceneContext.IsActive();
                var speechCategory=SpeechCategories.Command(category);
                bool background=category.Length>0 && !cutscene && !string.IsNullOrWhiteSpace(text);
                if(background)
                {
                    int frequency=speechCategory==SpeechCategory.Movement ? TtsSettings.MovementSpeechFrequency : TtsSettings.CombatSpeechFrequency;
                    if(DialogSpeechGuard119.IsOpen || BarkAudio.HasPrioritySpeech || TtsPlayback.HasPrioritySpeech ||
                        !AmbientSpeechGate119.Accept(frequency))
                    {
                        Suppress=true;
                        SuppressBarkVisual=true;
                        return;
                    }
                    TrackBackgroundBark=true;
                }
                if(!TtsSettings.Commands) { if(background) __state.NativeBackgroundWrapper=wrapper; return; }
                var bp=Read(unit,"Blueprint"); string name=S(Read(unit,"Name")); string id=S(Read(bp,"AssetGuid")); string gender=S(Read(unit,"Gender")??Read(bp,"Gender"));
                var segments=TextProcessor.Process(text,name,false);
                var seg=segments.Count>0?segments[0]:new Segment{Speaker=name.Length>0?name:"Unbekannter Sprecher"};
                seg.CharacterId=id.Length>0?"BP:"+id:"NAME:"+seg.Speaker;
                seg.Gender=gender=="Male"?"male":gender=="Female"?"female":"unknown";
                PlayerVoice.Apply(seg, unit);
                seg.SpeechGroup=Group(name,S(Read(bp,"name"))+" "+ev); seg.EventCategory=category;
                seg.Category = cutscene ? SpeechCategory.Cutscene : speechCategory;
                __state.Segment=seg; Suppress=true;
                if(background)
                {
                    DeferredSegment=seg; DeferredOwner=__instance; DeferredWrapper=wrapper;
                    __state.NativeBackgroundWrapper=wrapper;
                }
                else if(cutscene && !string.IsNullOrWhiteSpace(text))
                {
                    DeferredSegment=seg; DeferredOwner=__instance; DeferredWrapper=wrapper;
                }
                Main.ModEntry.Logger.Log("[ASK-TTS] "+name+" | "+seg.SpeechGroup+" | "+category+" | "+(seg.Text.Length>0?seg.Text:"ERSATZTEXT")+" | "+ev);
            } catch(Exception ex) { Main.ModEntry.Logger.Log("[ASK-ERROR] "+ex); }
        }
        static void Postfix(object __instance,State __state) {
            if(__state.NativeBackgroundWrapper!=null) NativeBackgroundCommands119.Track(__instance,__state.NativeBackgroundWrapper);
            if(__state.Segment==null || DeferredStarted) return;
            try { BarkAudio.End(__instance); BarkAudio.Begin(__instance,new List<Segment>{__state.Segment}); } catch(Exception ex) { Main.ModEntry.Logger.Log("[ASK-ERROR] "+ex); }
        }
        static Exception? Finalizer(Exception? __exception,State __state) { Suppress=__state.Previous; InsideAsk=__state.PreviousInside; SuppressBarkVisual=__state.PreviousVisual; TrackBackgroundBark=__state.PreviousTrack;
            DeferredStarted=__state.PreviousDeferred; DeferredSegment=__state.PreviousSegment; DeferredOwner=__state.PreviousOwner; DeferredWrapper=__state.PreviousWrapper; return __exception; }
    }
    [HarmonyPatch]
    public static class AskWwiseMute
    {
        static MethodBase TargetMethod() {
            var t=AccessTools.TypeByName("Kingmaker.Sound.Base.SoundEventsManager");
            foreach(var m in t.GetMethods(BindingFlags.Public|BindingFlags.Static)) { var p=m.GetParameters(); if(m.Name=="PostEvent" && p.Length==5 && p[0].ParameterType==typeof(string)) return m; }
            throw new MissingMethodException("SoundEventsManager.PostEvent");
        }
        static bool Prefix(ref uint __result) { if(!UnitAsksDiagnose.Suppress) return true; __result=0; return false; }
    }
    [HarmonyPatch]
    public static class AskStop
    {
        static MethodBase TargetMethod()=>AccessTools.Method(AccessTools.TypeByName("Kingmaker.Visual.Sound.UnitBarksManager"),"DiscardCurrentActiveBark");
        static void Prefix(object __instance) { DeferredBarkHandle119.CancelOwner(__instance); BarkAudio.End(__instance); }
    }
}

namespace RogueTraderGermanTTS
{
    [HarmonyPatch]
    public static class SoundPathDiagnostic
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            var t=AccessTools.TypeByName("Kingmaker.Sound.Base.SoundEventsManager");
            foreach(var m in t.GetMethods(BindingFlags.Public|BindingFlags.Static))
                if(m.Name=="PostEvent" && m.GetParameters().Length>0) yield return m;
        }
        [HarmonyPriority(Priority.First)]
        static void Prefix(object[] __args)
        {
            try {
                string ev=__args[0]?.ToString()??"";
                Main.ModEntry.Logger.Log("[SOUND-PATH] "+ev+" | bark="+BarkDiagnose.Mute+" | ask="+UnitAsksDiagnose.Suppress);
            } catch { }
        }
    }
}

namespace RogueTraderGermanTTS
{
    [HarmonyPatch]
    public static class CutsceneVoiceMuteTest
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            var t = AccessTools.TypeByName("Kingmaker.Sound.Base.SoundEventsManager");
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                var p = m.GetParameters();
                if (m.Name == "PostEvent" && m.ReturnType == typeof(uint) &&
                    p.Length > 0 && p[0].ParameterType == typeof(string)) yield return m;
            }
        }
        // Exact event names only: never mute entire narrative banks or buses.
        private static readonly HashSet<string> SpeechEvents = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DX_CSC_ServitorsAttack_Kunrad_01_01_Play",
            "DX_CSC_ServitorsAttack_Officer_01_01_Play",
            "DX_CSC_ServitorsAttack_Officer_02_05_Play",
            "NARR_ArgentaIntroVO_01_Play",
            "NARR_ArgentaIntroVO_02_Play",
            "NARR_ArgentaIntroVO_03_Play",
            "NARR_ArgentaIntroVOLoyal_Play",
            "NARR_ArgentaIntroAnverVO_Ship_Play",
            "NARR_ArgentaIntroAnverVO_KillTheBitch_Play",
            "DX_CSC_KunradRitual_Edeltrad_01_2_Play",
            "DX_CSC_KunradRitual_Edeltrad_02_1_Play",
            "DX_CSC_KunradRitual_Kunrad_Take1_001_Play",
            "DX_CSC_KunradRitual_Kunrad_Take1_002_Play",
            "DX_CSC_YrlietAbduction_02_02_Play",
            "NARR_Felec_Dialogue_01_Play",
            "NARR_Felec_Dialogue_02_Play",
            "NARR_FW_VO_Lizzy_1313_fr_Play",
            "NARR_VO_FW_LaceraxAttack_fr1059_Play",
            "NARR_VO_FW_LaceraxAttack_fr596_Play",
            "NARR_VO_FW_LaceraxAttack_fr815_Play"
        };
        static bool Prefix(string __0, ref uint __result)
        {
            if (!TtsSettings.Cutscenes) return true;
            if (string.IsNullOrEmpty(__0) || !SpeechEvents.Contains(__0)) return true;
            Main.ModEntry.Logger.Log("[CUTSCENE-VO-MUTED] " + __0);
            __result = 0;
            return false;
        }
    }
}
