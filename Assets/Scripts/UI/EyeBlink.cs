using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MergeDrop
{
    /// <summary>
    /// 플레이 중 무작위로 눈을 깜빡인다. 언제 깜빡일지와 지금 장면을 정하고, 그리기는 점수 문구까지 덮도록 GameHud가 맨 마지막에 부른다.
    /// 게임 배속과 상관없이 늘 같은 속도로 움직인다.
    /// </summary>
    public class EyeBlink : MonoBehaviour
    {
        // 깜빡임 중 눈이 완전히 감겨 있는 때.
        const float ClosedPart = 0.56f;

        // 다른 연출이 끝난 뒤 깜빡이기까지 적어도 쉬는 시간.
        const float RestAfterHold = 3f;

        GameConfig config;
        GameManager game;
        float waitLeft;
        float elapsed;
        bool isBlinking;
        bool hasClosed;
        float? nextWait;

        /// <summary>눈이 완전히 감겨 화면이 모두 가려진 순간.</summary>
        public event Action Closed;

        public void Init(GameConfig gameConfig, GameManager owner)
        {
            config = gameConfig;
            game = owner;
            Rest();
        }

        public bool IsBlinking => isBlinking;

        /// <summary>쉬는 시간과 상관없이 바로 한 번 깜빡인다.</summary>
        public void Play()
        {
            elapsed = 0f;
            hasClosed = false;
            isBlinking = config.BlinkFrames.Length > 0;
        }

        /// <summary>지금 깜빡임이 끝나면 평소처럼 쉬지 않고 seconds초 뒤에 다시 깜빡인다.</summary>
        public void PlayAgainAfter(float seconds) => nextWait = seconds;

        // 최소 시간을 쉬고, 거기에 무작위 시간을 더 기다린다.
        void Rest()
        {
            isBlinking = false;
            waitLeft = nextWait ?? config.BlinkCooldown + Random.Range(0f, config.BlinkRandomDelay);
            nextWait = null;
        }

        void Update()
        {
            // 배속과 상관없이 실제 시간으로 움직이므로, 일시정지 동안은 직접 쉰다.
            if (game.IsPaused)
                return;

            if (game.State != GameState.Playing)
            {
                nextWait = null;
                Rest();
                return;
            }

            if (isBlinking)
            {
                elapsed += Time.unscaledDeltaTime;
                if (!hasClosed && elapsed >= config.BlinkTime * ClosedPart)
                {
                    hasClosed = true;
                    Closed?.Invoke();
                }
                if (elapsed >= config.BlinkTime)
                    Rest();
                return;
            }

            waitLeft -= Time.unscaledDeltaTime;
            // 글씨나 이상 현상을 못 보고 지나치지 않게 미루고, 끝난 뒤에도 잠깐 쉰다.
            if (game.IsBlinkHeld)
                waitLeft = Mathf.Max(waitLeft, RestAfterHold);
            if (waitLeft <= 0f)
                Play();
        }

        /// <summary>깜빡이는 중이면 지금 장면으로 화면 전체를 덮는다. OnGUI에서 부른다.</summary>
        public void Draw()
        {
            if (!isBlinking || Event.current.type != EventType.Repaint)
                return;

            var frames = config.BlinkFrames;
            int index = Mathf.Min((int)(elapsed / config.BlinkTime * frames.Length), frames.Length - 1);
            var texture = frames[index].texture;
            var source = frames[index].textureRect;

            // 옆 칸이 묻어나지 않게 반 픽셀씩 안쪽만 쓴다.
            var uv = new Rect((source.x + 0.5f) / texture.width, (source.y + 0.5f) / texture.height,
                (source.width - 1f) / texture.width, (source.height - 1f) / texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, Screen.width, Screen.height), texture, uv);
        }
    }
}
