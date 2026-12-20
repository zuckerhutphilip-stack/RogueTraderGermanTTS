using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace RogueTraderGermanTTS
{
    // All native calls and buffer copies are serialized, including model disposal.
    internal sealed class NativePiper
    {
        private static readonly object Gate = new object();
        private static NativePiper? instance;
        private readonly IntPtr library;
        private readonly string espeak;
        private readonly CreateFn create;
        private readonly FreeFn free;
        private readonly OptionsFn defaults;
        private readonly StartFn start;
        private readonly NextFn next;
        private readonly MlsFn mls;
        private readonly PointerFn error;
        private readonly PointerFn version;

        [StructLayout(LayoutKind.Sequential)]
        private struct Options { public int Speaker; public float Length, Noise, NoiseW; }
        [StructLayout(LayoutKind.Sequential)]
        private struct Chunk
        {
            public IntPtr Samples; public UIntPtr Count; public int Rate;
            [MarshalAs(UnmanagedType.I1)] public bool Last;
            public IntPtr Phonemes; public UIntPtr PhonemeCount;
            public IntPtr Ids; public UIntPtr IdCount;
            public IntPtr Alignments; public UIntPtr AlignmentCount;
        }
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr CreateFn(IntPtr model, IntPtr config, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FreeFn(IntPtr model);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate Options OptionsFn(IntPtr model);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int StartFn(IntPtr model, IntPtr text, ref Options options);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NextFn(IntPtr model, out Chunk chunk);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int MlsFn(IntPtr model, IntPtr text, int speaker, float speed, out IntPtr samples, out UIntPtr count, out int rate);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr PointerFn();
        [DllImport("kernel32.dll", EntryPoint="LoadLibraryExW", CharSet=CharSet.Unicode, SetLastError=true, ExactSpelling=true)]
        private static extern IntPtr LoadLibraryEx(string path, IntPtr reserved, uint flags);
        [DllImport("kernel32.dll", CharSet=CharSet.Ansi, ExactSpelling=true, SetLastError=true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);
        [DllImport("kernel32.dll", SetLastError=true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr module);

        private T Bind<T>(string name) where T : Delegate
        {
            IntPtr address = GetProcAddress(library, name);
            if (address == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return Marshal.GetDelegateForFunctionPointer<T>(address);
        }
        private NativePiper(string directory)
        {
            if (!Environment.Is64BitProcess || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                throw new PlatformNotSupportedException("Native Piper requires Windows x64.");
            directory = Path.GetFullPath(directory);
            espeak = Path.Combine(directory, "espeak-ng-data");
            if (!Directory.Exists(espeak)) throw new DirectoryNotFoundException(espeak);
            library = LoadLibraryEx(Path.Combine(directory, "piper.dll"), IntPtr.Zero, 0x100 | 0x1000);
            if (library == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                create = Bind<CreateFn>("piper_create"); free = Bind<FreeFn>("piper_free");
                defaults = Bind<OptionsFn>("piper_default_synthesize_options");
                start = Bind<StartFn>("piper_synthesize_start"); next = Bind<NextFn>("piper_synthesize_next");
                mls = Bind<MlsFn>("rt_synthesize_mls"); error = Bind<PointerFn>("rt_get_last_error");
                version = Bind<PointerFn>("piper_version");
            }
            catch { FreeLibrary(library); throw; }
        }
        // Keep the DLL loaded for the lifetime of the game process.
        internal static NativePiper Initialize(string directory)
        {
            lock (Gate) return instance ??= new NativePiper(directory);
        }
        internal string Version { get { lock (Gate) return Marshal.PtrToStringUTF8(version()) ?? "unknown"; } }
        private Exception Failure(string operation, int code)
        {
            return new InvalidOperationException(operation + " (" + code + "): " + (Marshal.PtrToStringUTF8(error()) ?? ""));
        }
        internal Model Load(string modelPath, string configPath)
        {
            lock (Gate)
            {
                modelPath = Path.GetFullPath(modelPath); configPath = Path.GetFullPath(configPath);
                if (!File.Exists(modelPath)) throw new FileNotFoundException("Model missing", modelPath);
                if (!File.Exists(configPath)) throw new FileNotFoundException("Config missing", configPath);
                IntPtr a = IntPtr.Zero, b = IntPtr.Zero, c = IntPtr.Zero;
                try
                {
                    a = Marshal.StringToCoTaskMemUTF8(modelPath); b = Marshal.StringToCoTaskMemUTF8(configPath); c = Marshal.StringToCoTaskMemUTF8(espeak);
                    IntPtr handle = create(a,b,c);
                    if (handle == IntPtr.Zero) throw Failure("piper_create", -1);
                    return new Model(this, handle);
                }
                finally { Marshal.FreeCoTaskMem(a); Marshal.FreeCoTaskMem(b); Marshal.FreeCoTaskMem(c); }
            }
        }
        internal sealed class Audio
        {
            internal readonly float[] Samples;
            internal readonly int SampleRate;
            internal Audio(float[] samples, int rate) { Samples = samples; SampleRate = rate; }
        }
        internal sealed class Model : IDisposable
        {
            private readonly NativePiper api;
            private IntPtr handle;
            internal Model(NativePiper api, IntPtr handle) { this.api = api; this.handle = handle; }
            internal Audio Synthesize(string text, int speaker, float speed, bool useMls, Action? segmentCheck = null)
            {
                if (string.IsNullOrWhiteSpace(text) || text.IndexOf('\0') >= 0) throw new ArgumentException("Invalid text", nameof(text));
                if (float.IsNaN(speed) || float.IsInfinity(speed) || speed < 0.6f || speed > 1.5f) throw new ArgumentOutOfRangeException(nameof(speed));
                lock (Gate)
                {
                    if (handle == IntPtr.Zero) throw new ObjectDisposedException(nameof(Model));
                    IntPtr utf8 = Marshal.StringToCoTaskMemUTF8(text);
                    try
                    {
                        segmentCheck?.Invoke();
                        if (useMls)
                        {
                            int result = api.mls(handle, utf8, speaker, speed, out IntPtr ptr, out UIntPtr count, out int rate);
                            if (result != 0) throw api.Failure("rt_synthesize_mls", result);
                            return new Audio(Copy(ptr, count, rate), rate);
                        }
                        Options options = api.defaults(handle);
                        options.Speaker = speaker; options.Length /= speed;
                        int status = api.start(handle, utf8, ref options);
                        if (status != 0) throw api.Failure("piper_synthesize_start", status);
                        var samples = new List<float>(); int sampleRate = 0;
                        while (true)
                        {
                            segmentCheck?.Invoke();
                            status = api.next(handle, out Chunk chunk);
                            if (status != 0 && status != 1) throw api.Failure("piper_synthesize_next", status);
                            if (chunk.Count.ToUInt64() != 0)
                            {
                                if (sampleRate != 0 && sampleRate != chunk.Rate) throw new InvalidDataException("Sample rate changed");
                                sampleRate = chunk.Rate;
                                samples.AddRange(Copy(chunk.Samples, chunk.Count, chunk.Rate));
                            }
                            else if (status == 0 && !chunk.Last) throw new InvalidDataException("Empty intermediate chunk");
                            if (status == 1 || chunk.Last) break;
                        }
                        if (samples.Count == 0) throw new InvalidDataException("No audio generated");
                        return new Audio(samples.ToArray(), sampleRate);
                    }
                    finally { Marshal.FreeCoTaskMem(utf8); }
                }
            }
            private static float[] Copy(IntPtr ptr, UIntPtr count, int rate)
            {
                int length = checked((int)count.ToUInt64());
                if (ptr == IntPtr.Zero || length <= 0 || rate <= 0) throw new InvalidDataException("Invalid native audio");
                var samples = new float[length]; Marshal.Copy(ptr, samples, 0, length);
                foreach (float sample in samples) if (float.IsNaN(sample) || float.IsInfinity(sample)) throw new InvalidDataException("Invalid sample");
                return samples;
            }
            public void Dispose()
            {
                lock (Gate) { if (handle != IntPtr.Zero) { api.free(handle); handle = IntPtr.Zero; } }
            }
        }
    }
}
