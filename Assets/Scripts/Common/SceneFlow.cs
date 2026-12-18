using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MergeDrop
{
    /// <summary>
    /// 타이틀 씬과 게임 씬을 오간다. 화면을 검게 닫고 씬을 바꾼 뒤 다시 연다. 소리도 함께 작아졌다 커진다.
    /// 처음 부를 때 스스로 만들어지고, 씬이 바뀌어도 남는다.
    /// 게임으로 갈 때는 게임을 켠 뒤 처음 한 번만, 검은 화면에 안내 글을 띄웠다가 넘어갈 수 있다.
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        const string TitleScene = "Title";
        const string GameScene = "SampleScene";

        // 화면이 닫히는 시간과 열리는 시간(초). 각각 이만큼 걸린다.
        const float FadeTime = 0.4f;

        // 씬을 읽느라 한 프레임이 길어져도 화면이 한 번에 열리지 않게 한다.
        const float MaxFadeStep = 0.05f;

        // 다른 OnGUI 글자까지 모두 덮는다. 작을수록 앞에 그린다.
        const int GuiDepth = -1000;

        // 안내 글이 나타나고 사라지는 데 각각 걸리는 시간과, 다 보인 채 머무는 시간(초). 클릭으로 넘길 수 없다.
        const float NoticeFadeTime = 0.5f;
        const float NoticeHoldTime = 2.5f;

        // 안내 글 크기와, 그 아래 덧붙이는 작은 글의 크기. 화면 높이의 1/30이 1이다.
        const float NoticeSize = 1.6f;
        const float DetailSize = 1f;

        static SceneFlow instance;

        // 안내를 이미 보여 줬는지. 프로젝트에서 도메인 리로드를 꺼 두어 플레이할 때마다 직접 되돌린다.
        static bool noticeShown;

        float darkness;
        bool isMoving;

        string noticeText;
        string noticeDetail;
        Font noticeFont;
        float noticeAlpha;
        GUIStyle noticeStyle;
        GUIStyle detailStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => noticeShown = false;

        public static void GoToTitle() => Go(TitleScene, null, null, null);

        public static void GoToGame() => Go(GameScene, null, null, null);

        /// <summary>
        /// 게임으로 간다. 게임을 켠 뒤 처음 한 번은 화면이 닫힌 뒤 <paramref name="notice"/>와,
        /// 그 아래 작은 글씨로 <paramref name="detail"/>을 띄웠다가 넘어간다.
        /// </summary>
        public static void GoToGame(string notice, string detail, Font font) =>
            Go(GameScene, noticeShown ? null : notice, detail, font);

        // 바꾸는 동안 온 요청은 무시해, 연달아 클릭해도 화면을 건너뛰지 않는다.
        static void Go(string sceneName, string notice, string detail, Font font)
        {
            if (instance == null)
            {
                instance = new GameObject("SceneFlow").AddComponent<SceneFlow>();
                DontDestroyOnLoad(instance.gameObject);
            }

            if (!instance.isMoving)
                instance.StartCoroutine(instance.Move(sceneName, notice, detail, font));
        }

        IEnumerator Move(string sceneName, string notice, string detail, Font font)
        {
            isMoving = true;
            yield return FadeTo(1f);

            // 빌드 씬 목록에 없으면 null이다. 그때는 지금 씬을 다시 보여 준다.
            var loading = SceneManager.LoadSceneAsync(sceneName);

            // 안내를 보여 주는 동안 씬을 미리 읽어 두고, 안내가 끝나면 바로 바꾼다.
            if (!string.IsNullOrEmpty(notice))
            {
                if (loading != null)
                    loading.allowSceneActivation = false;

                noticeShown = true;
                yield return ShowNotice(notice, detail, font);

                if (loading != null)
                    loading.allowSceneActivation = true;
            }

            if (loading != null)
                yield return loading;

            yield return FadeTo(0f);
            isMoving = false;
        }

        IEnumerator ShowNotice(string text, string detail, Font font)
        {
            noticeText = text;
            noticeDetail = detail;
            noticeFont = font;
            noticeStyle = null;
            detailStyle = null;

            yield return FadeNotice(1f);
            for (float held = 0f; held < NoticeHoldTime; held += Time.unscaledDeltaTime)
                yield return null;
            yield return FadeNotice(0f);

            noticeText = null;
        }

        IEnumerator FadeNotice(float target)
        {
            while (!Mathf.Approximately(noticeAlpha, target))
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep) / NoticeFadeTime;
                noticeAlpha = Mathf.MoveTowards(noticeAlpha, target, step);
                yield return null;
            }
        }

        IEnumerator FadeTo(float target)
        {
            while (!Mathf.Approximately(darkness, target))
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep) / FadeTime;
                darkness = Mathf.MoveTowards(darkness, target, step);
                AudioListener.volume = 1f - darkness;
                yield return null;
            }
        }

        void OnGUI()
        {
            // 그리는 순서는 Repaint보다 앞선 이벤트에서 정해지므로, 그리지 않는 이벤트에서도 늘 먼저 정한다.
            GUI.depth = GuiDepth;
            if (darkness <= 0f || Event.current.type != EventType.Repaint)
                return;

            var prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, darkness);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prevColor;

            if (noticeText == null || noticeAlpha <= 0f)
                return;

            float unit = Screen.height / 30f;
            int size = Mathf.RoundToInt(unit * NoticeSize);
            if (noticeStyle == null || noticeStyle.fontSize != size)
                noticeStyle = ScreenText.CreateStyle(noticeFont, size, TextAnchor.MiddleCenter);

            var area = new Rect(0f, (Screen.height - unit * 3f) * 0.5f, Screen.width, unit * 3f);
            ScreenText.Draw(area, noticeText, noticeStyle, new Color(1f, 1f, 1f, noticeAlpha));

            if (string.IsNullOrEmpty(noticeDetail))
                return;

            int detailSize = Mathf.RoundToInt(unit * DetailSize);
            if (detailStyle == null || detailStyle.fontSize != detailSize)
                detailStyle = ScreenText.CreateStyle(noticeFont, detailSize, TextAnchor.MiddleCenter);

            var detailArea = new Rect(0f, area.yMax + unit * 0.5f, Screen.width, unit * 2f);
            ScreenText.Draw(detailArea, noticeDetail, detailStyle, new Color(1f, 1f, 1f, noticeAlpha * 0.75f));
        }

        // 바꾸는 도중에 플레이를 멈춰도 소리가 작아진 채로 남지 않게 한다.
        void OnDestroy() => AudioListener.volume = 1f;
    }
}
