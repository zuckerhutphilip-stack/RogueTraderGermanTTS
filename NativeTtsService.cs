using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeTtsService : IDisposable
    {
        private readonly NativeVoiceData data;
        private readonly NativeVoiceAssignment assignment;
        private readonly NativeModelManager models;
        private readonly NativeSynthesisQueue queue;

        internal NativeTtsService(string root)
        {
            data = new NativeVoiceData(root);
            assignment = new NativeVoiceAssignment(data);
            models = new NativeModelManager(root);
            queue = new NativeSynthesisQueue();
        }

        internal Task<TtsResult> FetchAsync(Segment segment, float speed,
            SynthesisPriority priority, CancellationToken token = default)
        {
            // Capture the request before handing it to the worker.
            string name = segment.Speaker, gender = segment.Gender;
            string character = segment.CharacterId, text = segment.Text;
            string group = segment.SpeechGroup, category = segment.EventCategory;
            string? explicitProfile = segment.ProfileId;
            return queue.Enqueue(() =>
            {
                try
                {
                    token.ThrowIfCancellationRequested();
                    string resolved = data.ResolveText(text, group, category);
                    if (resolved.Length == 0 || resolved.Length > 10000)
                        throw new ArgumentException("Invalid text length");
                    string profile = name == "Erzaehler" ? assignment.Assign("__narrator__") :
                        explicitProfile ?? assignment.Assign(character, gender, name);
                    var voice = data.SelectVoice(profile);
                    resolved = data.Normalize(resolved, voice.Model);
                    token.ThrowIfCancellationRequested();
                    var audio = models.Synthesize(voice.Model, resolved, voice.SpeakerId, speed);
                    token.ThrowIfCancellationRequested();
                    return new TtsResult { Audio = EncodeWave(audio), Profile = profile };
                }
                catch (Exception ex) { return new TtsResult { Error = ex.ToString() }; }
            }, priority, token);
        }

        private static byte[] EncodeWave(NativePiper.Audio audio)
        {
            int size = checked(audio.Samples.Length * 2);
            float peak = 0;
            foreach (float sample in audio.Samples) peak = Math.Max(peak, Math.Abs(sample));
            float gain = peak > 0 ? 0.95f / peak : 1f;
            using (var stream = new MemoryStream(checked(size + 44)))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(0x46464952); writer.Write(checked(size + 36));
                writer.Write(0x45564157); writer.Write(0x20746D66);
                writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(audio.SampleRate); writer.Write(checked(audio.SampleRate * 2));
                writer.Write((short)2); writer.Write((short)16);
                writer.Write(0x61746164); writer.Write(size);
                foreach (float sample in audio.Samples)
                    writer.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, sample * gain)) * 32767f));
                writer.Flush();
                return stream.ToArray();
            }
        }

        public void Dispose()
        {
            queue.Dispose();
            models.Dispose();
        }
    }
}
