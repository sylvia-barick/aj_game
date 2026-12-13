using System;
using System.Collections.Generic;

namespace RelicStack
{
    public enum PowerUpType { Shield, Magnet, Offering, SuperShoes, Freeze, GoldRush }

    /// Result of touching a hazard.
    public readonly struct HitResult
    {
        public readonly List<RelicType> Dropped; // relics that fell on the path (may be empty)
        public readonly bool RunEnded;           // true = the run is over, show results
        public readonly bool OfferRevive;        // true = show the revive offer

        public HitResult(List<RelicType> dropped, bool runEnded, bool offerRevive)
        {
            Dropped = dropped;
            RunEnded = runEnded;
            OfferRevive = offerRevive;
        }
    }

    /// Final numbers for one run. Feeds profile stats, missions, achievements and leaderboards.
    public sealed class RunResult
    {
        public string RunnerId;
        public bool IsDaily;
        public int Score;
        public float Distance;
        public int RelicsCollected;
        public int RelicsRecovered;
        public int MaxStack;
        public int MaxCombo;
        public int CleanEscapes;
        public int CloseCalls;
        public int Hits;
        public Biome HighestBiome;
        public int CoinsEarned;
        public List<MissionResult> Objectives;
    }

    /// One run from start to finish. Unity calls these methods; the rules live here.
    public sealed class RunSession
    {
        private const float DashDuration = 2f;
        private const float DashSpeedBonus = 0.3f;
        private const float OfferingBurstDuration = 3f;
        private const float OfferingSpeedBonus = 0.25f;
        private const float MagnetDuration = 4f;
        private const int SurgeAmount = 5;

        private readonly List<MissionDef> _objectives;
        private int _relicPoints;
        private int _bonusPoints;
        private bool _shieldArmed;
        private bool _braceArmed;
        private bool _reviveUsed;
        private float _dashTimer;
        private float _magnetTimer;
        private float _offeringTimer;
        private float _superShoesTimer;
        private float _freezeTimer;
        private float _goldRushTimer;
        private float _cooldown;

        public RunSession(RunnerDef runner, uint trackSeed, bool isDaily, IReadOnlyList<MissionDef> objectives)
        {
            Runner = runner;
            TrackSeed = trackSeed;
            IsDaily = isDaily;
            _objectives = new List<MissionDef>(objectives);
        }

        public RunnerDef Runner { get; }
        public uint TrackSeed { get; }
        public bool IsDaily { get; }
        public IReadOnlyList<MissionDef> Objectives => _objectives;
        public ComboSystem Combo { get; } = new ComboSystem();
        public List<RelicType> Carried { get; } = new List<RelicType>();

        public int StackWeight { get; private set; }
        public float Distance { get; private set; }
        public float RunSeconds { get; private set; }
        public float DistanceSinceHit { get; private set; }
        public float BestDistanceNoHit { get; private set; }
        public Biome CurrentBiome { get; private set; }

        public int RelicsCollected { get; private set; }
        public int RelicsRecovered { get; private set; }
        public int CleanEscapes { get; private set; }
        public int CloseCalls { get; private set; }
        public int MaxStack { get; private set; }
        public int MaxCombo => Combo.BestCount;
        public int Hits { get; private set; }
        public int MagnetUses { get; private set; }
        public int ShieldUses { get; private set; }
        public int OfferingUses { get; private set; }

        public bool IsOver { get; private set; }
        public RunResult Result { get; private set; }

        public int Score => (int)Distance * GameConfig.DistancePointsPerMeter + _relicPoints + _bonusPoints;

        public float StackMultiplier =>
            Math.Min(GameConfig.StackMultiplierCap, 1f + Carried.Count * GameConfig.StackMultiplierPerRelic);

        public bool CanRevive => !_reviveUsed && !IsOver;

        public bool BraceArmed => _braceArmed;
        public bool ShieldArmed => _shieldArmed;
        public bool MagnetActive => _magnetTimer > 0f;
        public bool DashActive => _dashTimer > 0f;
        public bool OfferingBurstActive => _offeringTimer > 0f;
        public bool SuperShoesActive => _superShoesTimer > 0f;
        public bool GuardianFrozen => _freezeTimer > 0f;
        public bool GoldRushActive => _goldRushTimer > 0f;
        public float SuperShoesTime => _superShoesTimer;
        public float FreezeTime => _freezeTimer;
        public float GoldRushTime => _goldRushTimer;
        public float AbilityCooldown => _cooldown;

