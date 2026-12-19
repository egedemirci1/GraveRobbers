using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace GraveRobbers.EditorTools
{
    internal static class EditorPerformanceMonitor
    {
        const string Key = "GraveRobbers.Reload.";
        const string Menu = "GraveRobbers/Performance/";
        const string Header = "Utc;Session;Sample;Reason;CompilationMs;BuildMs;ReloadMs;BeginMs;" +
            "LoadAssembliesMs;FinalizeMs;BeforeInitializeMs;InitializeTypesMs;InitializeMethodsMs;" +
            "RestoreInstancesMs;WorkingSetMiB;UnityAllocatedMiB;ManagedUsedMiB;ManagedHeapMiB;" +
            "LoadedObjects;Windows;UpdateHandlers;PlayModeHandlers;HierarchyHandlers;ProjectHandlers;" +
            "BeforeReloadHandlers;AfterReloadHandlers;SampleMs";

        static string Report => Path.GetFullPath("Logs/EditorPerformance.csv");
        static bool failed;

        [InitializeOnLoadMethod]
        static void Install()
        {
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess() ||
                Application.dataPath.Replace('\\', '/').Contains("/Library/VP/")) return;

            CompilationPipeline.compilationStarted += OnStart;
            CompilationPipeline.assemblyCompilationFinished += OnAssembly;
            CompilationPipeline.compilationFinished += OnFinish;
            EditorApplication.delayCall += RecordReload;
        }

        static void OnStart(object context)
        {
            failed = false;
            SessionState.SetString(Key + "Start", Stopwatch.GetTimestamp().ToString());
            SessionState.EraseString(Key + "Duration");
        }

        static void OnAssembly(string assembly, CompilerMessage[] messages)
        {
            failed |= Array.Exists(messages, m => m.type == CompilerMessageType.Error);
        }

        static void OnFinish(object context)
        {
            if (!long.TryParse(SessionState.GetString(Key + "Start", ""), out long start)) return;
            SessionState.EraseString(Key + "Start");
            long ms = (Stopwatch.GetTimestamp() - start) * 1000 / Stopwatch.Frequency;
            SessionState.SetString(Key + "Duration", ms.ToString());
            if (failed) EditorApplication.delayCall += RecordFailure;
        }

        static void RecordFailure() => Record("CompileError");
        static void RecordReload() => Record("Reload");

        [MenuItem(Menu + "Record snapshot")]
        static void Snapshot() => Record("Manual");

        [MenuItem(Menu + "Show CSV")]
        static void Show()
        {
            if (!File.Exists(Report)) Snapshot();
            if (File.Exists(Report)) EditorUtility.RevealInFinder(Report);
        }

        static void Record(string reason)
        {
            var timer = Stopwatch.StartNew();
            try
            {
                string id = SessionState.GetString(Key + "Session", "");
                if (id.Length == 0)
                {
                    id = Guid.NewGuid().ToString("N").Substring(0, 12);
                    SessionState.SetString(Key + "Session", id);
                }
                int sample = SessionState.GetInt(Key + "Sample", 0) + 1;
                string duration = "";
                if (reason != "Manual")
                {
                    duration = SessionState.GetString(Key + "Duration", "");
                    SessionState.EraseString(Key + "Duration");
                }

                var stages = new ReloadTimings();
                if (reason == "Reload")
                {
                    stages.Read(Application.consoleLogPath);
                    if (duration.Length > 0 || stages.Compiled) reason = "Compilation";
                }

                var editor = typeof(EditorApplication);
                var reload = typeof(AssemblyReloadEvents);
                string row = string.Join(";", DateTime.UtcNow.ToString("O"), id, sample, reason,
                    duration, stages.Columns, WorkingSet(), MiB(Profiler.GetTotalAllocatedMemoryLong()),
                    MiB(Profiler.GetMonoUsedSizeLong()), MiB(Profiler.GetMonoHeapSizeLong()),
                    Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Length,
                    Resources.FindObjectsOfTypeAll<EditorWindow>().Length,
                    Handlers(editor, "update"), Handlers(editor, "m_PlayModeStateChangedEvent"),
                    Handlers(editor, "m_HierarchyChangedEvent"), Handlers(editor, "m_ProjectChangedEvent"),
                    Handlers(reload, "m_BeforeAssemblyReloadEvent"), Handlers(reload, "m_AfterAssemblyReloadEvent"));

                Directory.CreateDirectory(Path.GetDirectoryName(Report));
                bool fresh = !File.Exists(Report) || new FileInfo(Report).Length == 0;
                using (var writer = new StreamWriter(Report, true))
                {
                    if (fresh) writer.WriteLine(Header);
                    writer.WriteLine(row + ";" + timer.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture));
                }
                SessionState.SetInt(Key + "Sample", sample);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Editor performance sample skipped. " + e.Message);
            }
        }

        // Unity 6 wraps some events in performance trackers. Never invoke or retain handlers.
        // Unknown layouts are missing data, not zero subscribers.
        static string Handlers(Type owner, string name)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic;
            var field = owner.GetField(name, flags | BindingFlags.Static);
            if (field == null) return "";
            object value = field.GetValue(null);
            if (value is Delegate callbacks) return callbacks.GetInvocationList().Length.ToString();
            if (value == null) return "0";
            foreach (var member in new[] { "m_Delegate", "m_DelegateOrList", "Reference" })
            {
                var part = value.GetType().GetField(member, flags | BindingFlags.Instance);
                if (part == null) return "";
                value = part.GetValue(value);
                if (value == null) return "0";
            }
            if (value is ICollection entries) return entries.Count.ToString();
            return value is Delegate ? "1" : "";
        }

        static long MiB(long bytes) => bytes / (1024 * 1024);

#if UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential)]
        struct MemoryCounters
        {
            public uint Size, PageFaults;
            public UIntPtr PeakWorkingSet, WorkingSet, PeakPaged, Paged, PeakNonPaged, NonPaged, PageFile, PeakPageFile;
        }

        [DllImport("psapi.dll")]
        static extern bool GetProcessMemoryInfo(IntPtr process, out MemoryCounters counters, int size);
#endif

        static string WorkingSet()
        {
#if UNITY_EDITOR_WIN
            // Windows pseudo-handle for the current process.
            if (GetProcessMemoryInfo(new IntPtr(-1), out var counters, Marshal.SizeOf<MemoryCounters>()))
                return MiB((long)counters.WorkingSet.ToUInt64()).ToString();
#endif
            using var process = Process.GetCurrentProcess();
            return process.WorkingSet64 > 0 ? MiB(process.WorkingSet64).ToString() : "";
        }
    }
}
