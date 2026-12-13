using System.Collections.Generic;
using UnityEngine;

namespace RelicStack
{
    /// Builds the temple walls, pillars, torches, jungle trees and rock piles beside the path, and the ground under
    /// the run. Scenery never affects collisions: TrackGenerator alone decides hits.
    public sealed class SceneryGenerator : MonoBehaviour
    {
        private const float GenerateAhead = 90f;
        private const float KeepBehind = 20f;
        private const float GroundAhead = 120f;
        private const uint Seed = 7u;
        private static readonly float[] Sides = { -1f, 1f };

        private struct Row
        {
            public float Z;
            public GameObject Root;
        }

        private readonly List<Row> _rows = new List<Row>();
        private SeededRandom _rng = new SeededRandom(Seed);
        private RunnerController _runner;
        private GameObject _ground;
        private float _nextRowZ;
        private int _rowIndex;
        private float _lastRunnerZ;

        private void Update()
        {
            if (_runner == null) _runner = FindAnyObjectByType<RunnerController>();
            if (_runner == null) return;

            float z = _runner.Z;
            if (z < _lastRunnerZ - 1f) ClearRows(); // a new run started, so the runner is back at the start
            _lastRunnerZ = z;

            if (_ground == null) _ground = EnvironmentFactory.Spawn("Ground", transform, Vector3.zero);
            _ground.transform.localPosition = new Vector3(0f, 0f, z + GroundAhead);

            while (_nextRowZ < z + GenerateAhead)
            {
                BuildRow(_nextRowZ, _rowIndex);
                _nextRowZ += EnvironmentRules.RowSpacing;
                _rowIndex++;
            }

            for (int i = _rows.Count - 1; i >= 0; i--)
            {
                if (_rows[i].Z >= z - KeepBehind) continue;
                if (_rows[i].Root != null) Destroy(_rows[i].Root);
                _rows.RemoveAt(i);
            }
        }

        private void ClearRows()
        {
            foreach (Row row in _rows)
            {
                if (row.Root != null) Destroy(row.Root);
            }
            _rows.Clear();
            _rng = new SeededRandom(Seed);
            _nextRowZ = 0f;
            _rowIndex = 0;
        }

        private void BuildRow(float z, int index)
        {
            Transform root = new GameObject("Scenery row " + index).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0f, 0f, z);
            _rows.Add(new Row { Z = z, Root = root.gameObject });

            // Grass on both sides of the path, in every row. Scenery only.
            EnvironmentFactory.Spawn(EnvironmentRules.VariantName("SideGrass", index), root, Vector3.zero);

            foreach (float side in Sides)
            {
                EnvironmentFactory.Spawn("SideWall", root, new Vector3(side * EnvironmentRules.WallX, 0f, 0f));

                if (index % 2 != 0) continue; // a pillar every second row

                var pillar = new Vector3(side * EnvironmentRules.PillarX, 0f, 0.6f);
                EnvironmentFactory.Spawn("Pillar", root, pillar);
                if (_rng.Range(2) == 0)
                {
                    EnvironmentFactory.Spawn("Torch", root,
                        new Vector3(pillar.x, EnvironmentRules.PillarHeight + 0.4f, pillar.z));
                }
            }

            if (_rng.Range(100) < 45)
            {
                float side = _rng.Range(2) == 0 ? -1f : 1f;
                var at = new Vector3(side * (8f + _rng.Range(600) / 100f), 0f, _rng.Range(600) / 100f);
                float scale = 0.9f + _rng.Range(60) / 100f;
                EnvironmentFactory.Spawn("JungleTree", root, at, _rng.Range(360), scale);
            }

            if (_rng.Range(100) < 30)
            {
                float side = _rng.Range(2) == 0 ? -1f : 1f;
                var at = new Vector3(side * (7f + _rng.Range(600) / 100f), 0f, _rng.Range(600) / 100f);
                float scale = 1f + _rng.Range(80) / 100f;
                EnvironmentFactory.Spawn("RockPile", root, at, _rng.Range(360), scale);
            }
        }
    }
}
