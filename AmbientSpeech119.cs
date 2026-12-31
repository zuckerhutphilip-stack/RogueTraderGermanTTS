using System;
using HarmonyLib;
using Kingmaker.Controllers.Dialog;

namespace RogueTraderGermanTTS
{
    internal static class AmbientSpeechGate119
    {
        private static readonly Random Random = new Random();
        private static readonly object Sync = new object();

        // Use a separate random source so the game's random sequence stays unchanged.
        internal static bool Accept(int frequency)
        {
            if (frequency <= 0) return false;
            if (frequency >= 100) return true;
            lock (Sync) return AcceptAt(frequency, Random.Next(100));
        }

        internal static bool AcceptAt(int frequency, int roll) =>
            frequency >= 100 || (frequency > 0 && roll >= 0 && roll < 100 && roll < frequency);
    }

    internal static class DialogSpeechGuard119
    {
        private static DialogController? controller;

        // The game keeps Dialog set during answer selection and between cues.
        internal static bool IsOpen => controller != null && controller.Dialog != null;

        internal static void Track(DialogController current)
        {
            if (current.Dialog == null) return;
            controller = current;
            BarkAudio.StopLowPriority();
        }

        internal static void ForgetIfClosed(DialogController current)
        {
            if (ReferenceEquals(controller, current) && current.Dialog == null) controller = null;
        }
    }

    [HarmonyPatch(typeof(DialogController), "StartScheduledDialogImmediately")]
    internal static class DialogSpeechStart119
    {
        private static void Postfix(DialogController __instance) => DialogSpeechGuard119.Track(__instance);
    }
}
