using System;
using UnityEngine;

namespace RogueTraderGermanTTS
{
    // Independent of the game's loading screen and its input controls.
    public sealed class AreaWarmOverlay119 : MonoBehaviour
    {
        private static GameObject? overlay;
        private GUIStyle? title, detail;

        internal static void Create()
        {
            if (overlay != null) return;
            overlay = new GameObject("GermanTTS-Gebietsanzeige");
            UnityEngine.Object.DontDestroyOnLoad(overlay);
            overlay.AddComponent<AreaWarmOverlay119>();
        }

        internal static void DestroyOverlay()
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
        }

        private static void Fill(Rect rect, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnGUI()
        {
            if(!TtsSettings.AreaProgressVisible)return;
            var state = AreaSpeechWarmup119.DisplayState();
            if (!state.Visible || Event.current.type != EventType.Repaint) return;
            int oldDepth = GUI.depth;
            Color oldColor = GUI.color;
            try
            {
                GUI.depth = -10000;
                GUI.color = Color.white;
                if (title == null) title = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }
                };
                if (detail == null) detail = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12, normal = { textColor = new Color(.82f, .87f, .92f) }
                };
                float scale = Mathf.Clamp(Screen.width / 1920f, .75f, 1.5f);
                float width = Mathf.Min(Screen.width - 24f, 500f * scale);
                float height = 82f * scale, x = (Screen.width - width) / 2f, y = 12f * scale;
                Fill(new Rect(x, y, width, height), new Color(.055f, .075f, .10f, .94f));
                float pad = 12f * scale;
                GUI.Label(new Rect(x + pad, y + 2f * scale, width - 2 * pad, 23f * scale),
                    "Sprachvorbereitung des Gebiets", title);
                string text = state.Total + (state.Discovering ? " bisher erkannt" : " Texte erkannt") +
                    " · " + state.Cached + " im Cache";
                GUI.Label(new Rect(x + pad, y + 23f * scale, width - 2 * pad, 20f * scale), text, detail);
                bool complete = !state.Discovering && state.Cached == state.Total;
                string status = complete ? "Erkannte Texte im Cache" :
                    state.WaitingForEntry ? "Spiel kann betreten werden" : "Läuft im Hintergrund";
                if(state.Errors>0)status="Vorbereitung · "+state.Errors+" Fehler";
                if(!state.Discovering && !complete && state.Processed>=state.Total && !state.CachePaused)
                    status="Erfassung beendet · Cache unvollständig";
                if (state.CachePaused) status += " · Cachegrenze erreicht";
                GUI.Label(new Rect(x + pad, y + 42f * scale, width - 2 * pad, 18f * scale), status, detail);
                var bar = new Rect(x + pad, y + 65f * scale, width - 2 * pad, 8f * scale);
                Fill(bar, new Color(.18f, .23f, .29f, 1f));
                var green = new Color(.26f, .76f, .55f, 1f);
                if (state.Discovering)
                {
                    float span = bar.width * .22f;
                    float offset = (Mathf.Sin(Time.realtimeSinceStartup * 2f) + 1f) * .5f * (bar.width - span);
                    Fill(new Rect(bar.x + offset, bar.y, span, bar.height), green);
                }
                else
                {
                    float fraction = state.Total == 0 ? 1f : Mathf.Clamp01((float)state.Cached / state.Total);
                    if (fraction > 0) Fill(new Rect(bar.x, bar.y, bar.width * fraction, bar.height), green);
                }
            }
            catch (Exception ex)
            {
                Main.ModEntry.Logger.Log("[AREA-OVERLAY] " + ex.GetType().Name);
                enabled = false;
            }
            finally { GUI.depth = oldDepth; GUI.color = oldColor; }
        }
    }
}
