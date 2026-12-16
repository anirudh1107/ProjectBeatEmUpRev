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
        /// UV rect that shows a screen capture the right way up in a RawImage. The capture comes back upside down
        /// where UVs start at the top (Direct3D, Metal, Vulkan).
        /// </summary>
        public static Rect CaptureUvRect => SystemInfo.graphicsUVStartsAtTop ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);

        /// <summary>
        /// Captures the finished frame and returns a blurred copy (see <see cref="Blur"/>). Call it after
        /// WaitForEndOfFrame, and release the result with <see cref="RenderTexture.ReleaseTemporary"/>.
        /// </summary>
        public static RenderTexture CaptureScreen(Material material, int downsampleSteps, int iterations, float spread)
        {
            RenderTexture capture = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(capture);
            RenderTexture blurred = Blur(capture, material, downsampleSteps, iterations, spread);
            RenderTexture.ReleaseTemporary(capture);
            return blurred;
        }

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
