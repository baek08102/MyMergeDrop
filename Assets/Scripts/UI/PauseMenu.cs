using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// ESC를 누르면 게임과 소리를 멈추고, 무당의 메모, 무구 조합 순서와 계속하기·타이틀로 버튼만 보여 준다.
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

        // 긴 이름을 줄일 때 이름 칸 너비 중 글자가 쓰는 비율.
        const float FitMargin = 0.92f;
        const float ButtonWidth = 9f;
        const float ButtonHeight = 2.4f;

        // 깜빡임과 결과 문구까지 모두 덮고, 화면 전환의 검은 막보다는 뒤에 그린다. 작을수록 앞이다.
        const int GuiDepth = -500;

        GameConfig config;
        GameManager game;
        float savedTimeScale = 1f;
        bool isLeaving;
        // 무구마다 이름 칸에 맞춘 글자 모양. 칸에 들어가는 이름은 기본 크기, 긴 이름만 작아진다.
        GUIStyle[] nameStyles;
        int styledSize;
        GUIStyle arrowStyle;
        GUIStyle noteStyle;
        GUIStyle buttonStyle;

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
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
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

        void OnGUI()
        {
            if (!IsOpen || config == null)
                return;

            GUI.depth = GuiDepth;
            float unit = Screen.height / 30f;
            EnsureStyles(unit);

            var prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, Dim);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prevColor;

            float notesBottom = DrawNotes(unit, unit * NotesTop);
            float bottom = DrawOrder(unit, notesBottom + unit * NotesGap);
            DrawButtons(unit, bottom + unit * 3f);
        }

        float DrawNotes(float unit, float top)
        {
            float y = top;
            foreach (string note in Notes)
            {
                ScreenText.Draw(new Rect(0f, y, Screen.width, unit * NoteHeight), note, noteStyle, NoteColor);
                y += unit * NoteHeight;
            }
            return y;
        }

        // 1단계부터 마지막 단계까지 그림과 이름을 화살표로 잇는다. 줄 끝에도 화살표를 두어 다음 줄로 이어짐을 보인다.
        float DrawOrder(float unit, float top)
        {
            int count = config.MaxLevel;
            float itemSize = unit * ItemSize;
            float arrowWidth = unit * ArrowWidth;
            float rowHeight = itemSize + unit * NameHeight;
            float rowWidth = PerRow * itemSize + PerRow * arrowWidth;
            float left = (Screen.width - rowWidth) * 0.5f;

            float y = top;
            for (int level = 1; level <= count; level++)
            {
                int column = (level - 1) % PerRow;
                if (column == 0 && level > 1)
                    y += rowHeight + unit * RowGap;

                float x = left + column * (itemSize + arrowWidth);
                var picture = new Rect(x, y, itemSize, itemSize);
                var prevColor = GUI.color;
                GUI.color = config.Color(level);
                GameHud.DrawSprite(picture, config.Sprite(level));
                GUI.color = prevColor;

                ScreenText.Draw(new Rect(x - arrowWidth * 0.5f, y + itemSize, itemSize + arrowWidth, unit * NameHeight),
                    config.Name(level), nameStyles[level - 1], Color.white);

                if (level < count)
                    ScreenText.Draw(new Rect(x + itemSize, y, arrowWidth, itemSize), "→", arrowStyle, Color.white);
            }

            return y + rowHeight;
        }

        void DrawButtons(float unit, float top)
        {
            float width = unit * ButtonWidth;
            float height = unit * ButtonHeight;
            float gap = unit * 2f;
            float left = (Screen.width - width * 2f - gap) * 0.5f;

            if (TextButton(new Rect(left, top, width, height), "계속하기"))
                Close();
            if (TextButton(new Rect(left + width + gap, top, width, height), "타이틀로"))
                LeaveToTitle();
        }

        // 버튼 상자 없이 글자만 그린다. 마우스를 올리면 또렷해진다.
        bool TextButton(Rect area, string text)
        {
            bool isOver = area.Contains(Event.current.mousePosition);
            ScreenText.Draw(area, text, buttonStyle, new Color(1f, 1f, 1f, isOver ? 1f : 0.6f));
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        void EnsureStyles(float unit)
        {
            int nameSize = Mathf.RoundToInt(unit * 0.9f);
            if (nameStyles != null && nameStyles.Length == config.MaxLevel && styledSize == nameSize)
                return;

            styledSize = nameSize;
            float slotWidth = unit * (ItemSize + ArrowWidth);
            nameStyles = new GUIStyle[config.MaxLevel];
            for (int level = 1; level <= config.MaxLevel; level++)
                nameStyles[level - 1] = CreateFittedStyle(config.Name(level), nameSize, slotWidth);

            arrowStyle = ScreenText.CreateStyle(config.Font, unit * 1.4f, TextAnchor.MiddleCenter);
            noteStyle = ScreenText.CreateStyle(config.Font, unit * 1.1f, TextAnchor.MiddleCenter);
            buttonStyle = ScreenText.CreateStyle(config.Font, unit * 1.3f, TextAnchor.MiddleCenter);
        }

        // 이름이 칸 너비를 넘으면 넘는 만큼 글자를 줄인다. 그림자가 옆으로 비켜 그려지는 몫도 남긴다.
        GUIStyle CreateFittedStyle(string text, int size, float width)
        {
            var style = ScreenText.CreateStyle(config.Font, size, TextAnchor.UpperCenter);
            float usable = width * FitMargin;
            float textWidth = style.CalcSize(new GUIContent(text)).x;
            if (textWidth > usable)
                style.fontSize = Mathf.Max(1, Mathf.FloorToInt(size * usable / textWidth));
            return style;
        }
    }
}
