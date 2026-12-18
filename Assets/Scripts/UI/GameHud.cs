using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MergeDrop
{
    /// <summary>다음 단계, 시작 안내, 클리어·게임오버 문구를 화면 Canvas의 TextMeshPro로 띄운다.</summary>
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

        // 글자 크기. 아래쪽 안내, 작은 안내와 위쪽 표시, 결과 문구.
        const float HintSize = 1.4f;
        const float SmallSize = 1.1f;
        const float ResultSize = 3.4f;

        // 오른쪽 위 "다음" 칸. 화면 오른쪽 끝에서 잰 왼쪽 끝, 글자 칸 너비, 그림 크기.
        const float NextFromRight = 7f;
        const float NextLabelWidth = 4f;
        const float NextPictureLeft = 3.6f;
        const float NextSize = 1.6f;

        const string IntroMutter = "뒤에 초를 켜 둬야 해…";
        const string Mutter = "눈 떼면 안 돼…";
        const string CandleHint = "좌클릭 꾹 — 불 붙이기";
        const string PauseKeyHint = "ESC — 무당의 수첩";

        GameConfig config;
        GameManager game;
        Dropper dropper;

        Canvas canvas;
        TextMeshProUGUI pauseKey;
        TextMeshProUGUI introMutter;
        TextMeshProUGUI lookBackKey;
        TextMeshProUGUI mutter;
        TextMeshProUGUI candleHint;
        TextMeshProUGUI score;
        TextMeshProUGUI nextLabel;
        Image nextPicture;
        Image clearDim;
        TextMeshProUGUI result;
        TextMeshProUGUI resultScore;
        TextMeshProUGUI restart;

        public void Init(GameConfig gameConfig, GameManager owner, Dropper drop)
        {
            config = gameConfig;
            game = owner;
            dropper = drop;
            Build();
        }

        void Build()
        {
            canvas = ScreenCanvas.Create("HudCanvas", transform, 0);
            var root = canvas.transform;

            clearDim = ScreenCanvas.Panel(root, new Color(0f, 0f, 0f, ClearDim));
            ScreenCanvas.Fill(clearDim.rectTransform);

            pauseKey = ScreenCanvas.Line(root, config, 0.6f, 2f, SmallSize, PauseKeyHint);
            introMutter = ScreenCanvas.Line(root, config, IntroMutterY, 2.5f, HintSize, IntroMutter);
            lookBackKey = ScreenCanvas.Line(root, config, KeyHintY, 2.5f, HintSize, "Space");
            mutter = ScreenCanvas.Line(root, config, KeyHintY, 2.5f, HintSize, Mutter);

            candleHint = ScreenCanvas.Text(root, config, SmallSize, CandleHint);
            candleHint.rectTransform.sizeDelta = new Vector2(16f, 2.5f) * ScreenCanvas.Unit;

            score = ScreenCanvas.Text(root, config, SmallSize, "", TextAlignmentOptions.Left);
            ScreenCanvas.Place(score.rectTransform, 1f, 0.5f, 12f, NextSize);

            nextLabel = ScreenCanvas.Text(root, config, SmallSize, "다음", TextAlignmentOptions.Left);
            PlaceFromRight(nextLabel.rectTransform, NextFromRight, NextLabelWidth);
            nextPicture = ScreenCanvas.Panel(root, Color.white);
            nextPicture.preserveAspect = true;
            PlaceFromRight(nextPicture.rectTransform, NextFromRight - NextPictureLeft, NextSize);

            result = ScreenCanvas.Line(root, config, 3f, 6f, ResultSize);
            resultScore = ScreenCanvas.Line(root, config, 9f, 2f, HintSize);
            restart = ScreenCanvas.Line(root, config, KeyHintY, 2.5f, HintSize, "클릭해서 타이틀로");
        }

        // 오른쪽 위 칸은 화면 너비가 달라도 오른쪽 끝에서 같은 거리에 둔다.
        static void PlaceFromRight(RectTransform rect, float fromRight, float width)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(-fromRight * ScreenCanvas.Unit, -0.5f * ScreenCanvas.Unit);
            rect.sizeDelta = new Vector2(width, NextSize) * ScreenCanvas.Unit;
        }

        void LateUpdate()
        {
            if (game == null)
                return;

            // 키 안내와 수첩 안내는 천천히 흐려졌다 또렷해진다.
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f);

            bool isIntro = game.NeedsLookBackHint;
            float introAlpha = isIntro ? game.IntroMutterAlpha : 0f;
            Show(lookBackKey, isIntro, Mathf.Lerp(0.35f, 0.9f, wave));
            Show(introMutter, introAlpha > 0f, introAlpha * 0.9f);

            bool needsCandle = !isIntro && game.NeedsCandleHint;
            Show(candleHint, needsCandle, 0.9f);
            if (needsCandle && Camera.main != null)
                ScreenCanvas.CenterAt(candleHint.rectTransform, canvas, Camera.main.WorldToScreenPoint(game.CandleHintPoint));

            bool isStatus = !isIntro && !needsCandle && game.IsAtTrunk;
            ShowStatus(isStatus);

            bool isResult = !isIntro && !needsCandle && !isStatus && game.IsResultVisible;
            ShowResult(isResult);

            float mutterAlpha = game.MutterAlpha;
            Show(mutter, mutterAlpha > 0f, mutterAlpha * 0.9f);

            Show(pauseKey, !PauseMenu.HasOpened && game.State <= GameState.Playing, Mathf.Lerp(0.35f, 0.85f, wave));
        }

        void ShowStatus(bool isShown)
        {
            Show(score, isShown && ShowScore, 1f);
            if (score.enabled)
                score.text = $"점수  {game.Score}";

            nextLabel.enabled = nextPicture.enabled = isShown;
            if (!isShown)
                return;

            int next = dropper.NextLevel;
            nextPicture.sprite = config.Sprite(next);
            nextPicture.color = config.Color(next);
        }

        // 결과는 위쪽에 크게, 안내는 타이틀의 시작 안내와 같은 자리에 띄운다.
        void ShowResult(bool isShown)
        {
            bool isCleared = isShown && game.State == GameState.Cleared;
            clearDim.enabled = isCleared;

            Show(result, isShown, 1f);
            if (isShown)
            {
                result.text = isCleared ? "여의주 완성" : "게임 오버";
                result.color = isCleared ? Color.white : WarningColor;
            }

            Show(resultScore, isShown && ShowScore, 1f);
            if (resultScore.enabled)
                resultScore.text = $"점수 {game.Score}";

            Show(restart, isShown && game.CanRestart, 1f);
        }

        static void Show(TextMeshProUGUI label, bool isShown, float alpha)
        {
            label.enabled = isShown;
            if (isShown)
                ScreenCanvas.SetAlpha(label, alpha);
        }
    }
}
