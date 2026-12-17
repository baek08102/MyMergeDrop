using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MergeDrop
{
    /// <summary>
    /// 귀 기울이던 귀신에게 들켰을 때의 장면. 잠깐 아무 일도 없다가, 조각을 떨어뜨린 자리로 거꾸로 매달린 얼굴이 뚝 떨어지고,
    /// 입을 벌리며 화면을 덮친 뒤 깜깜해진다. 시간은 GameManager가 흘려보낸다.
    /// </summary>
    public class CaughtScare : MonoBehaviour
    {
        enum Phase { None, Silence, Drop, Scream, Dark }

        // 게임 안의 그림보다 앞, 게임오버 장면(100)보다 뒤.
        const int ShadeOrder = 90;
        const int FaceOrder = 91;
        const int DarkOrder = 92;

        // 떨어지는 시간. 나머지 시간은 눈앞에 멈춰 흔들린다.
        const float FallTime = 0.08f;

        // 입을 벌리며 확 커지는 시간.
        const float LungeTime = 0.09f;

        // 얼굴 그림의 높이와 중심 위치. 화면 높이가 1이다.
        const float DropSize = 1.53f;
        const float DropY = 0.1f;
        const float LungeSize = 2.5f;
        const float LungeEndSize = 2.8f;
        const float FaceCenter = 0.089f;

        const float DropShade = 0.45f;
        const float LungeShade = 0.75f;
        const float SwingAngle = 5f;

        GameConfig config;
        Camera cam;
        CameraShake shake;
        GameSound sound;
        SpriteRenderer shade;
        SpriteRenderer face;
        SpriteRenderer dark;
        Phase phase;
        float elapsed;
        float duration;
        float dropX;

        /// <summary>장면이 진행 중인지. 떨어뜨린 직후의 조용한 순간부터 다시 밝아질 때까지다.</summary>
        public bool IsPlaying => phase != Phase.None;

        /// <summary>얼굴이나 어둠이 화면에 나와 있는지.</summary>
        public bool IsOnScreen => phase > Phase.Silence;

        /// <summary>화면이 완전히 깜깜해진 순간.</summary>
        public event Action Darkened;

        public void Init(GameConfig gameConfig, Camera camera, CameraShake cameraShake, GameSound gameSound)
        {
            config = gameConfig;
            cam = camera;
            shake = cameraShake;
            sound = gameSound;

            shade = Create("Shade", ShapeFactory.Square, ShadeOrder);
            face = Create("Face", config.CaughtClosed, FaceOrder);
            dark = Create("Dark", ShapeFactory.Square, DarkOrder);
            dark.color = Color.black;
            Stop();
        }

        /// <param name="worldX">얼굴이 떨어질 가로 자리</param>
        public void Play(float worldX)
        {
            dropX = worldX;
            Enter(Phase.Silence, Random.Range(config.CaughtMinSilence, config.CaughtMaxSilence));
        }

        /// <summary>바로 멈추고 치운다.</summary>
        public void Stop() => Enter(Phase.None, 0f);

        public void Tick(float deltaTime)
        {
            if (!IsPlaying)
                return;

            elapsed += deltaTime;
            if (elapsed >= duration)
                EnterNext();
            Draw();
        }

        void EnterNext()
        {
            switch (phase)
            {
                case Phase.Silence:
                    Enter(Phase.Drop, config.CaughtDropTime);
                    sound.Scare(config.ImpactSound);
                    break;
                case Phase.Drop:
                    Enter(Phase.Scream, config.CaughtScreamTime);
                    sound.Scare(config.ScreamSound);
                    shake.Jolt();
                    break;
                case Phase.Scream:
                    Enter(Phase.Dark, config.CaughtDarkTime);
                    sound.CutScare();
                    Darkened?.Invoke();
                    break;
                default:
                    Enter(Phase.None, 0f);
                    break;
            }
        }

        void Enter(Phase next, float time)
        {
            phase = next;
            elapsed = 0f;
            duration = time;

            bool showsFace = phase == Phase.Drop || phase == Phase.Scream;
            face.enabled = showsFace;
            shade.enabled = showsFace;
            dark.enabled = phase == Phase.Dark;
            face.sprite = phase == Phase.Scream ? config.CaughtOpen : config.CaughtClosed;
        }

        // 카메라를 따라가지 않으므로, 카메라가 흔들리면 얼굴도 함께 흔들려 보인다.
        void Draw()
        {
            if (cam == null || !IsOnScreen)
                return;

            CameraView.Stretch(shade, cam);
            CameraView.Stretch(dark, cam);
            if (face.sprite == null || !face.enabled)
                return;

            Vector2 center = (Vector2)cam.transform.position - shake.Offset;
            float view = cam.orthographicSize * 2f;

            if (phase == Phase.Drop)
            {
                float fall = Mathf.Clamp01(elapsed / FallTime);
                float swing = Mathf.Max(0f, elapsed - FallTime);
                shade.color = new Color(0f, 0f, 0f, DropShade * fall);
                // 멈춘 뒤에는 목이 매인 듯 위아래로 튕기고 좌우로 흔들린다.
                float bounce = Mathf.Sin(swing * 40f) * Mathf.Exp(-swing * 12f) * -0.05f;
                float y = Mathf.Lerp(DropSize, DropY, fall * fall) + bounce;
                Place(new Vector2(dropX, center.y + y * view), DropSize * view, Mathf.Sin(swing * 22f) * SwingAngle * Mathf.Exp(-swing * 5f));
                return;
            }

            float lunge = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / LungeTime), 3f);
            float size = Mathf.Lerp(DropSize, LungeSize, lunge) + (LungeEndSize - LungeSize) * Mathf.Clamp01(elapsed / duration);
            shade.color = new Color(0f, 0f, 0f, Mathf.Lerp(DropShade, LungeShade, lunge));
            float faceY = Mathf.Lerp(DropY, -FaceCenter * size, lunge);
            Place(new Vector2(Mathf.Lerp(dropX, center.x, lunge), center.y + faceY * view), size * view, Mathf.Sin(elapsed * 50f) * 1.2f);
        }

        void Place(Vector2 position, float height, float angle)
        {
            float scale = height / face.sprite.bounds.size.y;
            face.transform.localScale = new Vector3(scale, scale, 1f);
            face.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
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
