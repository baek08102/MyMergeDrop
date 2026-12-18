using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// F1로 여닫는 이벤트 시험 메뉴. 에디터와 Development Build에서는 처음부터 쓸 수 있다.
    /// 일반 빌드에서는 잠겨 있다가, ESC 화면의 개발자 모드 버튼으로 열면 그때부터 F1도 동작한다.
    /// 버튼으로 다시 닫으면 잠긴다. 저장하지 않아 게임을 다시 켜면 잠긴 채로 시작한다.
    /// 귀신 장면, 등 뒤 소리, 촛불, 가로등, 귀신 거리, 무구, 게임 속도를 바로 일으켜 볼 수 있다.
    /// </summary>
    public class EventTestMenu : MonoBehaviour
    {
        // 1080p 화면에서의 메뉴 크기. 화면 높이에 맞춰 키우거나 줄인다.
        const float Width = 380f;
        const float Height = 560f;
        const float BaseScreenHeight = 1080f;
        const float BaseScale = 1.3f;
        const float TopMargin = 80f;

        static EventTestMenu instance;

        bool isOpen;

        // 메뉴를 쓸 수 있는지. 일반 빌드에서는 개발자 모드 버튼으로 켜고 끈다.
        bool isUnlocked;
        Rect area;
        Vector2 scroll;

        /// <summary>메뉴가 열려 있고 마우스가 그 위에 있는지. 이때 누른 것은 게임이 받지 않는다.</summary>
        public static bool IsPointerOver
        {
            get
            {
                if (instance == null || !instance.isOpen || Mouse.current == null)
                    return false;
                Vector2 mouse = Mouse.current.position.ReadValue();
                // 화면 좌표는 아래가 0이고, 메뉴 좌표는 위가 0이다.
                var point = new Vector2(mouse.x, Screen.height - mouse.y) / instance.Scale;
                return instance.area.Contains(point);
            }
        }

        /// <summary>메뉴가 열려 있는지.</summary>
        public static bool IsOpen => instance != null && instance.isOpen;

        /// <summary>개발자 모드 버튼에서 부른다. 닫혀 있으면 열고, 열려 있으면 닫는다. 일반 빌드에서는 닫을 때 다시 잠근다.</summary>
        public static void Toggle()
        {
            if (instance == null)
                return;

            bool open = !instance.isOpen;
            instance.isUnlocked = open || Debug.isDebugBuild;
            instance.SetOpen(open);
        }

        float Scale => Screen.height / BaseScreenHeight * BaseScale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (instance != null)
                return;

            instance = new GameObject("EventTestMenu").AddComponent<EventTestMenu>();
            instance.isUnlocked = Debug.isDebugBuild;
            DontDestroyOnLoad(instance.gameObject);
        }

        void Update()
        {
            // 게임이 끝나거나 메뉴가 잠기면 게임오버 연출과 게임이 제 속도로 가게 배속을 푼다.
            var game = FindFirstObjectByType<GameManager>();
            if (Time.timeScale > 1f && (!isUnlocked || game == null || game.State != GameState.Playing))
                Time.timeScale = 1f;

            if (!isUnlocked)
                return;

            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
                SetOpen(!isOpen);
            if (isOpen)
                Cursor.visible = true;
        }

        void SetOpen(bool open)
        {
            if (isOpen == open)
                return;

            isOpen = open;
            // 길을 보는 동안은 라이터가 커서를 숨기므로, 메뉴를 여는 동안만 보이게 한다.
            var lighter = FindFirstObjectByType<Lighter>();
            Cursor.visible = isOpen || lighter == null || !lighter.IsShown;
        }

        void OnGUI()
        {
            if (!isUnlocked)
                return;

            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            if (!isOpen)
            {
                GUI.Label(new Rect(Screen.width / Scale - 130f, Screen.height / Scale - 26f, 130f, 24f), "F1 이벤트 시험");
                return;
            }

            // 왼쪽 위 룸미러와 오른쪽 위 다음 무구를 가리지 않게 오른쪽 아래에 둔다.
            float height = Mathf.Min(Height, Screen.height / Scale - TopMargin - 8f);
            area = new Rect(Screen.width / Scale - Width - 8f, Screen.height / Scale - height - 8f, Width, height);
            GUILayout.BeginArea(area, GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("이벤트 시험 (F1로 닫기)");

            var title = FindFirstObjectByType<TitleScreen>();
            if (title != null)
                DrawTitle(title);

            var game = FindFirstObjectByType<GameManager>();
            if (game != null)
                DrawGame(game);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static void DrawTitle(TitleScreen title)
        {
            GUILayout.Label("타이틀");
            if (GUILayout.Button("가로등 아래 귀신"))
                title.ShowGhostNow();
        }

        static void DrawGame(GameManager game)
        {
            GUILayout.Label($"상태 {game.State}");
            if (game.State == GameState.Rite)
            {
                GUILayout.Label("여의주를 클릭해 주문을 채운다.");
                return;
            }
            if (game.State != GameState.Playing)
            {
                GUILayout.Label("퍼즐이 시작되면 버튼이 나온다.");
                return;
            }

            GUILayout.Label($"게임 속도 {Time.timeScale:0.#}배");
            using (new GUILayout.HorizontalScope())
            {
                foreach (float speed in new[] { 1f, 5f, 10f, 20f })
                {
                    if (GUILayout.Button($"{speed}배"))
                        Time.timeScale = speed;
                }
            }

            var hauntings = FindFirstObjectByType<Hauntings>();
            if (hauntings != null)
            {
                GUILayout.Label("귀신 장면");
                if (GUILayout.Button("룸미러 (트렁크를 볼 때)"))
                    hauntings.StartMirror();
                if (GUILayout.Button("촛불 얼굴 (누르고 초에 불 붙이기)"))
                    hauntings.StartCandleFace();
                if (GUILayout.Button("트렁크 얼굴 (누르고 뒤돌아보기)"))
                    hauntings.StartTrunkFace();
                if (GUILayout.Button("코앞 얼굴 (누르고 뒤돌아보기)"))
                    hauntings.StartTurnFace();
                if (GUILayout.Button("등 뒤 부름 (돌아볼 때까지 되풀이)"))
                    hauntings.StartCall();
                if (GUILayout.Button("발자국 물 튐 (길을 볼 때)"))
                    hauntings.StartFootsteps();
                if (GUILayout.Button("바람에 촛불 꺼짐"))
                    hauntings.StartGust();
                if (GUILayout.Button("혼잣말 보기"))
                    game.ShowMutter();
            }

            var sound = FindFirstObjectByType<GameSound>();
            if (sound != null)
            {
                GUILayout.Label("등 뒤 소리");
                using (new GUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("속삭임"))
                        sound.TryWhisperBehind();
                    if (GUILayout.Button("숨소리"))
                        sound.BreatheBehind();
                    if (GUILayout.Button("어깨 두드림"))
                        sound.TapShoulder();
                }
            }

            var candle = FindFirstObjectByType<Candle>();
            if (candle != null)
            {
                GUILayout.Label($"촛불 {candle.Strength * 100f:0}%");
                using (new GUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("촛불 끄기"))
                        candle.PutOut();
                    if (GUILayout.Button("다음 불은 안 붙기"))
                        candle.FizzleNextTime();
                }
            }

            var lamps = FindFirstObjectByType<StreetLamps>();
            if (lamps != null)
            {
                GUILayout.Label("가로등");
                using (new GUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("모두 끄기"))
                    {
                        for (int number = 1; number <= lamps.Count; number++)
                            lamps.Force(number, 0f);
                    }
                    if (GUILayout.Button("다시 켜기"))
                        lamps.Release();
                }
                using (new GUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("깜빡이기"))
                        lamps.FlickerAll(2f);
                    if (GUILayout.Button("잠깐 정전"))
                        lamps.Blackout(0.2f);
                }
            }

            var ghost = FindFirstObjectByType<Ghost>();
            if (ghost != null)
            {
                GUILayout.Label($"귀신 거리 {ghost.Distance:0.00}");
                using (new GUILayout.HorizontalScope())
                {
                    // 0까지 당기면 바로 게임오버라 바로 앞에서 멈춘다.
                    foreach (float distance in new[] { 1f, 0.6f, 0.3f, 0.1f })
                    {
                        if (GUILayout.Button($"{distance}"))
                            ghost.SetDistance(distance);
                    }
                }
            }

            var spawner = FindFirstObjectByType<CellSpawner>();
            var stage = FindFirstObjectByType<StageManager>();
            if (spawner != null && stage != null)
            {
                GUILayout.Label("무구 떨어뜨리기");
                using (new GUILayout.HorizontalScope())
                {
                    for (int level = 6; level <= 9; level++)
                    {
                        if (GUILayout.Button($"{level}단계"))
                            spawner.Spawn(level, new Vector2(0f, stage.DropY));
                    }
                }
            }

            if (GUILayout.Button("여의주 장면 바로 보기"))
                game.StartRiteNow();
            if (GUILayout.Button("게임오버 바로 보기"))
                game.EndGame(GameState.GameOver);
        }
    }
}
