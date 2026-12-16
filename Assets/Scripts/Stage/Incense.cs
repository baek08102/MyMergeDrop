using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 통 옆에서 타들어 가는 향. 남은 길이가 귀신의 남은 거리와 같아, 다 타면 귀신이 도착한다.
    /// 향에 묶은 붉은 실은 가로등이 모두 꺼지는 자리와 거의 다 온 자리를 알려 준다.
    /// </summary>
    public class Incense : MonoBehaviour
    {
        // 아래쪽 붉은 실을 묶은 자리. 여기부터 불씨가 거세진다.
        const float LastMark = 0.1f;

        // 통의 벽에서 떨어진 거리와, 향로 바닥부터 향이 꽂힌 자리까지의 높이.
        const float GapFromBox = 1.75f;
        const float BurnerBottom = -0.2f;
        const float StickBase = 0.66f;

        const int StickOrder = 0;
        const int SmokeCount = 6;
        const float SmokeHeight = 1.5f;
        const float SmokeSeconds = 3.2f;

        static readonly Color EmberCore = new Color(1f, 0.74f, 0.31f);
        static readonly Color EmberGlow = new Color(0.95f, 0.27f, 0f);
        static readonly Color SmokeColor = new Color(0.55f, 0.58f, 0.55f);

        SpriteRenderer stick;
        SpriteRenderer core;
        SpriteRenderer glow;
        SpriteRenderer blackoutThread;
        SpriteRenderer lastThread;
        readonly SpriteRenderer[] smoke = new SpriteRenderer[SmokeCount];

        float fullLength;
        float blackoutMark;
        float shownDistance;

        /// <summary>지금 남은 길이. 처음 길이가 1이다.</summary>
        public float Remaining => fullLength > 0f ? stick.size.y / fullLength : 0f;

        /// <param name="blackoutDistance">가로등이 모두 꺼지는 남은 거리. 위쪽 붉은 실을 여기에 묶는다</param>
        /// <param name="wallX">통 오른쪽 벽의 안쪽 면</param>
        /// <param name="floorY">통 바닥의 높이</param>
        public void Init(GameConfig config, float blackoutDistance, float wallX, float floorY)
        {
            if (config.IncenseStick == null)
            {
                enabled = false;
                return;
            }

            blackoutMark = blackoutDistance;
            fullLength = config.IncenseStick.bounds.size.y;
            transform.position = new Vector3(wallX + GapFromBox, floorY + BurnerBottom + StickBase, 0f);

            // 잘라 보여 주기만 하고 눌러 줄이지 않으므로, 타도 무늬가 찌그러지지 않는다.
            stick = Create("Stick", config.IncenseStick, config.LampLitMaterial, StickOrder);
            stick.drawMode = SpriteDrawMode.Tiled;

            var burner = Create("Burner", config.IncenseBurner, config.LampLitMaterial, StickOrder + 2);
            burner.transform.localPosition = new Vector3(0f, -StickBase, 0f);

            blackoutThread = CreateThread("BlackoutThread", config, blackoutMark);
            lastThread = CreateThread("LastThread", config, LastMark);

            for (int i = 0; i < SmokeCount; i++)
                smoke[i] = Create($"Smoke{i + 1}", config.IncenseGlow, config.LampGlowMaterial, StickOrder + 3);
            glow = Create("EmberGlow", config.IncenseGlow, config.LampGlowMaterial, StickOrder + 4);
            core = Create("Ember", config.IncenseGlow, config.LampGlowMaterial, StickOrder + 5);

            SetDistance(1f);
        }

        /// <param name="distance">귀신의 남은 거리. 1이면 처음 길이, 0이면 다 탔다</param>
        public void SetDistance(float distance)
        {
            if (!enabled)
                return;

            shownDistance = Mathf.Clamp01(distance);
            stick.size = new Vector2(stick.sprite.bounds.size.x, fullLength * shownDistance);

            // 불씨가 닿은 실은 타서 없어지고, 귀신이 물러나 향이 길어지면 돌아온다.
            blackoutThread.enabled = shownDistance > blackoutMark;
            lastThread.enabled = shownDistance > LastMark;
        }

        void Update()
        {
            var tip = new Vector3(0f, fullLength * shownDistance, 0f);

            // 거의 다 타면 불씨가 커지고 빠르게 떨린다.
            float danger = Mathf.InverseLerp(LastMark, 0f, shownDistance);
            float speed = shownDistance <= LastMark ? 9f : 1.6f;
            float breath = Mathf.PerlinNoise(Time.time * speed, 0.5f);
            float strength = Mathf.Lerp(0.65f, 1f, breath);

            ShowLight(core, tip, EmberCore, strength, Mathf.Lerp(0.34f, 0.5f, danger));
            ShowLight(glow, tip, EmberGlow, strength * Mathf.Lerp(0.55f, 0.95f, danger),
                Mathf.Lerp(1.3f, 2.4f, danger) * Mathf.Lerp(0.9f, 1.1f, breath));

            for (int i = 0; i < SmokeCount; i++)
            {
                float rise = Mathf.Repeat(Time.time / SmokeSeconds + (float)i / SmokeCount, 1f);
                float drift = Mathf.Sin(Time.time * 0.9f + rise * 5f) * 0.16f * rise;
                var place = tip + new Vector3(drift, rise * SmokeHeight, 0f);
                ShowLight(smoke[i], place, SmokeColor, 0.13f * Mathf.Sin(rise * Mathf.PI), Mathf.Lerp(0.15f, 0.6f, rise));
                smoke[i].transform.localScale = Vector3.Scale(smoke[i].transform.localScale, new Vector3(0.6f, 1.5f, 1f));
            }
        }

        static void ShowLight(SpriteRenderer light, Vector3 localPosition, Color color, float strength, float size)
        {
            light.transform.localPosition = localPosition;
            float scale = size / light.sprite.bounds.size.x;
            light.transform.localScale = new Vector3(scale, scale, 1f);
            color.a = strength;
            light.color = color;
        }

        SpriteRenderer CreateThread(string threadName, GameConfig config, float mark)
        {
            var thread = Create(threadName, config.IncenseThread, config.LampLitMaterial, StickOrder + 1);
            thread.transform.localPosition = new Vector3(0f, fullLength * mark, 0f);
            return thread;
        }

        SpriteRenderer Create(string partName, Sprite sprite, Material material, int sortingOrder)
        {
            var sr = new GameObject(partName).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(transform, false);
            sr.sprite = sprite;
            if (material != null)
                sr.sharedMaterial = material;
            sr.sortingOrder = sortingOrder;
            return sr;
        }
    }
}
