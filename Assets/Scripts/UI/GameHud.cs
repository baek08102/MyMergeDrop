using UnityEngine;

namespace MergeDrop
{
    /// <summary>다음 단계, 시작 안내, 클리어·게임오버 문구를 IMGUI로 그린다.</summary>
    public class GameHud : MonoBehaviour
    {
        static readonly Color WarningColor = new Color(0.72f, 0.11f, 0.08f);

        // 점수는 매기기만 하고 보여 주지 않는다. 켜면 플레이 화면과 결과에 다시 나온다.
        static readonly bool ShowScore = false;

        // 클리어 문구가 읽히도록 게임 화면을 어둡게 덮는 정도. 게임오버는 얼굴 그림이 이미 화면을 덮는다.
        const float ClearDim = 0.6f;

        // 화면 높이의 1/30을 1로 잰, 아래쪽 안내 줄의 위치. 시작할 때의 혼잣말은 키 안내 바로 위에 띄운다.
        const float KeyHintY = 24.5f;
        const float IntroMutterY = 22f;

        const string IntroMutter = "뒤에 초를 켜 둬야 해…";
        const string CandleHint = "좌클릭 꾹 — 불 붙이기";
        const string PauseKeyHint = "ESC — 무당의 수첩";

        GameConfig config;
        GameManager game;
        Dropper dropper;
        GUIStyle textStyle;
        GUIStyle hintStyle;
        GUIStyle smallHintStyle;
        GUIStyle warningStyle;

        public void Init(GameConfig gameConfig, GameManager owner, Dropper drop)
        {
            config = gameConfig;
            game = owner;
            dropper = drop;
        }

        void OnGUI()
        {
            if (game == null)
                return;

            float unit = Screen.height / 30f;
            EnsureStyles(unit);

            if (game.NeedsLookBackHint)
            {
                DrawLookBackKey(unit);
                float introMutter = game.IntroMutterAlpha;
                if (introMutter > 0f)
                    DrawLine(unit, IntroMutterY, IntroMutter, introMutter * 0.9f);
            }
            else if (game.NeedsCandleHint)
                DrawCandleHint(unit);
            else if (game.IsAtTrunk)
                DrawStatus(unit);
            else if (game.IsResultVisible)
                DrawResult(unit);

            float mutter = game.MutterAlpha;
            if (mutter > 0f)
                DrawMutter(unit, mutter);

            if (!PauseMenu.HasOpened && game.State <= GameState.Playing)
                DrawPauseKey(unit);
        }

        // 수첩을 한 번 볼 때까지 화면 위쪽 가운데에서 ESC를 알려 준다. 돌아보는 키 안내처럼 천천히 숨 쉰다.
        void DrawPauseKey(float unit)
        {
            float alpha = Mathf.Lerp(0.35f, 0.85f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f));
            ScreenText.Draw(new Rect(0f, unit * 0.6f, Screen.width, unit * 2f), PauseKeyHint, smallHintStyle, new Color(1f, 1f, 1f, alpha));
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

        // 돌아보는 법을 몸으로 알게, 키 이름만 띄운다. 타이틀의 시작 안내와 같은 자리에서 천천히 흐려졌다 또렷해진다.
        void DrawLookBackKey(float unit)
        {
            float alpha = Mathf.Lerp(0.35f, 0.9f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f));
            DrawLine(unit, KeyHintY, "Space", alpha);
        }

        // 무당의 혼잣말. 돌아보는 키 안내와 같은 자리, 같은 글씨로 띄운다.
        void DrawMutter(float unit, float alpha) => DrawLine(unit, KeyHintY, "눈 떼면 안 돼…", alpha * 0.9f);

        // 첫 촛불을 붙이기 전, 깜깜한 길에서도 찾을 수 있게 초 바로 위에 붙여 띄운다.
        void DrawCandleHint(float unit)
        {
            var cam = Camera.main;
            if (cam == null)
                return;

            Vector3 point = cam.WorldToScreenPoint(game.CandleHintPoint);
            float width = unit * 16f;
            var area = new Rect(point.x - width * 0.5f, Screen.height - point.y - unit * 1.25f, width, unit * 2.5f);
            ScreenText.Draw(area, CandleHint, smallHintStyle, new Color(1f, 1f, 1f, 0.9f));
        }

        void DrawLine(float unit, float y, string text, float alpha) =>
            ScreenText.Draw(new Rect(0f, unit * y, Screen.width, unit * 2.5f), text, hintStyle, new Color(1f, 1f, 1f, alpha));

        // 여러 그림을 한 장에 모은 이미지여도 해당 스프라이트 영역만, 비율을 지켜 그린다.
        public static void DrawSprite(Rect area, Sprite sprite)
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
            smallHintStyle = ScreenText.CreateStyle(config.Font, unit * 1.1f, TextAnchor.MiddleCenter);
            warningStyle = ScreenText.CreateStyle(config.Font, unit * 3.4f, TextAnchor.MiddleCenter);
        }
    }
}
