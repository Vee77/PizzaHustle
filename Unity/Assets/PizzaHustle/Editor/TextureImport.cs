using UnityEditor;

namespace PizzaHustle.EditorTools
{
    /// <summary>How the photo textures are imported: what is colour, what is data, and small on the phone.</summary>
    public class TextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Textures")) return;
            var t = (TextureImporter)assetImporter;
            if (assetPath.Contains("Textures/Food"))
            {
                // surfaces are mixed into the pizza's own texture by the processor, so they must stay readable
                bool surface = System.Array.Exists(new[] { "cheese", "crust", "burnt", "dough", "sauce" }, n => assetPath.EndsWith(n + ".png"));
                t.textureType = TextureImporterType.Default;
                t.sRGBTexture = true;
                t.isReadable = surface;
                t.mipmapEnabled = !surface;
                t.wrapMode = surface ? UnityEngine.TextureWrapMode.Mirror : UnityEngine.TextureWrapMode.Clamp;
                t.maxTextureSize = surface ? 1024 : 256;
                t.textureCompression = surface ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
                return;
            }
            t.textureType = assetPath.Contains("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = assetPath.Contains("_color");
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = false;
            t.anisoLevel = 8;
            t.maxTextureSize = 1024;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
