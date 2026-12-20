using System;
using System.Diagnostics;
using UnityEngine;
using UnityModManagerNet;

namespace RogueTraderGermanTTS
{
    public sealed class TtsSettings : UnityModManager.ModSettings
    {
        public int AnalysisMode119 = 0;
        public int ProductionSettings119Version = 0;
        public bool Diagnostics119 = false;
        internal static bool Diagnostics => current.Diagnostics119;
        internal static int AnalysisMode => Math.Max(0, Math.Min(4, current.AnalysisMode119));
        public int SpeechVolume = 100;
        public int SpeechSpeed = 10; // Legacy migration
        public int DialogueSpeed = 0;
        public int CutsceneSpeed = 0;
        public int AmbientSpeed = 0;
        public int CombatSpeed = 0;
        public int MovementSpeed = 0;
        public bool TranslateCutscenes = true;
        public bool TranslateCommands = true;
        public int DialogueVolume = 100;
        public int CutsceneVolume = 100;
        public int AmbientVolume = 100;
        public int CombatVolume = 100;
        public int MovementVolume = 100;
        private static TtsSettings current = new TtsSettings();
        public static float Volume => current.SpeechVolume / 100f;
        private static int ClampSpeed(int value) => Math.Max(1, Math.Min(10, value));
        internal static float EffectiveSpeed(SpeechCategory category)
        {
            int value = category switch
            {
                SpeechCategory.Dialogue => current.DialogueSpeed,
                SpeechCategory.Cutscene => current.CutsceneSpeed,
                SpeechCategory.Ambient => current.AmbientSpeed,
                SpeechCategory.Combat => current.CombatSpeed,
                SpeechCategory.Movement => current.MovementSpeed,
                _ => current.SpeechSpeed
            };
            return (ClampSpeed(value == 0 ? current.SpeechSpeed : value) + 5) / 10f;
        }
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
            bool migrated = current.ProductionSettings119Version < 1;
            Migrate119(current);
            current.SpeechVolume = Clamp(current.SpeechVolume);
            current.DialogueVolume = Clamp(current.DialogueVolume);
            current.CutsceneVolume = Clamp(current.CutsceneVolume);
            current.AmbientVolume = Clamp(current.AmbientVolume);
            current.CombatVolume = Clamp(current.CombatVolume);
            current.MovementVolume = Clamp(current.MovementVolume);
            current.SpeechSpeed = Math.Max(1, Math.Min(10, current.SpeechSpeed));
            current.DialogueSpeed = ClampSpeed(current.DialogueSpeed == 0 ? current.SpeechSpeed : current.DialogueSpeed);
            current.CutsceneSpeed = ClampSpeed(current.CutsceneSpeed == 0 ? current.SpeechSpeed : current.CutsceneSpeed);
            current.AmbientSpeed = ClampSpeed(current.AmbientSpeed == 0 ? current.SpeechSpeed : current.AmbientSpeed);
            current.CombatSpeed = ClampSpeed(current.CombatSpeed == 0 ? current.SpeechSpeed : current.CombatSpeed);
            current.MovementSpeed = ClampSpeed(current.MovementSpeed == 0 ? current.SpeechSpeed : current.MovementSpeed);
            entry.OnGUI = Draw;
            entry.OnSaveGUI = e => current.Save(e);
            if (migrated) { try { current.Save(entry); } catch (Exception ex) { entry.Logger.Log("Sprachverarbeitung: Einstellungen konnten nicht gespeichert werden (" + ex.GetType().Name + ")."); } }
        }
        private static bool DrawVolume(string label, ref int value, bool master = false)
        {
            int old = value;
            GUILayout.Label(label + ": " + value + "%");
            value = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, 0, 100));
            if (!master) GUILayout.Label("Effektive Lautstärke: " + Mathf.RoundToInt(current.SpeechVolume * value / 100f) + "%");
            return old != value;
        }
        private static void Heading(string title, string description)
        {
            GUILayout.Space(8);
            var heading = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
            heading.normal.textColor = new Color(0.62f, 0.72f, 0.78f);
            GUILayout.Label(title, heading);
            var hint = new GUIStyle(GUI.skin.label) { fontSize = Math.Max(10, GUI.skin.label.fontSize > 0 ? GUI.skin.label.fontSize - 2 : 12), wordWrap = true };
            hint.normal.textColor = new Color(0.73f, 0.73f, 0.73f);
            GUILayout.Label(description, hint);
        }
        private static bool DrawCategory(string title, string description, ref int volume, ref int speed)
        {
            Heading(title, description);
            bool changed = DrawVolume("Lautstärke", ref volume);
            int old = speed;
            GUILayout.Label("Sprechgeschwindigkeit: " + speed + " (10 = Standard)");
            speed = Mathf.RoundToInt(GUILayout.HorizontalSlider(speed, 1, 10));
            return changed || old != speed;
        }
        internal static void Migrate119(TtsSettings settings)
        {
            // Previous values came from internal tests. Keep all other preferences.
            if (settings.ProductionSettings119Version < 1)
            {
                settings.AnalysisMode119 = 0;
                settings.ProductionSettings119Version = 1;
            }
            settings.AnalysisMode119 = Math.Max(0, Math.Min(4, settings.AnalysisMode119));
        }
        private static void Draw(UnityModManager.ModEntry entry)
        {
            Heading("Allgemeine Einstellungen", "Regelt die Gesamtlautstärke aller Sprachausgaben.");
            bool changed = DrawVolume("Masterlautstärke", ref current.SpeechVolume, true);
            changed |= DrawCategory("Normale Dialoge", "Gespräche mit Charakteren und Erzählertexte.", ref current.DialogueVolume, ref current.DialogueSpeed);
            changed |= DrawCategory("Cutscenes", "Sprachausgabe während Zwischensequenzen.", ref current.CutsceneVolume, ref current.CutsceneSpeed);
            changed |= DrawCategory("Umgebungsdialoge", "Automatische Gespräche und Kommentare in der Spielwelt.", ref current.AmbientVolume, ref current.AmbientSpeed);
            changed |= DrawCategory("Kampfausrufe", "Ausrufe und Sprachkommentare während eines Kampfes.", ref current.CombatVolume, ref current.CombatSpeed);
            changed |= DrawCategory("Bewegungskommentare", "Sprachreaktionen auf Bewegungs- und Steuerungsbefehle.", ref current.MovementVolume, ref current.MovementSpeed);
            int oldMode = current.AnalysisMode119;
            Heading("Sprachverarbeitung", "Automatisch passt die Analyse an die Auslastung an. Aus verwendet die bisherige Sprachausgabe.");
            current.AnalysisMode119 = GUILayout.SelectionGrid(AnalysisMode, new[]{"Automatisch", "Voll", "Reduziert", "Minimal", "Aus"}, 1);
            changed |= oldMode != current.AnalysisMode119;
            if (Main.Service != null)
            {
                GUILayout.Label(Main.Service.Status119);
                if (Main.Service.Failed119 && current.AnalysisMode119 != 4 && GUILayout.Button("Sprachverarbeitung erneut vorbereiten"))
                    Main.Service.Retry119();
            }
            bool oldDiagnostics = current.Diagnostics119;
            current.Diagnostics119 = GUILayout.Toggle(oldDiagnostics, "Technisches Sprachprotokoll (ohne Dialogtext)");
            changed |= oldDiagnostics != current.Diagnostics119;
            Heading("Weitere Einstellungen", "Geschwindigkeitsänderungen gelten ab der nächsten neu angeforderten Sprachausgabe.");
            bool cut = current.TranslateCutscenes, commands = current.TranslateCommands;
            current.TranslateCutscenes = GUILayout.Toggle(cut, "Cutscenes auf Deutsch vertonen");
            current.TranslateCommands = GUILayout.Toggle(commands, "Kampf- und Bewegungsbefehle auf Deutsch vertonen");
            if (GUILayout.Button("Standardeinstellungen wiederherstellen"))
            {
                current = new TtsSettings();
                Migrate119(current);
                current.DialogueSpeed = 10;
                current.CutsceneSpeed = 10;
                current.AmbientSpeed = 10;
                current.CombatSpeed = 10;
                current.MovementSpeed = 10;
                changed = true;
            }
            if (oldMode != current.AnalysisMode119) Main.Service?.Configure119(AnalysisMode);
            if (changed || cut != current.TranslateCutscenes || commands != current.TranslateCommands)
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
