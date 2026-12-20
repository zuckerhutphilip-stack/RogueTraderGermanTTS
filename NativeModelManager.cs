using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeModelManager : IDisposable
    {
        private const string Mls = "de_DE-mls-medium.onnx";
        private const string Narrator = "de_DE-thorsten-high.onnx";
        private const ulong GiB = 1073741824UL;
        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            public uint Length, Load;
            public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
        private static bool ReadMemory(out MemoryStatus status)
        {
            status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            return GlobalMemoryStatusEx(ref status);
        }
        internal static int LimitForRam(ulong bytes)
        {
            // Round near nominal capacity to account for hardware-reserved RAM.
            ulong gb = bytes / GiB + (bytes % GiB >= GiB / 2 ? 1UL : 0UL);
            return gb < 8 ? 2 : (int)Math.Min(17UL, 3UL + (gb - 8) / 4);
        }
        private readonly object gate = new object();
        private readonly string root;
        private readonly int additionalLimit;
        private readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private long sequence;
        private bool disposed;
        private sealed class Entry
        {
            internal readonly NativePiper.Model Model;
            internal long Last;
            internal Entry(NativePiper.Model model, long last) { Model = model; Last = last; }
        }
        internal NativeModelManager(string root, int additionalLimit = -1)
        {
            if (additionalLimit < -1 || additionalLimit > 15) throw new ArgumentOutOfRangeException(nameof(additionalLimit));
            this.root = Path.GetFullPath(root);
            this.additionalLimit = additionalLimit == -1 ? (ReadMemory(out var memory) ? LimitForRam(memory.TotalPhys) - 2 : 1) : additionalLimit;
        }
        private static bool Pinned(string name) => name == Mls || name == Narrator;
        internal int MaximumModels => additionalLimit + 2;
        internal int LoadedCount { get { lock (gate) return cache.Count; } }
        internal string[] LoadedModels { get { lock (gate) return cache.Keys.ToArray(); } }
        private void TrimMemory(string? protectedModel)
        {
            while (ReadMemory(out var memory) && memory.AvailPhys < 2 * GiB)
            {
                var victim = cache.Where(k => k.Key != protectedModel && (!Pinned(k.Key) || memory.AvailPhys < GiB))
                    .OrderBy(k => Pinned(k.Key)).ThenBy(k => k.Value.Last).Select(k => k.Key).FirstOrDefault();
                if (victim == null) break;
                Remove(victim);
            }
        }
        internal NativePiper.Audio Synthesize(string model, string text, int speaker, float speed, Action? segmentCheck = null)
        {
            if (string.IsNullOrWhiteSpace(model) || Path.GetFileName(model) != model || !model.EndsWith(".onnx", StringComparison.Ordinal) || model.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("Invalid model name", nameof(model));
            if (string.IsNullOrWhiteSpace(text) || text.IndexOf('\0') >= 0) throw new ArgumentException("Invalid text", nameof(text));
            if (speaker < 0) throw new ArgumentOutOfRangeException(nameof(speaker));
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0.6f || speed > 1.5f) throw new ArgumentOutOfRangeException(nameof(speed));
            lock (gate)
            {
                if (disposed) throw new ObjectDisposedException(nameof(NativeModelManager));
                TrimMemory(model);
                if (!cache.TryGetValue(model, out var entry))
                {
                    string config = Path.Combine(root, "voices", model + ".json");
                    string path = Path.Combine(root, "voices", model == Mls ? "de_DE-mls-medium_duration.onnx" : model);
                    if (!File.Exists(path) || !File.Exists(config)) throw new FileNotFoundException("Missing model or config: " + path);
                    if (!Pinned(model) && additionalLimit > 0 && cache.Keys.Count(k => !Pinned(k)) >= additionalLimit)
                        Remove(cache.Where(k => !Pinned(k.Key)).OrderBy(k => k.Value.Last).First().Key);
                    if (cache.Count >= MaximumModels)
                        Remove(cache.OrderBy(k => Pinned(k.Key)).ThenBy(k => k.Value.Last).First().Key);
                    var api = NativePiper.Initialize(Path.Combine(root, "Native"));
                    var loaded = api.Load(path, config);
                    try { entry = new Entry(loaded, ++sequence); cache.Add(model, entry); }
                    catch { loaded.Dispose(); throw; }
                }
                entry.Last = ++sequence;
                try { return entry.Model.Synthesize(text, speaker, speed, model == Mls, segmentCheck); }
                catch { Remove(model); throw; }
                finally
                {
                    if (additionalLimit == 0 && !Pinned(model) && cache.ContainsKey(model)) Remove(model);
                    TrimMemory(null);
                }
            }
        }
        private void Remove(string name)
        {
            cache[name].Model.Dispose();
            cache.Remove(name);
        }
        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                foreach (string name in cache.Keys.ToArray()) Remove(name);
                disposed = true;
            }
        }
    }
}
