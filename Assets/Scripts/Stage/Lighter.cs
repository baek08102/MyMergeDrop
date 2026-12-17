using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 뒤를 보는 동안 마우스 커서 대신 나오는 라이터. 누르는 동안 켜져 주변을 조금 비추고, 초에 대면 불을 붙일 수 있다.
    /// </summary>
    public class Lighter : MonoBehaviour
    {
        // 촛불(-3)보다 앞, 붉은 빛(50)보다 뒤.
        const int SortingOrder = 20;

        // 크기와, 초에 댄 것으로 치는 거리. 화면 높이가 1이다.
        const float BodyHeight = 0.1f;
        const float FlameHeight = 0.038f;
        const float GlowSize = 0.4f;
        const float Reach = 0.075f;

        // 라이터 그림에서 불구멍의 자리. 왼쪽 위가 (0, 0), 오른쪽 아래가 (1, 1)이다.
        static readonly Vector2 Nozzle = new Vector2(0.29f, 0.05f);

        // 1초에 밝기가 바뀌는 양.
        const float BrightenSpeed = 12f;

        static readonly Color GlowColor = new Color(1f, 0.6f, 0.25f);

        // 꺼져 있을 때 몸통이 보이는 정도.
        const float UnlitBrightness = 0.45f;

        Candle candle;
        SpriteRenderer body;
        SpriteRenderer flame;
        SpriteRenderer glow;
        float viewHeight;
        float strength;
        bool isPressed;

        /// <summary>나와 있는지. 뒤를 보는 동안 나온다.</summary>
        public bool IsShown { get; private set; }

        /// <summary>지금 밝기(0~1). 흔들림까지 들어 있다.</summary>
        public float Brightness { get; private set; }

        /// <summary>나와 있고 눌러서 켜고 있는지.</summary>
        public bool IsBurning => IsShown && isPressed;

        /// <summary>켠 채로 초에 대고 있는지.</summary>
        public bool IsTouchingCandle =>
            IsShown && isPressed && Vector2.Distance(transform.position, candle.WickPoint) <= Reach * viewHeight;

        public void Init(GameConfig config, Candle target, float roadViewHeight)
        {
            candle = target;
            viewHeight = roadViewHeight;

            body = Create("Body", config.LighterSprite, SortingOrder);
            glow = Create("Glow", config.IncenseGlow, SortingOrder - 1);
            glow.sharedMaterial = config.LampGlowMaterial;
            flame = Create("Flame", config.LighterFlameSprite, SortingOrder + 1);

            // 커서가 가리키는 곳이 불꽃이고, 몸통은 그 아래에 있다.
            Vector2 size = SizeOf(body.sprite, BodyHeight);
            Place(body, new Vector2((0.5f - Nozzle.x) * size.x, -FlameHeight * 0.5f - (0.5f - Nozzle.y) * size.y), size);
            if (glow.sprite != null)
                Place(glow, Vector2.zero, Vector2.one * GlowSize);
            Show(false);
        }

        /// <summary>라이터를 꺼내거나 넣는다. 나와 있는 동안은 마우스 커서를 숨긴다.</summary>
        public void Show(bool shown)
        {
            IsShown = shown;
            Cursor.visible = !shown;
            body.enabled = shown;
            if (!shown)
            {
                isPressed = false;
                strength = 0f;
            }
            Draw();
        }

        /// <param name="point">불꽃이 놓일 자리</param>
        /// <param name="pressed">눌러서 켜고 있는지</param>
        public void Hold(Vector2 point, bool pressed)
        {
            transform.position = point;
            isPressed = pressed;
        }

        void Update()
        {
            strength = Mathf.MoveTowards(strength, IsShown && isPressed ? 1f : 0f, BrightenSpeed * Time.deltaTime);
            Draw();
        }

        void Draw()
        {
            Brightness = strength * Mathf.Lerp(0.75f, 1f, Mathf.PerlinNoise(Time.time * 9f, 5.5f));
            flame.enabled = glow.enabled = strength > 0f;
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, Brightness * 0.6f);
            float flameHeight = FlameHeight * Mathf.Lerp(0.5f, 1f, Brightness);
            Place(flame, new Vector2(0f, (flameHeight - FlameHeight) * 0.5f), SizeOf(flame.sprite, flameHeight));

            body.color = Dim(Color.white, Mathf.Lerp(UnlitBrightness, 1f, Brightness));
        }

        void OnDisable() => Cursor.visible = true;

        static Color Dim(Color color, float amount) => new Color(color.r * amount, color.g * amount, color.b * amount);

        // 그림의 비율을 지키며 높이를 맞춘 크기.
        static Vector2 SizeOf(Sprite sprite, float height) =>
            new Vector2(sprite.bounds.size.x / sprite.bounds.size.y, 1f) * height;

        // 자리와 크기는 화면 높이가 1이다.
        void Place(SpriteRenderer part, Vector2 position, Vector2 size)
        {
            Vector2 bounds = part.sprite.bounds.size;
            part.transform.localPosition = position * viewHeight;
            part.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f) * viewHeight;
        }

        SpriteRenderer Create(string partName, Sprite sprite, int sortingOrder)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = sortingOrder;
            return part;
        }
    }
}
