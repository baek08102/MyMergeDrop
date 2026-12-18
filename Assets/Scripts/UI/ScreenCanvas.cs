using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDrop
{
    /// <summary>
    /// 화면에 붙는 Canvas와 TextMeshPro 글자를 코드로 만든다. 크기와 자리는 화면 높이의 1/30을 1로 잰다.
    /// 글자에는 배경이 밝거나 복잡해도 읽히도록 검은 그림자(Underlay)를 깐다.
    /// </summary>
    public static class ScreenCanvas
    {
        // 기준 화면 높이. 화면 높이에 맞춰 늘고 줄어, 1 = 기준 높이의 1/30이다.
        const float ReferenceHeight = 1080f;
        public const float Unit = ReferenceHeight / 30f;

        // 그림자의 진하기와, 글자 오른쪽 아래로 비켜 그리는 정도.
        const float ShadowAlpha = 0.85f;
        const float ShadowOffset = 0.6f;
        const float ShadowSoftness = 0.15f;

        // 폰트 에셋마다 그림자를 켠 재질 하나를 나눠 쓴다.
        static readonly Dictionary<TMP_FontAsset, Material> shadowMaterials = new Dictionary<TMP_FontAsset, Material>();

        /// <summary>화면 위에 덮이는 Canvas를 만든다. order가 클수록 앞에 그린다.</summary>
        public static Canvas Create(string name, Transform parent, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceHeight * 16f / 9f, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>화면 너비 전체에 걸친 한 줄 글자를 만든다. top과 height는 위에서부터 잰다.</summary>
        public static TextMeshProUGUI Line(Transform parent, GameConfig config, float top, float height, float size,
            string text = "", TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var label = Text(parent, config, size, text, alignment);
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top * Unit);
            rect.sizeDelta = new Vector2(0f, height * Unit);
            return label;
        }

        /// <summary>정한 칸에 글자를 만든다. 칸은 Place로 옮긴다.</summary>
        public static TextMeshProUGUI Text(Transform parent, GameConfig config, float size, string text = "",
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);

            var label = go.AddComponent<TextMeshProUGUI>();
            if (config.TextFont != null)
            {
                label.font = config.TextFont;
                label.fontSharedMaterial = ShadowMaterial(config.TextFont);
            }
            label.fontSize = size * Unit;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            label.color = Color.white;
            label.text = text;
            return label;
        }

        /// <summary>화면 위쪽 왼쪽을 기준으로 칸을 놓는다. 모두 1/30 단위다.</summary>
        public static void Place(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left * Unit, -top * Unit);
            rect.sizeDelta = new Vector2(width * Unit, height * Unit);
        }

        /// <summary>화면 픽셀 좌표(아래가 0)를 Canvas 안의 자리로 바꿔, 칸의 가운데를 그곳에 둔다.</summary>
        public static void CenterAt(RectTransform rect, Canvas canvas, Vector2 screenPoint)
        {
            var root = (RectTransform)canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var local);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = local;
        }

        /// <summary>그림자 없이 색만 칠하는 판. 화면을 어둡게 덮는 막이나 무구 그림에 쓴다.</summary>
        public static Image Panel(Transform parent, Color color, Sprite sprite = null)
        {
            var go = new GameObject(sprite != null ? sprite.name : "Panel");
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>칸을 화면 전체로 늘린다.</summary>
        public static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>글자의 투명도만 바꾼다. 그림자도 함께 흐려진다.</summary>
        public static void SetAlpha(Graphic graphic, float alpha)
        {
            var color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }

        static Material ShadowMaterial(TMP_FontAsset font)
        {
            if (shadowMaterials.TryGetValue(font, out var material) && material != null)
                return material;

            material = new Material(font.material) { name = font.name + " Shadow" };
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, ShadowAlpha));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, ShadowOffset);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -ShadowOffset);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, ShadowSoftness);
            shadowMaterials[font] = material;
            return material;
        }
    }
}
