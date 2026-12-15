using UnityEngine;

namespace MergeDrop
{
    /// <summary>점수, 다음 단계, 클리어·게임오버 문구를 IMGUI로 그린다.</summary>
    public class GameHud : MonoBehaviour
    {
        GameConfig config;
        GameManager game;
        Dropper dropper;
        GUIStyle textStyle;
        GUIStyle bigStyle;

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

            GUI.Label(new Rect(unit, unit * 0.5f, unit * 12f, unit * 1.6f), $"점수  {game.Score}", textStyle);

            // 다음 단계: 색 원 + 번호
            int next = dropper.NextLevel;
            float boxX = Screen.width - unit * 7f;
            GUI.Label(new Rect(boxX, unit * 0.5f, unit * 4f, unit * 1.6f), "다음", textStyle);
            float size = unit * 1.6f;
            var circleRect = new Rect(boxX + unit * 3.6f, unit * 0.5f, size, size);
            var prevColor = GUI.color;
            GUI.color = config.Color(next);
            GUI.DrawTexture(circleRect, config.Sprite(next).texture);
            GUI.color = prevColor;
            var numberStyle = new GUIStyle(textStyle) { alignment = TextAnchor.MiddleCenter };
            numberStyle.normal.textColor = new Color(0.12f, 0.12f, 0.16f);
            GUI.Label(circleRect, next.ToString(), numberStyle);

            if (game.State != GameState.Playing)
            {
                string result = game.State == GameState.Cleared
                    ? "여의주 완성!"
                    : $"게임 오버\n점수 {game.Score}";
                var area = new Rect(0, Screen.height * 0.35f, Screen.width, unit * 6f);
                string restart = game.CanRestart ? "클릭해서 다시 시작" : " ";
                GUI.Label(area, $"{result}\n<size={(int)(unit * 0.9f)}>{restart}</size>", bigStyle);
            }
        }

        void EnsureStyles(float unit)
        {
            int fontSize = Mathf.RoundToInt(unit * 1.1f);
            if (textStyle != null && textStyle.fontSize == fontSize)
                return;

            textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = fontSize,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
            };
            textStyle.normal.textColor = Color.white;

            bigStyle = new GUIStyle(textStyle)
            {
                fontSize = Mathf.RoundToInt(unit * 1.8f),
                alignment = TextAnchor.MiddleCenter,
                richText = true,
            };
        }
    }
}
