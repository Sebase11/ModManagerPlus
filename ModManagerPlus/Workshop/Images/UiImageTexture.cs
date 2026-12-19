using UnityEngine;

namespace ModManagerPlus
{
    internal static class UiImageTexture
    {
        // Call exactly once on a freshly decoded, readable straight-alpha image,
        // after encoding any cache copy and before its final Apply().
        public static void PremultiplyAlpha(Texture2D texture)
        {
            Color32[] pixels = texture.GetPixels32();
            bool changed = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                if (pixel.a == 255) continue;
                pixels[i] = new Color32(UiImagePixels.Premultiply(pixel.r, pixel.a),
                    UiImagePixels.Premultiply(pixel.g, pixel.a),
                    UiImagePixels.Premultiply(pixel.b, pixel.a), pixel.a);
                changed = true;
            }
            if (changed) texture.SetPixels32(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
        }
    }
}
