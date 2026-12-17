using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 고개 돌리기를 확인하는 시험 장면. 트렁크, 옆 풍경, 도로를 나란히 깔고,
    /// Space를 누르는 동안 뒤를 돌아본다. 돌아설 때마다 귀신이 가까워진다.
    /// 숫자 키로 돌아보는 방식을 바꾼다.
    /// </summary>
    public class HeadTurnTest : MonoBehaviour
    {
        const float ViewHeight = 10f;
        const float SectionWidth = ViewHeight * 16f / 9f;

        // 통의 안쪽. 트렁크 그림에 맞춘 자리.
        const float BoxHalfWidth = 3.1f;
        const float BoxTop = 1.6f;
        const float BoxBottom = -3.55f;
        const float BoxThickness = 0.3f;
        const float BoxPivot = -1f;

        // 숨을 쉬는 만큼 손이 오르내린다.
        const float BreathSpeed = 2.2f;
        const float BreathSize = 0.05f;

        // 귀신이 길 끝에 있을 때와 코앞일 때의 발 높이와 키.
        const float FarFeet = 1.1f;
        const float NearFeet = -4.9f;
        const float FarHeight = 0.8f;
        const float NearHeight = 8.8f;
        const float StepCloser = 0.18f;

        // 무구의 단계와 놓을 자리(x, y, 지름).
        static readonly (int Level, float X, float Y, float Size)[] Pieces =
        {
            (8, -1.75f, -2.4f, 2.15f), (7, 0f, -2.75f, 1.6f), (6, 1.3f, -2.85f, 1.35f), (4, 2.35f, -3.05f, 1f),
            (4, -0.3f, -1.45f, 1f), (6, 0.95f, -1.65f, 1.35f), (4, -2.6f, -1.1f, 1f),
        };

        /// <summary>퍼즐을 하는 동안의 시야.</summary>
        [Serializable]
        class Front
        {
            public Sprite background;

            [Tooltip("통을 붙잡은 손. 비워 두면 안 보인다")]
            public Sprite hands;

            [Tooltip("통과 무구의 크기. 가까이 볼수록 크다")]
            [Range(0.5f, 2f)] public float boxScale = 1f;
        }

        [SerializeField] GameConfig config;
        [SerializeField] HeadTurn headTurn;
        [SerializeField] Sprite side;

        [Tooltip("1번 키부터 차례로 고른다")]
        [SerializeField] HeadTurn.Style[] styles = Array.Empty<HeadTurn.Style>();

        [Tooltip("돌아보는 방식마다 짝이 되는 시야")]
        [SerializeField] Front[] fronts = Array.Empty<Front>();

        [Tooltip("켜면 7배 느리게 보여 준다")]
        [SerializeField] bool slow;

        SpriteRenderer trunk;
        SpriteRenderer hands;
        Transform box;
        SpriteRenderer ghost;
        float closeness;
        int styleIndex;

        void Start()
        {
            var cam = Camera.main;
            cam.orthographic = true;
            cam.orthographicSize = ViewHeight * 0.5f;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            BuildTrunk();
            Fill("Side", side, SectionWidth, -20);
            BuildRoad();

            headTurn.Init(cam, SectionWidth * 2f);
            headTurn.Turned += OnTurned;
            Choose(0);
        }

        void Update()
        {
            Time.timeScale = slow ? 1f / 7f : 1f;
            hands.transform.position = new Vector3(0f, Mathf.Sin(Time.time * BreathSpeed) * BreathSize, 0f);
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            for (int i = 0; i < styles.Length; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    Choose(i);
            }
            headTurn.WantsBack = keyboard.spaceKey.isPressed;
        }

        void Choose(int index)
        {
            styleIndex = index;
            headTurn.Use(styles[index]);

            var front = fronts[index];
            trunk.sprite = front.background;
            Fit(trunk, SectionWidth, ViewHeight);
            box.localScale = new Vector3(front.boxScale, front.boxScale, 1f);
            hands.sprite = front.hands;
            if (front.hands != null)
                Fit(hands, SectionWidth, ViewHeight);
        }

        void OnGUI()
        {
            var look = new GUIStyle(GUI.skin.label) { font = config.Font, fontSize = Screen.height / 40 };
            string text = "Space: 뒤돌아보기";
            for (int i = 0; i < styles.Length; i++)
                text += i == styleIndex ? $"    [{i + 1}. {styles[i].name}]" : $"    {i + 1}. {styles[i].name}";
            GUI.Label(new Rect(20f, 12f, Screen.width - 40f, Screen.height * 0.1f), text, look);
        }

        void OnDestroy() => Time.timeScale = 1f;

        // 안 보는 사이에 다가오고, 코앞까지 오면 처음부터 다시 온다.
        void OnTurned(bool isBack)
        {
            if (isBack)
                return;

            closeness = closeness + StepCloser > 0.95f ? 0f : closeness + StepCloser;
            PlaceGhost();
        }

        void BuildTrunk()
        {
            trunk = Fill("Trunk", fronts[0].background, 0f, -20);
            hands = Create("Hands", null, Vector2.zero, 5);

            // 통과 무구는 한 덩어리로 묶어 시야에 맞춰 키운다.
            box = new GameObject("Box").transform;
            box.SetParent(transform, false);
            box.position = new Vector3(0f, BoxPivot, 0f);

            float innerHeight = BoxTop - BoxBottom;
            var inside = InBox(Create("Inside", ShapeFactory.Square, new Vector2(0f, (BoxTop + BoxBottom) * 0.5f), -10));
            inside.color = new Color(0.03f, 0.025f, 0.02f, 0.6f);
            Fit(inside, BoxHalfWidth * 2f, innerHeight);

            float wallX = BoxHalfWidth + BoxThickness * 0.5f;
            float wallY = inside.transform.position.y;
            Fit(InBox(Create("LeftWall", config.BoxLeft, new Vector2(-wallX, wallY), 0)), BoxThickness, innerHeight);
            Fit(InBox(Create("RightWall", config.BoxRight, new Vector2(wallX, wallY), 0)), BoxThickness, innerHeight);
            Fit(InBox(Create("Floor", config.BoxFloor, new Vector2(0f, BoxBottom - BoxThickness * 0.5f), 1)),
                (BoxHalfWidth + BoxThickness) * 2f, BoxThickness);

            foreach (var piece in Pieces)
                Fit(InBox(Create($"Piece{piece.Level}", config.Sprite(piece.Level), new Vector2(piece.X, piece.Y), -1)), piece.Size, piece.Size);
        }

        SpriteRenderer InBox(SpriteRenderer sr)
        {
            sr.transform.SetParent(box, true);
            return sr;
        }

        void BuildRoad()
        {
            float x = SectionWidth * 2f;
            var road = Fill("Road", config.Background, x, -20);

            var lamps = new GameObject("StreetLamps").AddComponent<StreetLamps>();
            lamps.transform.SetParent(road.transform, false);
            lamps.Init(config.LampGlows, config.LampGlowMaterial, -19);

            ghost = Create("Ghost", config.GhostWalkFrames[0], new Vector2(x, 0f), -10);
            PlaceGhost();
        }

        void PlaceGhost()
        {
            int frame = Mathf.RoundToInt(closeness / StepCloser) % config.GhostWalkFrames.Length;
            ghost.sprite = config.GhostWalkFrames[frame];

            Bounds bounds = ghost.sprite.bounds;
            float scale = Mathf.Lerp(FarHeight, NearHeight, Mathf.Pow(closeness, 1.9f)) / bounds.size.y;
            float feet = Mathf.Lerp(FarFeet, NearFeet, Mathf.Pow(closeness, 1.6f));
            ghost.transform.localScale = new Vector3(scale, scale, 1f);
            ghost.transform.position = new Vector3(SectionWidth * 2f, feet - bounds.min.y * scale, 0f);
        }

        // 그림 하나로 화면 한 칸을 채운다.
        SpriteRenderer Fill(string objectName, Sprite sprite, float x, int sortingOrder)
        {
            var sr = Create(objectName, sprite, new Vector2(x, 0f), sortingOrder);
            Fit(sr, SectionWidth, ViewHeight);
            return sr;
        }

        SpriteRenderer Create(string objectName, Sprite sprite, Vector2 position, int sortingOrder)
        {
            var sr = new GameObject(objectName).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.transform.position = position;
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        static void Fit(SpriteRenderer sr, float width, float height)
        {
            Vector2 size = sr.sprite.bounds.size;
            sr.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        }
    }
}
