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
        public string NarratorProfile = "";
        public bool AssignAdditionalVoices = false;
        public bool ShowAreaProgress = true;
        internal static bool AreaProgressVisible => current.ShowAreaProgress;
        public bool FreeLove = false;
        internal static bool FreeLoveEnabled => current.FreeLove;
        public string ScyllaGenderOverrides = "";
        internal static string VoiceGender(string id,string fallback)
        {
            if(!id.StartsWith("scyllasband_",StringComparison.Ordinal))return fallback;
            foreach(string item in (current.ScyllaGenderOverrides??"").Split(';'))
            {
                string[] pair=item.Split('=');
                if(pair.Length==2 && pair[0]==id && (pair[1]=="female" || pair[1]=="male"))return pair[1];
            }
            return fallback;
        }
        private static void CycleScyllaGender(string id)
        {
            string value=VoiceGender(id,"unknown");
            var entries=new System.Collections.Generic.List<string>();
            foreach(string item in (current.ScyllaGenderOverrides??"").Split(';'))
                if(item.Length!=0 && !item.StartsWith(id+"=",StringComparison.Ordinal))entries.Add(item);
            if(value=="unknown")entries.Add(id+"=female");
            else if(value=="female")entries.Add(id+"=male");
            current.ScyllaGenderOverrides=string.Join(";",entries);
        }

        internal static string Narrator => current.NarratorProfile ?? "";
        private static int previewIndex, emotionIndex, styleIndex;
        private static readonly string[] Emotions = { "neutral", "happy", "excited", "sad", "angry", "fearful", "surprised", "disgusted" };
        private static readonly string[] Labels = { "Neutral", "Fröhlich", "Aufgeregt", "Traurig", "Wütend", "Ängstlich", "Überrascht", "Angewidert" };
        private static string ProfileLabel(string id) =>
            id.StartsWith("bluetts_",StringComparison.Ordinal) ? "BlueTTS · "+id.Substring(8).Replace('_',' ') :
            id.StartsWith("scyllasband_",StringComparison.Ordinal) ? "Scylla’s Band · "+id.Substring(12).Replace('_',' ') :
            id=="css_de_css10" ? "CSS10 · Deutsch" :
            id=="phonon_de_default" ? "Phonon · Deutsch" :
            id=="kani_Bert" ? "Kani · Bert" :
            id.StartsWith("moss_",StringComparison.Ordinal) ? "MOSS · "+id.Substring(5) :
            id.StartsWith("humaneness_",StringComparison.Ordinal) ? "Humaneness · "+id.Substring(11) :
            id.StartsWith("reverb_de_",StringComparison.Ordinal) ? "Reverb · Deutsch "+(id.Contains("_female_")?"weiblich":"männlich") :
            id.StartsWith("kugel_",StringComparison.Ordinal) ? "KugelAudio · "+id.Substring(6) :
            id.StartsWith("parler_",StringComparison.Ordinal) ? "Parler · "+id.Substring(7) :
            id.StartsWith("bark_de_speaker_",StringComparison.Ordinal) ? "Bark · Deutsch "+id.Substring(16) :
            id.StartsWith("voxtral_de_",StringComparison.Ordinal) ? "Voxtral · Deutsch "+(id.EndsWith("_female",StringComparison.Ordinal)?"weiblich":"männlich") :
            id.StartsWith("zonos_",StringComparison.Ordinal) ? "ZONOS3 Mini · "+id.Substring(6) :
            id.StartsWith("orpheus_",StringComparison.Ordinal) ? "Orpheus Natural · "+id.Substring(8) :
            id.StartsWith("orpheussynth_",StringComparison.Ordinal) ? "Orpheus Synthetic · "+id.Substring(13) :
            id;

        private static int NextPack(string[] ids,int index,int direction)
        {
            string key=ids[index].Split('_')[0];
            do {
                index=(index+direction+ids.Length)%ids.Length;
                if(index==0 && direction>0)break;
                if(index==ids.Length-1 && direction<0)break;
            } while(ids[index].Split('_')[0]==key);
            string target=ids[index].Split('_')[0];
            while(index>0 && ids[index-1].Split('_')[0]==target)index--;
            return index;
        }
        private static bool DrawVoicePacks()
        {
            var ids = Main.Service?.OptionalProfiles;
            if (ids == null || ids.Length == 0) return false;
            GUILayout.Label("Zusätzliche Stimmen · " + ids.Length + " Profile");
            previewIndex=Math.Min(previewIndex,ids.Length-1);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Vorheriges Paket"))previewIndex=NextPack(ids,previewIndex,-1);
            if(GUILayout.Button("Nächstes Paket"))previewIndex=NextPack(ids,previewIndex,1);
            GUILayout.EndHorizontal();
            Hint("Die Paket-Tasten wechseln das Sprachsystem. Mit Zurück, Weiter oder dem Regler wählst du ein einzelnes Profil.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Zurück")) previewIndex = (previewIndex + ids.Length - 1) % ids.Length;
            previewIndex = (int)GUILayout.HorizontalSlider(previewIndex,0,ids.Length-1);
            if (GUILayout.Button("Weiter")) previewIndex = (previewIndex + 1) % ids.Length;
            GUILayout.EndHorizontal();
            var id = ids[previewIndex];
            bool genderChanged=false;
            if(id.StartsWith("scyllasband_",StringComparison.Ordinal))
            {
                string g=VoiceGender(id,"unknown");
                if(GUILayout.Button("Stimmenzuordnung · "+(g=="female"?"weiblich":g=="male"?"männlich":"unbekannt")))
                {CycleScyllaGender(id);genderChanged=true;}
            }

            if(id.StartsWith("kugel_",StringComparison.Ordinal))
                GUILayout.Label("Experimentell · Vulkan · 5,7 GB Modellgröße plus Speicher für die Synthese");
            if(id.StartsWith("orpheus",StringComparison.Ordinal))
                GUILayout.Label("Experimentell · Vulkan · ca. 3,5 GB Grafikspeicher je Modell plus Arbeitsspeicher für die Synthese");
            bool tiny = id.StartsWith("tinyvoca_",StringComparison.Ordinal);
            bool experimental = id.StartsWith("tinytts_",StringComparison.Ordinal);
            var styles=Main.Service!.TinyStyles;
            if(experimental) {
                GUILayout.Label("Tiny-TTS · experimentelle Lautumsetzung und Audiorekonstruktion");
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Stil zurück"))styleIndex=(styleIndex+styles.Length-1)%styles.Length;
                styleIndex=(int)GUILayout.HorizontalSlider(styleIndex,0,styles.Length-1);
                if(GUILayout.Button("Stil weiter"))styleIndex=(styleIndex+1)%styles.Length;
                GUILayout.Label(NativeTinyExpressionLexicon119.Describe(styles[styleIndex]));
                GUILayout.EndHorizontal();
            }
            GUILayout.BeginHorizontal();
            GUILayout.Label(ProfileLabel(id));
            if (tiny && GUILayout.Button("Ausdruck · "+Labels[emotionIndex])) emotionIndex=(emotionIndex+1)%Emotions.Length;
            if (GUILayout.Button("Probehören"))
                TtsPlayback.Begin(new System.Collections.Generic.List<Segment> {
                    new Segment { Speaker="Stimmprobe", ProfileId=id, PreviewEmotion=experimental?styles[styleIndex]:Emotions[tiny?emotionIndex:0],
                        Text="Der Kapitän wartet auf Ihren Bericht. Willkommen an Bord!" } });
            GUILayout.EndHorizontal();
            Hint("Probehören spielt einen Beispielsatz mit der gewählten Stimme und, sofern verfügbar, dem gewählten Ausdruck ab.");
            var old=Narrator;
            GUILayout.Label("Erzähler · " + (Array.IndexOf(ids,old)<0 ? "Standard" : ProfileLabel(old)));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Als Erzähler verwenden")) current.NarratorProfile=id;
            if (GUILayout.Button("Standard wiederherstellen")) current.NarratorProfile="";
            GUILayout.EndHorizontal();
            Hint("Als Erzähler verwenden legt das Profil für Erzählertexte fest. Standard wiederherstellen verwendet Reverb · Deutsch männlich, bei fehlendem Reverb Thorsten.");
            return genderChanged || old!=Narrator;
        }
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
        public int AmbientFrequency = 100;
        public int CombatVolume = 100;
        public int CombatFrequency = 100;
        public int MovementVolume = 100;
        public int MovementFrequency = 100;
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
        internal static int AmbientSpeechFrequency => Clamp(current.AmbientFrequency);
        internal static int CombatSpeechFrequency => Clamp(current.CombatFrequency);
        internal static int MovementSpeechFrequency => Clamp(current.MovementFrequency);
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
            current.AmbientFrequency = Clamp(current.AmbientFrequency);
            current.CombatVolume = Clamp(current.CombatVolume);
            current.CombatFrequency = Clamp(current.CombatFrequency);
            current.MovementVolume = Clamp(current.MovementVolume);
            current.MovementFrequency = Clamp(current.MovementFrequency);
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
            GUILayout.Label("Sprechtempo: " + ((speed + 5) / 10f).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " ×");
            speed = Mathf.RoundToInt(GUILayout.HorizontalSlider(speed, 1, 10));
            Hint("1,0 × entspricht dem Grundtempo. Kleinere Werte sprechen langsamer, größere schneller.");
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
        private static int settingsPage;
        private static readonly string[] SettingsPages = {
            "Allgemein", "Lautstärke und Tempo", "NPC-Kommentare", "Stimmen", "Sprachverarbeitung"
        };

        private static void Hint(string text)
        {
            var style = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 12 };
            style.normal.textColor = new Color(0.73f, 0.73f, 0.73f);
            GUILayout.Label(text, style);
        }

        private static bool DrawFrequency(string title, string description, ref int value)
        {
            Heading(title, description);
            int old = value;
            GUILayout.Label("Häufigkeit: " + value + " %");
            value = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, 0, 100));
            Hint("0 % unterdrückt diese Kommentare samt Sprechblase. 100 % lässt alle verfügbaren Kommentare zu.");
            return old != value;
        }

        private static bool DrawLanguageSettings()
        {
            bool changed = false;
            Heading("Sprachverarbeitung", "Prüft Aussprache, Grammatik und Kontext vor der Sprachausgabe. Die automatische Stufe berücksichtigt die Auslastung.");
            int oldMode = current.AnalysisMode119;
            current.AnalysisMode119 = GUILayout.SelectionGrid(AnalysisMode,
                new[] { "Automatisch", "Voll", "Reduziert", "Minimal", "Aus" }, 1);
            string[] explanations = {
                "Automatisch wählt die Analysetiefe passend zur verfügbaren Leistung.",
                "Voll erlaubt die umfangreichste verfügbare Analyse.",
                "Reduziert begrenzt die Analysetiefe und spart Rechenzeit.",
                "Minimal verwendet die kleinste aktive Analysetiefe.",
                "Aus überspringt die zusätzliche Analyse. Grundlegende Aussprachekorrekturen bleiben aktiv."
            };
            Hint(explanations[AnalysisMode]);
            changed |= oldMode != current.AnalysisMode119;
            if (Main.Service != null)
            {
                Hint(Main.Service.Status119);
                if (Main.Service.Failed119 && current.AnalysisMode119 != 4 &&
                    GUILayout.Button("Sprachverarbeitung erneut vorbereiten"))
                    Main.Service.Retry119();
            }
            GUILayout.Space(8);
            bool oldDiagnostics = current.Diagnostics119;
            current.Diagnostics119 = GUILayout.Toggle(oldDiagnostics, "Technisches Sprachprotokoll");
            Hint("Schreibt technische Laufzeitwerte ohne Dialogtext ins Protokoll. Hilft bei der Fehlersuche.");
            changed |= oldDiagnostics != current.Diagnostics119;

            return changed;
        }

        private static void Draw(UnityModManager.ModEntry entry)
        {
            GUILayout.Space(6);
            GUILayout.Label("Rogue Trader German TTS · Einstellungen");
            settingsPage = GUILayout.SelectionGrid(settingsPage, SettingsPages, 3);
            GUILayout.Space(8);
            bool changed = false;
            int oldMode = current.AnalysisMode119;
            switch (settingsPage)
            {
                case 0:
                    Heading("Allgemein", "Grundlegende Funktionen der Mod.");
                    if (Main.Service != null)
                    {
                        long used = Main.Service.AudioCacheUsed / (long)AudioCacheBudget119.MiB;
                        long limit = Main.Service.AudioCacheLimit / (long)AudioCacheBudget119.MiB;
                        GUILayout.Label("Audio-Zwischenspeicher · " + used + " / " + limit + " MiB");
                        Hint("Passt sich automatisch dem freien Arbeitsspeicher an und wird beim Gebietswechsel geleert.");
                    }
                    changed |= DrawVolume("Gesamtlautstärke", ref current.SpeechVolume, true);
                    bool oldProgress=current.ShowAreaProgress;
                    current.ShowAreaProgress=GUILayout.Toggle(oldProgress,"Gebiets-Ladebalken anzeigen");
                    Hint("Zeigt die Vorbereitung im Ladebildschirm und im Spiel. Die Vorbereitung läuft auch bei ausgeblendeter Anzeige weiter.");
                    changed |= oldProgress!=current.ShowAreaProgress;
                    GUILayout.Space(8);
                    bool oldLove = current.FreeLove;
                    current.FreeLove = GUILayout.Toggle(oldLove, "Freie Liebe");
                    Hint("Erlaubt männlichen Figuren die Romanze mit Heinrix und weiblichen Figuren die Romanze mit Cassia. Passende hinterlegte Textstellen werden angepasst.");
                    changed |= oldLove != current.FreeLove;
                    GUILayout.Space(8);
                    bool cut = current.TranslateCutscenes, commands = current.TranslateCommands;
                    current.TranslateCutscenes = GUILayout.Toggle(cut, "Zwischensequenzen auf Deutsch vertonen");
                    Hint("Aktiviert die deutsche Sprachausgabe für unterstützte Zwischensequenzen.");
                    current.TranslateCommands = GUILayout.Toggle(commands, "Kampf- und Bewegungsbefehle vertonen");
                    Hint("Aktiviert die Sprachausgabe für entsprechende Befehlsreaktionen. Ihre Häufigkeit lässt sich unter NPC-Kommentare einstellen.");
                    changed |= cut != current.TranslateCutscenes || commands != current.TranslateCommands;
                    GUILayout.Space(12);
                    if (GUILayout.Button("Alle Standardeinstellungen wiederherstellen"))
                    {
                        current = new TtsSettings();
                        Migrate119(current);
                        current.DialogueSpeed = current.CutsceneSpeed = current.AmbientSpeed =
                            current.CombatSpeed = current.MovementSpeed = 10;
                        changed = true;
                    }
                    Hint("Setzt die Einstellungen dieser Mod zurück.");
                    break;
                case 1:
                    changed |= DrawCategory("Dialoge", "Gespräche mit Figuren und Erzählertexte.", ref current.DialogueVolume, ref current.DialogueSpeed);
                    changed |= DrawCategory("Zwischensequenzen", "Sprachausgabe während filmischer Sequenzen.", ref current.CutsceneVolume, ref current.CutsceneSpeed);
                    changed |= DrawCategory("Umgebung", "Spontane Gespräche und Kommentare in der Spielwelt.", ref current.AmbientVolume, ref current.AmbientSpeed);
                    changed |= DrawCategory("Kampf", "Ausrufe während des Kampfes.", ref current.CombatVolume, ref current.CombatSpeed);
                    changed |= DrawCategory("Bewegung", "Reaktionen auf Bewegungs- und Steuerungsbefehle.", ref current.MovementVolume, ref current.MovementSpeed);
                    break;
                case 2:
                    Heading("Spontane Stimmen", "Die Regler bestimmen, wie häufig verfügbare Kommentare einschließlich ihrer Sprechblasen erscheinen.");
                    Hint("Während wichtiger Dialoge werden störende Hintergrundstimmen und ihre Sprechblasen automatisch unterdrückt.");
                    changed |= DrawFrequency("Umgebung", "Gespräche und Bemerkungen in der Spielwelt.", ref current.AmbientFrequency);
                    changed |= DrawFrequency("Kampf", "Spontane Ausrufe während eines Kampfes.", ref current.CombatFrequency);
                    changed |= DrawFrequency("Bewegung", "Kommentare zu Bewegungs- und Steuerungsbefehlen.", ref current.MovementFrequency);
                    break;
                case 3:
                    Heading("Stimmen und Erzähler", "Höre Stimmen an und wähle bei Bedarf einen Erzähler.");
                    changed |= DrawVoicePacks();
                    if (Main.Service?.OptionalProfiles.Length == 0) Hint("Es sind derzeit keine zusätzlichen Stimmen verfügbar.");
                    break;
                case 4:
                    changed |= DrawLanguageSettings();
                    break;
            }
            if (oldMode != current.AnalysisMode119) Main.Service?.Configure119(AnalysisMode);
            if (changed) current.Save(entry);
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
