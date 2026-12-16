using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 그림 에셋 없이 코드로 원·사각형 스프라이트를 만든다.
    /// 원 스프라이트는 지름 1, 사각형 스프라이트는 한 변 1 (월드 단위)이다.
    /// </summary>
    public static class ShapeFactory
    {
        const int CircleTextureSize = 256;
        const int VignetteTextureSize = 256;

        static Sprite circle;
        static Sprite square;
        static Sprite vignette;

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                    circle = CreateCircleSprite();
                return circle;
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "SquareTexture" };
                    var pixels = new Color32[16];
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(pixels);
                    tex.Apply();
                    square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                    square.name = "Square";
                }
                return square;
            }
        }

        /// <summary>가운데는 투명하고 가장자리로 갈수록 진해지는 흰 그림. 화면 크기로 늘려서 쓴다.</summary>
        public static Sprite Vignette
        {
            get
            {
                if (vignette == null)
                    vignette = CreateVignetteSprite();
                return vignette;
            }
        }

        static Sprite CreateVignetteSprite()
        {
            const int size = VignetteTextureSize;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "VignetteTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var fromCenter = new Vector2(x, y) / (size - 1) * 2f - Vector2.one;
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.3f, fromCenter.magnitude));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "Vignette";
            return sprite;
        }

        static Sprite CreateCircleSprite()
        {
            int size = CircleTextureSize;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "CircleTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                    // 가장자리 1.5픽셀은 부드럽게 흐리고, 안쪽은 가장자리로 갈수록 살짝 어둡게.
                    float alpha = Mathf.Clamp01(radius - dist - 0.5f);
                    float shade = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((dist / radius - 0.75f) / 0.25f));
                    byte v = (byte)(255 * shade);
                    pixels[y * size + x] = new Color32(v, v, v, (byte)(255 * alpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "Circle";
            return sprite;
        }
    }
}
