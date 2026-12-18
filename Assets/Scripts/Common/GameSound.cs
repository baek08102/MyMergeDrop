using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 게임의 소리를 튼다. 빗소리(트렁크 앞과 길), 발소리, 숨소리, 어깨 두드리는 소리는 평소에 깔리고,
    /// IsQuiet를 켜면 모두 뚝 끊겼다가 끄면 빗소리부터 천천히 돌아온다. 나머지 소리는 조용한 동안에도 난다.
    /// </summary>
    public class GameSound : MonoBehaviour
    {
        // 끊긴 빗소리가 다시 다 차오르는 시간(초).
        const float RainReturnTime = 2.5f;

        // 가장 멀 때의 발소리 크기. 코앞이면 1.
        const float FarFootstep = 0.2f;

        // 퇴마 주문의 첫 글자에서 마지막 글자까지 징 소리가 높아지는 반음 수.
        const float RiteRise = 12f;

        // 뒷걸음질하는 발소리의 크기.
        const float BackFootstep = 0.35f;

        // 남은 거리가 이 값 이하일 때부터 난다.
        const float BreathDistance = 0.5f;
        const float KnockDistance = 0.2f;

        // 등 뒤의 신호 크기와, 유리 두드리는 소리를 어깨 두드리는 소리로 낮추는 정도.
        const float SignalVolume = 0.8f;
        const float TapPitch = 0.6f;

        // 촛불 밝기가 이보다 낮으면 가끔 심지가 튄다. 튀는 간격(초).
        const float SputterStrength = 0.3f;
        const float SputterMinWait = 2f;
        const float SputterMaxWait = 5f;

        // 합체가 잇달아도 뭉개지지 않게 동시에 낼 수 있는 수. 높은 단계의 합체 소리는 3초 넘게 울린다.
        const int MergeVoices = 6;

        // 퇴마 주문의 징 소리를 동시에 낼 수 있는 수. 주문 클릭 수만큼 두어, 빠르게 쳐도
        // 울리던 징이 뚝 끊기지 않는다.
        const int RiteVoices = 10;

        // 높이를 바꿔 내는 짧은 소리(발소리, 숨소리, 두드림)를 동시에 낼 수 있는 수.
        // 한 자리에서 높이를 바꾸면 아직 울리던 앞 소리의 높이까지 바뀌므로 자리를 돌려 쓴다.
        const int StepVoices = 3;

        // 2단계를 만들 때의 높이와, 한 단계마다 낮아지는 정도(반음). 느리게 틀어 낮추므로 그만큼 길어진다.
        const float FirstMergeTone = 7f;
        const float MergeToneStep = 2f;

        // 같은 소리를 이보다 짧은 간격(초)으로 또 틀면 무시한다. 매 프레임 같은 소리가 쌓여 커지는 일을 막는다.
        // 일부러 되풀이하는 소리는 모두 이보다 훨씬 길다(발소리 0.22초, 경고 0.8초).
        const float MinRepeat = 0.05f;

        // 경계선 경고가 되풀이되는 간격과, 처음 나기까지의 시간(초).
        const float WarnInterval = 0.8f;
        const float WarnDelay = 0.15f;

        GameConfig config;
        AudioSource rain;
        AudioSource trunkRain;
        AudioSource lighterLoop;
        AudioSource darkDrone;
        AudioSource ghostWhisper;
        float whisperTime;
        float whisperLength;
        Voices footstep;
        Voices breath;
        Voices knock;
        AudioSource effect;
        AudioSource scare;
        Voices merges;
        Voices riteGongs;
        float rainLevel;
        float distance = 1f;
        float breathWait;
        float knockWait;
        float warnWait;
        float backness;
        float sputterWait = SputterMaxWait;
        bool isLighterOn;
        readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();

        /// <summary>깔리는 소리를 모두 끊는다.</summary>
        public bool IsQuiet { get; set; }

        /// <summary>이상 현상이 깔리는 소리를 끊어 둔 동안인지. IsQuiet와 따로 켜고 끈다.</summary>
        public bool IsHushed { get; set; }

        /// <summary>경계선을 넘은 공이 있는지. 켜져 있는 동안 경고가 되풀이된다.</summary>
        public bool IsOverLine { get; set; }

        /// <summary>귀신의 남은 거리. 가까우면 숨소리와 어깨 두드리는 소리가 난다.</summary>
        public void SetDistance(float ghostDistance) => distance = ghostDistance;

        public void Init(GameConfig gameConfig)
        {
            config = gameConfig;
            rain = CreateSource();
            trunkRain = CreateSource();
            lighterLoop = CreateSource();
            darkDrone = CreateSource();
            ghostWhisper = CreateSource();
            footstep = new Voices(this, StepVoices);
            breath = new Voices(this, StepVoices);
            knock = new Voices(this, StepVoices);
            effect = CreateSource();
            scare = CreateSource();
            merges = new Voices(this, MergeVoices);
            riteGongs = new Voices(this, RiteVoices);
            AddLimiter();

            rain.clip = config.RainSound.Clip;
            rain.loop = true;
            rain.volume = 0f;
            if (rain.clip != null)
                rain.Play();

            trunkRain.clip = config.TrunkRainSound.Clip;
            trunkRain.loop = true;
            trunkRain.volume = 0f;
            if (trunkRain.clip != null)
                trunkRain.Play();

            lighterLoop.clip = config.LighterLoopSound.Clip;
            lighterLoop.loop = true;

            darkDrone.clip = config.DarkDroneSound.Clip;
            darkDrone.loop = true;
            darkDrone.volume = 0f;
            if (darkDrone.clip != null)
                darkDrone.Play();
        }

        public void Drop() => Play(effect, config.DropSound);

        /// <summary>합체 소리를 낸다. 단계가 높을수록 낮고 길다.</summary>
        public void Merge(int newLevel)
        {
            merges.Play(config.MergeSound, Mathf.Pow(2f, (FirstMergeTone - MergeToneStep * (newLevel - 2)) / 12f));
        }

        /// <summary>퇴마 주문 글자를 하나 채울 때의 징 소리. total번 가운데 count번째일수록 높아져, 마지막에 한 옥타브 위가 된다.</summary>
        public void RiteStrike(int count, int total)
        {
            float rise = total > 1 ? (count - 1f) / (total - 1f) : 0f;
            riteGongs.Play(config.GongSound, Mathf.Pow(2f, rise * RiteRise / 12f));
        }

        /// <summary>무구가 타는 소리.</summary>
        public void Burn() => Play(effect, config.BurnSound);

        /// <summary>귀신이 물러나는 징 소리.</summary>
        public void Gong() => Play(effect, config.GongSound);

        /// <summary>가로등이 꺼지는 소리.</summary>
        /// <param name="nearness">가로등이 가까운 정도(0~1)</param>
        public void LampOut(float nearness) => Play(effect, config.LampOutSound, Mathf.Lerp(0.25f, 1f, nearness));

        /// <summary>발소리를 한 번 낸다. 가까울수록 크고 묵직하다.</summary>
        public void Footstep()
        {
            if (IsQuiet || IsHushed)
                return;

            float closeness = 1f - distance;
            footstep.Play(config.FootstepSound, Mathf.Lerp(1.1f, 0.8f, closeness) * Random.Range(0.95f, 1.05f),
                Mathf.Lerp(FarFootstep, 1f, closeness * closeness));
        }

        /// <summary>쳐다보는 눈길에 밀려 한 걸음 뒷걸음질할 때 나는 낮고 작은 발소리.</summary>
        public void FootstepBack()
        {
            if (IsQuiet || IsHushed)
                return;

            footstep.Play(config.FootstepSound, 0.7f * Random.Range(0.95f, 1.05f), BackFootstep);
        }

        /// <summary>바로 등 뒤에서 나는 숨소리.</summary>
        public void BreatheBehind()
        {
            breath.Play(config.BreathSound, 0.9f, SignalVolume);
        }

        /// <summary>심지에 불씨만 튀고 붙지 않는 치익 소리.</summary>
        public void CandleFizzle() => Play(effect, config.CandleSputterSound);

        /// <summary>등 뒤에서 들리는 짧은 속삭임. 오른쪽 뒤에서 시작해 차 뒤로 돌아 왼쪽 귀 옆에서 끝난다.</summary>
        public bool TryWhisperBehind()
        {
            if (config.GhostWhisperSound.Clip == null)
                return false;

            // 앞의 속삭임이 남아 있으면 끊는다. 자리와 크기를 한 소리로 옮기므로, 남겨 두면 앞의 것까지 함께 튄다.
            ghostWhisper.Stop();
            whisperLength = config.GhostWhisperSound.Clip.length;
            whisperTime = 0f;
            MoveWhisper(0f);
            Play(ghostWhisper, config.GhostWhisperSound);
            return true;
        }

        /// <summary>왼쪽 귀 바로 옆에서 속삭인다. 자리는 움직이지 않는다. 속삭임 소리가 없으면 숨소리를 낸다.</summary>
        public void WhisperAtEar()
        {
            if (config.GhostWhisperSound.Clip == null)
            {
                BreatheBehind();
                return;
            }

            // 움직이던 속삭임이 있으면 그 자리 옮기기를 끝낸다.
            whisperTime = whisperLength = 0f;
            ghostWhisper.Stop();
            MoveWhisper(1f);
            Play(ghostWhisper, config.GhostWhisperSound);
        }

        // 속삭임의 자리. 오른쪽 뒤에서 멀게, 차에 가려 작게, 왼쪽 귀 옆에서 크게.
        void MoveWhisper(float progress)
        {
            ghostWhisper.panStereo = Mathf.Lerp(0.8f, -0.85f, progress);
            ghostWhisper.volume = progress < 0.5f
                ? Mathf.Lerp(0.6f, 0.3f, progress * 2f)
                : Mathf.Lerp(0.3f, 1f, (progress - 0.5f) * 2f);
        }

        /// <summary>어깨를 툭툭 치는 소리. 따로 만든 소리가 없으면 유리 두드리는 소리를 낮춰 낸다.</summary>
        public void TapShoulder()
        {
            if (config.ShoulderTapSound.Clip != null)
            {
                knock.Play(config.ShoulderTapSound, 1f, SignalVolume);
                return;
            }
            knock.Play(config.GlassKnockSound, TapPitch, SignalVolume);
        }

        /// <summary>뒤를 본 정도(0~1). 트렁크 앞의 빗소리와 길의 빗소리를 섞는다.</summary>
        public void SetBackness(float amount) => backness = Mathf.Clamp01(amount);

        /// <summary>고개를 돌리기 시작할 때.</summary>
        public void HeadTurn() => Play(effect, config.HeadTurnSound);

        /// <summary>라이터를 켜고 있는지. 켜는 순간 부싯돌 소리가 나고, 켜고 있는 동안 불꽃 소리가 되풀이된다.</summary>
        public void SetLighter(bool isOn)
        {
            if (isOn == isLighterOn)
                return;

            isLighterOn = isOn;
            if (isOn)
            {
                Play(effect, config.LighterIgniteSound);
                if (lighterLoop.clip != null)
                {
                    lighterLoop.volume = config.LighterLoopSound.Volume;
                    lighterLoop.Play();
                }
            }
            else
            {
                lighterLoop.Stop();
            }
        }

        /// <summary>꺼져 있던 심지에 불이 붙은 순간.</summary>
        public void CandleLit() => Play(effect, config.CandleLightSound);

        /// <summary>촛불이 완전히 꺼진 순간.</summary>
        public void CandleOut() => Play(effect, config.CandleOutSound);

        /// <summary>촛불의 세기(0~1). 약하면 가끔 심지가 튄다.</summary>
        public void SetCandle(bool isLit, float strength)
        {
            if (!isLit || strength >= SputterStrength || IsQuiet)
            {
                sputterWait = Random.Range(SputterMinWait, SputterMaxWait);
                return;
            }

            sputterWait -= Time.deltaTime;
            if (sputterWait > 0f)
                return;

            sputterWait = Random.Range(SputterMinWait, SputterMaxWait);
            Play(effect, config.CandleSputterSound, Random.Range(0.6f, 1f));
        }

        /// <summary>장면의 소리를 낸다. 앞의 소리와 겹쳐 난다.</summary>
        public void Scare(GameConfig.Sound sound) => Play(scare, sound);

        /// <summary>나고 있던 장면의 소리를 뚝 끊는다.</summary>
        public void CutScare() => scare.Stop();

        /// <summary>나고 있던 소리를 모두 끊고, 게임을 막 시작했을 때로 되돌린다.</summary>
        public void Stop()
        {
            CutAmbience();
            SetLighter(false);
            effect.Stop();
            scare.Stop();
            merges.Stop();
            riteGongs.Stop();
            IsOverLine = false;
            IsHushed = false;
            distance = 1f;
        }

        void Update()
        {
            if (whisperTime < whisperLength)
            {
                whisperTime += Time.deltaTime;
                MoveWhisper(Mathf.Clamp01(whisperTime / whisperLength));
            }

            if (IsQuiet || IsHushed)
                CutAmbience();
            else
                PlayAmbience();
            rain.volume = rainLevel * backness * config.RainSound.Volume;
            trunkRain.volume = trunkRain.clip != null
                ? rainLevel * (1f - backness) * config.TrunkRainSound.Volume
                : 0f;
            // 트렁크 앞의 빗소리가 없으면 길의 빗소리를 그대로 깐다.
            if (trunkRain.clip == null)
                rain.volume = rainLevel * config.RainSound.Volume;
            darkDrone.volume = rainLevel * config.DarkDroneSound.Volume;
            // 라이터는 플레이어가 직접 켜는 것이라 켜짐 상태는 그대로 두고, 깔리는 소리를 끊는 동안 불꽃 소리만 작게 한다.
            lighterLoop.volume = IsQuiet || IsHushed ? 0f : config.LighterLoopSound.Volume;

            warnWait = IsOverLine ? warnWait - Time.deltaTime : WarnDelay;
            if (warnWait <= 0f)
            {
                warnWait = WarnInterval;
                Play(effect, config.CreakSound, Random.Range(0.85f, 1f));
            }
        }

        void CutAmbience()
        {
            rainLevel = 0f;
            darkDrone.volume = 0f;
            ghostWhisper.Stop();
            rain.volume = 0f;
            trunkRain.volume = 0f;
            footstep.Stop();
            breath.Stop();
            knock.Stop();
            breathWait = Random.Range(1f, 3f);
            knockWait = Random.Range(0.5f, 1.5f);
        }

        void PlayAmbience()
        {
            rainLevel = Mathf.MoveTowards(rainLevel, 1f, Time.unscaledDeltaTime / RainReturnTime);

            // 가까울수록 크고 잦다.
            if (IsDue(BreathDistance, ref breathWait, out float closeness))
            {
                breathWait = Mathf.Lerp(9f, 4.5f, closeness) * Random.Range(0.85f, 1.15f);
                breath.Play(config.BreathSound, Random.Range(0.92f, 1.04f), Mathf.Lerp(0.5f, 1f, closeness));
            }
            if (IsDue(KnockDistance, ref knockWait, out closeness))
            {
                knockWait = Mathf.Lerp(4.5f, 1.6f, closeness) * Random.Range(0.7f, 1.3f);
                knock.Play(config.GlassKnockSound, TapPitch * Random.Range(0.95f, 1.08f), Mathf.Lerp(0.6f, 1f, closeness));
            }
        }

        // from 안에 들어와 있고 기다리는 시간이 끝났는지. closeness는 from에서 0, 도착하면 1.
        bool IsDue(float from, ref float wait, out float closeness)
        {
            closeness = 1f - distance / from;
            if (distance > from)
                return false;
            wait -= Time.deltaTime;
            return wait <= 0f;
        }

        void Play(AudioSource source, GameConfig.Sound sound, float scale = 1f)
        {
            if (CanPlay(sound))
                source.PlayOneShot(sound.Clip, sound.Volume * scale);
        }

        // 소리가 있고, 같은 소리를 방금 틀지 않았는지. 틀 수 있으면 지금 튼 것으로 적어 둔다.
        bool CanPlay(GameConfig.Sound sound)
        {
            if (sound.Clip == null)
                return false;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sound.Clip, out float last) && now - last < MinRepeat)
                return false;
            lastPlayed[sound.Clip] = now;
            return true;
        }

        AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        // 듣는 쪽에 리미터를 붙여, 소리가 한꺼번에 겹쳐도 튀지 않게 한다.
        static void AddLimiter()
        {
            var listener = FindFirstObjectByType<AudioListener>();
            if (listener != null && !listener.TryGetComponent<AudioLimiter>(out _))
                listener.gameObject.AddComponent<AudioLimiter>();
        }

        /// <summary>
        /// 같은 종류의 소리를 여러 자리에 돌려 가며 낸다. 자리마다 높이를 따로 두어, 새 소리의 높이가
        /// 아직 울리던 앞 소리를 바꾸지 않는다. 자리가 모자라면 가장 오래된 소리를 끊고 쓴다.
        /// </summary>
        sealed class Voices
        {
            readonly GameSound owner;
            readonly AudioSource[] sources;
            int next;

            public Voices(GameSound owner, int count)
            {
                this.owner = owner;
                sources = new AudioSource[count];
                for (int i = 0; i < count; i++)
                    sources[i] = owner.CreateSource();
            }

            public void Play(GameConfig.Sound sound, float pitch, float scale = 1f)
            {
                if (!owner.CanPlay(sound))
                    return;
                var source = sources[next];
                next = (next + 1) % sources.Length;
                source.Stop();
                source.pitch = pitch;
                source.PlayOneShot(sound.Clip, sound.Volume * scale);
            }

            public void Stop()
            {
                foreach (var source in sources)
                    source.Stop();
            }
        }
    }
}
