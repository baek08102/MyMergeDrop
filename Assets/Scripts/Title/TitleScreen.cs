using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 타이틀 화면. 밤의 자유로에 제목을 띄우고, 이따금 먼 가로등 아래에 귀신을 0.15초 깜빡 세웠다가 불을 껌뻑이며 지운다.
    /// 그림, 소리, 폰트만 게임과 함께 쓰고, 게임을 움직이는 코드는 쓰지 않는다. 클릭하면 게임을 시작한다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        const string GameName = "자유로";
        const string StartHint = "클릭해서 시작";

        // 게임을 켜고 처음 시작할 때 한 번, 검은 화면에 띄운다. 아래 줄은 작은 글씨로 덧붙인다.
        const string EarphoneNotice = "이어폰 착용을 권장합니다";
        const string PauseNotice = "시작하면 먼저 ESC를 눌러 무당의 수첩을 꼭 읽어 보세요";

        const int BackgroundOrder = -20;
        const int GhostOrder = -10;

        // 배경 그림 높이에 대한 비율. 길 끝의 높이(가운데가 0), 거기서 화면 바로 앞까지 도로가 내려오는 높이,
        // 화면 바로 앞에 섰을 때의 키.
        const float RoadEnd = 0.176f;
        const float RoadDrop = 0.741f;
        const float GhostHeight = 0.6f;

        // 귀신이 서는 가로등. 더 먼 곳은 너무 작아 보이지 않는다. 한 번 정하면 늘 같은 자리에 선다.
        const int FirstLamp = 2;
        const int LastLamp = 3;

        // 처음 껌뻑일 때까지와, 그 뒤로 다시 껌뻑일 때까지의 시간(초).
        const float FirstWait = 3f;
        const float MinWait = 4f;
        const float MaxWait = 8f;

        // 귀신이 보이는 시간과, 사라진 뒤 빈자리의 불이 껌뻑이는 시간(초).
        const float ShowTime = 0.15f;
        const float FlickerTime = 0.4f;

        // 뒷모습 대신 이쪽을 보는 정면 전신으로 서 있을 확률.
        const float FrontChance = 0.25f;

        [SerializeField] GameConfig config;

        StreetLamps lamps;
        SpriteRenderer background;
        SpriteRenderer ghost;
        InputAction clickAction;
        GUIStyle nameStyle;
        GUIStyle hintStyle;
        float wait = FirstWait;
        float elapsed;
        int lampNumber;
        bool isFlickering;

        void Start()
        {
            BuildRoad(Camera.main);

            ghost = CreateChild<SpriteRenderer>("Ghost");
            ghost.sortingOrder = GhostOrder;
            ghost.enabled = false;
            lampNumber = Random.Range(FirstLamp, LastLamp + 1);

            CreateChild<GameSound>("GameSound").Init(config);

            clickAction = InputSystem.actions.FindAction("UI/Click", true);
            clickAction.Enable();
        }

        // 비율을 지키며 화면을 꽉 채운다. 불빛 그림은 배경과 크기가 같아 그대로 겹치면 자리가 맞는다.
        void BuildRoad(Camera cam)
        {
            background = CreateChild<SpriteRenderer>("Background");
            background.sprite = config.Background;
            background.sortingOrder = BackgroundOrder;

            float viewHeight = cam.orthographicSize * 2f;
            Vector2 size = background.sprite.bounds.size;
            float scale = Mathf.Max(viewHeight / size.y, viewHeight * cam.aspect / size.x);
            background.transform.localScale = new Vector3(scale, scale, 1f);
            background.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

            lamps = new GameObject("StreetLamps").AddComponent<StreetLamps>();
            lamps.transform.SetParent(background.transform, false);
            lamps.Init(config.LampGlows, config.LampGlowMaterial, BackgroundOrder + 1);
        }

        void Update()
        {
            if (isFlickering)
                Haunt();
            else if ((wait -= Time.deltaTime) <= 0f)
                BeginFlicker();

            if (clickAction.WasPressedThisFrame() && !EventTestMenu.IsPointerOver)
                SceneFlow.GoToGame(EarphoneNotice, PauseNotice, config.Font);
        }

        /// <summary>기다리지 않고 가로등 아래 귀신을 보여 준다.</summary>
        public void ShowGhostNow()
        {
            if (!isFlickering)
                BeginFlicker();
        }

        // 아무도 없던 가로등 아래에 귀신이 깜빡 선다. 가끔은 이쪽을 보고 있다.
        void BeginFlicker()
        {
            isFlickering = true;
            elapsed = 0f;
            ghost.sprite = Random.value < FrontChance ? config.GhostBodyFront : config.GhostBodyBack;
            StandGhost(lamps.DepthOf(lampNumber));
        }

        // 잠깐 보인 뒤 사라지고, 빈자리의 불이 껌뻑인다.
        void Haunt()
        {
            elapsed += Time.deltaTime;
            if (ghost.enabled && elapsed >= ShowTime)
            {
                ghost.enabled = false;
                lamps.Flicker(lampNumber, FlickerTime);
            }

            if (elapsed < ShowTime + FlickerTime)
                return;

            isFlickering = false;
            wait = Random.Range(MinWait, MaxWait);
        }

        // 그림은 높이 1, 기준점은 발끝이다.
        void StandGhost(float depth)
        {
            float roadHeight = background.bounds.size.y;
            float height = roadHeight * GhostHeight * depth;
            ghost.transform.localScale = new Vector3(height, height, 1f);
            ghost.transform.position = background.transform.position
                + new Vector3(0f, roadHeight * (RoadEnd - RoadDrop * depth), 0f);
            ghost.enabled = true;
        }

        // 가로등이 Update에서 밝기를 정한 뒤에 받아 쓴다.
        void LateUpdate()
        {
            if (!ghost.enabled)
                return;

            var color = StreetLamps.LightColor.linear * lamps.LightAt(lamps.DepthOf(lampNumber));
            color = color.gamma;
            color.a = 1f;
            ghost.color = color;
        }

        void OnGUI()
        {
            float unit = Screen.height / 30f;
            EnsureStyles(unit);

            ScreenText.Draw(new Rect(0f, unit * 2f, Screen.width, unit * 8f), GameName, nameStyle, Color.white);

            // 안내는 천천히 흐려졌다 또렷해진다.
            float alpha = Mathf.Lerp(0.35f, 0.9f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f));
            ScreenText.Draw(new Rect(0f, unit * 24.5f, Screen.width, unit * 2.5f), StartHint, hintStyle, new Color(1f, 1f, 1f, alpha));
        }

        void EnsureStyles(float unit)
        {
            int nameSize = Mathf.RoundToInt(unit * 6f);
            if (nameStyle != null && nameStyle.fontSize == nameSize)
                return;

            nameStyle = ScreenText.CreateStyle(config.Font, nameSize, TextAnchor.MiddleCenter);
            hintStyle = ScreenText.CreateStyle(config.Font, unit * 1.4f, TextAnchor.MiddleCenter);
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
