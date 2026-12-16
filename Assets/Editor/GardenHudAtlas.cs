using UnityEditor;
using UnityEngine;
using System.IO;

// Pack the approved HUD sprites without including the full concept in the player.
internal static class GardenHudAtlas
{
    [MenuItem("Tools/MiniGarden/Pack home HUD")]
    static void Pack()
    {
        const string path="Assets/Resources/MiniGarden/Hud.png";
        var source=new Texture2D(2,2);
        var atlas=new Texture2D(912,368,TextureFormat.RGBA32,false);
        try
        {
            source.LoadImage(File.ReadAllBytes("Docs/MiniatureGarden/Base-v3.png"));
            if(source.width!=910 || source.height!=1728) throw new InvalidDataException("Expected Base-v3 at 910x1728");
            atlas.SetPixels32(new Color32[912*368]);
            void Tile(int x,int y,int w,int h,int left,int top)
            {
                atlas.SetPixels(left,368-top-h,w,h,source.GetPixels(x,1728-y-h,w,h));
            }
            Tile(0,1586,910,142,0,0);
            Tile(102,20,85,65,0,152);
            Tile(337,20,85,65,90,152);
            Tile(550,20,70,65,180,152);
            Tile(733,20,78,65,260,152);
            
            
            Tile(635,1458,107,57,350,230);
            File.WriteAllBytes(path,atlas.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);
            ti.npotScale=TextureImporterNPOTScale.None;
            ti.mipmapEnabled=false;
            ti.wrapMode=TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        finally {Object.DestroyImmediate(source); Object.DestroyImmediate(atlas);}
    }
}

