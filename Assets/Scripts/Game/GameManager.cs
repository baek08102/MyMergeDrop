using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 게임 흐름 관리. 시작할 때 스테이지, 귀신, 스포너, 드로퍼, 입력, HUD를 만들어 연결하고
    /// 점수, 게임 상태, 게임오버 판정, 재시작을 맡는다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Cell cellPrefab;

        // 남은 거리가 이만큼 줄면 중간, 코앞으로 본다.
        const float MiddleDistance = 0.5f;
        const float CloseDistance = 0.2f;

        readonly List<Cell> cells = new List<Cell>();

        StageManager stage;
        Ghost ghost;
        GhostListening listening;
        JumpScare jumpScare;
        GlassMarks glassMarks;
        Incense incense;
        CameraShake shake;
        DangerOverlay danger;
        ScreenFlash flash;
        CellSpawner spawner;
        Dropper dropper;
        EyeBlink blink;
        float overTimer;
        float endedAt;
        float pendingPush;
        float flashWait;
        float blackoutDistance;
        int configVersion;

        public int Score { get; private set; }
        public GameState State { get; private set; }
        /// <summary>귀신이 귀를 기울이는 중인지. 이때 떨어뜨리면 들킨다.</summary>
        public bool IsGhostListening => listening.IsListening;

        /// <summary>떨어뜨리는 소리를 들켰다고 알려 줄 때인지.</summary>
        public bool IsCaughtShown => listening.IsCaughtShown;

        public IReadOnlyList<Cell> Cells => cells;

        /// <summary>게임이 끝난 직후의 연속 클릭으로 결과를 못 보고 넘어가지 않게 잠깐 기다린다.</summary>
        public bool CanRestart => IsResultVisible && Time.unscaledTime - endedAt >= config.RestartDelay;

        /// <summary>결과 문구를 보여 줄 때인지. 게임오버 장면이 나오는 동안은 아니다.</summary>
        public bool IsResultVisible => State != GameState.Playing && !jumpScare.IsPlaying;

        void Start()
        {
            var cam = Camera.main;

            stage = CreateChild<StageManager>("Stage");
            stage.Init(config, cam);

            ghost = CreateChild<Ghost>("Ghost");
            ghost.Init(config, stage);

            glassMarks = CreateChild<GlassMarks>("GlassMarks");
            glassMarks.Init(config, cam);

            blackoutDistance = Ghost.DistanceAt(stage.Lamps.NearestDepth);
            incense = CreateChild<Incense>("Incense");
            incense.Init(config, blackoutDistance, stage.InnerHalfWidth, stage.FloorTopY);

            shake = CreateChild<CameraShake>("CameraShake");
            shake.Init(config, cam);

            listening = CreateChild<GhostListening>("GhostListening");
            listening.Init(config, ghost, shake);

            danger = CreateChild<DangerOverlay>("DangerOverlay");
            danger.Init(config, cam);

            flash = CreateChild<ScreenFlash>("ScreenFlash");
            flash.Init(config, cam);

            jumpScare = CreateChild<JumpScare>("JumpScare");
            jumpScare.Init(config, cam);

            spawner = CreateChild<CellSpawner>("Cells");
            spawner.Init(config, cellPrefab);
            spawner.Spawned += OnCellSpawned;

            dropper = CreateChild<Dropper>("Dropper");
            dropper.Init(config, stage, spawner);
            dropper.Dropped += listening.HearDrop;

            CreateChild<PlayerController>("Player").Init(this, dropper, cam, shake);

            blink = CreateChild<EyeBlink>("EyeBlink");
            blink.Init(config, this);

            gameObject.AddComponent<GameHud>().Init(config, this, dropper, blink);

            configVersion = config.Version;
        }

        void Update()
        {
            if (configVersion != config.Version)
                ApplyConfig();

            if (State != GameState.Playing)
                return;

            bool anyOver = IsAnyCellOverLine();
            overTimer = anyOver ? overTimer + Time.deltaTime : 0f;
            stage.ShowDanger(anyOver, Mathf.Clamp01(overTimer / config.OverLimit));

            MoveGhost();
            ShowGhostDistance(ghost.Distance);

            if (overTimer >= config.OverLimit || ghost.HasArrived)
                EndGame(GameState.GameOver);
        }

        // 귀를 기울이거나 달려드는 동안은 걷지 않는다.
        // 무구를 쓴 뒤 번쩍일 때까지는 귀신이 멈춰 있다가, 가장 밝은 순간에 물러난다.
        void MoveGhost()
        {
            if (listening.Tick(Time.deltaTime, CanGhostListen()))
                return;

            if (pendingPush <= 0f)
            {
                ghost.Approach(Time.deltaTime);
                return;
            }

            flashWait -= Time.deltaTime;
            if (flashWait > 0f)
                return;

            flash.Play();
            ghost.Retreat(pendingPush);
            pendingPush = 0f;
        }

        // 코앞에서 들켜 바로 끝나거나, 다른 일에 가려 글씨를 놓치는 일이 없게 한다.
        bool CanGhostListen() =>
            ghost.Distance > CloseDistance && pendingPush <= 0f && overTimer <= 0f && !blink.IsBlinking;

        // 남은 거리에 맞춰 향, 가로등, 손자국과 금, 떨림, 붉은 빛을 바꾼다. 조각과 조작은 건드리지 않는다.
        void ShowGhostDistance(float distance)
        {
            float closeness = Mathf.InverseLerp(CloseDistance, 0f, distance);
            // 불이 모두 꺼진 뒤에는 가까울수록 가로등이 자주 되살아난다.
            float reviveInterval = Mathf.Lerp(config.LampReviveLast, config.LampReviveFirst,
                Mathf.InverseLerp(0f, blackoutDistance, distance));
            stage.Lamps.FollowGhost(ghost.Depth, reviveInterval);
            incense.SetDistance(distance);
            glassMarks.SetDistance(distance);
            shake.SetDistance(Mathf.InverseLerp(MiddleDistance, CloseDistance, distance), closeness);
            danger.SetCloseness(closeness);
        }

        // 게임이 끝나거나 다시 시작할 때, 기다리던 번쩍임을 취소하고 거리에 따른 연출을 모두 멈춘다.
        void StopEffects()
        {
            pendingPush = 0f;
            flash.Stop();
            listening.Stop();
            glassMarks.SetDistance(1f);
            shake.Stop();
            danger.Stop();
        }

        /// <summary>point에 있는, 지금 쓸 수 있는 무구. 없으면 null.</summary>
        public Cell FindUsable(Vector2 point)
        {
            if (State != GameState.Playing)
                return null;

            foreach (var cell in cells)
            {
                if (config.GhostPush(cell.Level) > 0f && cell.Covers(point))
                    return cell;
            }
            return null;
        }

        /// <summary>무구를 태워 없애고, 잠시 뒤 화면이 번쩍이는 순간 귀신을 물러나게 한다. 점수는 주지 않는다.</summary>
        public void Use(Cell cell)
        {
            if (State != GameState.Playing || cell.IsRemoving)
                return;

            // 번쩍이기 전에 또 쓰면 물러나는 양만 더해, 한 번 번쩍일 때 함께 물러난다.
            if (pendingPush <= 0f)
                flashWait = config.FlashDelay;
            pendingPush += config.GhostPush(cell.Level);
            listening.Cancel();
            cell.Burn();
        }

        public void TryRestart()
        {
            if (CanRestart)
                Restart();
        }

        public void Restart()
        {
            foreach (var cell in cells.ToArray())
                cell.Remove();

            Score = 0;
            overTimer = 0f;
            jumpScare.Hide();
            StopEffects();
            ghost.ResetDistance();
            stage.Lamps.ResetAll();
            SetState(GameState.Playing);
            dropper.ResetQueue();
        }

        /// <summary>게임을 끝낸다. 이미 끝났으면 먼저 나온 결과를 유지한다.</summary>
        public void EndGame(GameState result)
        {
            if (State != GameState.Playing)
                return;

            endedAt = Time.unscaledTime;
            StopEffects();
            SetState(result);
            if (result == GameState.GameOver)
                jumpScare.Play();
        }

        // 드롭과 합체는 플레이 중에만 된다.
        void SetState(GameState state)
        {
            State = state;
            bool playing = state == GameState.Playing;
            dropper.IsActive = playing;
            foreach (var cell in cells)
                cell.CanMerge = playing;
        }

        bool IsAnyCellOverLine()
        {
            foreach (var cell in cells)
            {
                if (Time.time - cell.SpawnTime < config.SpawnGrace)
                    continue;
                if (cell.TopY > config.LineY)
                    return true;
            }
            return false;
        }

        void OnCellSpawned(Cell cell)
        {
            cell.CanMerge = State == GameState.Playing;
            cell.Merged += OnCellMerged;
            cell.Removed += OnCellRemoved;
            cells.Add(cell);
        }

        // 합쳐서 n단계가 생기면 n × (n + 1) / 2점. 마지막 단계가 생기면 클리어.
        void OnCellMerged(int newLevel)
        {
            Score += newLevel * (newLevel + 1) / 2;
            if (newLevel >= config.MaxLevel)
                EndGame(GameState.Cleared);
        }

        void OnCellRemoved(Cell cell) => cells.Remove(cell);

        /// <summary>플레이 중 설정 에셋이 바뀌면 이미 만들어진 것들에도 반영한다.</summary>
        void ApplyConfig()
        {
            configVersion = config.Version;
            stage.ApplyConfig();
            spawner.ApplyConfig();
            dropper.RefreshPreview();
            foreach (var cell in cells)
                cell.ApplyConfig();
        }

        T CreateChild<T>(string childName) where T : Component
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
