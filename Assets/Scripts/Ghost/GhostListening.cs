using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 눈 없는 귀신이 가끔 멈춰 서서 귀를 기울인다. 그동안 조각을 떨어뜨리면 소리를 듣고 달려든다.
    /// 언제 시작하고 끝낼지와 들켰는지를 정하고, 귀신이 걷는 것은 GameManager가 맡는다.
    /// </summary>
    public class GhostListening : MonoBehaviour
    {
        enum Phase { Waiting, Listening, Rushing }

        // 들켰을 때 달려드는 시간과, 글씨를 띄워 두는 시간.
        const float RushTime = 0.4f;
        const float CaughtTextTime = 1.2f;

        GameConfig config;
        Ghost ghost;
        CameraShake shake;
        Phase phase;
        float waitLeft;
        float elapsed;
        float duration;
        float rushLeft;
        float caughtTextLeft;

        /// <summary>귀를 기울이는 중인지. 이때 떨어뜨리면 들킨다.</summary>
        public bool IsListening => phase == Phase.Listening;

        /// <summary>들켰다고 알려 줄 때인지. 달려든 뒤에도 잠깐 이어진다.</summary>
        public bool IsCaughtShown => caughtTextLeft > 0f;

        public void Init(GameConfig gameConfig, Ghost target, CameraShake cameraShake)
        {
            config = gameConfig;
            ghost = target;
            shake = cameraShake;
            Stop();
        }

        /// <summary>모두 멈추고, 게임을 막 시작했을 때로 되돌린다.</summary>
        public void Stop()
        {
            phase = Phase.Waiting;
            caughtTextLeft = 0f;
            rushLeft = 0f;
            waitLeft = config.ListenFirstWait;
        }

        /// <summary>기다리지 않고 바로 귀를 기울인다.</summary>
        public void Begin()
        {
            if (phase != Phase.Waiting)
                return;

            phase = Phase.Listening;
            elapsed = 0f;
            duration = Random.Range(config.ListenMinTime, config.ListenMaxTime);
            caughtTextLeft = 0f;
        }

        /// <summary>귀 기울이기를 그만둔다. 이미 달려드는 중이면 끝까지 달려든다.</summary>
        public void Cancel()
        {
            if (phase == Phase.Listening)
                Rest();
        }

        /// <summary>조각이 떨어지는 소리를 들려준다. 글씨를 보고 멈출 시간은 봐준다.</summary>
        public void HearDrop()
        {
            if (phase != Phase.Listening || elapsed < config.ListenGrace)
                return;

            phase = Phase.Rushing;
            rushLeft = config.CaughtRush;
            caughtTextLeft = CaughtTextTime;
            shake.Jolt();
        }

        /// <summary>시간을 흘려보낸다. 귀신이 평소처럼 걸으면 안 되는 동안 true.</summary>
        /// <param name="canBegin">지금 귀를 기울이기 시작해도 되는지. 안 되는 동안은 기다리는 시간도 멈춘다</param>
        public bool Tick(float deltaTime, bool canBegin)
        {
            caughtTextLeft -= deltaTime;

            switch (phase)
            {
                case Phase.Listening:
                    elapsed += deltaTime;
                    if (elapsed >= duration)
                        Rest();
                    return true;

                case Phase.Rushing:
                    float rush = Mathf.Min(rushLeft, config.CaughtRush * deltaTime / RushTime);
                    rushLeft -= rush;
                    ghost.Approach(rush * config.GhostArriveTime);
                    if (rushLeft <= 0f)
                        Rest();
                    return true;

                default:
                    if (canBegin)
                        waitLeft -= deltaTime;
                    if (!canBegin || waitLeft > 0f)
                        return false;
                    Begin();
                    return true;
            }
        }

        void Rest()
        {
            phase = Phase.Waiting;
            waitLeft = Random.Range(config.ListenMinWait, config.ListenMaxWait);
        }
    }
}
