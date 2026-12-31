using System;
using HarmonyLib;
using Kingmaker.Designers.EventConditionActionSystem.Conditions;
using Kingmaker.DialogSystem.Blueprints;

namespace RogueTraderGermanTTS
{
    internal static class FreeLoveRuntime
    {
        internal static FreeLoveGender PlayerGender()
        {
            if (!TtsSettings.FreeLoveEnabled) return FreeLoveGender.Unknown;
            try
            {
                var player = Kingmaker.Game.Instance?.Player;
                if (player == null) return FreeLoveGender.Unknown;
                var entity = player.MainCharacter.Entity;
                if (entity == null) return FreeLoveGender.Unknown;
                switch (entity.Gender.ToString())
                {
                    case "Male": return FreeLoveGender.Male;
                    case "Female": return FreeLoveGender.Female;
                    default: return FreeLoveGender.Unknown;
                }
            }
            catch (Exception)
            {
                // The player may not exist yet during loading or in the main menu.
                return FreeLoveGender.Unknown;
            }
        }

        internal static void AllowCheck(string name, FreeLoveGender required, ref bool result)
        {
            if (!TtsSettings.FreeLoveEnabled || result) return;
            if (FreeLoveRules.IsRomanceCheck(name, required, PlayerGender()))
                result = true;
        }

        internal static void Rewrite(string id, ref string text)
        {
            if (!TtsSettings.FreeLoveEnabled || string.IsNullOrEmpty(text)) return;
            // Only the two localized passages with a fixed gender need rewriting.
            if (string.Equals(id, "d6ddb14975de4fbbb34a3aaa1e300d0b", StringComparison.OrdinalIgnoreCase)
                || string.Equals(id, "c3641afb60904d0ab65ba492b225bd6a", StringComparison.OrdinalIgnoreCase))
                text = FreeLoveRules.Rewrite(id, text, PlayerGender());
        }
    }

    [HarmonyPatch(typeof(PcMale), "CheckCondition")]
    internal static class FreeLoveMaleCheckPatch
    {
        private static void Postfix(PcMale __instance, ref bool __result)
            => FreeLoveRuntime.AllowCheck(__instance.name, FreeLoveGender.Male, ref __result);
    }

    [HarmonyPatch(typeof(PcFemale), "CheckCondition")]
    internal static class FreeLoveFemaleCheckPatch
    {
        private static void Postfix(PcFemale __instance, ref bool __result)
            => FreeLoveRuntime.AllowCheck(__instance.name, FreeLoveGender.Female, ref __result);
    }

    [HarmonyPatch(typeof(BlueprintCue), "get_DisplayText")]
    internal static class FreeLoveCueTextPatch
    {
        private static void Postfix(BlueprintCue __instance, ref string __result)
            => FreeLoveRuntime.Rewrite(__instance.AssetGuid, ref __result);
    }

    [HarmonyPatch(typeof(BlueprintAnswer), "get_DisplayText")]
    internal static class FreeLoveAnswerTextPatch
    {
        private static void Postfix(BlueprintAnswer __instance, ref string __result)
            => FreeLoveRuntime.Rewrite(__instance.AssetGuid, ref __result);
    }
}
