using System.Collections.Generic;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>
    /// 게임 흐름 관리. 시작할 때 스테이지, 촛불, 라이터, 귀신, 스포너, 드로퍼, 입력, HUD를 만들어 연결하고
    /// 게임 상태, 점수, 게임오버 판정을 맡는다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Cell cellPrefab;

        // 남은 거리가 이만큼 줄면 중간, 코앞으로 본다.
        const float MiddleDistance = 0.5f;
        const float CloseDistance = 0.2f;

        // 촛불이 약할 때 귀신이 다가오는 빠르기. 꺼졌을 때가 1이다.
        const float WeakLightPace = 0.5f;

        // 시작할 때의 혼잣말이 또렷하게 떠 있는 시간과, 그 뒤 흐려지는 시간(초).
        const float IntroMutterHold = 2.5f;
        const float IntroMutterFade = 1f;

        // 첫 촛불 안내를 불꽃 위로 띄우는 높이. 길이 보이는 화면 높이에 대한 비율.
        const float CandleHintRise = 0.09f;

        readonly List<Cell> cells = new List<Cell>();

        StageManager stage;
        HeadTurn turn;
        Candle candle;
        Lighter lighter;
        Ghost ghost;
        Hauntings hauntings;
        JumpScare jumpScare;
        FinalRite rite;
        Cell pearl;
        CameraShake shake;
        DangerOverlay danger;
        CellSpawner spawner;
        Dropper dropper;
        PauseMenu pauseMenu;
        GameSound sound;
        float overTimer;
        float endedAt;
        float blackoutDistance;
        int configVersion;
        // 처음 꺼진 촛불을 다시 붙인 뒤, 밀려나는 귀신을 보게 붙잡아 두는 남은 시간.
        float firstPushLeft;
        // 플레이어가 직접 밀어낸 거리의 합. 처음 붙잡아 둔 동안은 세지 않는다.
        float playerPushed;
        float mutterStartedAt = -1f;
        float introStartedAt;

        public int Score { get; private set; }
        public GameState State { get; private set; } = GameState.Intro;

        /// <summary>뒤를 보려고 Space를 누르고 있는지. PlayerController가 넣는다.</summary>
        public bool IsLookingBack { get; set; }

        /// <summary>트렁크를 보며 퍼즐을 하는 중인지. 돌아보거나 얼굴이 나오는 동안은 아니다.</summary>
        public bool IsAtTrunk => State == GameState.Playing && turn.IsFront && !hauntings.IsInTrunk;

        /// <summary>뒤를 보며 라이터를 쓸 수 있는 동안인지.</summary>
        public bool IsAtRoad => State <= GameState.Playing && turn.IsBack;

        /// <summary>시작하기 전에 트렁크를 보고 있어, 돌아보는 키를 알려 줘야 하는지.</summary>
        public bool NeedsLookBackHint => State == GameState.Intro && turn.IsFront;

        /// <summary>
        /// 시작할 때의 혼잣말 "뒤에 초를 켜 둬야 해…"를 얼마나 또렷하게 보일지. 0이면 안 보인다.
        /// 트렁크에서 시작한 직후에만 떴다가 흐려지고, 그 전에 돌아보면 사라진다.
        /// </summary>
        public float IntroMutterAlpha
        {
            get
            {
                if (!NeedsLookBackHint)
                    return 0f;
                float left = IntroMutterHold + IntroMutterFade - (Time.time - introStartedAt);
                return Mathf.Clamp01(left / IntroMutterFade);
            }
        }

        /// <summary>첫 촛불을 붙이기 전에 뒤를 보고 있어, 초에 불 붙이는 법을 알려 줘야 하는지.</summary>
        public bool NeedsCandleHint => State == GameState.Intro && turn.IsBack && !candle.IsLit;

        /// <summary>첫 촛불 안내를 띄울 자리. 불꽃 바로 위의 월드 좌표다.</summary>
        public Vector2 CandleHintPoint => candle.WickPoint + Vector2.up * (stage.ViewHeight * CandleHintRise);

        /// <summary>
        /// 무당의 혼잣말 "눈 떼면 안 돼…"를 얼마나 또렷하게 보일지. 0이면 안 보인다.
        /// 밀어내기를 거의 안 쓰는데 귀신이 가까이 오면 한 판에 한 번 나온다.
        /// </summary>
        public float MutterAlpha
        {
            get
            {
                if (mutterStartedAt < 0f || State > GameState.Playing)
                    return 0f;
                float left = config.MutterShowTime - (Time.time - mutterStartedAt);
                return Mathf.Clamp01(left);
            }
        }

        /// <summary>눈을 깜빡여 가리면 안 되는 동안인지.</summary>
        public bool IsBlinkHeld => !CanHaunt;

        /// <summary>무서운 일을 새로 시작해도 되는지.</summary>
        public bool CanHaunt => IsAtTrunk && overTimer <= 0f;

        /// <summary>ESC 메뉴로 게임이 멈춘 동안인지.</summary>
        public bool IsPaused => pauseMenu != null && pauseMenu.IsOpen;

        /// <summary>
        /// ESC로 멈춰도 되는지. 게임 중이고, 점프스케어·트렁크나 길에서 벌어지는 일·처음 밀어내기·고개를 돌리는 중이 아닐 때.
        /// </summary>
        public bool CanPause => State <= GameState.Playing
            && !jumpScare.IsPlaying
            && !hauntings.IsInTrunk && !hauntings.HoldsBack && !hauntings.IsHolding
            && firstPushLeft <= 0f
            && !turn.IsTurning;

        public IReadOnlyList<Cell> Cells => cells;

        /// <summary>게임이 끝난 직후의 연속 클릭으로 결과를 못 보고 넘어가지 않게 잠깐 기다린다.</summary>
        public bool CanRestart => IsResultVisible && Time.unscaledTime - endedAt >= config.RestartDelay;

        /// <summary>결과 문구를 보여 줄 때인지. 게임오버 장면이 나오는 동안은 아니다.</summary>
        public bool IsResultVisible => State >= GameState.Cleared && !jumpScare.IsPlaying;

        /// <summary>여의주로 퇴마 주문을 채우는 마지막 장면 중인지.</summary>
        public bool IsInRite => State == GameState.Rite;

        void Start()
        {
            var cam = Camera.main;

            sound = CreateChild<GameSound>("GameSound");
            sound.Init(config);

            stage = CreateChild<StageManager>("Stage");
            stage.Init(config, cam);
            stage.Lamps.WentOut += OnLampWentOut;
            blackoutDistance = Ghost.DistanceAt(stage.Lamps.NearestDepth);

            shake = CreateChild<CameraShake>("CameraShake");
            shake.Init(config, cam);

            turn = CreateChild<HeadTurn>("HeadTurn");
            turn.Init(cam, stage.RoadX, config.HeadTurnShader, shake);
            turn.Use(config.HeadTurnStyle);
            turn.TurnStarted += _ => sound.HeadTurn();

            candle = CreateChild<Candle>("Candle");
            candle.Init(config, stage.CandleFoot, stage.ViewHeight);
            candle.Lit += stage.Lamps.Release;
            candle.Lit += sound.CandleLit;
            candle.WentOut += PutOutLamps;
            candle.WentOut += sound.CandleOut;
            candle.Lit += OnCandleLit;

            CreateChild<CandleLight>("CandleLight").Init(config, candle, stage.Trunk, stage.BoxCenter);

            lighter = CreateChild<Lighter>("Lighter");
            lighter.Init(config, candle, stage.ViewHeight);
            candle.Fizzled += lighter.Recoil;
            candle.Fizzled += sound.CandleFizzle;

            ghost = CreateChild<Ghost>("Ghost");
            ghost.Init(config, stage, candle, lighter);
            ghost.Stepped += sound.Footstep;
            ghost.SteppedBack += sound.FootstepBack;

            danger = CreateChild<DangerOverlay>("DangerOverlay");
            danger.Init(config, cam, turn);

            jumpScare = CreateChild<JumpScare>("JumpScare");
            jumpScare.Init(config, cam, sound, shake);

            rite = CreateChild<FinalRite>("FinalRite");
            rite.Init(config, cam, sound, shake, turn, danger);
            rite.Succeeded += () => EndGame(GameState.Cleared);
            rite.Failed += () => EndGame(GameState.GameOver);

            hauntings = CreateChild<Hauntings>("Hauntings");
            hauntings.Init(config, turn, ghost, candle, stage, sound, shake);

            spawner = CreateChild<CellSpawner>("Cells");
            spawner.Init(config, cellPrefab);
            spawner.Spawned += OnCellSpawned;

            dropper = CreateChild<Dropper>("Dropper");
            dropper.Init(config, stage, spawner);
            dropper.IsActive = false;
            dropper.Dropped += sound.Drop;

            CreateChild<PlayerController>("Player").Init(this, dropper, lighter, cam, shake);
            gameObject.AddComponent<GameHud>().Init(config, this, dropper);
            pauseMenu = CreateChild<PauseMenu>("PauseMenu");
            pauseMenu.Init(config, this);

            // 촛불이 꺼진 깜깜한 트렁크에서 시작한다.
            PutOutLamps();
            introStartedAt = Time.time;

            configVersion = config.Version;
        }

        void Update()
        {
            if (configVersion != config.Version)
                ApplyConfig();

            sound.IsQuiet = State >= GameState.Cleared;
            if (lighter.IsShown != IsAtRoad)
                lighter.Show(IsAtRoad);
            sound.SetBackness(turn.Progress);
            sound.SetLighter(lighter.IsBurning && State <= GameState.Playing);
            sound.SetCandle(candle.IsLit && State == GameState.Playing, candle.Strength);
            // 길이 보이는 동안은 귀신이 그 자리에 멈춰 있고, 다시 돌아볼 때마다 더 가까이 서 있다.
            ghost.IsWatched = !turn.IsFront;

            if (State == GameState.Intro)
                LightFirstCandle();
            else if (State == GameState.Playing)
                Play();
            else if (State == GameState.Rite)
                Rite();
        }

        // 돌아봐서 초에 불을 붙이고 트렁크로 돌아오면 퍼즐이 시작된다. 안 붙이고 돌아오면 그대로 기다린다.
        void LightFirstCandle()
        {
            turn.WantsBack = IsLookingBack;
            candle.Tick(Time.deltaTime, lighter.IsTouchingCandle);
            if (!candle.IsLit || !turn.IsFront)
                return;

            SetState(GameState.Playing);
            hauntings.Begin();
        }

        void Play()
        {
            // 트렁크 안에서 일이 벌어지면, 이미 돌아선 뒤에는 다시 뒤를 볼 수 없다.
            // 길에서 얼굴이 나오는 동안과, 처음 귀신을 밀어내는 동안은 Space를 떼도 뒤를 본 채로 둔다.
            if (firstPushLeft > 0f)
                firstPushLeft -= Time.deltaTime;
            bool holdsBack = hauntings.HoldsBack || firstPushLeft > 0f;
            turn.WantsBack = (IsLookingBack || holdsBack) && (!hauntings.IsInTrunk || turn.IsBack);
            dropper.IsActive = IsAtTrunk;

            candle.Tick(Time.deltaTime, lighter.IsTouchingCandle);
            if (IsAtTrunk)
                CountOverLine();
            else
                sound.IsOverLine = false;
            if (!hauntings.IsHolding && !hauntings.IsInTrunk)
                MoveGhost();
            ShowGhostDistance(ghost.Distance);
            CheckMutter();

            if (overTimer >= config.OverLimit || ghost.HasArrived)
                EndGame(GameState.GameOver);
        }

        // 마지막 장면 동안은 촛불, 귀신, 경계선, 이상 현상이 모두 멈춘다. 뒤를 보고 있었으면 트렁크로 돌아온 뒤에 시작한다.
        void Rite()
        {
            turn.WantsBack = false;
            if (!rite.HasBegun && turn.IsFront)
                rite.Begin(pearl);
        }

        /// <summary>여의주 cell이 완성되어 마지막 장면을 시작한다.</summary>
        public void BeginRite(Cell cell)
        {
            if (State != GameState.Playing || rite.HasBegun)
                return;

            pearl = cell;
            hauntings.Stop();
            SetState(GameState.Rite);
            sound.IsOverLine = false;
            stage.ShowDanger(false, 0f);
        }

        /// <summary>여의주를 바로 하나 떨어뜨리고 마지막 장면을 시작한다. 이벤트 시험 메뉴에서 부른다.</summary>
        public void StartRiteNow()
        {
            if (State == GameState.Playing)
                BeginRite(spawner.Spawn(config.MaxLevel, new Vector2(0f, stage.DropY)));
        }

        /// <summary>마지막 장면에서 point를 클릭했다. PlayerController가 넣는다.</summary>
        public void StrikeRite(Vector2 point) => rite.Strike(point);

        // 트렁크가 안 보이는 동안 손해를 보지 않게, 시간은 트렁크를 볼 때만 흐른다.
        void CountOverLine()
        {
            bool anyOver = IsAnyCellOverLine();
            sound.IsOverLine = anyOver;
            overTimer = anyOver ? overTimer + Time.deltaTime : 0f;
            stage.ShowDanger(anyOver, Mathf.Clamp01(overTimer / config.OverLimit));
        }

        // 촛불이 꺼지면 다가오고, 약하면 천천히 다가온다. 밝으면 그 자리에 서 있다가, 쳐다보고 있으면 밀려난다.
        // 첫 촛불 동안은 움직이지 않는다.
        void MoveGhost()
        {
            if (!candle.IsLit)
                ghost.Approach(Time.deltaTime);
            else if (candle.LitCount <= 1)
                return;
            else if (candle.Strength < config.GhostWeakLight)
                ghost.Approach(Time.deltaTime * WeakLightPace);
            else if (turn.IsBack)
                PushGhost();
        }

        void PushGhost()
        {
            bool isFirst = firstPushLeft > 0f;
            float before = ghost.Distance;
            ghost.Push(Time.deltaTime / config.GhostPushTime * (isFirst ? config.GhostFirstPushBoost : 1f));
            if (!isFirst)
                playerPushed += ghost.Distance - before;
        }

        // 퍼즐 중 처음 꺼진 촛불을 다시 붙이면, 귀신을 중간 거리에 세워 두고 밀려나는 모습을 꼭 보게 한다.
        void OnCandleLit()
        {
            if (State != GameState.Playing || candle.LitCount != 2 || hauntings.IsHolding)
                return;

            if (ghost.Distance > config.GhostFirstPullDistance)
                ghost.SetDistance(config.GhostFirstPullDistance);
            ghost.ShowAtPlace();
            firstPushLeft = config.GhostFirstHoldTime;
        }

        // 밀어내기를 거의 안 쓰는데 귀신이 가까이 오면, 한 판에 한 번 혼잣말을 띄운다.
        void CheckMutter()
        {
            if (mutterStartedAt < 0f && playerPushed < config.MutterPushedLimit && ghost.Distance < config.MutterDistance)
                ShowMutter();
        }

        /// <summary>혼잣말을 지금 띄운다. 이벤트 시험 메뉴에서도 부른다.</summary>
        public void ShowMutter() => mutterStartedAt = Time.time;

        // 남은 거리에 맞춰 가로등, 소리, 떨림, 붉은 빛을 바꾼다. 조각과 조작은 건드리지 않는다.
        void ShowGhostDistance(float distance)
        {
            float closeness = Mathf.InverseLerp(CloseDistance, 0f, distance);
            // 불이 모두 꺼진 뒤에는 가까울수록 가로등이 자주 되살아난다.
            float reviveInterval = Mathf.Lerp(config.LampReviveLast, config.LampReviveFirst,
                Mathf.InverseLerp(0f, blackoutDistance, distance));
            stage.Lamps.FollowGhost(ghost.Depth, reviveInterval);
            sound.SetDistance(distance);
            shake.SetDistance(Mathf.InverseLerp(MiddleDistance, CloseDistance, distance), closeness);
            danger.SetCloseness(closeness);
        }

        // 촛불이 꺼지면 길의 불빛도 모두 나가, 다시 붙일 때까지 귀신이 보이지 않는다.
        void PutOutLamps()
        {
            for (int number = 1; number <= stage.Lamps.Count; number++)
                stage.Lamps.Force(number, 0f);
        }

        /// <summary>게임을 끝낸다. 이미 끝났으면 먼저 나온 결과를 유지한다.</summary>
        public void EndGame(GameState result)
        {
            if (State != GameState.Playing && State != GameState.Rite)
                return;

            endedAt = Time.unscaledTime;
            hauntings.Stop();
            sound.Stop();
            shake.Stop();
            danger.Stop();
            // 도는 중에 끝나도 결과가 화면에 꼭 맞게 나오도록 바로 멈춘다.
            turn.Snap();
            SetState(result);
            // 게임오버 소리는 얼굴이 달려드는 순간에 장면이 낸다.
            if (result == GameState.GameOver)
                jumpScare.Play(candle);
            else
                sound.Scare(config.ClearSound);
        }

        // 드롭과 합체는 플레이 중에만 된다.
        void SetState(GameState state)
        {
            State = state;
            bool playing = state == GameState.Playing;
            dropper.IsActive = playing && turn.IsFront;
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

        // 게임이 끝날 때의 소리에 끼어들지 않게 한다.
        void OnLampWentOut(int number)
        {
            if (State == GameState.Playing)
                sound.LampOut((float)number / stage.Lamps.Count);
        }

        // 합쳐서 n단계가 생기면 n × (n + 1) / 2점. 마지막 단계인 여의주가 생기면 마지막 장면이 시작된다.
        // 합쳐진 무구는 Merged보다 먼저 Spawned로 목록에 들어와 있다.
        void OnCellMerged(int newLevel)
        {
            Score += newLevel * (newLevel + 1) / 2;
            sound.Merge(newLevel);
            if (newLevel >= config.MaxLevel)
                BeginRite(cells.FindLast(cell => cell.Level == newLevel && !cell.IsRemoving));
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
