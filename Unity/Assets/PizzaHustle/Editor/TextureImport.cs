using UnityEditor;

namespace PizzaHustle.EditorTools
{
    /// <summary>How the photo textures are imported: what is colour, what is data, and small on the phone.</summary>
    public class TextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (assetPath.Contains("Resources/UI/Hints/"))
            {
                var h = (TextureImporter)assetImporter;
                h.textureType = TextureImporterType.Default;
                h.alphaIsTransparency = true;
                h.npotScale = TextureImporterNPOTScale.None;
                h.mipmapEnabled = false;
                h.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                return;
            }
            if (assetPath.Contains("Resources/UI/Openings/"))
            {
                // chapter pictures: shown one at a time across the whole screen
                var o = (TextureImporter)assetImporter;
                o.textureType = TextureImporterType.Default;
                o.sRGBTexture = true;
                o.npotScale = TextureImporterNPOTScale.None;
                o.mipmapEnabled = false;
                o.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                o.maxTextureSize = 2048;
                o.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (assetPath.Contains("Resources/UI/"))
            {
                // menu art: whole pixels, its own shape, clean edges when shrunk
                var u = (TextureImporter)assetImporter;
                u.textureType = TextureImporterType.Default;
                u.sRGBTexture = true;
                u.alphaSource = TextureImporterAlphaSource.FromInput;
                u.alphaIsTransparency = true;
                u.npotScale = TextureImporterNPOTScale.None;
                u.mipmapEnabled = true;
                u.mipMapBias = -0.4f;
                u.wrapMode = assetPath.EndsWith("checker.png") ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp;
                u.maxTextureSize = 4096;
                u.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!assetPath.Contains("Resources/Textures")) return;
            if (assetPath.Contains("Textures/Wipe"))
            {
                // the spills are painted onto one sheet in code, so they stay readable; the cloth is only drawn
                var s = (TextureImporter)assetImporter;
                bool cloth = assetPath.EndsWith("cloth.png");
                s.textureType = TextureImporterType.Default;
                s.sRGBTexture = true;
                s.alphaSource = TextureImporterAlphaSource.FromInput;
                s.alphaIsTransparency = true;
                s.isReadable = !cloth;
                s.mipmapEnabled = cloth;
                s.wrapMode = UnityEngine.TextureWrapMode.Clamp;
                s.maxTextureSize = 512;
                s.textureCompression = cloth ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                return;
            }
            if (assetPath.Contains("Textures/Surfaces"))
            {
                var w = (TextureImporter)assetImporter;
                w.sRGBTexture = true;
                w.mipmapEnabled = true;
                w.anisoLevel = 8;
                w.wrapMode = assetPath.EndsWith("boxlid.png") ? UnityEngine.TextureWrapMode.Clamp : UnityEngine.TextureWrapMode.Repeat;
                w.maxTextureSize = 1024;
                w.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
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
                t.maxTextureSize = surface || assetPath.EndsWith("_strip.png") || assetPath.EndsWith("olive.png") ? 1024 : 512;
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
