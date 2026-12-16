using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 플레이 중 무작위로 눈을 깜빡인다. 언제 깜빡일지와 지금 장면을 정하고, 그리기는 점수 문구까지 덮도록 GameHud가 맨 마지막에 부른다.
    /// 게임 배속과 상관없이 늘 같은 속도로 움직인다.
    /// </summary>
    public class EyeBlink : MonoBehaviour
    {
        GameConfig config;
        GameManager game;
        float waitLeft;
        float elapsed;
        bool isBlinking;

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
            isBlinking = config.BlinkFrames.Length > 0;
        }

        // 최소 시간을 쉬고, 거기에 무작위 시간을 더 기다린다.
        void Rest()
        {
            isBlinking = false;
            waitLeft = config.BlinkCooldown + Random.Range(0f, config.BlinkRandomDelay);
        }

        void Update()
        {
            if (game.State != GameState.Playing)
            {
                Rest();
                return;
            }

            if (isBlinking)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= config.BlinkTime)
                    Rest();
                return;
            }

            waitLeft -= Time.unscaledDeltaTime;
            // 글씨를 못 보고 들키지 않게, 귀신이 귀를 기울이는 동안은 미룬다.
            if (waitLeft <= 0f && !game.IsGhostListening)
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
