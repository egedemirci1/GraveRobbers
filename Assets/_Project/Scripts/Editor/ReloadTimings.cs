using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;

namespace GraveRobbers.EditorTools
{
    // Durations are nested in Editor.log. Keep them separate instead of summing them.
    internal sealed class ReloadTimings
    {
        const string Cursor = "GraveRobbers.Reload.LogPosition";
        const string Build = "*** Tundra build success (";
        const string Marker = "Domain Reload Profiling: ";
        static readonly string[] Stages =
        {
            "BeginReloadAssembly", "LoadAllAssembliesAndSetupDomain", "FinalizeReload",
            "BeforeProcessingInitializeOnLoad", "ProcessInitializeOnLoadAttributes",
            "ProcessInitializeOnLoadMethodAttributes", "AwakeInstancesAfterBackupRestoration"
        };

        readonly string[] values = new string[Stages.Length + 2];
        public string Columns => string.Join(";", values);
        public bool Compiled { get; private set; }

        public void Read(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                long.TryParse(SessionState.GetString(Cursor, ""), out long start);
                if (start > 0 && start <= file.Length) file.Position = start;
                var tail = ReadTail(file);
                SessionState.SetString(Cursor, file.Position.ToString());
                Parse(tail);
            }
            catch (IOException) { /* Other metrics remain useful if the log is locked. */ }
            catch (UnauthorizedAccessException) { }
        }

        // Some Windows sessions overwrite an older file with a zero-filled gap before stale data.
        // Stop at that gap and retain only the most recent blocks, even on a long first session.
        static string ReadTail(Stream file)
        {
            const int size = 65536;
            var previous = new byte[size];
            var current = new byte[size];
            int last = 0;
            while (true)
            {
                int count = file.Read(current, 0, size);
                int zero = Array.IndexOf(current, (byte)0, 0, count);
                if (zero >= 0)
                {
                    file.Position -= count - zero;
                    count = zero;
                }
                if (count < size)
                    return Encoding.UTF8.GetString(previous, 0, last) + Encoding.UTF8.GetString(current, 0, count);
                (previous, current) = (current, previous);
                last = size;
            }
        }

        void Parse(string text)
        {
            int index = text.LastIndexOf(Marker, StringComparison.Ordinal);
            if (index < 0) return;
            values[1] = Milliseconds(text, index + Marker.Length);
            int build = text.LastIndexOf(Build, index, StringComparison.Ordinal);
            int prior = index > 0 ? text.LastIndexOf(Marker, index - 1, StringComparison.Ordinal) : -1;
            if (build > prior)
            {
                int start = build + Build.Length;
                Compiled = text.IndexOf("Reloading assemblies after finishing script compilation.",
                    start, index - start, StringComparison.Ordinal) >= 0;
                int end = text.IndexOf(" seconds", start, index - start, StringComparison.Ordinal);
                if (Compiled && end > start &&
                    double.TryParse(text.Substring(start, end - start),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
                    values[0] = Math.Round(1000 * seconds).ToString(CultureInfo.InvariantCulture);
            }

            using var reader = new StringReader(text.Substring(index));
            reader.ReadLine();
            while (reader.ReadLine() is string line && line.Length > 0 && char.IsWhiteSpace(line[0]))
            {
                line = line.TrimStart();
                int split = line.IndexOf(" (", StringComparison.Ordinal);
                if (split < 0) continue;
                int stage = Array.IndexOf(Stages, line.Substring(0, split));
                if (stage >= 0) values[stage + 2] = Milliseconds(line, split + 2);
            }
        }

        static string Milliseconds(string text, int start)
        {
            int end = text.IndexOf("ms", start, StringComparison.Ordinal);
            return end > start && int.TryParse(text.Substring(start, end - start), out var ms)
                ? ms.ToString() : "";
        }
    }
}
