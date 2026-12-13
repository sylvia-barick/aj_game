using System;
using System.Collections.Generic;
using UnityEngine;

namespace RelicStack
{
    public enum GameState { Running, ReviveOffer, Over }

    /// Connects Unity to the core rules. Owns one run at a time.
    public sealed class RunManager : MonoBehaviour
    {
        private const float SwipeThreshold = InputRules.SwipeDistance;
        private const float StartGap = 12f;
        private const float CatchGap = 0.6f;
        private const float ReviveGap = 8f;
        private const float OfferingFallBack = 5f;
        private const float MagnetBaseRange = 8f;
        private const float GuardianHeight = 1.2f;

        private RunnerController _runner;
        private TrackGenerator _track;
        private Transform _guardian;
        private readonly List<TrackEvent> _events = new List<TrackEvent>();
        private float _guardianZ;
        private readonly GuardianPursuit _pursuit = new GuardianPursuit();
        private PowerUpType? _held;
        private Vector2 _pointerStart;
        private bool _pointerDown;
        private float _pointerStartTime;
        private bool _multiTouch;         // two or more fingers are down, so no swipe or tap comes from them
        private bool _abilityTapPending;
        private bool _itemTapPending;
        private readonly FlickDetector _stick = new FlickDetector();

        public PlayerProfile Profile { get; private set; }
        public RunSession Session { get; private set; }
        public GameState State { get; private set; }
        public RunResult LastResult { get; private set; }
        public List<AchievementDef> LastUnlocks { get; } = new List<AchievementDef>();
        public PowerUpType? HeldItem => _held;
        public float GuardianGap => _runner.Z - _guardianZ;

        private void Awake()
        {
            _runner = FindAnyObjectByType<RunnerController>();
            _track = FindAnyObjectByType<TrackGenerator>();
            _guardian = CreateGuardian();
        }

        private void Start()
        {
            Profile = ProfileStore.Load();
            StartRun();
        }

        private void Update()
        {
            if (Session == null) return;

            if (State == GameState.Over)
            {
                if (Input.GetKeyDown(KeyCode.R)) StartRun();
                return;
            }
            if (State == GameState.ReviveOffer) return;

            HandleInput();

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Session.Tick(dt);

            float baseSpeed = RunSession.BaseSpeedAt(Session.RunSeconds);
            float moved = baseSpeed * Session.SpeedMultiplier * dt;
            _runner.Advance(moved);
            Session.AddDistance(moved);

            // The guardian only chases after a graze. While it chases, a heavy stack lets it catch up.
            // A frozen guardian stands still.
            if (!Session.GuardianFrozen) _guardianZ += _pursuit.Step(moved, baseSpeed, dt);
            _guardian.position = new Vector3(0f, GuardianHeight, _guardianZ);

            _track.Tick(_runner.Z);
            float magnetRange = Session.MagnetActive ? MagnetBaseRange * Session.Runner.MagnetRadiusMultiplier : 0f;
            _events.Clear();
            _track.Process(_runner.Z, _runner.Lane, _runner.Y, _runner.Height,
                           _runner.Airborne || _runner.Sliding, magnetRange, _events);

            foreach (TrackEvent e in _events)
            {
                ApplyEvent(e);
                if (State != GameState.Running) break;
            }

            if (State == GameState.Running && GuardianGap < CatchGap) Caught();
        }

        public void StartRun()
        {
            uint seed = (uint)UnityEngine.Random.Range(1, int.MaxValue);
            RunnerDef runner = RunnerRoster.Get(Profile.SelectedRunnerId);
            Session = new RunSession(runner, seed, false, MissionSystem.PickOnePerDifficulty(seed));

            _runner.ResetRunner();
            _track.Reset(seed);
            _guardianZ = _runner.Z - StartGap;
            _pursuit.Reset(chasing: false);
            _guardian.position = new Vector3(0f, GuardianHeight, _guardianZ);
            _held = null;
            LastResult = null;
            LastUnlocks.Clear();
            State = GameState.Running;
        }

        /// Called by the ability button.
        public void UseAbility()
        {
            if (State == GameState.Running) Session.TryUseAbility();
        }

        /// Called by the item button. Offering only counts if you had relics to give.
        public void UseItem()
        {
            if (State != GameState.Running || _held == null) return;

            PowerUpType type = _held.Value;
            int given = Session.UsePowerUp(type);
            if (type == PowerUpType.Offering)
            {
                if (given == 0) return;
                _guardianZ -= OfferingFallBack;
            }
            _held = null;
        }

        /// Called by the revive button. Greybox: no ad yet, so this is instant.
        public void AcceptRevive()
        {
            if (State != GameState.ReviveOffer) return;
            Session.Revive();
            _guardianZ = _runner.Z - ReviveGap;
            _pursuit.Reset(chasing: true); // the guardian caught you, so it keeps chasing
            State = GameState.Running;
        }

        public void DeclineRevive()
        {
            if (State == GameState.ReviveOffer) FinishRun();
        }

