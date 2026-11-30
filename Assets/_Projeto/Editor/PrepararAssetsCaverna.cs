using UnityEditor;
using UnityEngine;
using System.IO;

public static class PrepararAssetsCaverna
{
    [MenuItem("Fox's Way Home/Preparar sprites da caverna")]
    public static void Preparar()
    {
        const string root = "Assets/classic_platformer_stone_cave";
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;
            string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (name == "pickable" || name.StartsWith("box") || name.StartsWith("lock") || name.StartsWith("strawberry")) continue;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Sprite;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            // Preserve existing sprite slices and world scale.
            importer.SaveAndReimport();
            count++;
        }
        Debug.Log("Caverna: " + count + " texturas PNG configuradas.");
    }
}
