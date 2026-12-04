using UnityEngine;

namespace UI
{
    /// <summary>
    /// Blurs a texture on the GPU: halves it a few times, then runs horizontal and vertical Gaussian passes
    /// with the blur material (Hidden/UI/GaussianBlur). Used once per pause on a screenshot of the game.
    /// </summary>
    public static class ScreenBlur
    {
        private static readonly int DirectionId = Shader.PropertyToID("_Direction");

        /// <summary>
        /// Returns a blurred copy of <paramref name="source"/> as a temporary render texture. Release it with
        /// <see cref="RenderTexture.ReleaseTemporary"/>. Without a material the copy is only downsampled.
        /// </summary>
        public static RenderTexture Blur(Texture source, Material material, int downsampleSteps, int iterations, float spread)
        {
            int width = source.width;
            int height = source.height;

            RenderTexture current = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            current.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, current);

            for (int i = 0; i < downsampleSteps; i++)
            {
                width = Mathf.Max(1, width / 2);
                height = Mathf.Max(1, height / 2);
                RenderTexture smaller = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                smaller.filterMode = FilterMode.Bilinear;
                Graphics.Blit(current, smaller);
                RenderTexture.ReleaseTemporary(current);
                current = smaller;
            }

            if (material == null || iterations <= 0)
            {
                return current;
            }

            RenderTexture other = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            other.filterMode = FilterMode.Bilinear;

            for (int i = 0; i < iterations; i++)
            {
                material.SetVector(DirectionId, new Vector4(spread / width, 0f, 0f, 0f));
                Graphics.Blit(current, other, material);
                material.SetVector(DirectionId, new Vector4(0f, spread / height, 0f, 0f));
                Graphics.Blit(other, current, material);
            }

            RenderTexture.ReleaseTemporary(other);
            return current;
        }
    }
}
