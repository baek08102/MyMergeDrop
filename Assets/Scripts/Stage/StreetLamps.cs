using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MergeDrop
{
    /// <summary>
    /// 배경의 가로등. 귀신이 지나친 것부터 꺼지고, 필요하면 불러서 깜빡이거나 끄고 켤 수도 있다.
    /// 가로등은 좌우 한 쌍이 한 번호이고, 1이 가장 멀고 Count가 가장 가깝다.
    /// </summary>
    public class StreetLamps : MonoBehaviour
    {
        // 배경 그림에서 가로등이 서 있는 깊이. 1이 화면 바로 앞이고, 작을수록 멀다(원근 크기와 같다).
        static readonly float[] Depths = { 0.075f, 0.12f, 0.19f, 0.3f, 0.47f, 0.74f };

        // 빛이 닿는 범위. 1이면 옆 가로등까지, 작을수록 가로등 사이가 어둡다.
        const float LightReach = 0.3f;
        const float DepthStep = 1.6f;

        // 귀신이 지나칠 때 껌뻑이다 꺼지는 시간(초).
        const float PassFlickerSeconds = 1.5f;

        // 귀신이 모두 지나쳐 불이 다 꺼지면, 가장 가까운 가로등이 이따금 잠깐 되살아나 귀신을 비춘다.
        const float ReviveSeconds = 0.6f;

        // 되살아날 때 처음에 반드시 켜져 있는 시간(초). 내내 어둡게 껌뻑이다 끝나지 않게 한다.
        const float ReviveLitSeconds = 0.15f;

        /// <summary>가로등 빛이 물체에 닿았을 때의 색.</summary>
        public static readonly Color LightColor = new Color(1f, 0.93f, 0.72f);

        class Lamp
        {
            public SpriteRenderer Glow;
            public bool IsLit = true;
            public bool IsPassed;
            public float FlickerUntil;
            public float NextChangeAt;
            public float FlickerBrightness;
            public float Brightness = 1f;
            public float? Forced;
            public bool WasOn = true;
            public float FadeOutAt = float.NegativeInfinity;
            public float FadeInAt = float.NegativeInfinity;
        }

        // 불이 꺼질 때 잦아드는 시간(초). 처음에 한 번 움찔했다가 다시 뛰고 사그라진다.
        const float FadeOutSeconds = 0.45f;

        // 다시 켜질 때 가까운 등부터 다음 등까지의 간격과 서서히 밝아지는 시간(초).
        const float FadeInStep = 0.15f;
        const float FadeInSeconds = 0.5f;

        Lamp[] lamps = System.Array.Empty<Lamp>();
        float blackoutUntil;
        float revivedAt;
        bool isAllPassed;

        public int Count => lamps.Length;

        /// <summary>켜져 있던 가로등이 꺼진 순간. 인자는 번호이고, 한꺼번에 꺼지면 가장 가까운 것만 알린다.</summary>
        public event Action<int> WentOut;

        /// <summary>가장 밝은 가로등의 지금 밝기(0~1). 0이면 켜진 불이 하나도 없다.</summary>
        public float MaxBrightness
        {
            get
            {
                float max = 0f;
                foreach (var lamp in lamps)
                    max = Mathf.Max(max, lamp.Brightness);
                return max;
            }
        }

        public void Init(Sprite[] glows, Material glowMaterial, int sortingOrder)
        {
            lamps = new Lamp[glows.Length];
            for (int i = 0; i < glows.Length; i++)
            {
                var glow = new GameObject($"Lamp{i + 1}").AddComponent<SpriteRenderer>();
                glow.transform.SetParent(transform, false);
                glow.sprite = glows[i];
                glow.sharedMaterial = glowMaterial;
                glow.sortingOrder = sortingOrder;
                lamps[i] = new Lamp { Glow = glow };
            }
        }

        public bool IsLit(int number) => TryGet(number, out var lamp) && lamp.IsLit;

        /// <summary>가장 가까운 가로등의 깊이. 귀신이 여기를 지나치면 불이 모두 꺼진다.</summary>
        public float NearestDepth => Depths[Depths.Length - 1];

        /// <summary>깜빡임과 정전까지 반영한 지금 밝기(0~1).</summary>
        public float BrightnessOf(int number) => TryGet(number, out var lamp) ? lamp.Brightness : 0f;

        /// <summary>도로 위 깊이. 1이 화면 바로 앞이고, 작을수록 멀다.</summary>
        public float DepthOf(int number) => Depths[Mathf.Clamp(number, 1, Depths.Length) - 1];

        /// <summary>
        /// 귀신이 depth 깊이에 있을 때에 맞춘다. 지나친 가로등은 껌뻑이다 꺼지고, 귀신이 물러나면 바로 켜진다.
        /// 지나치거나 물러난 순간에만 바꾸므로, 그 밖의 때에 따로 끄고 켠 것은 그대로 남는다.
        /// </summary>
        /// <param name="reviveInterval">불이 모두 꺼진 뒤 가장 가까운 가로등이 되살아나는 간격(초)</param>
        public void FollowGhost(float depth, float reviveInterval)
        {
            for (int number = 1; number <= Count && number <= Depths.Length; number++)
            {
                var lamp = lamps[number - 1];
                bool isPassed = depth >= Depths[number - 1];
                if (isPassed == lamp.IsPassed)
                    continue;

                lamp.IsPassed = isPassed;
                if (isPassed)
                    TurnOff(number, PassFlickerSeconds);
                else
                    TurnOn(number);
            }

            ReviveNearest(reviveInterval);
        }

        // 귀신은 불빛이 없으면 보이지 않으므로, 되살아날 때마다 더 가까이 와 있는 것처럼 보인다.
        // 간격은 매번 새로 받으므로, 귀신이 다가오거나 물러나면 박자도 바로 바뀐다.
        void ReviveNearest(float interval)
        {
            bool wasAllPassed = isAllPassed;
            isAllPassed = Count > 0 && lamps[Count - 1].IsPassed;
            if (!isAllPassed)
                return;

            if (!wasAllPassed)
            {
                revivedAt = Time.time;
                return;
            }

            if (Time.time < revivedAt + interval)
                return;

            revivedAt = Time.time;
            Flicker(Count, ReviveSeconds);
            lamps[Count - 1].FlickerBrightness = 1f;
            lamps[Count - 1].NextChangeAt = Time.time + ReviveLitSeconds;
        }

        /// <summary>한 쌍을 seconds초 동안 껌뻑인 뒤 원래 상태로 돌아간다. 꺼진 가로등도 껌뻑인다.</summary>
        public void Flicker(int number, float seconds)
        {
            if (!TryGet(number, out var lamp))
                return;

            lamp.FlickerUntil = Time.time + seconds;
            lamp.NextChangeAt = Time.time;
        }

        /// <summary>모든 가로등을 제각각 껌뻑인다.</summary>
        public void FlickerAll(float seconds)
        {
            for (int number = 1; number <= Count; number++)
                Flicker(number, seconds);
        }

        /// <summary>한 쌍을 끈다. flickerSeconds를 주면 그동안 껌뻑이다 꺼진다.</summary>
        public void TurnOff(int number, float flickerSeconds = 0f) => Switch(number, false, flickerSeconds);

        /// <summary>한 쌍을 켠다. flickerSeconds를 주면 그동안 껌뻑이다 켜진다.</summary>
        public void TurnOn(int number, float flickerSeconds = 0f) => Switch(number, true, flickerSeconds);

        /// <summary>seconds초 동안 모든 불이 나갔다가 원래 상태로 돌아온다.</summary>
        public void Blackout(float seconds) => blackoutUntil = Time.time + seconds;

        /// <summary>한 쌍을 정한 밝기(0~1)로 붙잡아 둔다. 켜짐과 꺼짐, 깜빡임은 그대로 두므로 Release로 풀면 원래대로 보인다.</summary>
        public void Force(int number, float brightness)
        {
            if (!TryGet(number, out var lamp))
                return;

            // 환하던 불을 끄면 바로 꺼지지 않고 한 번 움찔한 뒤 잦아든다.
            bool wasShining = lamp.Brightness > 0.5f && lamp.Forced != 0f;
            if (brightness <= 0f && wasShining)
                lamp.FadeOutAt = Time.time;
            lamp.Forced = brightness;
        }

        /// <summary>붙잡아 둔 밝기를 모두 푼다. 가까운 가로등부터 차례로 서서히 켜진다.</summary>
        public void Release()
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                lamps[i].Forced = null;
                lamps[i].FadeInAt = Time.time + (lamps.Length - 1 - i) * FadeInStep;
            }
        }

        /// <summary>모두 켜고 깜빡임과 정전을 멈춘다.</summary>
        public void ResetAll()
        {
            blackoutUntil = 0f;
            Release();
            foreach (var lamp in lamps)
                lamp.FadeInAt = float.NegativeInfinity;
            for (int number = 1; number <= Count; number++)
                TurnOn(number);
        }

        void Switch(int number, bool isLit, float flickerSeconds)
        {
            if (!TryGet(number, out var lamp))
                return;

            lamp.IsLit = isLit;
            Flicker(number, flickerSeconds);
        }

        bool TryGet(int number, out Lamp lamp)
        {
            bool exists = number >= 1 && number <= Count;
            lamp = exists ? lamps[number - 1] : null;
            return exists;
        }

        void Update()
        {
            int wentOut = 0;
            for (int number = 1; number <= Count; number++)
            {
                var lamp = lamps[number - 1];
                lamp.Brightness = CurrentBrightness(lamp) * Fade(lamp);
                lamp.Glow.color = new Color(1f, 1f, 1f, lamp.Brightness);

                bool isOn = IsOn(lamp);
                if (lamp.WasOn && !isOn)
                    wentOut = number;
                lamp.WasOn = isOn;
            }
            if (wentOut > 0)
                WentOut?.Invoke(wentOut);
        }

        // 껌뻑이는 동안은 아직 꺼지지 않은 것으로 친다. 이미 꺼진 가로등이 잠깐 되살아난 것은 켜진 것으로 치지 않는다.
        static bool IsOn(Lamp lamp)
        {
            if (lamp.Forced.HasValue)
                return lamp.Forced.Value > 0f;
            return lamp.IsLit || lamp.WasOn && Time.time < lamp.FlickerUntil;
        }

        /// <summary>
        /// 도로 위 depth 깊이에 서 있는 물체가 받는 빛(0~1). 가로등 바로 아래면 밝고 사이에서는 어둡다.
        /// 깜빡임과 꺼짐도 반영된다.
        /// </summary>
        public float LightAt(float depth)
        {
            float light = 0f;
            for (int i = 0; i < lamps.Length && i < Depths.Length; i++)
            {
                // 가로등 간격은 깊이의 비율이 일정하므로, 몇 칸 떨어졌는지를 로그로 잰다.
                float steps = Mathf.Log(Mathf.Max(depth, 0.001f) / Depths[i], DepthStep);
                float reach = steps / LightReach;
                light += lamps[i].Brightness * Mathf.Exp(-reach * reach);
            }
            return Mathf.Clamp01(light);
        }

        // 꺼질 때와 다시 켜질 때의 밝기 비율.
        static float Fade(Lamp lamp)
        {
            if (lamp.Forced.HasValue)
                return 1f;

            float t = (Time.time - lamp.FadeInAt) / FadeInSeconds;
            if (t < 0f)
                return 0f;
            return t < 1f ? Mathf.SmoothStep(0f, 1f, t) : 1f;
        }

        float CurrentBrightness(Lamp lamp)
        {
            if (Time.time < blackoutUntil)
                return 0f;
            if (lamp.Forced == 0f)
            {
                float t = (Time.time - lamp.FadeOutAt) / FadeOutSeconds;
                if (t < 0.25f)
                    return Mathf.Lerp(1f, 0.15f, t / 0.25f);
                if (t < 0.35f)
                    return 0.9f;
                if (t < 1f)
                    return 0.9f * (1f - (t - 0.35f) / 0.65f) * (1f - (t - 0.35f) / 0.65f);
                return 0f;
            }
            if (lamp.Forced.HasValue)
                return lamp.Forced.Value;
            if (Time.time >= lamp.FlickerUntil)
                return lamp.IsLit ? 1f : 0f;

            // 밝기와 간격을 매번 새로 뽑아 고장 난 전등처럼 불규칙하게 만든다.
            if (Time.time >= lamp.NextChangeAt)
            {
                bool dark = Random.value < 0.5f;
                lamp.FlickerBrightness = dark ? Random.Range(0f, 0.15f) : Random.Range(0.5f, 1f);
                lamp.NextChangeAt = Time.time + Random.Range(0.04f, 0.22f);
            }
            return lamp.FlickerBrightness;
        }
    }
}
