using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// The web version: Casino Express > Build Web Version, or a Temp/webbuild.request file from outside the editor.
// Builds the game for WebGL into Builds/Web, writes how it went to Temp/webbuild.result, then puts the editor
// back on the platform it was on.
[InitializeOnLoad]
static class WebBuild
{
    const string Req = "Temp/webbuild.request", Result = "Temp/webbuild.result";
    const string Scene = "Assets/Scenes/Main.unity", Out = "Builds/Web";

    static WebBuild() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (!File.Exists(Req) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        try { File.Delete(Req); } catch (IOException) { return; }   // still being written; try again next editor tick
        EditorApplication.delayCall += Build;
    }

    [MenuItem("Casino Express/Build Web Version")]
    static void Build()
    {
        var wasGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
        var wasTarget = EditorUserBuildSettings.activeBuildTarget;
        string log;
        try
        {
            NameGame();
            // The glow looked up by name in Interior.cs (AddMat) only reaches a build if the build is told to carry it.
            IncludeShader("Legacy Shaders/Particles/Additive");
            // Plays from any web server: the files are compressed, and the page unpacks them itself if the server doesn't.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            // Our own page (Assets/WebGLTemplates/CasinoExpress): the game fills the window or itch.io's frame, and a
            // two-storey carriage rolls across while it loads.
            PlayerSettings.WebGL.template = "PROJECT:CasinoExpress";
            AssetDatabase.SaveAssets();   // unsaved, these were lost when the build switched platform
            if (Directory.Exists(Out)) Directory.Delete(Out, true);   // start clean: no files left over from an older build
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { Scene }, locationPathName = Out,
                target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            log = "fallback " + PlayerSettings.WebGL.decompressionFallback + "  " + s.result + "  time " + s.totalTime.ToString(@"m\:ss") + "  size " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB  errors " + s.totalErrors + "  warnings " + s.totalWarnings + "\n";
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) log += m.content + "\n";
        }
        catch (System.Exception e) { log = "Failed  " + e + "\n"; }
        File.WriteAllText(Result, log);
        Debug.Log("[WebBuild] " + log);
        if (EditorUserBuildSettings.activeBuildTarget != wasTarget)
            EditorApplication.delayCall += () => EditorUserBuildSettings.SwitchActiveBuildTarget(wasGroup, wasTarget);
    }

    // The game is called Casino Express: its name in the player settings, including the Windows Store fields that
    // still carried the old name.
    const string GameName = "Casino Express";
    static void NameGame()
    {
        PlayerSettings.productName = GameName;
        var so = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
        foreach (var (field, value) in new[] { ("metroPackageName", "CasinoExpress"), ("metroApplicationDescription", GameName) })
        {
            var p = so.FindProperty(field);
            if (p != null) p.stringValue = value;
        }
        so.ApplyModifiedProperties();
    }

    static void IncludeShader(string name)
    {
        var sh = Shader.Find(name);
        if (sh == null) return;
        var so = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
        var list = so.FindProperty("m_AlwaysIncludedShaders");
        for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
        list.InsertArrayElementAtIndex(list.arraySize);
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }
}