        /// Read by the runner controller every frame.
        public float SpeedMultiplier
        {
            get
            {
                float penalty = Math.Min(GameConfig.SpeedPenaltyCap,
                    StackWeight * GameConfig.SpeedPenaltyPerWeight * Runner.WeightPenaltyMultiplier);
                float speed = 1f + Runner.SpeedBonus - penalty;
                speed *= BiomeSystem.Get(CurrentBiome).SpeedMultiplier;
                if (DashActive) speed *= 1f + DashSpeedBonus;
                if (OfferingBurstActive) speed *= 1f + OfferingSpeedBonus;
                return Math.Max(0.5f, speed);
            }
        }

        /// Read by the runner controller when jumping.
        public float JumpMultiplier
        {
            get
            {
                float penalty = Math.Min(GameConfig.JumpPenaltyCap,
                    StackWeight * GameConfig.JumpPenaltyPerWeight * Runner.WeightPenaltyMultiplier);
                float multiplier = Math.Max(0.5f, 1f - penalty);
                if (SuperShoesActive) multiplier *= GameConfig.SuperShoesJumpFactor;
                return multiplier;
            }
        }

        /// Call every frame with the frame's delta time. Not called while paused.
        public void Tick(float dt)
        {
            if (IsOver) return;
            RunSeconds += dt;
            _dashTimer = Math.Max(0f, _dashTimer - dt);
            _magnetTimer = Math.Max(0f, _magnetTimer - dt);
            _offeringTimer = Math.Max(0f, _offeringTimer - dt);
            _cooldown = Math.Max(0f, _cooldown - dt);
            _superShoesTimer = Math.Max(0f, _superShoesTimer - dt);
            _freezeTimer = Math.Max(0f, _freezeTimer - dt);
            _goldRushTimer = Math.Max(0f, _goldRushTimer - dt);
        }

        /// Base run speed in meters per second, by seconds since the run started.
        /// It starts slow, holds through the warm-up, then climbs a little every second up to the cap.
        public static float BaseSpeedAt(float runSeconds)
        {
            if (runSeconds <= GameConfig.SpeedWarmupSeconds) return GameConfig.SpeedStart;
            float ramped = GameConfig.SpeedStart + (runSeconds - GameConfig.SpeedWarmupSeconds) * GameConfig.SpeedRampPerSecond;
            return Math.Min(GameConfig.SpeedMax, ramped);
        }

        /// Call with the meters moved this frame.
        public void AddDistance(float meters)
        {
            if (IsOver || meters <= 0f) return;
            Distance += meters;
            DistanceSinceHit += meters;
            BestDistanceNoHit = Math.Max(BestDistanceNoHit, DistanceSinceHit);
            CurrentBiome = BiomeSystem.GetBiome(Distance);
        }

        /// Call when a relic is picked up. recovered = it fell earlier in this run.
        public void OnRelicCollected(RelicType type, bool recovered)
        {
            if (IsOver) return;
            RelicDef def = BiomeSystem.GetRelic(type);
            int rush = GoldRushActive ? GameConfig.GoldRushMultiplier : 1;
            _relicPoints += (int)Math.Round(def.Points * StackMultiplier * rush);
            Carried.Add(type);
            StackWeight += def.Weight;
            RelicsCollected++;
            if (recovered) RelicsRecovered++;
            MaxStack = Math.Max(MaxStack, Carried.Count);
        }

        /// Call when the runner passes an obstacle without touching it.
        public void OnObstacleCleared(bool closeCall)
        {
            if (IsOver) return;
            _bonusPoints += Combo.OnCleanEscape(closeCall, Runner.CloseCallComboMultiplier);
            CleanEscapes++;
            if (closeCall) CloseCalls++;
        }

