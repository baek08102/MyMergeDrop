using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 여의주가 완성된 뒤의 마지막 장면. 제한 시간 안에 여의주를 정한 횟수만큼 클릭해 퇴마 주문을 완성한다.
    /// 여의주만 뚫린 채 화면 바깥부터 어둠이 좁혀 오고, 귀신이 다가오는 소리와 떨림, 붉은 빛이 점점 세진다.
    /// 클릭할 때마다 화면 가운데에 주문 글자가 하나씩 펑 하고 뜬다. 다 채우면 Succeeded, 시간을 넘기면 Failed를 알린다.
    /// </summary>
    public class FinalRite : MonoBehaviour
    {
        // 위험 표시(50, 51)보다 앞, 화면 번쩍임(60)과 게임오버 장면(100)보다 뒤.
        const int DarkOrder = 58;

        // 어둠 그림. 가운데에서 HoleInner까지는 뚫려 있고, HoleOuter부터 깜깜하다. 그림의 반지름이 1이다.
        const int TextureSize = 256;
        const float HoleInner = 0.3f;
        const float HoleOuter = 0.95f;

        // 마지막 순간 뚫린 자리의 반지름. 여의주 반지름의 배수다.
        const float EndHoleScale = 1.25f;

        // 카메라를 여의주로 당긴다. 여의주가 화면 높이의 이만큼을 채우도록 확대하고, 이 시간(초) 만에 확 당긴다.
        const float FocusFill = 0.42f;
        const float FocusInTime = 0.35f;
        const float FocusOutTime = 0.8f;
        const float FocusJolt = 0.6f;
        const float FocusJoltTime = 0.25f;

        // 심장이 뛰듯 뚫린 자리가 조금씩 오므라든다. 갈수록 빨리 뛴다.
        const float PulseSize = 0.05f;
        const float FirstBeatRate = 1.2f;
        const float LastBeatRate = 3f;

        // 다가오는 발소리의 간격(초). 갈수록 잦아진다.
        const float FirstStepGap = 0.9f;
        const float LastStepGap = 0.22f;

        // 실패하면 뚫린 자리가 다 닫히는 시간, 성공하면 어둠이 걷히는 시간(초).
        const float CloseTime = 0.35f;
        const float OpenTime = 0.6f;

        // 글자가 튀어나오는 시간과 처음 크기, 성공한 뒤 글자가 남아 있다가 흐려지는 시간(초).
        const float PopTime = 0.18f;
        const float PopScale = 1.9f;
        const float SpellStayTime = 1f;
        const float SpellFadeTime = 0.8f;

        // 클릭한 순간 여의주가 빛나는 시간(초)과 화면이 흔들리는 세기.
        const float HighlightTime = 0.15f;
        const float StrikeJolt = 0.35f;
        const float StrikeJoltTime = 0.15f;

        static readonly Color InkColor = new Color(1f, 0.88f, 0.6f);

        // 글자 줄의 높이. 화면 위가 0, 아래가 1이다. 크게 당긴 여의주를 가리지 않게 위쪽에 둔다.
        const float SpellLine = 0.13f;

        enum Phase { Idle, Running, Cleared, Failed }

        GameConfig config;
        Camera cam;
        GameSound sound;
        CameraShake shake;
        HeadTurn turn;
        DangerOverlay danger;
        float frontViewHeight;
        ScreenFlash flash;
        SpriteRenderer hole;
        readonly SpriteRenderer[] frame = new SpriteRenderer[4];
        Cell pearl;
        Phase phase;
        float elapsed;
        float startRadius;
        float radius;
        float closeFrom;
        float endedAt;
        float stepLeft;
        float beat;
        float highlightLeft;
        float[] struckAt = Array.Empty<float>();
        int struck;
        GUIStyle spellStyle;

        /// <summary>장면이 시작됐는지. 끝난 뒤에도 그렇다.</summary>
        public bool HasBegun => phase != Phase.Idle;

        /// <summary>주문을 다 채웠다.</summary>
        public event Action Succeeded;

        /// <summary>제한 시간을 넘겼다.</summary>
        public event Action Failed;

        string Spell => string.IsNullOrEmpty(config.RiteSpell) ? "急" : config.RiteSpell;

        int Clicks => Mathf.Max(1, config.RiteClicks);

        public void Init(GameConfig gameConfig, Camera camera, GameSound gameSound, CameraShake cameraShake, HeadTurn headTurn,
            DangerOverlay dangerOverlay)
        {
            config = gameConfig;
            cam = camera;
            sound = gameSound;
            shake = cameraShake;
            turn = headTurn;
            danger = dangerOverlay;

            flash = new GameObject("Flash").AddComponent<ScreenFlash>();
            flash.transform.SetParent(transform, false);
            flash.Init(config, cam);

            hole = CreateDark("Hole", CreateHoleSprite());
            for (int i = 0; i < frame.Length; i++)
                frame[i] = CreateDark($"Frame{i}", ShapeFactory.Square);
            ShowDark(false, 1f);
        }

        /// <summary>여의주 target에 시선을 모으며 장면을 시작한다.</summary>
        public void Begin(Cell target)
        {
            pearl = target;
            phase = Phase.Running;
            elapsed = 0f;
            struck = 0;
            struckAt = new float[Clicks];
            stepLeft = FirstStepGap;
            beat = 0f;

            // 처음에는 화면이 모두 뚫린 자리 안에 들어오게 한다.
            float viewHeight = cam.orthographicSize * 2f;
            frontViewHeight = viewHeight;
            FocusCamera(FocusInTime);
            shake.Jolt(FocusJolt, FocusJoltTime);
            var half = new Vector2(viewHeight * cam.aspect, viewHeight) * 0.5f;
            Vector2 center = cam.transform.position;
            Vector2 from = PearlPosition - center;
            startRadius = (new Vector2(Mathf.Abs(from.x) + half.x, Mathf.Abs(from.y) + half.y)).magnitude;
            radius = startRadius;
            ShowDark(true, 1f);
            PlaceDark();
        }

        /// <summary>point를 클릭했다. 여의주 위면 주문 글자를 하나 채운다.</summary>
        public void Strike(Vector2 point)
        {
            if (phase != Phase.Running || pearl == null || !pearl.Covers(point))
                return;

            struckAt[struck] = Time.time;
            struck++;
            sound.RiteStrike(struck, Clicks);
            pearl.SetHighlight(true);
            highlightLeft = HighlightTime;
            shake.Jolt(StrikeJolt, StrikeJoltTime);

            if (struck < Clicks)
                return;

            // 다 채우면 화면이 번쩍이고 어둠과 귀신의 기척이 한 번에 걷힌다.
            phase = Phase.Cleared;
            endedAt = Time.time;
            highlightLeft = 0f;
            flash.Play();
            turn.Unfocus(FocusOutTime);
            Succeeded?.Invoke();
        }

        void Update()
        {
            if (phase == Phase.Idle)
                return;

            if (highlightLeft > 0f)
            {
                highlightLeft -= Time.deltaTime;
                if (highlightLeft <= 0f && pearl != null && phase == Phase.Running)
                    pearl.SetHighlight(false);
            }

            if (phase == Phase.Running)
            {
                // 굴러가는 여의주를 계속 따라간다.
                FocusCamera(FocusInTime);
                Run();
            }
            else if (phase == Phase.Failed)
                radius = Mathf.Lerp(closeFrom, 0f, (Time.time - endedAt) / CloseTime);
            else
                ShowDark(true, 1f - (Time.time - endedAt) / OpenTime);

            PlaceDark();
        }

        void Run()
        {
            elapsed += Time.deltaTime;
            float tension = Mathf.Clamp01(elapsed / config.RiteTime);

            // 남은 시간 대신 어둠이 좁혀 온다. 크기가 고르게 줄어 보이도록 비율로 줄인다.
            float endRadius = pearl != null ? pearl.Radius * EndHoleScale : startRadius * 0.1f;
            beat += Time.deltaTime * Mathf.Lerp(FirstBeatRate, LastBeatRate, tension);
            float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(beat * Mathf.PI)), 8f);
            radius = startRadius * Mathf.Pow(endRadius / startRadius, tension) * (1f - PulseSize * pulse);

            // 실제 귀신은 멈춰 있고, 다가오는 기척만 남은 거리 0을 향해 세진다.
            sound.SetDistance(1f - tension);
            shake.SetDistance(tension, tension * tension);
            danger.SetCloseness(tension);
            stepLeft -= Time.deltaTime;
            if (stepLeft <= 0f)
            {
                sound.Footstep();
                stepLeft = Mathf.Lerp(FirstStepGap, LastStepGap, tension);
            }

            if (elapsed < config.RiteTime)
                return;

            phase = Phase.Failed;
            endedAt = Time.time;
            closeFrom = radius;
            Failed?.Invoke();
        }

        // 여의주가 화면 높이의 FocusFill만큼을 채우도록 당긴다.
        void FocusCamera(float seconds)
        {
            if (pearl == null || frontViewHeight <= 0f)
                return;
            float zoom = pearl.Radius * 2f / FocusFill / frontViewHeight;
            turn.Focus(PearlPosition, zoom, seconds);
        }

        Vector2 PearlPosition => pearl != null ? (Vector2)pearl.transform.position : (Vector2)cam.transform.position;

        // 뚫린 그림을 여의주에 맞추고, 그 바깥은 네 장의 검은 판으로 덮는다.
        void PlaceDark()
        {
            Vector2 center = PearlPosition;
            float size = Mathf.Max(0.0001f, 2f * radius / HoleInner);
            hole.transform.position = center;
            hole.transform.localScale = new Vector3(size, size, 1f);

            float far = (cam.orthographicSize * 2f * cam.aspect + startRadius) * 4f;
            float half = size * 0.5f;
            Place(frame[0], center + Vector2.left * (half + far * 0.5f), new Vector2(far, size + far * 2f));
            Place(frame[1], center + Vector2.right * (half + far * 0.5f), new Vector2(far, size + far * 2f));
            Place(frame[2], center + Vector2.up * (half + far * 0.5f), new Vector2(size, far));
            Place(frame[3], center + Vector2.down * (half + far * 0.5f), new Vector2(size, far));
        }

        static void Place(SpriteRenderer target, Vector2 position, Vector2 size)
        {
            Vector2 spriteSize = target.sprite.bounds.size;
            target.transform.position = position;
            target.transform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        }

        void ShowDark(bool shown, float alpha)
        {
            var color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
            hole.enabled = shown && alpha > 0f;
            hole.color = color;
            foreach (var piece in frame)
            {
                piece.enabled = hole.enabled;
                piece.color = color;
            }
        }

        SpriteRenderer CreateDark(string childName, Sprite sprite)
        {
            var renderer = new GameObject(childName).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = DarkOrder;
            return renderer;
        }

        static Sprite CreateHoleSprite()
        {
            const int size = TextureSize;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "RiteHoleTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var fromCenter = new Vector2(x, y) / (size - 1) * 2f - Vector2.one;
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HoleInner, HoleOuter, fromCenter.magnitude));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "RiteHole";
            return sprite;
        }

        // 채운 글자를 화면 가운데 위쪽에 한 줄로 띄운다. 클릭할 여의주를 가리지 않게 통 위의 빈 곳에 둔다.
        // 막 채운 글자는 크게 튀어나왔다가 자리 잡는다.
        void OnGUI()
        {
            if (phase == Phase.Idle || struck == 0)
                return;

            float alpha = 1f;
            if (phase == Phase.Cleared)
                alpha = 1f - Mathf.Clamp01((Time.time - endedAt - SpellStayTime) / SpellFadeTime);
            else if (phase == Phase.Failed)
                alpha = 1f - Mathf.Clamp01((Time.time - endedAt) / CloseTime);
            if (alpha <= 0f)
                return;

            float unit = Screen.height / 30f;

            string spell = Spell;
            int clicks = Clicks;
            float cell = Mathf.Min(unit * 5f, Screen.width * 0.92f / clicks);
            int fontSize = Mathf.RoundToInt(cell * 0.84f);
            if (spellStyle == null || spellStyle.fontSize != fontSize)
                spellStyle = ScreenText.CreateStyle(config.Font, fontSize, TextAnchor.MiddleCenter);
            float left = (Screen.width - cell * clicks) * 0.5f;
            float top = Screen.height * SpellLine - cell * 0.5f;
            var saved = GUI.matrix;
            for (int i = 0; i < struck; i++)
            {
                var area = new Rect(left + cell * i, top, cell, cell);
                float t = Mathf.Clamp01((Time.time - struckAt[i]) / PopTime);
                float scale = Mathf.Lerp(PopScale, 1f, 1f - (1f - t) * (1f - t));
                GUIUtility.ScaleAroundPivot(Vector2.one * scale, area.center);
                ScreenText.Draw(area, spell[i % spell.Length].ToString(), spellStyle, new Color(InkColor.r, InkColor.g, InkColor.b, alpha * Mathf.Lerp(0.6f, 1f, t)));
                GUI.matrix = saved;
            }
        }
    }
}
