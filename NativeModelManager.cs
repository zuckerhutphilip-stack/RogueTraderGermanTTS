using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace RogueTraderGermanTTS
{
    internal sealed class NativeModelManager : IDisposable
    {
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
            internal readonly IDisposable Model;
            internal long Last;
            internal Entry(IDisposable model, long last) { Model = model; Last = last; }
        }
        internal NativeModelManager(string root, int additionalLimit = -1)
        {
            if (additionalLimit < -1 || additionalLimit > 15) throw new ArgumentOutOfRangeException(nameof(additionalLimit));
            this.root = Path.GetFullPath(root);
            this.additionalLimit = additionalLimit == -1 ? (ReadMemory(out var memory) ? LimitForRam(memory.TotalPhys) - 2 : 1) : additionalLimit;
        }
        private static bool Pinned(string name) => name == "reverb.engine" || name == "pocketkokoro.engine";
        private IDisposable LoadExternal(string model)
        {
            if(NativeSubtitldWorker.IsModel(model))return new NativeSubtitldWorker(root,model);
            return new NativeVoiceWorker(root,model);
        }
        internal int MaximumModels => additionalLimit + 2;
        internal int LoadedCount { get { lock (gate) return cache.Count; } }
        internal string[] LoadedModels { get { lock (gate) return cache.Keys.ToArray(); } }
        // A speculative GPU voice must not evict the GPU model the game is using.
        internal bool CanPrefetch(string model)
        {
            lock(gate)
            {
                if(disposed || NativeSafety119.IsLow())return false;
                if(!NativeVoiceWorker.UsesGpu(model))return true;
                return !cache.Any(k=>k.Key!=model &&
                    NativeVoiceWorker.UsesGpu(k.Key));
            }
        }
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
        internal SpeechAudio119 Synthesize(string model, string text, int speaker, float speed, Action? segmentCheck = null,
            int emotion = 0, System.Threading.CancellationToken token = default, Action<SpeechAudio119>? onChunk=null)
        {
            if (NativeSpeechBudget119.IsExcluded(model))
                throw new InvalidOperationException("Sprachsystem wegen Zeitbudget ausgeschlossen: "+model);
            bool external = model != null && NativeVoiceWorker.Programs.ContainsKey(model);
            if (string.IsNullOrWhiteSpace(model) || Path.GetFileName(model) != model || !external || model.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("Invalid model name", nameof(model));
            if (string.IsNullOrWhiteSpace(text) || text.IndexOf('\0') >= 0) throw new ArgumentException("Invalid text", nameof(text));
            if (speaker < 0) throw new ArgumentOutOfRangeException(nameof(speaker));
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0.6f || speed > 1.5f) throw new ArgumentOutOfRangeException(nameof(speed));
            lock (gate)
            {
                if (disposed) throw new ObjectDisposedException(nameof(NativeModelManager));
                TrimMemory(model);
                // Reserve graphics memory for the game by caching at most one GPU voice model.
                if (NativeVoiceWorker.UsesGpu(model))
                    foreach(var other in cache.Where(k=>k.Key!=model &&
                        NativeVoiceWorker.UsesGpu(k.Key))
                        .Select(k=>k.Key).ToArray()) Remove(other);
                if (!cache.TryGetValue(model, out var entry))
                {
                    if(!external)throw new InvalidOperationException("Nicht zugeordnetes Sprachsystem: "+model);
                    if (!Pinned(model) && additionalLimit > 0 && cache.Keys.Count(k => !Pinned(k)) >= additionalLimit)
                        Remove(cache.Where(k => !Pinned(k.Key)).OrderBy(k => k.Value.Last).First().Key);
                    if (cache.Count >= MaximumModels)
                        Remove(cache.OrderBy(k => Pinned(k.Key)).ThenBy(k => k.Value.Last).First().Key);
                    IDisposable loaded = LoadExternal(model);
                    try { entry = new Entry(loaded, ++sequence); cache.Add(model, entry); }
                    catch { loaded.Dispose(); throw; }
                }
                entry.Last = ++sequence;
                try
                {
                    if(entry.Model is NativeSubtitldWorker addon)return addon.Synthesize(text,speaker,emotion,speed,segmentCheck,token,onChunk);
                    if (entry.Model is NativeVoiceWorker worker)
                    {
                        return worker.Synthesize(text, speaker, emotion, speed, segmentCheck, token,onChunk);
                    }
                    throw new InvalidOperationException("Unbekannter Sprachsystemtyp.");
                }
                catch { if(cache.ContainsKey(model))Remove(model); token.ThrowIfCancellationRequested(); throw; }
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