        /// Call when the runner touches a hazard.
        public HitResult OnHit()
        {
            if (IsOver) return new HitResult(new List<RelicType>(), true, false);

            if (_shieldArmed)
            {
                _shieldArmed = false;
                return new HitResult(new List<RelicType>(), false, false);
            }

            Hits++;
            DistanceSinceHit = 0f;
            Combo.Break();

            if (Carried.Count == 0)
            {
                if (CanRevive) return new HitResult(new List<RelicType>(), false, true);
                Finish();
                return new HitResult(new List<RelicType>(), true, false);
            }

            int dropCount = _braceArmed ? 1 : Math.Max(1, Carried.Count / 2);
            dropCount = Math.Min(dropCount, Carried.Count);
            _braceArmed = false;

            int start = Carried.Count - dropCount;
            List<RelicType> dropped = Carried.GetRange(start, dropCount);
            Carried.RemoveRange(start, dropCount);
            foreach (RelicType t in dropped) StackWeight -= BiomeSystem.GetRelic(t).Weight;
            return new HitResult(dropped, false, false);
        }

        /// An obstacle hit ends the run at once: no relics are dropped and no revive is offered.
        /// The shield is handled by OnHit before this is called.
        public void OnFatalHit()
        {
            if (IsOver) return;
            Hits++;
            DistanceSinceHit = 0f;
            Combo.Break();
            Finish();
        }

        /// Call when the player accepts the revive offer (after the rewarded ad). Once per run.
        public void Revive()
        {
            if (!CanRevive) return;
            _reviveUsed = true;
            RelicType signature = BiomeSystem.Get(CurrentBiome).SignatureRelic;
            RelicDef def = BiomeSystem.GetRelic(signature);
            for (int i = 0; i < GameConfig.ReviveRelics; i++)
            {
                Carried.Add(signature);
                StackWeight += def.Weight;
            }
            MaxStack = Math.Max(MaxStack, Carried.Count);
        }

        /// Uses the held item. Returns how many relics were given away (Offering only).
        public int UsePowerUp(PowerUpType type)
        {
            if (IsOver) return 0;
            switch (type)
            {
                case PowerUpType.Shield:
                    _shieldArmed = true;
                    ShieldUses++;
                    return 0;

                case PowerUpType.Magnet:
                    _magnetTimer = MagnetDuration;
                    MagnetUses++;
                    return 0;

                case PowerUpType.Offering:
                {
                    int given = Carried.Count;
                    if (given == 0) return 0;
                    _bonusPoints += given * GameConfig.OfferingPointsPerRelic;
                    Carried.Clear();
                    StackWeight = 0;
                    _offeringTimer = OfferingBurstDuration;
                    OfferingUses++;
                    return given;
                }

                case PowerUpType.SuperShoes:
                    _superShoesTimer = GameConfig.SuperShoesDuration;
                    return 0;

                case PowerUpType.Freeze:
                    _freezeTimer = GameConfig.GuardianFreezeSeconds;
                    return 0;

                case PowerUpType.GoldRush:
                    _goldRushTimer = GameConfig.GoldRushDuration;
                    return 0;

                default:
                    return 0;
            }
        }

        /// Uses the runner's ability if it is off cooldown.
        public bool TryUseAbility()
        {
            if (IsOver || _cooldown > 0f) return false;
            switch (Runner.Active)
            {
                case ActiveAbility.Brace: _braceArmed = true; break;
                case ActiveAbility.Dash: _dashTimer = DashDuration; break;
                case ActiveAbility.Surge: Combo.Surge(SurgeAmount); break;
                case ActiveAbility.Pull: _magnetTimer = MagnetDuration; break;
            }
            _cooldown = Runner.ActiveCooldown;
            return true;
        }

        /// Ends the run: the guardian caught you, or the player declined revive.
        public RunResult EndRun()
        {
            if (!IsOver) Finish();
            return Result;
        }

        private void Finish()
        {
            IsOver = true;
            List<MissionResult> results = MissionSystem.Evaluate(this, _objectives);

            int missionCoins = 0;
            if (!IsDaily) // daily objectives pay out through DailySystem.ClaimDaily
            {
                foreach (MissionResult r in results)
                {
                    if (r.Completed) missionCoins += r.Def.Reward;
                }
            }

            Result = new RunResult
            {
                RunnerId = Runner.Id,
                IsDaily = IsDaily,
                Score = Score,
                Distance = Distance,
                RelicsCollected = RelicsCollected,
                RelicsRecovered = RelicsRecovered,
                MaxStack = MaxStack,
                MaxCombo = MaxCombo,
                CleanEscapes = CleanEscapes,
                CloseCalls = CloseCalls,
                Hits = Hits,
                HighestBiome = CurrentBiome,
                CoinsEarned = RelicsCollected + (int)(Distance / 100f) + missionCoins,
                Objectives = results,
            };
        }
    }
}
