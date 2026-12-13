using System.IO;
using UnityEditor;

// Test runs started from outside the editor: when Temp/perfprobe.request appears, the editor enters
// Play mode, waits the number of seconds written in the file, then leaves Play mode again.
// The game writes its frame timings to Temp/perf.txt while it runs.
[InitializeOnLoad]
static class PerfProbe
{
    const string Req = "Temp/perfprobe.request", Key = "PerfProbe.StopAt";

    static PerfProbe() { EditorApplication.update += Tick; }

    static void Tick()
    {
        float stopAt = SessionState.GetFloat(Key, -1f);
        if (stopAt < 0 && File.Exists(Req) && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling)
        {
            float secs;
            try
            {
                if (!float.TryParse(File.ReadAllText(Req).Trim(), out secs) || secs <= 0) secs = 40f;
                File.Delete(Req);
            }
            catch (IOException) { return; }   // still being written; try again next editor tick
            SessionState.SetFloat(Key, (float)EditorApplication.timeSinceStartup + secs + 10f);   // +10 s to get into Play mode
            EditorApplication.isPlaying = true;
            return;
        }
        if (stopAt > 0 && EditorApplication.timeSinceStartup > stopAt)
        {
            SessionState.EraseFloat(Key);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }
    }
}
