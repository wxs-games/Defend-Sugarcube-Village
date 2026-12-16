using UnityEditor;
using UnityEngine;

// The video-like enemy animations use UV-based atlases; keep source artwork intact
// and reduce only their WebGL imports. Other platforms retain their own settings.
public static class DouyinWebGLTextureOptimization
{
    private static readonly string[] Folders = {
        "Assets/Resources/OrganicCombat/StonekinMotionVideo",
        "Assets/Resources/OrganicCombat/GateWardenMotion",
        "Assets/Resources/OrganicCombat/EmberFoxMotion",
        "Assets/Resources/OrganicCombat/MossMotionVideo",
        "Assets/Resources/OrganicCombat/ColossusSlamVideo"
    };

    [MenuItem("Tools/Douyin/Optimize WebGL Media")]
    public static void Apply()
    {
        int changed = 0;
        // Legacy motion uses normalized UVs. Keep the current MiniGarden stride pages untouched.
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", Folders))
            changed += LimitAtlas(AssetDatabase.GUIDToAssetPath(guid), 512);
        // These are older fallback frames. Keep the live vehicle atlases at full resolution.
        string[] fallback = { "Assets/Resources/DefenseArena/CannonAim",
            "Assets/Resources/DefenseArena/MortarAim", "Assets/Resources/DefenseArena/MortarVideoAim",
            "Assets/Resources/DefenseArena/CardIdleMortar", "Assets/Resources/OrganicCombat/ColossusWalk",
            "Assets/Resources/OrganicCombat/ColossusRoar" };
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", fallback))
            changed += LimitAtlas(AssetDatabase.GUIDToAssetPath(guid), 256);
        changed += LimitAtlas("Assets/Resources/Outpost/Carry.png",1024);
        foreach (var key in new[] { "Bristleback","BuildCarrier","Hornhide","Moonwing","Stonekin","VioletStalker" })
            changed += LimitAtlas("Assets/Resources/OrganicCombat/"+key+".png",512);
        int sounds = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] {"Assets/Resources"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) continue;
            bool music = path.Contains("PreparationLoop") || path.Contains("LowIntegrityTension") || path.Contains("BattleLoop");
            var previous = importer.GetOverrideSampleSettings("WebGL");
            var settings = previous;
            settings.preloadAudioData = true;
            settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.quality = music ? .62f : .82f;
            if (importer.ContainsSampleSettingsOverride("WebGL") && settings.Equals(previous)) continue;
            if (!importer.SetOverrideSampleSettings("WebGL", settings))
                throw new System.InvalidOperationException("WebGL audio override rejected: " + path);
            importer.SaveAndReimport();
            sounds++;
        }
        Debug.Log($"Douyin WebGL media updated: {changed} textures, {sounds} clips");
    }

    private static int LimitAtlas(string path, int size)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return 0;
        var settings = importer.GetPlatformTextureSettings("WebGL");
        if (settings.overridden && settings.maxTextureSize <= size) return 0;
        settings.overridden = true;
        settings.maxTextureSize = size;
        importer.SetPlatformTextureSettings(settings);
        importer.SaveAndReimport();
        return 1;
    }
}
