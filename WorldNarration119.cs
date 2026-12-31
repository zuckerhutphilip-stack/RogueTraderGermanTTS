using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Kingmaker.Controllers.Dialog;
using Kingmaker.DialogSystem.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View.MapObjects;

namespace RogueTraderGermanTTS
{
    internal static class WorldNarration119
    {
        [ThreadStatic] private static int interactionDepth;
        private static readonly PropertyInfo? MapObject = AccessTools.Property(typeof(DialogController), "MapObject");
        internal static void Enter() => interactionDepth++;
        internal static void Leave() => interactionDepth = Math.Max(0, interactionDepth - 1);
        internal static bool IsInteractionBark(object? entity) => entity is MapObjectEntity || interactionDepth > 0;

        // Explicit unit speakers keep their own voices, even in a world interaction.
        internal static bool IsWorldCue(bool world, BlueprintCue cue)
        {
            if (!world) return false;
            var speaker = cue.Speaker;
            return cue.IsNarratorText || speaker == null || speaker.NoSpeaker ||
                (speaker.SpeakerPortrait == null && speaker.Blueprint == null);
        }

        internal static bool IsWorldCue(DialogController controller, BlueprintCue cue)
        {
            try { return IsWorldCue(MapObject?.GetValue(controller) != null && controller.FirstSpeaker == null, cue); }
            catch (Exception) { return false; }
        }

        internal static bool IsWorldBark(object? entity, bool hasExplicitName) =>
            entity is MapObjectEntity || (interactionDepth > 0 && entity == null && !hasExplicitName);
    }

    [HarmonyPatch]
    internal static class WorldInteractionScope119
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var type in new[] { typeof(InteractionBarkPart), typeof(InteractionActionPart),
                typeof(InteractionDialogPart), typeof(InteractionSkillCheckPart) })
            {
                var method = AccessTools.DeclaredMethod(type, "OnInteract");
                if (method != null) yield return method;
            }
        }
        private static void Prefix() => WorldNarration119.Enter();
        private static void Finalizer() => WorldNarration119.Leave();
    }
}
