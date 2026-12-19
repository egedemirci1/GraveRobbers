using GraveRobbers.World;
using UnityEditor;
using UnityEngine;

public sealed class RouteValidationWindow : EditorWindow
{
    int first = 1, count = 10000, loop = 1;
    int done, blocked, retries, fallbacks, longestSeed;
    float width, radius, grade, length, budget;
    string failure;
    SeededRoute route;
    bool running;

    [MenuItem("Grave Robbers/Map Validator")]
    static void Open() => GetWindow<RouteValidationWindow>("Map Validator");

    public static void StartBatch(int start, int total, int number = 1)
    {
        var window = GetWindow<RouteValidationWindow>("Map Validator");
        window.Stop();
        window.first = start;
        window.count = total;
        window.loop = number;
        window.Begin();
    }

    void Begin()
    {
        route = Object.FindAnyObjectByType<SeededRoute>();
        done = blocked = retries = fallbacks = longestSeed = 0;
        width = radius = float.PositiveInfinity;
        length = grade = budget = 0;
        failure = null;
        if (!route || EditorApplication.isPlayingOrWillChangePlaymode)
            failure = "Open Prototype in Edit Mode.";
        else if (first < 1 || count < 1 || (long)first + count - 1 > int.MaxValue || loop < 1)
            failure = "Enter a positive seed range and loop.";
        else
        {
            running = true;
            EditorApplication.update += Tick;
        }
    }

    void OnDisable() => Stop();

    void Stop()
    {
        running = false;
        EditorApplication.update -= Tick;
    }

    public string Summary => $"{done}/{count} seeds, loop {loop}, blocked {blocked}\n" +
        $"Retried sections {retries}, including {fallbacks} fallbacks\n" +
        (done > blocked ? $"Min width {width:F3} m, radius {radius:F2} m, max grade {grade:P2}\n" +
        $"Longest {length:F1} m / {budget:F1} m after approach (seed {longestSeed})" : "") +
        (failure == null ? "" : "\n" + failure);

    void Tick()
    {
        if (!route || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Stop();
            return;
        }
        double until = EditorApplication.timeSinceStartup + .024;
        do
        {
            int seed = first + done;
            var report = route.ValidateSeed(seed, loop);
            done++;
            if (report.Error != null)
            {
                blocked++;
                failure ??= $"First failure on seed {seed}. {report.Error}";
                if (report.Budget <= 0)
                {
                    Stop();
                    break;
                }
                continue;
            }
            retries += report.Retried;
            fallbacks += report.Fallbacks;
            width = Mathf.Min(width, report.MinWidth);
            radius = Mathf.Min(radius, report.MinRadius);
            grade = Mathf.Max(grade, report.MaxGrade);
            budget = report.Budget;
            if (report.Longest > length)
            {
                longestSeed = seed;
                length = report.Longest;
            }
        } while (done < count && EditorApplication.timeSinceStartup < until);
        Repaint();
        if (running && done < count) return;
        Stop();
        Debug.Log("[Map Validator] " + Summary);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Route geometry and fuel", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(running))
        {
            first = EditorGUILayout.IntField("First seed", first);
            count = EditorGUILayout.IntField("Seed count", count);
            loop = EditorGUILayout.IntField("Loop", loop);
            if (GUILayout.Button("Validate")) Begin();
        }
        if (running && GUILayout.Button("Cancel")) Stop();
        if (done > 0 || failure != null)
            EditorGUILayout.HelpBox(Summary, failure == null ? MessageType.Info : MessageType.Warning);
    }
}
