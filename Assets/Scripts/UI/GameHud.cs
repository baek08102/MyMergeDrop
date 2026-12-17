using UnityEngine;

namespace MergeDrop
{
    /// <summary>다음 단계, 안내, 클리어·게임오버 문구를 IMGUI로 그리고, 그 위에 눈 깜빡임을 덮는다.</summary>
    public class GameHud : MonoBehaviour
    {
        static readonly Color WarningColor = new Color(0.72f, 0.11f, 0.08f);

        // 점수는 매기기만 하고 보여 주지 않는다. 켜면 플레이 화면과 결과에 다시 나온다.
        static readonly bool ShowScore = false;

        // 클리어 문구가 읽히도록 게임 화면을 어둡게 덮는 정도. 게임오버는 얼굴 그림이 이미 화면을 덮는다.
        const float ClearDim = 0.6f;

        GameConfig config;
        GameManager game;
        Dropper dropper;
        EyeBlink blink;
        GUIStyle textStyle;
        GUIStyle hintStyle;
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

            if (game.State == GameState.Playing)
            {
                DrawStatus(unit);
                DrawListening(unit);
            }
            else if (game.IsResultVisible)
            {
                DrawResult(unit);
            }

            // 글자까지 모두 덮어야 하므로 맨 마지막에 그린다.
            blink.Draw();
        }

        void DrawStatus(float unit)
        {
            if (ShowScore)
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

            GUI.Label(new Rect(unit, Screen.height - unit * 3.2f, unit * 20f, unit * 2.8f), UseHint(), textStyle);
        }

        // 결과는 위쪽에 크게, 안내는 타이틀의 시작 안내와 같은 자리에 띄운다.
        void DrawResult(float unit)
        {
            bool isCleared = game.State == GameState.Cleared;
            if (isCleared)
            {
                var prevColor = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, ClearDim);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;
            }

            ScreenText.Draw(new Rect(0f, unit * 3f, Screen.width, unit * 6f),
                isCleared ? "여의주 완성" : "게임 오버", warningStyle, isCleared ? Color.white : WarningColor);
            if (ShowScore)
                ScreenText.Draw(new Rect(0f, unit * 9f, Screen.width, unit * 2f), $"점수 {game.Score}", hintStyle, Color.white);
            if (game.CanRestart)
                ScreenText.Draw(new Rect(0f, unit * 24.5f, Screen.width, unit * 2.5f), "클릭해서 타이틀로", hintStyle, Color.white);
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
            ScreenText.Draw(area, text, warningStyle, WarningColor);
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

            textStyle = ScreenText.CreateStyle(config.Font, fontSize, TextAnchor.MiddleLeft);
            textStyle.normal.textColor = Color.white;
            hintStyle = ScreenText.CreateStyle(config.Font, unit * 1.4f, TextAnchor.MiddleCenter);
            warningStyle = ScreenText.CreateStyle(config.Font, unit * 3.4f, TextAnchor.MiddleCenter);
        }
    }
}
