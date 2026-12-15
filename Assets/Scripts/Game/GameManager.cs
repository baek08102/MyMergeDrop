using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MergeDrop
{
    /// <summary>
    /// 게임 흐름 관리. 시작할 때 스테이지, 스포너, 드로퍼, HUD를 만들어 연결하고
    /// 점수, 게임오버 판정, 재시작을 맡는다.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameConfig config;
        [SerializeField] Cell cellPrefab;

        readonly List<Cell> cells = new List<Cell>();

        StageManager stage;
        CellSpawner spawner;
        Dropper dropper;
        InputAction clickAction;
        float overTimer;
        float gameOverAt;
        int configVersion;

        public int Score { get; private set; }
        public bool IsGameOver { get; private set; }
        public IReadOnlyList<Cell> Cells => cells;

        /// <summary>게임오버 직후의 연속 클릭으로 결과를 못 보고 넘어가지 않게 잠깐 기다린다.</summary>
        public bool CanRestart => IsGameOver && Time.time - gameOverAt >= config.RestartDelay;

        void Start()
        {
            var cam = Camera.main;

            stage = CreateChild<StageManager>("Stage");
            stage.Init(config, cam);

            spawner = CreateChild<CellSpawner>("Cells");
            spawner.Init(config, cellPrefab);
            spawner.Spawned += OnCellSpawned;

            dropper = CreateChild<Dropper>("Dropper");
            dropper.Init(config, stage, spawner, cam);

            gameObject.AddComponent<GameHud>().Init(config, this, dropper);

            clickAction = InputSystem.actions.FindAction("UI/Click", true);
            configVersion = config.Version;
        }

        void Update()
        {
            if (configVersion != config.Version)
                ApplyConfig();

            if (IsGameOver)
            {
                if (CanRestart && clickAction.WasPressedThisFrame())
                    Restart();
                return;
            }

            bool anyOver = IsAnyCellOverLine();
            overTimer = anyOver ? overTimer + Time.deltaTime : 0f;
            stage.ShowDanger(anyOver, Mathf.Clamp01(overTimer / config.OverLimit));

            if (overTimer >= config.OverLimit)
                EndGame();
        }

        public void Restart()
        {
            foreach (var cell in cells.ToArray())
                cell.Remove();

            Score = 0;
            overTimer = 0f;
            IsGameOver = false;
            dropper.IsActive = true;
            dropper.ResetQueue();
        }

        void EndGame()
        {
            IsGameOver = true;
            gameOverAt = Time.time;
            dropper.IsActive = false;
            foreach (var cell in cells)
                cell.CanMerge = false;
        }

        bool IsAnyCellOverLine()
        {
            foreach (var cell in cells)
            {
                if (Time.time - cell.SpawnTime < config.SpawnGrace)
                    continue;
                if (cell.transform.position.y + cell.Radius > config.LineY)
                    return true;
            }
            return false;
        }

        void OnCellSpawned(Cell cell)
        {
            cell.CanMerge = !IsGameOver;
            cell.Merged += OnCellMerged;
            cell.Removed += OnCellRemoved;
            cells.Add(cell);
        }

        // 합쳐서 n단계가 생기면 n × (n + 1) / 2점.
        void OnCellMerged(int newLevel) => Score += newLevel * (newLevel + 1) / 2;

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
