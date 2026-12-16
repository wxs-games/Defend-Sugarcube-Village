using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Run in a disposable copy to keep platform settings out of the WebGL project.
public static class SugarcubePreview
{
    public static void Build()
    {
        string dest = Environment.GetEnvironmentVariable("SUGARCUBE_OUTPUT");
        if (string.IsNullOrEmpty(dest) || !Application.isBatchMode)
            throw new BuildFailedException("Specify SUGARCUBE_OUTPUT in batch mode.");
        var target = EditorUserBuildSettings.activeBuildTarget;
        PlayerSettings.productName = "守住方糖村";
        PlayerSettings.bundleVersion = "0.2.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        string file;
        if (target == BuildTarget.Android)
        {
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.buildApkPerCpuArchitecture = false;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.wxsgames.boundarydefense.preview");
            PlayerSettings.Android.bundleVersionCode = 3;
            file = "Defend-Sugarcube-Village-v0.2.0-Android-arm64.apk";
        }
        else if (target == BuildTarget.StandaloneWindows64)
        {
            PlayerSettings.defaultScreenWidth=540;
            PlayerSettings.defaultScreenHeight=1170;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.resizableWindow=true;
            file = "Windows/DefendSugarcubeVillage.exe";
        }
        else throw new BuildFailedException("Expected Android or Windows x64.");
        string output=Path.Combine(dest,file);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray(),
            locationPathName=output, target=target, options=BuildOptions.CompressWithLz4HC
        });
        if(report.summary.result!=BuildResult.Succeeded) throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log("SUGARCUBE_OK " + output + " " + report.summary.totalSize);
    }
}
