using UnityEngine;

namespace RelicStack
{
    /// Moves the runner along +Z and handles lanes, jump and slide. The character's Animator and particle effects
    /// live on the same object (see Assets/Editor/MixamoRunnerBuilder.cs). Collisions are checked by TrackGenerator.
    public sealed class RunnerController : MonoBehaviour
    {
        public const float LaneWidth = 2f;
        public const float StandHeight = 2f;
        public const float SlideHeight = 1f;
        public const float JumpHeight = 1.6f;
        public const float SlideDuration = 0.8f;
        /// While sliding, Aj's body is squashed to this share of his height, pivoting on his feet.
        public const float SlideBodyHeight = 0.6f;
        private const float SlideBlendTime = 0.12f;

        private const float Gravity = 30f;
        private const float LaneLerpSpeed = 12f;

        private static readonly int AirborneHash = Animator.StringToHash("Airborne");
        private static readonly int SlidingHash = Animator.StringToHash("Sliding");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int WaveHash = Animator.StringToHash("Wave");

        private Animator _animator;
        private ParticleSystem _dust;
        private ParticleSystem _jumpDust;
        private ParticleSystem _sparkle;
        private ParticleSystem _hitBurst;
        private int _lane = 1;
        private float _verticalSpeed;
        private float _slideTimer;
        private Transform _body;
        private Vector3 _bodyScale;
        private float _bodyDrop;

        public int Lane => _lane;
        public float Y { get; private set; }
        public float Z => transform.position.z;
        public float Height => Sliding ? SlideHeight : StandHeight;
        public bool Airborne => Y > 0.001f;
        public bool Sliding => _slideTimer > 0f;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _dust = FindEffect("Effects/Dust");
            _jumpDust = FindEffect("Effects/JumpDust");
            _sparkle = FindEffect("Effects/Sparkle");
            _hitBurst = FindEffect("Effects/HitBurst");
            _body = transform.Find("Aj");
            if (_body != null) _bodyScale = _body.localScale;
        }

        public void ResetRunner()
        {
            _lane = 1;
            _verticalSpeed = 0f;
            _slideTimer = 0f;
            Y = 0f;
            transform.position = Vector3.zero;
            if (_animator != null && _animator.isActiveAndEnabled) _animator.Play("Run", 0, 0f);
            _bodyDrop = 0f;
            ApplyBodyDrop();
        }

        public void Advance(float meters)
        {
            transform.position += Vector3.forward * meters;
        }

        public void MoveLane(int direction)
        {
            _lane = Mathf.Clamp(_lane + direction, 0, 2);
        }

        /// heightMultiplier comes from RunSession.JumpMultiplier (weight makes jumps shorter).
        public bool TryJump(float heightMultiplier)
        {
            if (Airborne || Sliding) return false;
            _verticalSpeed = Mathf.Sqrt(2f * Gravity * JumpHeight * heightMultiplier);
            SetTrigger(JumpHash);
            Burst(_jumpDust, 10);
            return true;
        }

        public bool TrySlide()
        {
            if (Airborne || Sliding) return false;
            _slideTimer = SlideDuration;
            return true;
        }

        /// Called when the runner touches a hazard.
        public void PlayHit()
        {
            SetTrigger(HitHash);
            Burst(_hitBurst, 24);
        }

        /// Plays the hand-wave motion once, then returns to running.
        public void PlayWave()
        {
            SetTrigger(WaveHash);
        }

        /// Called when the runner picks up a relic.
        public void PlaySparkle()
        {
            Burst(_sparkle, 12);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_slideTimer > 0f) _slideTimer -= dt;

            _verticalSpeed -= Gravity * dt;
            Y += _verticalSpeed * dt;
            if (Y <= 0f)
            {
                Y = 0f;
                _verticalSpeed = 0f;
            }

            float targetX = (_lane - 1) * LaneWidth;
            float x = Mathf.Lerp(transform.position.x, targetX, 1f - Mathf.Exp(-LaneLerpSpeed * dt));
            transform.position = new Vector3(x, Y, transform.position.z);

            UpdateAnimation();
            UpdateBodyDrop(dt);
        }

        /// Squashes Aj toward his feet while sliding, so the drop is visible and his top passes under the arch.
        private void UpdateBodyDrop(float dt)
        {
            float target = Sliding ? 1f : 0f;
            _bodyDrop = Mathf.MoveTowards(_bodyDrop, target, dt / SlideBlendTime);
            ApplyBodyDrop();
        }

        private void ApplyBodyDrop()
        {
            if (_body == null) return;
            float height = Mathf.Lerp(1f, SlideBodyHeight, _bodyDrop);
            _body.localScale = Vector3.Scale(_bodyScale, new Vector3(1f, height, 1f));
        }

        private void UpdateAnimation()
        {
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetBool(AirborneHash, Airborne);
                _animator.SetBool(SlidingHash, Sliding);
            }
            SetPlaying(_dust, !Airborne && !Sliding);
        }

        private void SetTrigger(int hash)
        {
            if (_animator != null && _animator.isActiveAndEnabled) _animator.SetTrigger(hash);
        }

        private ParticleSystem FindEffect(string path)
        {
            Transform t = transform.Find(path);
            return t != null ? t.GetComponent<ParticleSystem>() : null;
        }

        private static void Burst(ParticleSystem ps, int count)
        {
            if (ps != null) ps.Emit(count);
        }

        private static void SetPlaying(ParticleSystem ps, bool playing)
        {
            if (ps == null) return;
            if (playing && !ps.isPlaying) ps.Play();
            else if (!playing && ps.isPlaying) ps.Stop();
        }
    }
}
