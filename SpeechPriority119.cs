namespace RogueTraderGermanTTS
{
    internal static class SpeechPriority119
    {
        internal static int Of(Segment segment) => segment.Category switch
        {
            SpeechCategory.Cutscene => 400,
            SpeechCategory.Dialogue => segment.Speaker == "Erzaehler" ? 200 : 300,
            SpeechCategory.Ambient => 100,
            _ => 50
        };
    }
}
