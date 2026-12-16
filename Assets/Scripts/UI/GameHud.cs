using UnityEngine;

namespace MergeDrop
{
    /// <summary>점수, 다음 단계, 클리어·게임오버 문구를 IMGUI로 그리고, 그 위에 눈 깜빡임을 덮는다.</summary>
    public class GameHud : MonoBehaviour
    {
        static readonly Color WarningColor = new Color(0.72f, 0.11f, 0.08f);
        static readonly Color WarningShadow = new Color(0f, 0f, 0f, 0.85f);

        GameConfig config;
        GameManager game;
        Dropper dropper;
        EyeBlink blink;
        GUIStyle textStyle;
        GUIStyle bigStyle;
        GUIStyle warningStyle;

        public void Init(GameConfig gameConfig, GameManager owner, Dropper drop, EyeBlink eyeBlink)
        {
            config = gameConfig;
            game = owner;
            dropper = drop;
            blink = eyeBlink;
        }

        void OnGUI()
        {
            if (game == null)
                return;

            // 들켰을 때의 얼굴과 어둠은 글자까지 모두 가린다.
            if (game.IsScareOnScreen)
                return;

            float unit = Screen.height / 30f;
            EnsureStyles(unit);

            GUI.Label(new Rect(unit, unit * 0.5f, unit * 12f, unit * 1.6f), $"점수  {game.Score}", textStyle);

            int next = dropper.NextLevel;
            float boxX = Screen.width - unit * 7f;
            GUI.Label(new Rect(boxX, unit * 0.5f, unit * 4f, unit * 1.6f), "다음", textStyle);
            float size = unit * 1.6f;
            var nextRect = new Rect(boxX + unit * 3.6f, unit * 0.5f, size, size);
            var prevColor = GUI.color;
            GUI.color = config.Color(next);
            DrawSprite(nextRect, config.Sprite(next));
            GUI.color = prevColor;

            if (game.State == GameState.Playing)
                GUI.Label(new Rect(unit, Screen.height - unit * 3.2f, unit * 20f, unit * 2.8f), UseHint(), textStyle);

            if (game.State == GameState.Playing)
                DrawListening(unit);

            if (game.IsResultVisible)
            {
                string result = game.State == GameState.Cleared
                    ? "여의주 완성!"
                    : $"게임 오버\n점수 {game.Score}";
                var area = new Rect(0, Screen.height * 0.35f, Screen.width, unit * 6f);
                string restart = game.CanRestart ? "클릭해서 다시 시작" : " ";
                GUI.Label(area, $"{result}\n<size={(int)(unit * 0.9f)}>{restart}</size>", bigStyle);
            }

            // 글자까지 모두 덮어야 하므로 맨 마지막에 그린다.
            blink.Draw();
        }

        // 귀신이 귀를 기울이면 화면 위쪽에 크게 알린다. 글씨는 가늘게 떨린다.
        void DrawListening(float unit)
        {
            if (!game.IsGhostListening)
                return;

            const string text = "소리 내지 마";
            float tremble = unit * 0.15f;
            var offset = new Vector2(Mathf.PerlinNoise(Time.time * 18f, 0.3f) - 0.5f, Mathf.PerlinNoise(Time.time * 18f, 7.7f) - 0.5f) * tremble;
            var area = new Rect(offset.x, unit * 0.6f + offset.y, Screen.width, unit * 4.4f);
            var shadow = new Rect(area.x + unit * 0.12f, area.y + unit * 0.12f, area.width, area.height);

            warningStyle.normal.textColor = WarningShadow;
            GUI.Label(shadow, text, warningStyle);
            warningStyle.normal.textColor = WarningColor;
            GUI.Label(area, text, warningStyle);
        }

        string UseHint()
        {
            for (int level = 1; level <= config.MaxLevel; level++)
            {
                if (config.GhostPush(level) > 0f)
                    return $"왼쪽 Ctrl + 클릭  무구 사용\n<size={(int)(textStyle.fontSize * 0.75f)}>{config.Name(level)}부터 쓸 수 있음</size>";
            }
            return "";
        }

        // 여러 그림을 한 장에 모은 이미지여도 해당 스프라이트 영역만, 비율을 지켜 그린다.
        static void DrawSprite(Rect area, Sprite sprite)
        {
            var texture = sprite.texture;
            var source = sprite.textureRect;
            float scale = Mathf.Min(area.width / source.width, area.height / source.height);
            var size = source.size * scale;
            var target = new Rect(area.center - size * 0.5f, size);
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                source.width / texture.width, source.height / texture.height);
            GUI.DrawTextureWithTexCoords(target, texture, uv);
        }

        void EnsureStyles(float unit)
        {
            int fontSize = Mathf.RoundToInt(unit * 1.1f);
            if (textStyle != null && textStyle.fontSize == fontSize)
                return;

            textStyle = new GUIStyle(GUI.skin.label)
            {
                font = config.Font,
                fontSize = fontSize,
                alignment = TextAnchor.MiddleLeft,
                richText = true,
            };
            textStyle.normal.textColor = Color.white;

            bigStyle = new GUIStyle(textStyle)
            {
                fontSize = Mathf.RoundToInt(unit * 1.8f),
                alignment = TextAnchor.MiddleCenter,
                richText = true,
            };

            warningStyle = new GUIStyle(bigStyle) { fontSize = Mathf.RoundToInt(unit * 3.4f) };
        }
    }
}
