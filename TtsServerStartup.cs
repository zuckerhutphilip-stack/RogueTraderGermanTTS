using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace RogueTraderGermanTTS
{
    internal static class TtsServerStartup
    {
        private static readonly object Gate = new object();
        private static Task? startup;
        internal static void Start()
        {
            lock (Gate) { if (startup == null) startup = Task.Run(Initialize); }
        }
        internal static void EnsureReady()
        {
            Start();
            startup!.GetAwaiter().GetResult();
        }
        private static bool Healthy()
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:8765/health");
                req.Proxy = null; req.Timeout = 1000; req.ReadWriteTimeout = 1000;
                using var response = (HttpWebResponse)req.GetResponse();
                using var reader = new StreamReader(response.GetResponseStream());
                string body = reader.ReadToEnd();
                return response.StatusCode == HttpStatusCode.OK &&
                    Regex.IsMatch(body, "\\\"status\\\"\\s*:\\s*\\\"ok\\\"") && body.Contains("\"profiles\"") && body.Contains("\"replacement_groups\"");
            }
            catch { return false; }
        }
        private static bool PortOpen()
        {
            try { using var client = new TcpClient(); client.Connect("127.0.0.1", 8765); return true; }
            catch (SocketException) { return false; }
        }
        private static void Initialize()
        {
            try
            {
                if (Healthy()) { Main.ModEntry.Logger.Log("[TTS-SERVER] Existing server reused."); return; }
                bool occupied = PortOpen();
                if (!occupied)
                {
                    string root = Path.Combine(Main.ModEntry.Path, "TTS");
                    string python = Path.Combine(root, "python", "python.exe");
                    string launcher = Path.Combine(root, "tts_autostart.py");
                    if (!File.Exists(python) || !File.Exists(launcher) || !File.Exists(Path.Combine(root, "tts_server_v02.py")))
                        throw new FileNotFoundException("TTS environment or launcher missing: " + root);
                    using var current = Process.GetCurrentProcess();
                    using var child = Process.Start(new ProcessStartInfo { FileName = python, Arguments = "-u \"" + launcher + "\" " + current.Id, WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true });
                    if (child == null) throw new InvalidOperationException("Python start failed.");
                    Main.ModEntry.Logger.Log("[TTS-SERVER] Python launched; waiting for health.");
                    WaitReady(child);
                }
                else WaitReady(null);
                Main.ModEntry.Logger.Log("[TTS-SERVER] Ready.");
            }
            catch (Exception ex) { Main.ModEntry.Logger.Log("[TTS-SERVER-ERROR] " + ex); throw; }
        }
        private static void WaitReady(Process? child)
        {
            var timer = Stopwatch.StartNew();
            while (timer.Elapsed.TotalSeconds < 60)
            {
                if (Healthy()) return;
                if (child != null && child.HasExited) throw new InvalidOperationException("Python exited: " + child.ExitCode + "; see TTS/tts_autostart.log");
                Thread.Sleep(250);
            }
            throw new TimeoutException("TTS server not ready; see TTS/tts_autostart.log");
        }
    }
}
