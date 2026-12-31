using System;
using System.Threading;

namespace RogueTraderGermanTTS
{
    // Conservative, causal noise-floor estimation for synthesized mono speech.
    // Each frame uses only current/past input. Overlap-add needs one window of
    // buffering if used as a streaming processor.
    internal static class SpeechDenoiser119
    {
        internal static SpeechAudio119 Apply(SpeechAudio119 audio, CancellationToken token, int strength = 100)
        {
            double amount = Math.Max(50, Math.Min(200, strength)) / 100.0;
            double minimumGain = Math.Max(0.25, 1 - 0.40 * amount);
            float[] input = audio.Samples;
            int rate = audio.SampleRate;
            if (input.Length < rate / 4 || rate < 8000 || rate > 48000) return audio;
            int n = rate <= 24000 ? 1024 : 2048;
            int hop = n / 4, bins = n / 2 + 1;
            var re = new double[n]; var im = new double[n];
            var window = new double[n];
            var power = new double[bins]; var gain = new double[bins];
            var target = new double[bins]; var minima = new double[8, bins];
            var current = new double[bins];
            var average = new double[bins]; var floorEstimate = new double[bins];
            var sorted = new double[8];
            var output = new float[input.Length];
            var norm = new float[input.Length];
            for (int i = 0; i < n; i++)
                window[i] = Math.Sqrt(0.5 - 0.5 * Math.Cos(2 * Math.PI * (i + 0.5) / n));
            for (int k = 0; k < bins; k++)
            {
                current[k] = double.PositiveInfinity; gain[k] = 1;
                for (int b = 0; b < 8; b++) minima[b, k] = double.PositiveInfinity;
            }
            int frame = 0, block = 0, completed = 0;
            for (int pos = -n + hop; pos < input.Length; pos += hop, frame++)
            {
                if ((frame & 63) == 0) token.ThrowIfCancellationRequested();
                Array.Clear(im, 0, n);
                for (int i = 0; i < n; i++)
                {
                    int p = pos + i;
                    re[i] = p >= 0 && p < input.Length ? input[p] * window[i] : 0;
                }
                Transform(re, im, false);
                for (int k = 0; k < bins; k++)
                {
                    power[k] = re[k] * re[k] + im[k] * im[k];
                    // Ignore padded startup frames for floor estimation.
                    if (pos >= 0)
                    {
                        average[k] = frame == 3 ? power[k] : 0.65 * average[k] + 0.35 * power[k];
                        current[k] = Math.Min(current[k], average[k]);
                    }
                }
                if (pos >= 0 && (frame - 3) % 12 == 11)
                {
                    for (int k = 0; k < bins; k++)
                    {
                        minima[block, k] = current[k];
                        current[k] = double.PositiveInfinity;
                    }
                    block = (block + 1) % 8;
                    completed = Math.Min(8, completed + 1);
                    for (int k = 0; k < bins; k++)
                    {
                        for (int b = 0; b < completed; b++) sorted[b] = minima[b, k];
                        Array.Sort(sorted, 0, completed);
                        floorEstimate[k] = sorted[completed / 2] * 1.8;
                    }
                }
                for (int k = 0; k < bins; k++)
                {
                    double desired = 1;
                    if (completed >= 3 && pos >= 0)
                    {
                        double floor = floorEstimate[k];
                        // Soft attenuation with a floor to protect quiet consonants.
                        double ratio = 1.5 * amount * floor / Math.Max(power[k], 1e-16);
                        double frequency = (double)k * rate / n;
                        double weight = Math.Max(0, Math.Min(1, (frequency - 250) / 750));
                        desired = 1 - weight * (1 - Math.Max(minimumGain, 1 - ratio));
                    }
                    target[k] = desired;
                }
                for (int k = 0; k < bins; k++)
                {
                    double smooth = (target[Math.Max(0, k - 1)] + 2 * target[k] + target[Math.Min(bins - 1, k + 1)]) / 4;
                    // Restore speech quickly, lower the gain gradually.
                    gain[k] += (smooth - gain[k]) * (smooth > gain[k] ? 0.65 : 0.18);
                    re[k] *= gain[k]; im[k] *= gain[k];
                    if (k > 0 && k < n / 2) { re[n-k] *= gain[k]; im[n-k] *= gain[k]; }
                }
                Transform(re, im, true);
                for (int i = 0; i < n; i++)
                {
                    int p = pos + i;
                    if (p < 0 || p >= input.Length) continue;
                    output[p] += (float)(re[i] * window[i]);
                    norm[p] += (float)(window[i] * window[i]);
                }
            }
            for (int i = 0; i < output.Length; i++)
                output[i] = norm[i] > 1e-6f ? output[i] / norm[i] : input[i];
            return new SpeechAudio119(output, rate);
        }

        private static void Transform(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    double t = re[i]; re[i] = re[j]; re[j] = t;
                    t = im[i]; im[i] = im[j]; im[j] = t;
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = (inverse ? 2 : -2) * Math.PI / len;
                double wr0 = Math.Cos(angle), wi0 = Math.Sin(angle);
                for (int i = 0; i < n; i += len)
                {
                    double wr = 1, wi = 0;
                    for (int j = 0; j < len / 2; j++)
                    {
                        int a = i + j, b = a + len / 2;
                        double tr = wr * re[b] - wi * im[b], ti = wr * im[b] + wi * re[b];
                        re[b] = re[a] - tr; im[b] = im[a] - ti;
                        re[a] += tr; im[a] += ti;
                        double next = wr * wr0 - wi * wi0;
                        wi = wr * wi0 + wi * wr0; wr = next;
                    }
                }
            }
            if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
        }
    }
}
