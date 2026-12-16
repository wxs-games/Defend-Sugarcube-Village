using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

internal static class DouyinGameExport
{
    [MenuItem("Tools/Douyin/Export Optimized Game")]
    public static void Export()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode and select WebGL before exporting.");

        // Generate into a fresh folder so the previous hashed data/wasm files cannot leak into the next build.
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Build/Douyin-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")));
        var dll = Array.Find(AppDomain.CurrentDomain.GetAssemblies(), a => a.GetType("TTSDK.Tool.DouyinBuilder") != null);
        if (dll == null) throw new InvalidOperationException("TTSDK Editor build tools were not loaded.");
        var t = dll.GetType("TTSDK.Tool.StarkBuilderSettings", true);
        var original = t.GetMethod("LoadSettings", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { true });
        if (original == null) throw new InvalidOperationException("Configure the Douyin app in TTSDK first.");
        var settings = UnityEngine.Object.Instantiate((UnityEngine.Object)original);
        try
        {
            DouyinWebGLTextureOptimization.Apply();
            Directory.CreateDirectory(output);
            t.GetField("OutputDir").SetValue(settings, output);
            t.GetField("isWebGL2").SetValue(settings, true);
            t.GetField("needCompress").SetValue(settings, true);
            t.GetField("isOldBuildFormat").SetValue(settings, false);
            void SetEnum(string name, string value)
            {
                var field = t.GetField(name);
                field.SetValue(settings, Enum.Parse(field.FieldType, value));
            }
            SetEnum("framework", "Wasm");
            SetEnum("wasmSubFramework", "WebGL");
            SetEnum("dataLoadType", "Package");
            var publishType = t.GetProperty("publishType");
            publishType.SetValue(settings, Enum.Parse(publishType.PropertyType, "AndroidWebGLWithIOS"));
            var build = dll.GetType("TTSDK.Tool.DouyinBuilder", true).GetMethod("BuildWebGL", new[] { t });
            var status = build.Invoke(null, new object[] { settings });
            var st = status.GetType();
            if (!(bool)st.GetProperty("Success").GetValue(status))
                throw new InvalidOperationException("TTSDK: " + st.GetProperty("ErrorMessage").GetValue(status),
                    (Exception)st.GetProperty("Exception").GetValue(status));
            string folder = Path.Combine(output, "tt-minigame");
            SyncProjectName(folder);
            AdaptAudio(folder);
            Debug.Log("Douyin game ready: " + folder);
        }
        finally { UnityEngine.Object.DestroyImmediate(settings); }
    }

    // Some SDK versions derive projectname from the directory, not the player title.
    internal static void SyncProjectName(string folder)
    {
        string file = Path.Combine(folder,"project.config.json");
        string json = File.ReadAllText(file);
        var key = new System.Text.RegularExpressions.Regex(@"""projectname""\s*:\s*""(?:\\.|[^""\\])*""");
        if (key.Matches(json).Count != 1)
            throw new InvalidDataException("Expected one projectname in " + file);
        string field = JsonUtility.ToJson(new ProjectTitle { projectname=PlayerSettings.productName });
        string updated = key.Replace(json, _ => field.Substring(1,field.Length-2));
        if (updated != json) File.WriteAllText(file,updated,new UTF8Encoding(false));
    }

    [Serializable] private sealed class ProjectTitle { public string projectname; }

    // TTSDK replaces Unity audio imports after the Unity build callbacks have run.
    // Bind only this player's three imports. Never modify the SDK or global adapter.
    internal static void AdaptAudio(string folder)
    {
        string file = Path.Combine(folder, "webgl.framework.js");
        string source = File.ReadAllText(file);
        if (source.Contains("var outpostSound = createOutpostAudio(")) return;
        string wrapper = File.ReadAllText(Path.Combine(Application.dataPath, "Editor/OutpostAudio.js.txt"));
        void ReplaceOnce(string expected, string value)
        {
            int at = source.IndexOf(expected, StringComparison.Ordinal);
            if (at < 0 || at != source.LastIndexOf(expected, StringComparison.Ordinal))
                throw new InvalidDataException("Unsupported Unity/TTSDK audio imports: " + expected);
            source = source.Replace(expected, value);
        }
        const string adapter = "UnityNamespace.UnitySoundAdapter._JS_Sound_";
        ReplaceOnce(adapter + "Load,", "outpostSound.load,");
        ReplaceOnce(adapter + "GetLength,", "outpostSound.length,");
        ReplaceOnce(adapter + "ReleaseInstance,", "outpostSound.release,");
        const string marker = "var asmLibraryArg=";
        ReplaceOnce(marker, "\n" + wrapper + "\n" + marker);
        File.WriteAllText(file, source, new UTF8Encoding(false));
    }
}
