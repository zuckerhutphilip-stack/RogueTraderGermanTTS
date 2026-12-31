namespace RogueTraderGermanTTS
{
    internal sealed class SpeechAudio119
    {
        internal readonly float[] Samples;
        internal readonly int SampleRate, PauseAfterMs;
        internal readonly bool IsNormalized;
        internal SpeechAudio119(float[] samples,int rate,bool normalized=false,int pauseAfterMs=0)
        { Samples=samples; SampleRate=rate; IsNormalized=normalized; PauseAfterMs=pauseAfterMs; }
    }
}
