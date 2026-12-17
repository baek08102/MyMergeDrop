using System.Collections;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 아무도 없는 길에 발자국처럼 물만 튀며 다가오다 바로 앞에서 멎는다. 사람은 그리지 않는다.
    /// 물이 먼저 옆으로 튀고, 납작한 물결이 한 박자 늦게 퍼진다.
    /// </summary>
    public class RoadSplashes : MonoBehaviour
    {
        // 길의 귀신(-10)보다 뒤, 도로 그림보다 앞.
        const int SortingOrder = -11;

        // 발자국 하나: 도로 위 깊이(1이 화면 바로 앞), 가운데에서 비켜 난 정도(깊이 1에서 화면 높이 비율), 튀는 때(초), 크기 비율.
        static readonly (float depth, float side, float at, float size)[] Steps =
        {
            (0.35f, -0.12f, 0f, 1f),
            (0.6f, 0.1f, 0.27f, 1f),
            (0.92f, 0.02f, 0.67f, 0.5f),
        };

        // 물 튐과 물결의 크기(깊이 1에서 화면 높이 비율)와 시간(초).
        const float SplashSize = 0.22f;
        const float SplashTime = 0.3f;
        const float RippleStart = 0.1f;
        const float RippleEnd = 0.6f;
        const float RippleTime = 1.1f;
        const float RippleDelay = 0.08f;

        // 빛을 못 받아도 이만큼은 보인다.
        const float MinLight = 0.55f;

        GameConfig config;
        StageManager stage;
        GameSound sound;
        SpriteRenderer[] splashes;
        SpriteRenderer[] ripples;

        public void Init(GameConfig gameConfig, StageManager stageManager, GameSound gameSound)
        {
            config = gameConfig;
            stage = stageManager;
            sound = gameSound;
            splashes = new SpriteRenderer[Steps.Length];
            ripples = new SpriteRenderer[Steps.Length];
            for (int i = 0; i < Steps.Length; i++)
            {
                splashes[i] = CreatePart($"Splash{i}", config.WaterSplashSprite);
                ripples[i] = CreatePart($"Ripple{i}", config.WaterRippleSprite);
            }
        }

        public void Hide()
        {
            if (splashes == null)
                return;
            foreach (var part in splashes)
                part.enabled = false;
            foreach (var part in ripples)
                part.enabled = false;
        }

        /// <summary>발자국 셋이 다가오고 물결이 다 사라질 때까지.</summary>
        public IEnumerator Play()
        {
            if (config.WaterSplashSprite == null || config.WaterRippleSprite == null)
                yield break;

            float end = Steps[Steps.Length - 1].at + RippleDelay + RippleTime;
            int stepped = 0;
            for (float t = 0f; t < end; t += Time.deltaTime)
            {
                while (stepped < Steps.Length && t >= Steps[stepped].at)
                {
                    sound.Footstep();
                    stepped++;
                }
                for (int i = 0; i < Steps.Length; i++)
                    Draw(i, t - Steps[i].at);
                yield return null;
            }
            Hide();
        }

        void Draw(int index, float t)
        {
            var step = Steps[index];
            float scale = step.depth * stage.ViewHeight * step.size;
            Vector2 ground = new Vector2(stage.RoadX + step.side * step.depth * stage.ViewHeight, stage.RoadY(step.depth));
            float light = Mathf.Max(MinLight, stage.Lamps.LightAt(step.depth));
            Color water = StreetLamps.LightColor * light;

            var splash = splashes[index];
            float s = t / SplashTime;
            splash.enabled = s >= 0f && s < 1f;
            if (splash.enabled)
            {
                Fit(splash, ground + Vector2.up * (SplashSize * scale * 0.35f), SplashSize * scale * (0.7f + 0.3f * s));
                splash.color = new Color(water.r, water.g, water.b, 1f - s * s);
            }

            var ripple = ripples[index];
            float r = (t - RippleDelay) / RippleTime;
            ripple.enabled = r >= 0f && r < 1f;
            if (ripple.enabled)
            {
                float width = Mathf.Lerp(RippleStart, RippleEnd, Mathf.Sqrt(r)) * scale;
                Fit(ripple, ground, width / ripple.sprite.bounds.size.x * ripple.sprite.bounds.size.y);
                ripple.color = new Color(water.r, water.g, water.b, 0.6f * (1f - r));
            }
        }

        // 그림의 비율을 지키며 높이를 맞추고 한가운데를 center에 둔다.
        static void Fit(SpriteRenderer part, Vector2 center, float height)
        {
            part.transform.position = center;
            float k = height / part.sprite.bounds.size.y;
            part.transform.localScale = new Vector3(k, k, 1f);
        }

        SpriteRenderer CreatePart(string partName, Sprite sprite)
        {
            var part = new GameObject(partName).AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = sprite;
            part.sortingOrder = SortingOrder;
            part.enabled = false;
            return part;
        }
    }
}
