using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 등 뒤의 길에 켜 둔 촛불. 시간이 갈수록 약해지다 꺼지고, 라이터를 잠깐 대고 있으면 다시 환하게 붙는다.
    /// 시간은 GameManager가 흘려보낸다.
    /// </summary>
    public class Candle : MonoBehaviour
    {
        // 길 위의 그림(-10)보다 앞에 그린다.
        const int BodyOrder = -4;

        // 초의 크기. 길 화면의 높이가 1이다. 심지까지 들어 있다.
        const float PictureHeight = 0.111f;
        const float FlameHeight = 0.06f;
        const float GlowSize = 0.85f;

        // 불꽃 밑동이 놓이는 심지의 자리.
        static readonly Vector2 FlameFoot = new Vector2(0.0015f, 0.103f);

        // 남은 시간에 비해 처음에는 천천히, 끝에서 빠르게 어두워진다.
        const float FadePower = 0.7f;

        // 붙고 꺼지는 순간 밝기가 바뀌는 빠르기. 1초에 바뀌는 양이다.
        const float BrightenSpeed = 5f;

        // 붙이는 동안 튀는 불씨의 가장 밝은 정도.
        const float SparkBrightness = 0.25f;

        // 꺼진 초의 밝기. 깜깜한 길에서도 초가 있다는 것은 보인다.
        const float UnlitBrightness = 0.38f;

        // 움찔할 때 남는 밝기.
        const float FlinchBrightness = 0.2f;

        static readonly Color GlowColor = new Color(1f, 0.55f, 0.2f);

        GameConfig config;
        SpriteRenderer body;
        SpriteRenderer flame;
        SpriteRenderer glow;
        float viewHeight;
        float left;
        float held;
        float burnedTime;
        float steady;
        float flinchLeft;

        /// <summary>지금 밝기(0~1). 흔들림까지 들어 있다.</summary>
        public float Brightness { get; private set; }

        /// <summary>흔들림을 뺀 밝기(0~1). 꺼지면 0이다.</summary>
        public float Strength => Mathf.Pow(left, FadePower);

        public bool IsLit => left > 0f;

        /// <summary>심지가 있는 자리.</summary>
        public Vector2 WickPoint => (Vector2)transform.position + (FlameFoot + Vector2.up * (FlameHeight * 0.3f)) * viewHeight;

        /// <summary>지금까지 불을 붙인 횟수.</summary>
        public int LitCount { get; private set; }

        /// <summary>꺼져 있던 초에 불이 붙은 순간.</summary>
        public event Action Lit;

        public event Action WentOut;

        /// <param name="foot">초가 서는 자리</param>
        /// <param name="roadViewHeight">길을 볼 때 화면의 높이</param>
        public void Init(GameConfig gameConfig, Vector2 foot, float roadViewHeight)
        {
            config = gameConfig;
            viewHeight = roadViewHeight;
            transform.position = foot;

            body = Create("Body", config.CandleSprite, BodyOrder);
            glow = Create("Glow", config.IncenseGlow, BodyOrder - 1);
            glow.sharedMaterial = config.LampGlowMaterial;
            flame = Create("Flame", config.CandleFlameSprite, BodyOrder + 1);

            Place(body, new Vector2(0f, PictureHeight * 0.5f) * viewHeight, SizeOf(body.sprite, PictureHeight * viewHeight));
            Draw();
        }

        /// <summary>초를 태우고, 라이터를 대고 있는 동안은 다시 붙인다.</summary>
        /// <param name="isTouched">켠 라이터를 대고 있는지</param>
        public void Tick(float deltaTime, bool isTouched)
        {
            held = isTouched ? held + deltaTime : 0f;

            if (held >= config.CandleRelightTime)
                Light();
            else if (IsLit)
                Burn(deltaTime);
        }

        /// <summary>seconds 동안 불꽃이 움찔하며 어두워졌다가 다시 밝아진다. 꺼지지는 않는다.</summary>
        public void Flinch(float seconds) => flinchLeft = seconds;

        /// <summary>바로 끈다.</summary>
        public void PutOut()
        {
            if (!IsLit)
                return;

            left = 0f;
            WentOut?.Invoke();
        }

        void Burn(float deltaTime)
        {
            burnedTime += deltaTime;
            float next = left - deltaTime / BurnTime;
            if (next > 0f)
                left = next;
            else
                PutOut();
        }

        // 첫 촛불은 어떻게 되는지 일찍 겪어 보게 빨리 꺼지고, 그 뒤로는 갈수록 빨리 꺼진다.
        float BurnTime => LitCount <= 1
            ? config.CandleFirstTime
            : Mathf.Lerp(config.CandleStartTime, config.CandleEndTime, burnedTime / config.CandleHasteTime);

        // 붙인 뒤에도 계속 대고 있으면 환한 채로 둔다.
        void Light()
        {
            bool wasLit = IsLit;
            if (left < 1f)
                LitCount++;
            left = 1f;
            if (!wasLit)
                Lit?.Invoke();
        }

        void Update()
        {
            steady = Mathf.MoveTowards(steady, Strength, BrightenSpeed * Time.deltaTime);

            // 약해질수록 불안하게 흔들린다.
            float shiver = Mathf.Lerp(0.35f, 0.07f, steady);
            float noise = Mathf.PerlinNoise(Time.time * 7f, 0.5f);
            Brightness = Mathf.Clamp01(steady * (1f - shiver * noise));
            if (flinchLeft > 0f)
            {
                flinchLeft -= Time.deltaTime;
                Brightness *= FlinchBrightness;
            }
            Draw();
        }

        void Draw()
        {
            // 꺼진 초에 불을 붙이는 동안은 불씨가 튀며 점점 커진다.
            float spark = IsLit ? 0f : Mathf.Clamp01(held / config.CandleRelightTime)
                * Mathf.PerlinNoise(Time.time * 22f, 3.3f) * SparkBrightness * 2f;
            float light = Mathf.Max(Brightness, spark);

            body.color = Dim(Color.white, Mathf.Lerp(UnlitBrightness, 1f, light));
            flame.enabled = glow.enabled = light > 0.01f;
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, light * 0.8f);

            float size = Mathf.Lerp(0.35f, 1f, light);
            float sway = (Mathf.PerlinNoise(Time.time * 4f, 9.1f) - 0.5f) * 0.006f;
            Vector2 tip = (FlameFoot + new Vector2(sway, FlameHeight * 0.5f * size)) * viewHeight;
            Place(flame, tip, SizeOf(flame.sprite, FlameHeight * size * viewHeight));
            if (glow.sprite != null)
                Place(glow, tip, Vector2.one * (GlowSize * Mathf.Lerp(0.4f, 1f, light) * viewHeight));
        }

        static Color Dim(Color color, float amount) => new Color(color.r * amount, color.g * amount, color.b * amount);

        // 그림의 비율을 지키며 높이를 맞춘 크기.
        static Vector2 SizeOf(Sprite sprite, float height) =>
            new Vector2(sprite.bounds.size.x / sprite.bounds.size.y, 1f) * height;

        static void Place(SpriteRenderer part, Vector2 position, Vector2 size)
        {
            Vector2 bounds = part.sprite.bounds.size;
            part.transform.localPosition = position;
            part.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1f);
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