        private void HandleInput()
        {
            Vector2 swipe = PollSwipe();
            if (swipe.magnitude > SwipeThreshold)
            {
                if (Mathf.Abs(swipe.x) > Mathf.Abs(swipe.y)) _runner.MoveLane(swipe.x > 0f ? 1 : -1);
                else if (swipe.y > 0f) Jump();
                else Slide();
            }

            if (_abilityTapPending)
            {
                _abilityTapPending = false;
                UseAbility();
            }
            if (_itemTapPending)
            {
                _itemTapPending = false;
                UseItem();
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) _runner.MoveLane(-1);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) _runner.MoveLane(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) Jump();
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Slide();
            if (Input.GetKeyDown(KeyCode.E)) UseAbility();
            if (Input.GetKeyDown(KeyCode.Q)) UseItem();

            HandleController();
        }

        /// Controller: the left stick or the D-pad changes lane, jumps and slides.
        /// A jumps, B uses the ability, X uses the item.
        private void HandleController()
        {
            UnityEngine.InputSystem.Gamepad pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null) return;

            switch (_stick.Step(pad.leftStick.ReadValue()))
            {
                case FlickDirection.Left: _runner.MoveLane(-1); break;
                case FlickDirection.Right: _runner.MoveLane(1); break;
                case FlickDirection.Up: Jump(); break;
                case FlickDirection.Down: Slide(); break;
            }

            if (pad.dpad.left.wasPressedThisFrame) _runner.MoveLane(-1);
            if (pad.dpad.right.wasPressedThisFrame) _runner.MoveLane(1);
            if (pad.dpad.up.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame) Jump();
            if (pad.dpad.down.wasPressedThisFrame) Slide();
            if (pad.buttonEast.wasPressedThisFrame) UseAbility();
            if (pad.buttonWest.wasPressedThisFrame) UseItem();
        }

        private void Jump()
        {
            _runner.TryJump(Session.JumpMultiplier);
        }

        private void Slide()
        {
            _runner.TrySlide();
        }

        private void ApplyEvent(TrackEvent e)
        {
            switch (e.Type)
            {
                case TrackEventType.Collected:
                    if (e.Kind == TrackKind.PowerUp)
                    {
                        if (_held == null) _held = e.Power;
                    }
                    else
                    {
                        Session.OnRelicCollected(e.Relic, e.Recovered);
                        _runner.PlaySparkle();
                    }
                    break;

                case TrackEventType.Graze:
                    // Touched the fire without a full hit: the guardian comes closer and starts chasing.
                    _guardianZ += _pursuit.OnGraze();
                    break;

                case TrackEventType.Cleared:
                    Session.OnObstacleCleared(e.CloseCall);
                    break;

                case TrackEventType.Hit:
                    if (Session.ShieldArmed)
                    {
                        Session.OnHit(); // the shield takes this hit and the run goes on
                        break;
                    }
                    // Any obstacle ends the run at once: no relics dropped, no revive offer.
                    _runner.PlayHit();
                    Session.OnFatalHit();
                    FinishRun();
                    break;
            }
        }

        private void Caught()
        {
            if (Session.CanRevive) State = GameState.ReviveOffer;
            else FinishRun();
        }

        private void FinishRun()
        {
            State = GameState.Over;
            LastResult = Session.EndRun();
            Profile.ApplyRun(LastResult);
            LastUnlocks.AddRange(AchievementSystem.CheckAll(Profile));

            var board = new LocalLeaderboard(Profile);
            board.Submit(Boards.AllTimeScore, LastResult.Score, LastResult.RunnerId, DateTime.UtcNow);
            board.Submit(Boards.AllTimeDistance, (int)LastResult.Distance, LastResult.RunnerId, DateTime.UtcNow);

            ProfileStore.Save(Profile);
        }

        /// Returns the swipe vector when a swipe ends this frame (mouse or touch), otherwise zero.
        /// Reads one finger or the mouse. A swipe steers. A short tap uses the ability.
        /// Two fingers at once use the item. Returns the swipe movement, or zero.
        private Vector2 PollSwipe()
        {
            Vector2 result = Vector2.zero;
            if (Input.touchCount == 0) _multiTouch = false;

            if (Input.touchCount >= 2)
            {
                if (!_multiTouch && Input.GetTouch(1).phase == TouchPhase.Began) _itemTapPending = true;
                _multiTouch = true;
                _pointerDown = false;
            }
            else if (Input.touchCount == 1)
            {
                if (_multiTouch) return result;
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began)
                {
                    _pointerStart = t.position;
                    _pointerStartTime = Time.unscaledTime;
                    _pointerDown = true;
                }
                else if ((t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) && _pointerDown)
                {
                    result = t.position - _pointerStart;
                    FinishPointer(result);
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                _pointerStart = Input.mousePosition;
                _pointerStartTime = Time.unscaledTime;
                _pointerDown = true;
            }
            else if (Input.GetMouseButtonUp(0) && _pointerDown)
            {
                result = (Vector2)Input.mousePosition - _pointerStart;
                FinishPointer(result);
            }

            return result;
        }

        private void FinishPointer(Vector2 movement)
        {
            _pointerDown = false;
            if (InputRules.IsTap(movement, Time.unscaledTime - _pointerStartTime)) _abilityTapPending = true;
        }

        private static Transform CreateGuardian()
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Guardian";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(1.4f, 1.2f, 1.4f);
            go.GetComponent<Renderer>().sharedMaterial = CollectibleFactory.MakeMaterial(new Color(0.35f, 0.1f, 0.1f), 0f, 0.2f);
            return go.transform;
        }
    }
}
