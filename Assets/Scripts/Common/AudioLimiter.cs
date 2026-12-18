using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 듣는 쪽(AudioListener)에 붙어 최종 소리를 누른다. 여러 소리가 한꺼번에 겹쳐도 Ceiling을 넘지 않게 해,
    /// 갑자기 튀거나 찢어지는 소리를 막는다. 평소 크기의 소리는 건드리지 않는다.
    /// 소리 스레드에서 돌므로 유니티 API를 부르지 않는다.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public class AudioLimiter : MonoBehaviour
    {
        // 넘지 않을 최대 크기 (선형). 0.7은 약 -3dBFS. 소리 하나의 최대 크기(-1~-3dBFS)는 거의 건드리지 않는다.
        public const float Ceiling = 0.7f;

        // 눌렀던 소리가 원래 크기로 돌아오는 시간(초). 짧으면 펌핑, 길면 다음 소리까지 작아진다.
        const float ReleaseTime = 0.25f;

        float release;
        float envelope;

        /// <summary>최근에 가장 세게 누른 정도(dB, 0 이하). 시험용.</summary>
        public float LastReduction { get; private set; }

        /// <summary>LastReduction을 0으로 되돌린다. 시험용.</summary>
        public void ResetReduction() => LastReduction = 0f;

        void Awake() => UpdateRelease(AudioSettings.outputSampleRate);

        void UpdateRelease(int sampleRate) => release = Mathf.Exp(-1f / (Mathf.Max(1, sampleRate) * ReleaseTime));

        void OnAudioFilterRead(float[] data, int channels)
        {
            for (int i = 0; i < data.Length; i += channels)
            {
                // 한 순간의 모든 채널 가운데 가장 큰 값으로 바로 올라가고, 천천히 내려온다.
                float peak = 0f;
                for (int c = 0; c < channels; c++)
                    peak = Mathf.Max(peak, Mathf.Abs(data[i + c]));
                envelope = peak > envelope ? peak : envelope * release + peak * (1f - release);

                if (envelope <= Ceiling)
                    continue;

                float gain = Ceiling / envelope;
                float reduction = 20f * Mathf.Log10(gain);
                if (reduction < LastReduction)
                    LastReduction = reduction;
                for (int c = 0; c < channels; c++)
                    data[i + c] *= gain;
            }
        }
    }
}
