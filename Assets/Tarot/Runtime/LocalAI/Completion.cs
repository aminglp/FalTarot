#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Tarot.LocalAI
{
    // One short-lived local process per reading. Only the child can receive the prompt.
    internal static class Completion
    {
        const int Outbound = 2, NonBlocking = 1, RejectRemote = 8;
        const int Connected = 535, Listening = 536, BufferSize = 65536;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateNamedPipe(string name, int access, int mode, int instances,
            int outputSize, int inputSize, int timeout, IntPtr security);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ConnectNamedPipe(SafeFileHandle pipe, IntPtr overlapped);
        [DllImport("kernel32.dll")]
        static extern bool GetNamedPipeClientProcessId(SafeFileHandle pipe, out int id);
        [DllImport("kernel32.dll")]
        static extern bool WriteFile(SafeFileHandle pipe, byte[] bytes, int size, out int written, IntPtr ov);
        [DllImport("kernel32.dll")]
        static extern bool FlushFileBuffers(SafeFileHandle pipe);

        public static string Run(string folder, ModelSettings config, string prompt, int count,
                                 bool retry, CancellationToken token)
        {
            string name = @"\\.\pipe\FalTarot-" + Guid.NewGuid().ToString("N");
            var utf = new UTF8Encoding(false);
            byte[] data = utf.GetBytes(prompt);
            if (data.Length > BufferSize || config.model != Path.GetFileName(config.model) ||
                config.seconds < 1 || config.threads < 1 || config.maxTokens < 1) return null;
            var invariant = CultureInfo.InvariantCulture;
            var start = new ProcessStartInfo {
                FileName = Path.Combine(folder, "llama-completion.exe"),
                WorkingDirectory = folder,
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden,
                StandardOutputEncoding = utf, RedirectStandardOutput = true, RedirectStandardError = true,
                Arguments = "-m \"" + config.model + "\" --no-conversation --no-display-prompt --no-warmup" +
                    " --no-escape --grammar " + ResponseFormat.GrammarArgument(count) +
                    " --seed " + (retry ? config.retrySeed : config.seed) +
                    " -c 4096 -n " + config.TokenBudget(count) +
                    " -t " + config.threads + " -tb " + (config.threads + 1) +
                    " --repeat-last-n " + config.repeatWindow +
                    " --repeat-penalty " + config.repeatPenalty.ToString(invariant) +
                    " --dry-multiplier " + config.dryMultiplier.ToString(invariant) +
                    " --dry-allowed-length " + config.dryAllowedLength +
                    " --dry-penalty-last-n " + config.dryWindow +
                    " --temp " + config.temperature.ToString(invariant) + " -f \"" + name + "\""
            };
            using (var pipe = CreateNamedPipe(name, Outbound, NonBlocking | RejectRemote, 1, BufferSize, 0,
                                               0, IntPtr.Zero))
            {
                if (pipe.IsInvalid) throw new IOException("Prompt pipe unavailable");
                token.ThrowIfCancellationRequested();
                using (var process = Process.Start(start))
                {
                    void Stop()
                    {
                        try { if (!process.HasExited) process.Kill(); }
                        catch (InvalidOperationException) {}
                        catch (System.ComponentModel.Win32Exception) {}
                    }
                    using (token.Register(Stop))
                    try
                    {
                        var output = process.StandardOutput.ReadToEndAsync();
                        var errors = process.StandardError.ReadToEndAsync();
                        while (!ConnectNamedPipe(pipe, IntPtr.Zero))
                        {
                            int code = Marshal.GetLastWin32Error();
                            if (code == Connected) break;
                            if (code != Listening || process.HasExited) return null;
                            token.ThrowIfCancellationRequested();
                            Thread.Sleep(12);
                        }
                        if (!GetNamedPipeClientProcessId(pipe, out int id) || id != process.Id ||
                            !WriteFile(pipe, data, data.Length, out int n, IntPtr.Zero) || n != data.Length ||
                            !FlushFileBuffers(pipe)) return null;
                        pipe.Dispose(); // EOF for the child's -f reader
                        process.WaitForExit();
                        token.ThrowIfCancellationRequested();
                        errors.GetAwaiter().GetResult();
                        return process.ExitCode == 0 ? output.GetAwaiter().GetResult() : null;
                    }
                    finally { Stop(); }
                }
            }
        }
    }
}
#endif
