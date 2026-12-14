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
        public int DialogueVolume = 100;
        public int CutsceneVolume = 100;
        public int AmbientVolume = 100;
        public int CombatVolume = 100;
        public int MovementVolume = 100;
        private static TtsSettings current = new TtsSettings();
        public static float Volume => current.SpeechVolume / 100f;
        public static double SpeedFactor => (current.SpeechSpeed + 5) / 10.0;
        public static bool Cutscenes => current.TranslateCutscenes;
        public static bool Commands => current.TranslateCommands;
        internal static float EffectiveVolume(SpeechCategory category)
        {
            int value = category switch
            {
                SpeechCategory.Dialogue => current.DialogueVolume,
                SpeechCategory.Cutscene => current.CutsceneVolume,
                SpeechCategory.Ambient => current.AmbientVolume,
                SpeechCategory.Combat => current.CombatVolume,
                SpeechCategory.Movement => current.MovementVolume,
                _ => 100
            };
            return Volume * value / 100f;
        }
        public override void Save(UnityModManager.ModEntry entry) => Save(this, entry);
        private static int Clamp(int value) => Math.Max(0, Math.Min(100, value));
        public static void Initialize(UnityModManager.ModEntry entry)
        {
            current = Load<TtsSettings>(entry);
            current.SpeechVolume = Clamp(current.SpeechVolume);
            current.DialogueVolume = Clamp(current.DialogueVolume);
            current.CutsceneVolume = Clamp(current.CutsceneVolume);
            current.AmbientVolume = Clamp(current.AmbientVolume);
            current.CombatVolume = Clamp(current.CombatVolume);
            current.MovementVolume = Clamp(current.MovementVolume);
            current.SpeechSpeed = Math.Max(1, Math.Min(10, current.SpeechSpeed));
            entry.OnGUI = Draw;
            entry.OnSaveGUI = e => current.Save(e);
        }
        private static bool DrawVolume(string label, ref int value, bool master = false)
        {
            int old = value;
            GUILayout.Label(label + ": " + value + "%");
            value = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, 0, 100));
            if (!master) GUILayout.Label("Effektive Lautstaerke: " + Mathf.RoundToInt(current.SpeechVolume * value / 100f) + "%");
            return old != value;
        }
        private static void Draw(UnityModManager.ModEntry entry)
        {
            bool changed = DrawVolume("Masterlautstaerke", ref current.SpeechVolume, true);
            changed |= DrawVolume("Normale Dialoge", ref current.DialogueVolume);
            changed |= DrawVolume("Cutscenes", ref current.CutsceneVolume);
            changed |= DrawVolume("Umgebungsdialoge", ref current.AmbientVolume);
            changed |= DrawVolume("Kampfausrufe", ref current.CombatVolume);
            changed |= DrawVolume("Bewegungskommentare", ref current.MovementVolume);
            int speed = current.SpeechSpeed;
            bool cut = current.TranslateCutscenes, commands = current.TranslateCommands;
            GUILayout.Label("Sprechgeschwindigkeit: " + speed + " (10 = Standard)");
            current.SpeechSpeed = Mathf.RoundToInt(GUILayout.HorizontalSlider(speed, 1, 10));
            current.TranslateCutscenes = GUILayout.Toggle(cut, "Cutscenes auf Deutsch vertonen");
            current.TranslateCommands = GUILayout.Toggle(commands, "Kampf- und Bewegungsbefehle auf Deutsch vertonen");
            if (GUILayout.Button("Standardeinstellungen wiederherstellen"))
            {
                current = new TtsSettings();
                changed = true;
            }
            if (changed || speed != current.SpeechSpeed || cut != current.TranslateCutscenes || commands != current.TranslateCommands)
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
