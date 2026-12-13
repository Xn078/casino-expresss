using System.IO;
using UnityEditor;

namespace CasinoExpress
{
    [InitializeOnLoad]
    static class PerfProbe
    {
        const string Req="Temp/perfprobe.request", Key = "PerfProbe.StopAt";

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
                catch (IOException) { return; }
                SessionState.SetFloat(Key, (float)EditorApplication.timeSinceStartup + secs + 10f);
                EditorApplication.isPlaying = true;
                return;
            }
            if (stopAt > 0 && EditorApplication.timeSinceStartup > stopAt)
            {
                SessionState.EraseFloat(Key);
                if(EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            }
        }
    }
}
