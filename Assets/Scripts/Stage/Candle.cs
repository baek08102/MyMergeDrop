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

        // 붙지 않고 튀는 불씨의 색, 크기(화면 높이 비율), 사라지는 시간(초).
        static readonly Color SparkColor = new Color(1f, 0.6f, 0.25f);
        const float SparkSize = 0.004f;
        const float SparkTime = 0.45f;

        // 바람에 찢겨 꺼지는 시간(초), 연기가 남는 시간(초)과 높이·오르는 거리(화면 높이 비율).
        const float TearTime = 0.4f;
        const float SmokeTime = 1.6f;
        const float SmokeHeight = 0.12f;
        const float SmokeRise = 0.02f;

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
        int fizzleOn;
        float sparkAt = float.NegativeInfinity;
        readonly SpriteRenderer[] sparks = new SpriteRenderer[2];
        SpriteRenderer smoke;
        float tearAt = -1f;
        float smokeAt = float.NegativeInfinity;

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

        /// <summary>라이터를 충분히 댔는데 불씨만 튀고 붙지 않은 순간. 한 판에 한 번, 첫 점화 뒤에 일어난다.</summary>
        public event Action Fizzled;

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
            smoke = Create("Smoke", config.CandleSmokeSprite, BodyOrder + 1);
            smoke.enabled = false;
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = Create($"Spark{i}", ShapeFactory.Circle, BodyOrder + 2);

            // 첫 촛불은 늘 붙는다. 그 뒤로는 붙일 때마다 정한 확률로 불씨만 튄다.
            fizzleOn = 0;

            Place(body, new Vector2(0f, PictureHeight * 0.5f) * viewHeight, SizeOf(body.sprite, PictureHeight * viewHeight));
            Draw();
        }

        /// <summary>초를 태우고, 라이터를 대고 있는 동안은 다시 붙인다.</summary>
        /// <param name="isTouched">켠 라이터를 대고 있는지</param>
        public void Tick(float deltaTime, bool isTouched)
        {
            held = isTouched ? held + deltaTime : 0f;

            if (held >= config.CandleRelightTime && !IsLit && LitCount + 1 == fizzleOn)
                Fizzle();
            else if (held >= config.CandleRelightTime)
                Light();
            else if (IsLit)
                Burn(deltaTime);
        }

        /// <summary>seconds 동안 불꽃이 움찔하며 어두워졌다가 다시 밝아진다. 꺼지지는 않는다.</summary>
        public void Flinch(float seconds) => flinchLeft = seconds;

        /// <summary>바람에 불꽃 윗부분부터 찢겨 나가듯 꺼진다.</summary>
        public void Gust()
        {
            if (IsLit && tearAt < 0f)
                tearAt = Time.time;
        }

        /// <summary>바로 끈다.</summary>
        public void PutOut()
        {
            if (!IsLit)
                return;

            left = 0f;
            tearAt = -1f;
            smokeAt = Time.time;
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

        /// <summary>다음에 붙일 때 불씨만 튀고 붙지 않게 한다.</summary>
        public void FizzleNextTime() => fizzleOn = LitCount + 1;

        // 불씨 두 점만 튀고 붙지 않는다. 처음부터 다시 대야 붙는다.
        void Fizzle()
        {
            fizzleOn = 0;
            held = 0f;
            sparkAt = Time.time;
            Fizzled?.Invoke();
        }

        // 꺼진 심지에서 연기가 가늘게 올라가며 옅어진다.
        void DrawSmoke()
        {
            if (smoke.sprite == null)
                return;

            float t = (Time.time - smokeAt) / SmokeTime;
            smoke.enabled = t >= 0f && t < 1f;
            if (!smoke.enabled)
                return;

            float height = SmokeHeight * viewHeight;
            Vector2 bottom = (FlameFoot + Vector2.up * (SmokeRise * t)) * viewHeight;
            Place(smoke, bottom + Vector2.up * (height * 0.5f), SizeOf(smoke.sprite, height));
            smoke.color = new Color(1f, 1f, 1f, 0.7f * Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)));
        }

        // 튄 불씨 두 점이 하나는 오른쪽 위로, 하나는 위로 날아가며 사그라진다.
        void DrawSparks()
        {
            float t = (Time.time - sparkAt) / SparkTime;
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i].enabled = t >= 0f && t < 1f;
                if (!sparks[i].enabled)
                    continue;

                Vector2 heading = i == 0 ? new Vector2(0.014f, 0.028f) : new Vector2(0.003f, 0.04f);
                Vector2 from = FlameFoot * viewHeight;
                sparks[i].transform.localPosition = from + heading * (viewHeight * Mathf.Sqrt(t));
                sparks[i].transform.localScale = Vector3.one * (SparkSize * viewHeight * (1f - 0.5f * t));
                sparks[i].color = new Color(SparkColor.r, SparkColor.g, SparkColor.b, 1f - t);
            }
        }

        // 붙인 뒤에도 계속 대고 있으면 환한 채로 둔다.
        void Light()
        {
            bool wasLit = IsLit;
            if (left < 1f)
                LitCount++;
            left = 1f;
            if (wasLit)
                return;

            // 다음에 붙일 때 불씨만 튈지 미리 정한다.
            fizzleOn = UnityEngine.Random.value < config.CandleFizzleChance ? LitCount + 1 : 0;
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
            if (tearAt >= 0f && Time.time - tearAt >= TearTime)
                PutOut();
            Draw();
        }

        void Draw()
        {
            // 꺼진 초에 불을 붙이는 동안은 불씨가 튀며 점점 커진다.
            float spark = IsLit ? 0f : Mathf.Clamp01(held / config.CandleRelightTime)
                * Mathf.PerlinNoise(Time.time * 22f, 3.3f) * SparkBrightness * 2f;
            float light = Mathf.Max(Brightness, spark);
            // 찢겨 꺼지는 동안은 밝기를 그대로 둔다.
            float tear = tearAt >= 0f ? Mathf.Clamp01((Time.time - tearAt) / TearTime) : 0f;
            if (tear > 0f)
                light = Mathf.Max(light, 0.8f);

            body.color = Dim(Color.white, Mathf.Lerp(UnlitBrightness, 1f, light));
            flame.enabled = glow.enabled = light > 0.01f;
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, light * 0.8f);

            float size = Mathf.Lerp(0.35f, 1f, light);
            float sway = (Mathf.PerlinNoise(Time.time * 4f, 9.1f) - 0.5f) * 0.006f;
            Vector2 tip = (FlameFoot + new Vector2(sway, FlameHeight * 0.5f * size)) * viewHeight;
            Vector2 flameSize = SizeOf(flame.sprite, FlameHeight * size * viewHeight);
            if (tear > 0f)
            {
                // 윗끝이 먼저 오른쪽으로 꺾이고 몸통이 길게 늘어나며 따라간다. 심지에 붙은 뿌리는 그대로다.
                float bend = tear * tear;
                Vector2 foot = FlameFoot * viewHeight;
                flameSize = new Vector2(flameSize.x * (1f - 0.5f * tear), flameSize.y * (1f + 0.7f * tear));
                tip = foot + (Vector2)(Quaternion.Euler(0f, 0f, -75f * bend) * (Vector2.up * flameSize.y * 0.5f));
            }
            Place(flame, tip, flameSize);
            flame.transform.localRotation = Quaternion.Euler(0f, 0f, -75f * tear * tear);
            DrawSmoke();
            if (glow.sprite != null)
                Place(glow, tip, Vector2.one * (GlowSize * Mathf.Lerp(0.4f, 1f, light) * viewHeight));
            DrawSparks();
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
