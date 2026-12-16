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

        /// <summary>모든 가로등이 잠깐 꺼졌다가 아무 일 없이 켜진다.</summary>
        Blackout,

        /// <summary>정전 뒤 불이 켜지면 귀신이 통 바로 뒤에서 들여다보고 있다.</summary>
        RightBehind,
    }

    /// <summary>
    /// 한 판에 한두 번, 무작위로 이상한 일을 일으킨다. 같은 판에 같은 일은 다시 나오지 않는다.
    /// 첫 번째는 늘 정전이고, 그중 절반은 불이 켜졌을 때 귀신이 통 바로 뒤에 와 있다. 보이는 것만 바꾼다.
    /// </summary>
    public class StrangeEvents : MonoBehaviour
    {
        const float MirrorTime = 1.4f;
        const float HandTime = 3f;

        // 들여다보던 귀신이 사라질 때 다시 꺼져 있는 시간.
        const float LeaveDarkTime = 0.2f;

        // 귀신이 이보다 가까우면, 거리에 따른 손자국이나 꺼진 가로등과 구별되지 않는다.
        const float HandDistance = 0.55f;
        const float BlackoutDistance = 0.35f;
        const float BehindDistance = 0.5f;

        static readonly StrangeEvent[] All = { StrangeEvent.MirrorFace, StrangeEvent.HandPrint, StrangeEvent.Blackout, StrangeEvent.RightBehind };

        readonly List<StrangeEvent> shown = new List<StrangeEvent>();
        readonly List<StrangeEvent> candidates = new List<StrangeEvent>();

        GameConfig config;
        GameManager game;
        Ghost ghost;
        StreetLamps lamps;
        GlassMarks marks;
        GhostPeek peek;
        MirrorFace face;
        float waitLeft;
        float activeLeft;
        float appearAt;
        bool isDark;
        bool comesBehind;

        public bool IsActive => activeLeft > 0f;

        public void Init(GameConfig gameConfig, GameManager owner, Ghost target, StreetLamps streetLamps, GlassMarks glassMarks, GhostPeek ghostPeek)
        {
            config = gameConfig;
            game = owner;
            ghost = target;
            lamps = streetLamps;
            marks = glassMarks;
            peek = ghostPeek;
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
            if (!isDark)
                return;

            isDark = false;
            activeLeft = 0f;
            lamps.Blackout(0f);
            HidePeek();
        }

        void HidePeek()
        {
            if (!peek.IsShown)
                return;
            peek.SetShown(false);
            ghost.IsHidden = false;
        }

        /// <param name="canBegin">지금 새로 시작해도 되는지. 때가 됐는데 안 되면 될 때까지 미룬다</param>
        public void Tick(float deltaTime, bool canBegin)
        {
            activeLeft -= deltaTime;
            if (isDark)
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

            var next = candidates[Random.Range(0, candidates.Count)];
            shown.Add(next);
            waitLeft = Random.Range(config.StrangeNextMin, config.StrangeNextMax);
            Show(next);
        }

        static bool IsDarkEvent(StrangeEvent strange) =>
            strange == StrangeEvent.Blackout || strange == StrangeEvent.RightBehind;

        // 불이 켜지는 순간 들여다보고 있다가, 다시 꺼졌다 켜지면 사라진다.
        void TickDark(float deltaTime)
        {
            if (comesBehind)
            {
                appearAt -= deltaTime;
                if (!peek.IsShown && appearAt <= 0f && appearAt > -config.BehindTime)
                {
                    peek.SetShown(true);
                    ghost.IsHidden = true;
                }
                else if (peek.IsShown && appearAt <= -config.BehindTime)
                {
                    HidePeek();
                    lamps.Blackout(LeaveDarkTime);
                }
            }

            if (activeLeft <= 0f)
                EndDark();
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
                    EndDark();
                    isDark = true;
                    comesBehind = strange == StrangeEvent.RightBehind;
                    appearAt = Random.Range(config.BlackoutMinTime, config.BlackoutMaxTime);
                    lamps.Blackout(appearAt);
                    activeLeft = appearAt + (comesBehind ? config.BehindTime + LeaveDarkTime : 0f);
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
