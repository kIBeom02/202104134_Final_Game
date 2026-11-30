using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class HerbalistNpcAnimator : MonoBehaviour
    {
        public enum AnimState
        {
            Idle,
            IdleToTalk,
            Talk,
            TalkToIdle
        }

        private static readonly int[] IdleDurationsMs =
        {
            140, 140, 140, 140, 140, 140, 140, 140,
            140, 140, 140, 140, 140, 140, 140, 140
        };
        private static readonly int[] IdleToTalkDurationsMs = { 100, 100, 110, 110 };
        private static readonly int[] TalkDurationsMs =
        {
            125, 125, 125, 125, 125, 125,
            125, 125, 125, 125, 125, 125
        };
        private static readonly int[] TalkToIdleDurationsMs = { 100, 100, 110, 110 };

        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Sprite[] _idleFrames;
        [SerializeField] private Sprite[] _idleToTalkFrames;
        [SerializeField] private Sprite[] _talkFrames;
        [SerializeField] private Sprite[] _talkToIdleFrames;

        private AnimState _state = AnimState.Idle;
        private int _frameIndex;
        private float _frameTimerSeconds;
        private bool _playerInRange;

        public AnimState CurrentState => _state;
        public int CurrentFrameIndex => _frameIndex;
        public bool IsPlayerInRange => _playerInRange;

        public void Configure(
            SpriteRenderer spriteRenderer,
            Sprite[] idleFrames,
            Sprite[] idleToTalkFrames,
            Sprite[] talkFrames,
            Sprite[] talkToIdleFrames)
        {
            _spriteRenderer = spriteRenderer;
            _idleFrames = idleFrames;
            _idleToTalkFrames = idleToTalkFrames;
            _talkFrames = talkFrames;
            _talkToIdleFrames = talkToIdleFrames;

            if (_spriteRenderer != null && _idleFrames != null && _idleFrames.Length > 0)
            {
                _spriteRenderer.sprite = _idleFrames[0];
            }
        }

        private void Awake()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            EnterState(AnimState.Idle);
        }

        private void OnEnable()
        {
            _playerInRange = false;
            EnterState(AnimState.Idle);
        }

        private void Update()
        {
            // Idle 상태에서 플레이어가 범위에 들어오면 즉시 idle_to_talk 전환 시작
            if (_state == AnimState.Idle && _playerInRange)
            {
                EnterState(AnimState.IdleToTalk);
                return;
            }

            // Talk 상태에서 플레이어가 범위를 벗어나면 즉시 talk_to_idle 전환 시작
            if (_state == AnimState.Talk && !_playerInRange)
            {
                EnterState(AnimState.TalkToIdle);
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
                case AnimState.Idle:
                    if (_playerInRange)
                    {
                        EnterState(AnimState.IdleToTalk, true);
                    }
                    else
                    {
                        _frameIndex = 0;
                        ApplyCurrentSprite();
                    }
                    break;

                case AnimState.IdleToTalk:
                    // 전환 도중 플레이어가 다시 나갔다면 전환을 끝까지 재생한 뒤 TalkToIdle로 전환
                    if (_playerInRange)
                    {
                        EnterState(AnimState.Talk, true);
                    }
                    else
                    {
                        EnterState(AnimState.TalkToIdle, true);
                    }
                    break;

                case AnimState.Talk:
                    if (!_playerInRange)
                    {
                        EnterState(AnimState.TalkToIdle, true);
                    }
                    else
                    {
                        _frameIndex = 0;
                        ApplyCurrentSprite();
                    }
                    break;

                case AnimState.TalkToIdle:
                    // 전환 도중 플레이어가 다시 들어왔다면 전환을 끝까지 재생한 뒤 IdleToTalk로 전환
                    if (_playerInRange)
                    {
                        EnterState(AnimState.IdleToTalk, true);
                    }
                    else
                    {
                        EnterState(AnimState.Idle, true);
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
                case AnimState.Idle: return _idleFrames;
                case AnimState.IdleToTalk: return _idleToTalkFrames;
                case AnimState.Talk: return _talkFrames;
                case AnimState.TalkToIdle: return _talkToIdleFrames;
                default: return _idleFrames;
            }
        }

        private static int[] GetActiveDurationsMs(AnimState state)
        {
            switch (state)
            {
                case AnimState.Idle: return IdleDurationsMs;
                case AnimState.IdleToTalk: return IdleToTalkDurationsMs;
                case AnimState.Talk: return TalkDurationsMs;
                case AnimState.TalkToIdle: return TalkToIdleDurationsMs;
                default: return IdleDurationsMs;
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
                if (_state == AnimState.Talk)
                {
                    EnterState(AnimState.TalkToIdle);
                }
            }
        }
    }
}
