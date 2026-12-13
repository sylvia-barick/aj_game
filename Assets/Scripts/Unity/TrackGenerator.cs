using System.Collections.Generic;
using UnityEngine;

namespace RelicStack
{
    public enum TrackKind { Relic, PowerUp, LaneBlock, LowBar, HighBar, Floor }
    public enum TrackEventType { Collected, Hit, Cleared, Graze }

    public sealed class TrackItem
    {
        public TrackKind Kind;
        public int Lane;          // 0..2, or -1 for full width
        public float Z;
        public RelicType Relic;
        public PowerUpType Power;
        public GameObject Go;
        public bool Dropped;      // fell off the runner after a hit
        public bool Consumed;
        public bool Engaged;      // runner overlapped this obstacle
        public bool Grazed;      // runner touched the edge without a full hit
        public bool Tagged;       // runner was jumping or sliding during the overlap
    }

    public struct TrackEvent
    {
        public TrackEventType Type;
        public TrackKind Kind;
        public RelicType Relic;
        public PowerUpType Power;
        public bool Recovered;
        public bool CloseCall;
    }

    /// Builds the track ahead of the runner and checks collisions with distance tests (no physics).
    /// The sizes come from EnvironmentRules, so the 3D visuals match the hit rules.
    public sealed class TrackGenerator : MonoBehaviour
    {
        private const float RowSpacing = EnvironmentRules.RowSpacing;
        private const float GenerateAhead = 90f;
        private const float KeepBehind = 20f;
        private const float OverlapZ = 0.9f;        // runner half-depth plus item half-depth
        private const float FirstRowZ = 8f;

        private readonly List<TrackItem> _items = new List<TrackItem>();
        private SeededRandom _rng = new SeededRandom(1u);
        private float _nextRowZ;
        private bool _lastRowWasObstacle;

        public void Reset(uint seed)
        {
            foreach (TrackItem item in _items)
            {
                if (item.Go != null) Destroy(item.Go);
            }
            _items.Clear();
            _rng = new SeededRandom(seed);
            _nextRowZ = FirstRowZ;
            _lastRowWasObstacle = false;
        }

        /// Call every frame with the runner's Z position.
        public void Tick(float runnerZ)
        {
            while (_nextRowZ < runnerZ + GenerateAhead)
            {
                GenerateRow(_nextRowZ);
                _nextRowZ += RowSpacing;
            }

            for (int i = _items.Count - 1; i >= 0; i--)
            {
                TrackItem item = _items[i];
                bool behind = item.Z < runnerZ - KeepBehind;
                bool droppedAndPassed = item.Dropped && runnerZ > item.Z + 2f;
                if (!behind && !droppedAndPassed) continue;

                if (item.Go != null) Destroy(item.Go);
                _items.RemoveAt(i);
            }
        }

        /// Checks the runner against nearby items and appends what happened to events.
        /// magnetRange is 0 when the magnet is off; otherwise relics within that range are pulled from any lane.
        public void Process(float runnerZ, int lane, float y, float height, bool jumpingOrSliding,
                            float magnetRange, List<TrackEvent> events)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                TrackItem item = _items[i];
                if (item.Consumed || item.Kind == TrackKind.Floor) continue;

                if (item.Kind == TrackKind.Relic || item.Kind == TrackKind.PowerUp)
                {
                    float ahead = item.Z - runnerZ;
                    bool magnet = magnetRange > 0f;
                    bool inRange = magnet
                        ? ahead > -OverlapZ && ahead < magnetRange
                        : Mathf.Abs(ahead) < OverlapZ;
                    bool laneOk = magnet || item.Lane == lane;

                    if (inRange && laneOk)
                    {
                        item.Consumed = true;
                        if (item.Go != null)
                        {
                            Destroy(item.Go);
                            item.Go = null;
                        }
                        events.Add(new TrackEvent
                        {
                            Type = TrackEventType.Collected,
                            Kind = item.Kind,
                            Relic = item.Relic,
                            Power = item.Power,
                            Recovered = item.Dropped,
                        });
                    }
                    continue;
                }

