using System;
using UnityEngine;

namespace MergeDrop
{
    /// <summary>프리팹으로 공을 만든다.</summary>
    public class CellSpawner : MonoBehaviour
    {
        GameConfig config;
        Cell prefab;

        public event Action<Cell> Spawned;

        public PhysicsMaterial2D CellMaterial { get; private set; }

        public void Init(GameConfig gameConfig, Cell cellPrefab)
        {
            config = gameConfig;
            prefab = cellPrefab;
            CellMaterial = new PhysicsMaterial2D("Cell");
            ApplyConfig();
        }

        public void ApplyConfig()
        {
            CellMaterial.friction = config.Friction;
            CellMaterial.bounciness = config.Bounciness;
        }

        public Cell Spawn(int level, Vector2 position)
        {
            var cell = Instantiate(prefab, position, Quaternion.identity, transform);
            cell.name = $"Cell_{level}";
            cell.Init(config, this, level);
            Spawned?.Invoke(cell);
            return cell;
        }

        void OnDestroy() => Destroy(CellMaterial);
    }
}
