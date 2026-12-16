using UnityEditor;

// These larger atlases exist only for the editor's local preview.
internal sealed class RadarPreviewImporter : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Editor/RadarPreview/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
    }
}