                // Obstacles. dz is positive once the runner is past the item.
                float dz = runnerZ - item.Z;
                if (Mathf.Abs(dz) < OverlapZ)
                {
                    item.Engaged = true;
                    if (jumpingOrSliding) item.Tagged = true;

                    bool inLane = item.Lane < 0 || item.Lane == lane;
                    Contact contact = ObstacleContact.Classify(item.Kind, inLane, y, height);

                    if (contact == Contact.Hit)
                    {
                        item.Consumed = true;
                        events.Add(new TrackEvent { Type = TrackEventType.Hit, Kind = item.Kind });
                        continue;
                    }

                    if (contact == Contact.Graze && !item.Grazed)
                    {
                        item.Grazed = true;
                        events.Add(new TrackEvent { Type = TrackEventType.Graze, Kind = item.Kind });
                    }
                }

                if (item.Engaged && dz > OverlapZ)
                {
                    item.Consumed = true;
                    if (item.Grazed) continue; // a graze is not a clean escape
                    events.Add(new TrackEvent
                    {
                        Type = TrackEventType.Cleared,
                        Kind = item.Kind,
                        CloseCall = item.Tagged,
                    });
                }
            }
        }

        /// Drops relics just ahead of the runner in its lane, so recovering them means staying in that lane.
        public void DropRelics(float runnerZ, int lane, IReadOnlyList<RelicType> relics)
        {
            for (int i = 0; i < relics.Count; i++)
            {
                AddItem(new TrackItem
                {
                    Kind = TrackKind.Relic,
                    Lane = lane,
                    Z = runnerZ + 2f + i * 1.2f,
                    Relic = relics[i],
                    Dropped = true,
                });
            }
        }

        private void GenerateRow(float z)
        {
            RelicType relic = BiomeSystem.Get(BiomeSystem.GetBiome(z)).SignatureRelic;
            int roll = _rng.Range(100);
            bool allowObstacle = !_lastRowWasObstacle;
            bool obstacle = false;

            if (roll < 25)
            {
                int lane = _rng.Range(3);
                for (int i = 0; i < 3; i++)
                {
                    AddItem(new TrackItem { Kind = TrackKind.Relic, Lane = lane, Z = z + i * 1.5f, Relic = relic });
                }
            }
            else if (roll < 60 && allowObstacle)
            {
                obstacle = true;
                if (roll < 40)
                {
                    AddItem(new TrackItem { Kind = TrackKind.LaneBlock, Lane = _rng.Range(3), Z = z });
                }
                else if (roll < 50)
                {
                    AddItem(new TrackItem { Kind = TrackKind.LowBar, Lane = -1, Z = z });
                }
                else
                {
                    AddItem(new TrackItem { Kind = TrackKind.HighBar, Lane = -1, Z = z });
                }
            }

            _lastRowWasObstacle = obstacle;
            AddItem(new TrackItem { Kind = TrackKind.Floor, Lane = -1, Z = z });
        }

        private void AddItem(TrackItem item)
        {
            item.Go = BuildVisual(item);
            _items.Add(item);
        }

        /// Obstacles and the path come from the temple prefabs. Relics and power-ups stay simple shapes.
        private GameObject BuildVisual(TrackItem item)
        {
            float x = item.Lane < 0 ? 0f : (item.Lane - 1) * RunnerController.LaneWidth;

            switch (item.Kind)
            {
                case TrackKind.Relic:
                    return CollectibleFactory.Coin(Elements.Coin(item.Relic), transform, new Vector3(x, 1f, item.Z));
                case TrackKind.PowerUp:
                    return CollectibleFactory.ElementBlock(Elements.Cube(item.Power), transform, new Vector3(x, 1f, item.Z));
                case TrackKind.LaneBlock:
                    return EnvironmentFactory.Spawn("Rock", transform, new Vector3(x, 0f, item.Z));
                case TrackKind.LowBar:
                    return EnvironmentFactory.Spawn("FireBar", transform, new Vector3(0f, 0f, item.Z));
                case TrackKind.HighBar:
                    return EnvironmentFactory.Spawn("HangingBeam", transform, new Vector3(0f, 0f, item.Z));
                default:
                    return EnvironmentFactory.Spawn(EnvironmentRules.VariantName("PathSlab", Mathf.RoundToInt(item.Z / EnvironmentRules.RowSpacing)),
                        transform, new Vector3(0f, 0f, item.Z));
            }
        }
    }
}
