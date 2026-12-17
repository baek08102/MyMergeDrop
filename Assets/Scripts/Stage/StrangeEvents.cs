using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    public enum StrangeEvent
    {
        /// <summary>청동거울에 얼굴이 비친다.</summary>
        MirrorFace,

        /// <summary>귀신이 멀리 있는데 손자국이 찍힌다.</summary>
        HandPrint,

        /// <summary>가로등이 먼 것부터 꺼져 깜깜해졌다가 아무 일 없이 켜진다.</summary>
        Blackout,

        /// <summary>정전 뒤 희미한 불빛 속에서 귀신이 통 바로 뒤에서 올라온다.</summary>
        RightBehind,
    }

    /// <summary>
    /// 한 판에 한두 번, 무작위로 이상한 일을 일으킨다. 같은 판에 같은 일은 다시 나오지 않는다.
    /// 첫 번째는 늘 정전으로 시작하고, 그중 여럿은 귀신이 통 바로 뒤에서 올라온다. 보이는 것만 바꾼다.
    /// </summary>
    public class StrangeEvents : MonoBehaviour
    {
        // 정전의 순서. 바로 뒤가 아니면 Dark에서 끝난다.
        enum DarkPhase { None, Closing, Dark, Peek, Leave }

        const float MirrorTime = 1.4f;
        const float HandTime = 3f;

        // 첫 불이 꺼지기 전에 모두 껌뻑이는 시간.
        const float WarnTime = 0.5f;

        // 귀신이 올라오는 동안 가장 가까운 가로등의 밝기.
        const float PeekBrightness = 0.5f;

        // 쳐다보던 귀신이 사라질 때 다시 꺼져 있는 시간.
        const float LeaveDarkTime = 0.2f;

        // 귀신이 이보다 가까우면, 거리에 따른 손자국이나 꺼진 가로등과 구별되지 않는다.
        const float HandDistance = 0.55f;
        const float BlackoutDistance = 0.35f;
        const float BehindDistance = 0.4f;

        static readonly StrangeEvent[] All = { StrangeEvent.MirrorFace, StrangeEvent.HandPrint, StrangeEvent.Blackout, StrangeEvent.RightBehind };

        readonly List<StrangeEvent> shown = new List<StrangeEvent>();
        readonly List<StrangeEvent> candidates = new List<StrangeEvent>();

        GameConfig config;
        GameManager game;
        Ghost ghost;
        StreetLamps lamps;
        GlassMarks marks;
        GhostPeek peek;
        GameSound sound;
        MirrorFace face;
        float waitLeft;
        float activeLeft;
        DarkPhase phase;
        float phaseElapsed;
        float phaseTime;
        bool comesBehind;
        int firstLit;

        public bool IsActive => phase != DarkPhase.None || activeLeft > 0f;

        /// <summary>불이 모두 나가 깔리는 소리까지 끊겨야 하는 동안인지.</summary>
        public bool IsSilent => phase > DarkPhase.Closing;

        public void Init(GameConfig gameConfig, GameManager owner, Ghost target, StreetLamps streetLamps, GlassMarks glassMarks, GhostPeek ghostPeek, GameSound gameSound)
        {
            config = gameConfig;
            game = owner;
            ghost = target;
            lamps = streetLamps;
            marks = glassMarks;
            peek = ghostPeek;
            sound = gameSound;
            Stop();
        }

        /// <summary>나와 있는 것을 치우고, 게임을 막 시작했을 때로 되돌린다.</summary>
        public void Stop()
        {
            if (face != null)
                Destroy(face.gameObject);
            marks.ClearSurprise();
            EndDark();

            shown.Clear();
            activeLeft = 0f;
            waitLeft = Random.Range(config.StrangeFirstMin, config.StrangeFirstMax);
        }

        /// <summary>정전과 바로 뒤의 귀신을 바로 끝낸다. 거울 속 얼굴과 손자국은 그대로 둔다.</summary>
        public void EndDark()
        {
            if (phase == DarkPhase.None)
                return;

            phase = DarkPhase.None;
            lamps.Release();
            ghost.AppearAtPlace();
            HidePeek();
        }

        void HidePeek()
        {
            if (!peek.IsShown)
                return;
            peek.Hide();
            ghost.IsHidden = false;
            sound.CutScare();
        }

        /// <param name="canBegin">지금 새로 시작해도 되는지. 때가 됐는데 안 되면 될 때까지 미룬다</param>
        public void Tick(float deltaTime, bool canBegin)
        {
            activeLeft -= deltaTime;
            if (phase != DarkPhase.None)
                TickDark(deltaTime);
            if (shown.Count >= config.StrangeMaxCount)
                return;

            waitLeft -= deltaTime;
            if (waitLeft > 0f || !canBegin)
                return;

            candidates.Clear();
            foreach (var strange in All)
            {
                if (!shown.Contains(strange) && CanShow(strange) && (shown.Count > 0 || IsDarkEvent(strange)))
                    candidates.Add(strange);
            }
            if (candidates.Count == 0)
                return;

            var next = Pick();
            shown.Add(next);
            waitLeft = Random.Range(config.StrangeNextMin, config.StrangeNextMax);
            Show(next);
        }

        static bool IsDarkEvent(StrangeEvent strange) =>
            strange == StrangeEvent.Blackout || strange == StrangeEvent.RightBehind;

        // 첫 번째는 바로 뒤를 더 자주 고르고, 그다음부터는 고르게 뽑는다.
        StrangeEvent Pick()
        {
            if (shown.Count == 0 && candidates.Contains(StrangeEvent.RightBehind))
                return Random.value < config.BehindChance ? StrangeEvent.RightBehind : StrangeEvent.Blackout;
            return candidates[Random.Range(0, candidates.Count)];
        }

        void Enter(DarkPhase next, float time)
        {
            phase = next;
            phaseElapsed = 0f;
            phaseTime = time;
        }

        void TickDark(float deltaTime)
        {
            phaseElapsed += deltaTime;
            if (phase == DarkPhase.Closing)
                CloseIn();
            else if (phase == DarkPhase.Peek)
                Rise(deltaTime);

            if (phaseElapsed >= phaseTime)
                EnterNext();
        }

        // 두 번째 손이 걸릴 때와 눈이 다 드러났을 때 소리를 낸다. 첫 번째 손의 소리는 시작할 때 낸다.
        void Rise(float deltaTime)
        {
            float before = (phaseElapsed - deltaTime) / config.BehindRiseTime;
            float rise = phaseElapsed / config.BehindRiseTime;
            peek.Show(Mathf.Clamp01(rise));

            if (before < GhostPeek.SecondHandAt && rise >= GhostPeek.SecondHandAt)
                sound.Scare(config.ScratchSound);
            if (before < 1f && rise >= 1f)
                sound.Scare(config.ImpactSound);
        }

        void EnterNext()
        {
            switch (phase)
            {
                case DarkPhase.Closing:
                    ForceAll(0f);
                    Enter(DarkPhase.Dark, Random.Range(config.BlackoutMinTime, config.BlackoutMaxTime));
                    break;
                case DarkPhase.Dark when comesBehind:
                    // 통 뒤로 온 것이므로 길 위에서는 숨긴다.
                    ghost.IsHidden = true;
                    lamps.Force(lamps.Count, PeekBrightness);
                    peek.Show(0f);
                    sound.Scare(config.ScratchSound);
                    Enter(DarkPhase.Peek, config.BehindRiseTime + config.BehindTime);
                    break;
                case DarkPhase.Peek:
                    HidePeek();
                    ForceAll(0f);
                    Enter(DarkPhase.Leave, LeaveDarkTime);
                    break;
                default:
                    EndDark();
                    break;
            }
        }

        void BeginDark()
        {
            EndDark();
            firstLit = 1;
            while (firstLit <= lamps.Count && !lamps.IsLit(firstLit))
                firstLit++;

            lamps.FlickerAll(WarnTime);
            Enter(DarkPhase.Closing, WarnTime + (lamps.Count - firstLit) * config.BlackoutStepTime);
        }

        // 켜져 있던 가로등이 먼 것부터 꺼지고, 그때마다 귀신이 다음 불빛 아래까지 와 있다.
        void CloseIn()
        {
            if (phaseElapsed < WarnTime)
                return;

            int off = Mathf.Min(firstLit + (int)((phaseElapsed - WarnTime) / config.BlackoutStepTime), lamps.Count);
            for (int number = 1; number <= off; number++)
                lamps.Force(number, 0f);
            if (off < lamps.Count)
                ghost.AppearAt(lamps.DepthOf(off + 1));
        }

        void ForceAll(float brightness)
        {
            for (int number = 1; number <= lamps.Count; number++)
                lamps.Force(number, brightness);
        }

        bool CanShow(StrangeEvent strange)
        {
            switch (strange)
            {
                case StrangeEvent.MirrorFace: return config.MirrorFace != null && FindMirror() != null;
                case StrangeEvent.HandPrint: return ghost.Distance > HandDistance;
                case StrangeEvent.RightBehind: return ghost.Distance > BehindDistance;
                default: return ghost.Distance > BlackoutDistance;
            }
        }

        /// <summary>기다리지 않고 바로 보여 준다. 거울이 없으면 얼굴은 나오지 않는다.</summary>
        public void Show(StrangeEvent strange)
        {
            switch (strange)
            {
                case StrangeEvent.MirrorFace:
                    var mirror = FindMirror();
                    if (mirror == null || config.MirrorFace == null)
                        return;
                    face = mirror.ShowFace(config.MirrorFace, MirrorTime);
                    activeLeft = MirrorTime;
                    break;
                case StrangeEvent.HandPrint:
                    marks.Surprise(HandTime);
                    activeLeft = HandTime;
                    break;
                default:
                    comesBehind = strange == StrangeEvent.RightBehind;
                    BeginDark();
                    break;
            }
        }

        Cell FindMirror()
        {
            foreach (var cell in game.Cells)
            {
                if (cell.Level == config.MirrorLevel && !cell.IsRemoving)
                    return cell;
            }
            return null;
        }
    }
}
