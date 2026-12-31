using System;
using System.Collections.Generic;

namespace RogueTraderGermanTTS
{
    internal static class NativeSpeechBudget119
    {
        private static readonly HashSet<string> Excluded = new HashSet<string>(StringComparer.Ordinal)
        {
            "mio_tts_v1.onnx",
            "sopro.engine",
            "bark.engine",
            "canora.engine",
            "chatterbox.engine",
            "humaneness.engine",
            "kani.engine",
            "kittentts.engine",
            "kokorode.engine",
            "kugel.engine",
            "libra-tts.engine",
            "martin.engine",
            "ming.engine",
            "moss.engine",
            "omnivoice.engine",
            "orpheus.engine",
            "orpheussynth.engine",
            "parler.engine",
            "phonon.engine",
            "voxcpm.engine",
            "voxtral.engine",
            "zonos.engine",
        };
        internal static bool IsExcluded(string model) => Excluded.Contains(model) || NativeVoiceQuality119.IsRejectedModel(model);
    }
}
