using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

        // 다른 화면 글자까지 모두 덮는다. 클수록 앞에 그린다.
        const int CanvasOrder = 1000;

        // 안내 글이 나타나고 사라지는 데 각각 걸리는 시간과, 다 보인 채 머무는 시간(초). 클릭으로 넘길 수 없다.
        const float NoticeFadeTime = 0.5f;
        const float NoticeHoldTime = 2.5f;

        // 안내 글 크기와, 그 아래 덧붙이는 작은 글의 크기와 진하기. 화면 높이의 1/30이 1이다.
        const float NoticeSize = 1.6f;
        const float DetailSize = 1f;
        const float DetailAlpha = 0.75f;

        static SceneFlow instance;

        // 안내를 이미 보여 줬는지. 프로젝트에서 도메인 리로드를 꺼 두어 플레이할 때마다 직접 되돌린다.
        static bool noticeShown;

        float darkness;
        bool isMoving;

        Canvas canvas;
        Image curtain;
        TextMeshProUGUI notice;
        TextMeshProUGUI detail;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => noticeShown = false;

        public static void GoToTitle() => Go(TitleScene, null, null, null);

        public static void GoToGame() => Go(GameScene, null, null, null);

        /// <summary>
        /// 게임으로 간다. 게임을 켠 뒤 처음 한 번은 화면이 닫힌 뒤 <paramref name="noticeText"/>와,
        /// 그 아래 작은 글씨로 <paramref name="detailText"/>를 띄웠다가 넘어간다.
        /// </summary>
        public static void GoToGame(string noticeText, string detailText, GameConfig config) =>
            Go(GameScene, noticeShown ? null : noticeText, detailText, config);

        // 바꾸는 동안 온 요청은 무시해, 연달아 클릭해도 화면을 건너뛰지 않는다.
        static void Go(string sceneName, string noticeText, string detailText, GameConfig config)
        {
            if (instance == null)
            {
                instance = new GameObject("SceneFlow").AddComponent<SceneFlow>();
                DontDestroyOnLoad(instance.gameObject);
                instance.BuildCurtain();
            }

            if (!instance.isMoving)
                instance.StartCoroutine(instance.Move(sceneName, noticeText, detailText, config));
        }

        void BuildCurtain()
        {
            canvas = ScreenCanvas.Create("Canvas", transform, CanvasOrder);
            curtain = ScreenCanvas.Panel(canvas.transform, Color.clear);
            ScreenCanvas.Fill(curtain.rectTransform);
            canvas.enabled = false;
        }

        IEnumerator Move(string sceneName, string noticeText, string detailText, GameConfig config)
        {
            isMoving = true;
            yield return FadeTo(1f);

            // 빌드 씬 목록에 없으면 null이다. 그때는 지금 씬을 다시 보여 준다.
            var loading = SceneManager.LoadSceneAsync(sceneName);

            // 안내를 보여 주는 동안 씬을 미리 읽어 두고, 안내가 끝나면 바로 바꾼다.
            if (!string.IsNullOrEmpty(noticeText))
            {
                if (loading != null)
                    loading.allowSceneActivation = false;

                noticeShown = true;
                yield return ShowNotice(noticeText, detailText, config);

                if (loading != null)
                    loading.allowSceneActivation = true;
            }

            if (loading != null)
                yield return loading;

            yield return FadeTo(0f);
            isMoving = false;
        }

        IEnumerator ShowNotice(string noticeText, string detailText, GameConfig config)
        {
            // 안내 글의 가운데가 화면 가운데에 오게 하고, 작은 글은 그 바로 아래에 둔다.
            if (notice == null)
            {
                notice = ScreenCanvas.Line(canvas.transform, config, 13.5f, 3f, NoticeSize);
                detail = ScreenCanvas.Line(canvas.transform, config, 17f, 2f, DetailSize);
            }
            notice.text = noticeText;
            detail.text = detailText ?? "";
            notice.enabled = detail.enabled = true;

            yield return FadeNotice(0f, 1f);
            for (float held = 0f; held < NoticeHoldTime; held += Time.unscaledDeltaTime)
                yield return null;
            yield return FadeNotice(1f, 0f);

            notice.enabled = detail.enabled = false;
        }

        IEnumerator FadeNotice(float from, float to)
        {
            for (float alpha = from; ; )
            {
                ScreenCanvas.SetAlpha(notice, alpha);
                ScreenCanvas.SetAlpha(detail, alpha * DetailAlpha);
                if (Mathf.Approximately(alpha, to))
                    yield break;
                yield return null;
                alpha = Mathf.MoveTowards(alpha, to, Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep) / NoticeFadeTime);
            }
        }

        IEnumerator FadeTo(float target)
        {
            canvas.enabled = true;
            while (!Mathf.Approximately(darkness, target))
            {
                float step = Mathf.Min(Time.unscaledDeltaTime, MaxFadeStep) / FadeTime;
                darkness = Mathf.MoveTowards(darkness, target, step);
                curtain.color = new Color(0f, 0f, 0f, darkness);
                AudioListener.volume = 1f - darkness;
                yield return null;
            }
            canvas.enabled = darkness > 0f;
        }

        // 바꾸는 도중에 플레이를 멈춰도 소리가 작아진 채로 남지 않게 한다.
        void OnDestroy() => AudioListener.volume = 1f;
    }
}
