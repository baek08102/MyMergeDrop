using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MergeDrop
{
    /// <summary>
    /// ESC를 누르면 게임과 소리를 멈추고, 무당의 메모, 무구 조합 순서와 계속하기·타이틀로 글자 버튼만 보여 준다.
    /// 무서운 장면이 벌어지는 동안은 열리지 않는다(GameManager.CanPause). 다시 ESC를 누르면 계속한다.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        // 게임 화면을 어둡게 덮는 정도.
        const float Dim = 0.8f;

        // 한 줄에 놓는 무구 수.
        const int PerRow = 5;

        // 화면 높이의 1/30을 1로 잰 크기들. 무구 그림 칸, 무구 사이 화살표 칸, 이름 줄 높이, 줄 사이.
        const float ItemSize = 3.2f;
        const float ArrowWidth = 2f;
        const float NameHeight = 1.4f;
        const float RowGap = 1.6f;

        // 무당이 적어 둔 메모. 방법은 말하지 않고 목표와 귀신의 성질만 흘린다.
        static readonly string[] Notes =
        {
            "끝에 맺히는 구슬이라야 그것을 돌려보낸다",
            "어둠 속에서는 그것이 가까워진다",
            "불빛 속에서 눈 마주치는 걸 싫어한다",
        };

        // 메모 글씨 색. 낡은 종이에 쓴 먹처럼 흰색보다 누렇게.
        static readonly Color NoteColor = new Color(0.86f, 0.8f, 0.66f);

        // 메모가 시작하는 높이, 한 줄 높이, 메모와 무구 조합 사이.
        const float NotesTop = 1.6f;
        const float NoteHeight = 1.7f;
        const float NotesGap = 1.8f;

        // 글자 크기. 메모, 무구 이름(긴 이름은 칸에 맞춰 작아진다), 화살표, 글자 버튼.
        const float NoteSize = 1.1f;
        const float NameSize = 0.9f;
        const float ArrowSize = 1.4f;
        const float ButtonSize = 1.3f;

        // 글자 버튼 칸과 사이, 무구 조합 아래로 떨어진 거리. 마우스를 올리기 전에는 흐리게 둔다.
        const float ButtonWidth = 9f;
        const float ButtonHeight = 2.4f;
        const float ButtonGap = 2f;
        const float ButtonsGap = 3f;
        const float ButtonIdleAlpha = 0.6f;

        // 오른쪽 아래 구석의 작은 개발자 모드 버튼. 글자 크기, 칸 크기, 화면 끝에서 떨어진 거리.
        const float DevButtonSize = 0.8f;
        const float DevButtonWidth = 9f;
        const float DevButtonHeight = 1.6f;
        const float DevButtonMargin = 0.6f;
        const string DevModeOn = "개발자 모드 끄기";
        const string DevModeOff = "개발자 모드";

        // 게임 화면의 글자는 덮고, 화면 전환의 검은 막보다는 뒤에 그린다. 클수록 앞이다.
        const int CanvasOrder = 100;

        GameConfig config;
        GameManager game;
        Canvas canvas;
        TextMeshProUGUI devButton;
        float savedTimeScale = 1f;
        bool isLeaving;

        /// <summary>메뉴가 떠 있어 게임이 멈춘 동안인지.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>게임을 켠 뒤 한 번이라도 메뉴를 열어 수첩을 봤는지. 보기 전까지는 시작할 때 ESC를 알려 준다.</summary>
        public static bool HasOpened { get; private set; }

        // 도메인 리로드를 꺼 두어 플레이할 때마다 직접 되돌린다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => HasOpened = false;

        public void Init(GameConfig gameConfig, GameManager owner)
        {
            config = gameConfig;
            game = owner;
            Build();
            canvas.enabled = false;
        }

        void Update()
        {
            if (isLeaving || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            if (IsOpen)
                Close();
            else if (game.CanPause)
                Open();
        }

        void Open()
        {
            IsOpen = true;
            HasOpened = true;
            canvas.enabled = true;
            devButton.text = EventTestMenu.IsOpen ? DevModeOn : DevModeOff;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            canvas.enabled = false;
            Time.timeScale = savedTimeScale;
            AudioListener.pause = false;
        }

        // 화면이 닫히는 동안에도 게임이 움직이지 않게, 멈춘 채로 떠난다. 씬이 바뀌며 OnDestroy에서 되돌린다.
        void LeaveToTitle()
        {
            isLeaving = true;
            SceneFlow.GoToTitle();
        }

        void OnDestroy()
        {
            if (!IsOpen)
                return;

            Time.timeScale = savedTimeScale;
            AudioListener.pause = false;
        }

        void Build()
        {
            EnsureEventSystem();
            canvas = ScreenCanvas.Create("PauseCanvas", transform, CanvasOrder);
            var root = canvas.transform;

            var dim = ScreenCanvas.Panel(root, new Color(0f, 0f, 0f, Dim));
            ScreenCanvas.Fill(dim.rectTransform);
            // 막이 클릭을 받아, 멈춘 동안 뒤의 게임으로 새지 않게 한다.
            dim.raycastTarget = true;

            float y = NotesTop;
            foreach (string note in Notes)
            {
                ScreenCanvas.Line(root, config, y, NoteHeight, NoteSize, note).color = NoteColor;
                y += NoteHeight;
            }

            float bottom = BuildOrder(root, y + NotesGap);
            BuildButtons(root, bottom + ButtonsGap);
        }

        // 1단계부터 마지막 단계까지 그림과 이름을 화살표로 잇는다. 줄 끝에도 화살표를 두어 다음 줄로 이어짐을 보인다.
        // 가로 자리는 화면 가운데를 기준으로 잰다.
        float BuildOrder(Transform root, float top)
        {
            int count = config.MaxLevel;
            float rowHeight = ItemSize + NameHeight;
            float left = -(PerRow * ItemSize + PerRow * ArrowWidth) * 0.5f;

            float y = top;
            for (int level = 1; level <= count; level++)
            {
                int column = (level - 1) % PerRow;
                if (column == 0 && level > 1)
                    y += rowHeight + RowGap;

                float x = left + column * (ItemSize + ArrowWidth);
                var picture = ScreenCanvas.Panel(root, config.Color(level), config.Sprite(level));
                PlaceFromCenter(picture.rectTransform, x, y, ItemSize, ItemSize);

                var name = ScreenCanvas.Text(root, config, NameSize, config.Name(level), TextAlignmentOptions.Top);
                name.enableAutoSizing = true;
                name.fontSizeMin = 1f;
                name.fontSizeMax = NameSize * ScreenCanvas.Unit;
                PlaceFromCenter(name.rectTransform, x - ArrowWidth * 0.5f, y + ItemSize, ItemSize + ArrowWidth, NameHeight);

                if (level < count)
                {
                    var arrow = ScreenCanvas.Text(root, config, ArrowSize, "→");
                    PlaceFromCenter(arrow.rectTransform, x + ItemSize, y, ArrowWidth, ItemSize);
                }
            }

            return y + rowHeight;
        }

        void BuildButtons(Transform root, float top)
        {
            float left = -(ButtonWidth * 2f + ButtonGap) * 0.5f;
            PlaceFromCenter(CreateTextButton(root, "계속하기", ButtonSize, Close).rectTransform, left, top, ButtonWidth, ButtonHeight);
            PlaceFromCenter(CreateTextButton(root, "타이틀로", ButtonSize, LeaveToTitle).rectTransform,
                left + ButtonWidth + ButtonGap, top, ButtonWidth, ButtonHeight);

            // 이벤트 시험 창을 켜고 끈다. 창이 이 구석을 덮을 때 창을 누른 것까지 받지 않게 한다.
            devButton = CreateTextButton(root, DevModeOff, DevButtonSize, ToggleDevMode, TextAlignmentOptions.BottomRight);
            var rect = devButton.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-DevButtonMargin, DevButtonMargin) * ScreenCanvas.Unit;
            rect.sizeDelta = new Vector2(DevButtonWidth, DevButtonHeight) * ScreenCanvas.Unit;
        }

        void ToggleDevMode()
        {
            if (EventTestMenu.IsPointerOver)
                return;

            EventTestMenu.Toggle();
            devButton.text = EventTestMenu.IsOpen ? DevModeOn : DevModeOff;
        }

        // 버튼 상자 없이 글자만 둔다. 마우스를 올리면 또렷해지고, 칸 어디를 눌러도 된다. 자리는 부르는 쪽이 정한다.
        TextMeshProUGUI CreateTextButton(Transform root, string text, float size, UnityEngine.Events.UnityAction onClick,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            var label = ScreenCanvas.Text(root, config, size, text, alignment);
            label.raycastTarget = true;

            var button = label.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            var colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, ButtonIdleAlpha);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(1f, 1f, 1f, ButtonIdleAlpha);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(onClick);
            return label;
        }

        // 화면 위쪽 가운데를 기준으로 칸을 놓는다. 모두 1/30 단위다.
        static void PlaceFromCenter(RectTransform rect, float left, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top) * ScreenCanvas.Unit;
            rect.sizeDelta = new Vector2(width, height) * ScreenCanvas.Unit;
        }

        // 글자 버튼이 클릭을 받으려면 씬에 EventSystem이 하나 있어야 한다.
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
                return;

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }
}
