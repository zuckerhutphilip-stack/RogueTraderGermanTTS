using System;
using System.Diagnostics;
using UnityEngine;
using UnityModManagerNet;

namespace RogueTraderGermanTTS
{
    public sealed class TtsSettings : UnityModManager.ModSettings
    {
        public int SpeechVolume = 100;
        public int SpeechSpeed = 10;
        public bool TranslateCutscenes = true;
        public bool TranslateCommands = true;
        private static TtsSettings current = new TtsSettings();
        public static float Volume => current.SpeechVolume / 100f;
        public static double SpeedFactor => (current.SpeechSpeed + 5) / 10.0;
        public static bool Cutscenes => current.TranslateCutscenes;
        public static bool Commands => current.TranslateCommands;
        public override void Save(UnityModManager.ModEntry entry) => Save(this, entry);
        public static void Initialize(UnityModManager.ModEntry entry)
        {
            current = Load<TtsSettings>(entry);
            current.SpeechVolume = Math.Max(0, Math.Min(100, current.SpeechVolume));
            current.SpeechSpeed = Math.Max(1, Math.Min(10, current.SpeechSpeed));
            entry.OnGUI = Draw;
            entry.OnSaveGUI = e => current.Save(e);
        }
        private static void Draw(UnityModManager.ModEntry entry)
        {
            int volume = current.SpeechVolume, speed = current.SpeechSpeed;
            bool cut = current.TranslateCutscenes, commands = current.TranslateCommands;
            GUILayout.Label("Sprachlautstaerke: " + volume + "%");
            current.SpeechVolume = Mathf.RoundToInt(GUILayout.HorizontalSlider(volume, 0, 100));
            GUILayout.Label("Sprechgeschwindigkeit: " + speed + " (10 = Standard)");
            current.SpeechSpeed = Mathf.RoundToInt(GUILayout.HorizontalSlider(speed, 1, 10));
            current.TranslateCutscenes = GUILayout.Toggle(cut, "Cutscenes auf Deutsch vertonen");
            current.TranslateCommands = GUILayout.Toggle(commands, "Kampf- und Bewegungsbefehle auf Deutsch vertonen");
            if (GUILayout.Button("Standardeinstellungen wiederherstellen"))
            {
                current.SpeechVolume = 100; current.SpeechSpeed = 10;
                current.TranslateCutscenes = true; current.TranslateCommands = true;
            }
            if (volume != current.SpeechVolume || speed != current.SpeechSpeed || cut != current.TranslateCutscenes || commands != current.TranslateCommands)
                current.Save(entry);
        }
    }
    internal static class CutsceneContext
    {
        internal static bool IsActive()
        {
            var frames = new StackTrace(false).GetFrames();
            if (frames == null) return false;
            foreach (var frame in frames)
            {
                var name = frame.GetMethod()?.DeclaringType?.FullName ?? "";
                if (name.StartsWith("Kingmaker.AreaLogic.Cutscenes.", StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }
}
