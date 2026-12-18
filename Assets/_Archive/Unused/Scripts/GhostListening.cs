using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MergeDrop
{
    /// <summary>
    /// 눈 없는 귀신이 가끔 멈춰 서서 귀를 기울인다. 그동안 조각을 떨어뜨리면 들킨다.
    /// 언제 시작하고 끝낼지와 들켰는지를 정하고, 귀신이 걷는 것과 들킨 뒤의 일은 GameManager가 맡는다.
    /// </summary>
    public class GhostListening : MonoBehaviour
    {
        GameConfig config;
        float waitLeft;
        float elapsed;
        float duration;

        /// <summary>귀를 기울이는 중인지. 이때 떨어뜨리면 들킨다.</summary>
        public bool IsListening { get; private set; }

        /// <summary>떨어뜨리는 소리를 들켰을 때.</summary>
        public event Action Caught;

        public void Init(GameConfig gameConfig)
        {
            config = gameConfig;
            Stop();
        }

        /// <summary>모두 멈추고, 게임을 막 시작했을 때로 되돌린다.</summary>
        public void Stop()
        {
            IsListening = false;
            waitLeft = config.ListenFirstWait;
        }

        /// <summary>기다리지 않고 바로 귀를 기울인다.</summary>
        public void Begin()
        {
            if (IsListening)
                return;

            IsListening = true;
            elapsed = 0f;
            duration = Random.Range(config.ListenMinTime, config.ListenMaxTime);
        }

        /// <summary>귀 기울이기를 그만둔다.</summary>
        public void Cancel()
        {
            if (IsListening)
                Rest();
        }

        /// <summary>조각이 떨어지는 소리를 들려준다. 글씨를 보고 멈출 시간은 봐준다.</summary>
        public void HearDrop()
        {
            if (!IsListening || elapsed < config.ListenGrace)
                return;

            Rest();
            Caught?.Invoke();
        }

        /// <summary>시간을 흘려보낸다. 귀신이 평소처럼 걸으면 안 되는 동안 true.</summary>
        /// <param name="canBegin">지금 귀를 기울이기 시작해도 되는지. 안 되는 동안은 기다리는 시간도 멈춘다</param>
        public bool Tick(float deltaTime, bool canBegin)
        {
            if (IsListening)
            {
                elapsed += deltaTime;
                if (elapsed >= duration)
                    Rest();
                return true;
            }

            if (canBegin)
                waitLeft -= deltaTime;
            if (!canBegin || waitLeft > 0f)
                return false;

            Begin();
            return true;
        }

        void Rest()
        {
            IsListening = false;
            waitLeft = Random.Range(config.ListenMinWait, config.ListenMaxWait);
        }
    }
}
