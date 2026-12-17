using UnityEngine;

namespace MergeDrop
{
    /// <summary>배경이 밝거나 복잡해도 읽히도록, 검은 그림자를 깔고 글자를 그린다. OnGUI에서 부른다.</summary>
    public static class ScreenText
    {
        const float ShadowAlpha = 0.85f;

        // 글자 크기에 대한 그림자 거리의 비율.
        const float ShadowOffset = 0.035f;

        /// <summary>폰트를 넣은 기본 모양. 색은 Draw에서 정한다.</summary>
        public static GUIStyle CreateStyle(Font font, float size, TextAnchor alignment) =>
            new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = Mathf.RoundToInt(size),
                alignment = alignment,
                richText = true,
                wordWrap = false,
            };

        public static void Draw(Rect area, string text, GUIStyle style, Color color)
        {
            float offset = style.fontSize * ShadowOffset;
            var shadow = new Rect(area.x + offset, area.y + offset, area.width, area.height);

            style.normal.textColor = new Color(0f, 0f, 0f, ShadowAlpha * color.a);
            GUI.Label(shadow, text, style);
            style.normal.textColor = color;
            GUI.Label(area, text, style);
        }
    }
}
