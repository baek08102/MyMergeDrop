using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 눈이 감긴 순간 가끔 귀신을 사라지게 한다.
    /// 곧 눈이 한 번 더 깜빡이며 제자리에 나타난다. 보이는 것만 바꾸고 남은 거리는 건드리지 않는다.
    /// </summary>
    public class BlinkTrick : MonoBehaviour
    {
        // 가로등 불빛이 남아 있어야 사라진 것을 알 수 있다.
        const float VanishDistance = 0.35f;

        GameConfig config;
        GameManager game;
        Ghost ghost;
        EyeBlink blink;
        bool isForced;
        bool skipNext;

        /// <summary>지금 귀신이 사라져 있는지.</summary>
        public bool IsActive { get; private set; }

        public void Init(GameConfig gameConfig, GameManager owner, Ghost target, EyeBlink eyeBlink)
        {
            config = gameConfig;
            game = owner;
            ghost = target;
            blink = eyeBlink;
            blink.Closed += OnEyesClosed;
            Stop();
        }

        /// <summary>제자리로 돌리고, 게임을 막 시작했을 때로 되돌린다.</summary>
        public void Stop()
        {
            End();
            isForced = false;
        }

        /// <summary>귀신을 다시 보이게 한다. 바로 다음 깜빡임에는 속이지 않는다.</summary>
        public void End()
        {
            if (IsActive)
                ghost.IsHidden = false;
            IsActive = false;
            skipNext = true;
        }

        /// <summary>바로 눈을 깜빡이며 사라지게 한다.</summary>
        public void Play()
        {
            isForced = true;
            blink.Play();
        }

        void OnEyesClosed()
        {
            if (IsActive)
            {
                End();
                if (!isForced)
                    return;
            }

            bool tricks = isForced || CanTrick();
            isForced = false;
            skipNext = false;
            if (!tricks)
                return;

            IsActive = true;
            ghost.IsHidden = true;
            blink.PlayAgainAfter(Random.Range(config.TrickMinTime, config.TrickMaxTime));
        }

        bool CanTrick() =>
            !skipNext && game.CanHaunt && ghost.Distance > VanishDistance && Random.value < config.TrickChance;
    }
}
