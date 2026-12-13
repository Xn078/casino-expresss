using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace CasinoExpress
{
    [InitializeOnLoad]
    static class WebBuild
    {
        const string Req ="Temp/webbuild.request", Result = "Temp/webbuild.result";
        const string Scene = "Assets/Scenes/Main.unity", Out = "Builds/Web";

        static WebBuild() { EditorApplication.update += Tick; }

        static void Tick()
        {
            if (!File.Exists(Req) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try { File.Delete(Req); } catch(IOException) { return; }
            EditorApplication.delayCall += Build;
        }

        [MenuItem("Casino Express/Build Web Version")]
        static void Build()
        {
            BuildTargetGroup wasGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
            var wasTarget = EditorUserBuildSettings.activeBuildTarget;
            string log;
            try
            {
                NameGame();
                IncludeShader("Legacy Shaders/Particles/Additive");
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.template = "PROJECT:CasinoExpress";
                AssetDatabase.SaveAssets();
                if (Directory.Exists(Out)) Directory.Delete(Out, true);
                BuildPlayerOptions opts = new BuildPlayerOptions
                {
                    scenes=new[] { Scene }, locationPathName = Out,
                    target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(opts);
                var s = report.summary;
                log = "fallback " + PlayerSettings.WebGL.decompressionFallback+"  " + s.result + "  time " + s.totalTime.ToString(@"m\:ss") + "  size " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB  errors " + s.totalErrors + "  warnings " + s.totalWarnings + "\n";
                foreach (BuildStep step in report.steps)
                    foreach(BuildStepMessage m in step.messages)
                        if (m.type == LogType.Error || m.type == LogType.Exception) log += m.content + "\n";
            }
            catch (System.Exception e) { log = "Failed  " + e + "\n"; }
            File.WriteAllText(Result, log);
            Debug.Log("[WebBuild] " + log);
            if(EditorUserBuildSettings.activeBuildTarget != wasTarget)
                EditorApplication.delayCall += () => EditorUserBuildSettings.SwitchActiveBuildTarget(wasGroup, wasTarget);
        }

        const string GameName = "Casino Express";
        static void NameGame()
        {
            PlayerSettings.productName =GameName;
            SerializedObject so =new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            foreach (var (field, value) in new[] { ("metroPackageName","CasinoExpress"), ("metroApplicationDescription", GameName) })
            {
                SerializedProperty p = so.FindProperty(field);
                if(p != null) p.stringValue = value;
            }
            so.ApplyModifiedProperties();
        }
        static void IncludeShader(string name)
        {
            Shader sh = Shader.Find(name);
            if (sh == null) return;
            SerializedObject so = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < list.arraySize; i++) if(list.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}
