using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class BlacksmithNpcAnimator : MonoBehaviour
    {
        public enum AnimState
        {
            Work,
            WorkToIdle,
            Idle,
            IdleToWork
        }

        private static readonly int[] WorkDurationsMs = { 110, 110, 230, 50, 45, 40, 80, 70, 90, 120 };
        private static readonly int[] WorkToIdleDurationsMs = { 100, 110, 140, 110, 110, 120, 150 };
        private static readonly int[] IdleDurationsMs = { 160, 160, 160, 160, 160, 160, 160, 160 };
        private static readonly int[] IdleToWorkDurationsMs = { 120, 120, 120, 100, 110 };

        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Sprite[] _workFrames;
        [SerializeField] private Sprite[] _workToIdleFrames;
        [SerializeField] private Sprite[] _idleFrames;
        [SerializeField] private Sprite[] _idleToWorkFrames;

        private AnimState _state = AnimState.Work;
        private int _frameIndex;
        private float _frameTimerSeconds;
        private bool _playerInRange;

        public AnimState CurrentState => _state;
        public int CurrentFrameIndex => _frameIndex;
        public bool IsPlayerInRange => _playerInRange;

        public void Configure(
            SpriteRenderer spriteRenderer,
            Sprite[] workFrames,
            Sprite[] workToIdleFrames,
            Sprite[] idleFrames,
            Sprite[] idleToWorkFrames)
        {
            _spriteRenderer = spriteRenderer;
            _workFrames = workFrames;
            _workToIdleFrames = workToIdleFrames;
            _idleFrames = idleFrames;
            _idleToWorkFrames = idleToWorkFrames;

            if (_spriteRenderer != null && _workFrames != null && _workFrames.Length > 0)
            {
                _spriteRenderer.sprite = _workFrames[0];
            }
        }

        private void Awake()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            EnterState(AnimState.Work);
        }

        private void OnEnable()
        {
            _playerInRange = false;
            EnterState(AnimState.Work);
        }

        private void Update()
        {
            // Idle 상태에서 플레이어가 범위를 벗어나면 즉시 idle_to_work 전환 시작
            if (_state == AnimState.Idle && !_playerInRange)
            {
                EnterState(AnimState.IdleToWork);
                return;
            }

            Sprite[] frames = GetActiveFrames(_state);
            int[] durationsMs = GetActiveDurationsMs(_state);
            if (frames == null || frames.Length == 0 || _spriteRenderer == null)
            {
                return;
            }

            _frameTimerSeconds += Time.deltaTime;
            float currentFrameDurationSec = GetFrameDurationSeconds(durationsMs, _frameIndex);

            while (_frameTimerSeconds >= currentFrameDurationSec && currentFrameDurationSec > 0.0001f)
            {
                _frameTimerSeconds -= currentFrameDurationSec;

                int nextFrame = _frameIndex + 1;
                if (nextFrame < frames.Length)
                {
                    _frameIndex = nextFrame;
                    _spriteRenderer.sprite = frames[_frameIndex];
                    currentFrameDurationSec = GetFrameDurationSeconds(durationsMs, _frameIndex);
                }
                else
                {
                    OnCycleFinished();
                    frames = GetActiveFrames(_state);
                    durationsMs = GetActiveDurationsMs(_state);
                    if (frames == null || frames.Length == 0)
                    {
                        return;
                    }
                    currentFrameDurationSec = GetFrameDurationSeconds(durationsMs, _frameIndex);
                }
            }
        }

        private void OnCycleFinished()
        {
            switch (_state)
            {
                case AnimState.Work:
                    // work 사이클은 절대 중간에 끊지 않고, 마지막 프레임까지 끝난 시점에만 전환 판단
                    if (_playerInRange)
                    {
                        EnterState(AnimState.WorkToIdle, true);
                    }
                    else
                    {
                        _frameIndex = 0;
                        ApplyCurrentSprite();
                    }
                    break;

                case AnimState.WorkToIdle:
                    // 전환 도중 플레이어가 다시 나갔다면 전환을 끝까지 재생한 뒤 IdleToWork로 전환
                    if (_playerInRange)
                    {
                        EnterState(AnimState.Idle, true);
                    }
                    else
                    {
                        EnterState(AnimState.IdleToWork, true);
                    }
                    break;

                case AnimState.Idle:
                    if (!_playerInRange)
                    {
                        EnterState(AnimState.IdleToWork, true);
                    }
                    else
                    {
                        _frameIndex = 0;
                        ApplyCurrentSprite();
                    }
                    break;

                case AnimState.IdleToWork:
                    // 전환 도중 플레이어가 다시 들어왔다면 전환을 끝까지 재생한 뒤 WorkToIdle로 전환
                    if (_playerInRange)
                    {
                        EnterState(AnimState.WorkToIdle, true);
                    }
                    else
                    {
                        EnterState(AnimState.Work, true);
                    }
                    break;
            }
        }

        private void EnterState(AnimState newState, bool preserveRemainderTime = false)
        {
            _state = newState;
            _frameIndex = 0;
            if (!preserveRemainderTime)
            {
                _frameTimerSeconds = 0f;
            }
            ApplyCurrentSprite();
        }

        private void ApplyCurrentSprite()
        {
            Sprite[] frames = GetActiveFrames(_state);
            if (_spriteRenderer != null && frames != null && _frameIndex >= 0 && _frameIndex < frames.Length)
            {
                _spriteRenderer.sprite = frames[_frameIndex];
            }
        }

        private Sprite[] GetActiveFrames(AnimState state)
        {
            switch (state)
            {
                case AnimState.Work: return _workFrames;
                case AnimState.WorkToIdle: return _workToIdleFrames;
                case AnimState.Idle: return _idleFrames;
                case AnimState.IdleToWork: return _idleToWorkFrames;
                default: return _workFrames;
            }
        }

        private static int[] GetActiveDurationsMs(AnimState state)
        {
            switch (state)
            {
                case AnimState.Work: return WorkDurationsMs;
                case AnimState.WorkToIdle: return WorkToIdleDurationsMs;
                case AnimState.Idle: return IdleDurationsMs;
                case AnimState.IdleToWork: return IdleToWorkDurationsMs;
                default: return WorkDurationsMs;
            }
        }

        private static float GetFrameDurationSeconds(int[] durationsMs, int index)
        {
            if (durationsMs == null || durationsMs.Length == 0)
            {
                return 0.12f;
            }
            int clamped = Mathf.Clamp(index, 0, durationsMs.Length - 1);
            return durationsMs[clamped] * 0.001f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other != null && other.TryGetComponent<PlayerController>(out _))
            {
                _playerInRange = true;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!_playerInRange && other != null && other.TryGetComponent<PlayerController>(out _))
            {
                _playerInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null && other.TryGetComponent<PlayerController>(out _))
            {
                _playerInRange = false;
                if (_state == AnimState.Idle)
                {
                    EnterState(AnimState.IdleToWork);
                }
            }
        }
    }
}
