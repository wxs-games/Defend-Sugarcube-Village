using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Douyin.Prototype.Editor
{
    // Inject only into the temporary WebGL build scene. Never serialize account
    // configuration back into the source scene or into native test builds.
    internal sealed class RewardBuildConfig : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || report.summary.platform != BuildTarget.WebGL) return;
            string id = Environment.GetEnvironmentVariable("DOUYIN_REWARDED_AD_UNIT_ID")?.Trim();
            foreach (var root in scene.GetRootGameObjects())
            foreach (var game in root.GetComponentsInChildren<DefensePrototype>(true))
            {
                var settings = new SerializedObject(game);
                var enabled = settings.FindProperty("useDouyinRewardedAds");
                var unit = settings.FindProperty("douyinRewardedAdUnitId");
                if (!string.IsNullOrWhiteSpace(id))
                {
                    enabled.boolValue = true;
                    unit.stringValue = id;
                }
                if (Environment.GetEnvironmentVariable("DOUYIN_REWARD_ANALYTICS") == "1")
                    settings.FindProperty("reportRewardEvents").boolValue = true;
                if (enabled.boolValue && string.IsNullOrWhiteSpace(unit.stringValue))
                    throw new BuildFailedException("Rewarded ads enabled without an ad unit ID.");
                if (!enabled.boolValue)
                    Debug.LogWarning("Rewarded ads unconfigured. Free game only. No simulated ads in this build.");
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
