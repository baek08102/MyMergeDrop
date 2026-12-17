using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MergeDrop
{
    /// <summary>
    /// 타이틀 씬과 게임 씬을 오간다. 화면을 검게 닫고 씬을 바꾼 뒤 다시 연다. 소리도 함께 작아졌다 커진다.
    /// 처음 부를 때 스스로 만들어지고, 씬이 바뀌어도 남는다.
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

        static SceneFlow instance;

        float darkness;
        bool isMoving;

        public static void GoToTitle() => Go(TitleScene);

        public static void GoToGame() => Go(GameScene);

        // 바꾸는 동안 온 요청은 무시해, 연달아 클릭해도 화면을 건너뛰지 않는다.
        static void Go(string sceneName)
        {
            if (instance == null)
            {
                instance = new GameObject("SceneFlow").AddComponent<SceneFlow>();
                DontDestroyOnLoad(instance.gameObject);
            }

            if (!instance.isMoving)
                instance.StartCoroutine(instance.Move(sceneName));
        }

        IEnumerator Move(string sceneName)
        {
            isMoving = true;
            yield return FadeTo(1f);

            // 빌드 씬 목록에 없으면 null이다. 그때는 지금 씬을 다시 보여 준다.
            var loading = SceneManager.LoadSceneAsync(sceneName);
            if (loading != null)
                yield return loading;

            yield return FadeTo(0f);
            isMoving = false;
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
            if (darkness <= 0f || Event.current.type != EventType.Repaint)
                return;

            GUI.depth = GuiDepth;
            var prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, darkness);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prevColor;
        }

        // 바꾸는 도중에 플레이를 멈춰도 소리가 작아진 채로 남지 않게 한다.
        void OnDestroy() => AudioListener.volume = 1f;
    }
}
