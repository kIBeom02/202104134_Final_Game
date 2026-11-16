using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class MonsterController : MonoBehaviour
    {
        private enum MonsterState
        {
            Idle,
            Move,
            Attack,
            Hurt,
            Dead
        }

        [Header("Monster Identity & Stats")]
        [SerializeField] private string _monsterName = "슬라임";
        [SerializeField] private int _maxHp = 60;
        [SerializeField] private int _attackPower = 16;
        [SerializeField] private int _goldReward = 120;
        [SerializeField] private float _moveSpeed = 1.6f;
        [SerializeField] private float _patrolRadius = 2.0f;
        [SerializeField] private float _aggroRange = 6.5f;
        [SerializeField] private float _attackRange = 1.65f;
        [SerializeField] private float _attackCooldown = 1.4f;
        [SerializeField] private float _attackHitNormalizedTime = 0.55f;

        [Header("Animation Frames")]
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Sprite[] _idleFrames;
        [SerializeField] private Sprite[] _moveFrames;
        [SerializeField] private Sprite[] _attackFrames;
        [SerializeField] private Sprite[] _hurtFrames;
        [SerializeField] private Sprite[] _deathFrames;
        [SerializeField] private float _frameDuration = 0.10f;

        private PlayerController _player;
        private BoxCollider2D _collider;
        private Vector3 _spawnPosition;
        private int _currentHp;
        private MonsterState _state = MonsterState.Idle;

        private int _facingDir = -1;
        private int _patrolDir = 1;
        private float _patrolIdleTimer;
        private float _attackCooldownTimer;
        private bool _attackDealtDamage;

        private int _frameIndex;
        private float _frameTimer;

        private Texture2D _whiteTex;

        public string MonsterName => _monsterName;
        public int CurrentHp => _currentHp;
        public int MaxHp => _maxHp;
        public bool IsDead => _state == MonsterState.Dead;

        public void Configure(
            string monsterName,
            int maxHp,
            int attackPower,
            int goldReward,
            float moveSpeed,
            float patrolRadius,
            float aggroRange,
            float attackRange,
            float attackCooldown,
            Sprite[] idleFrames,
            Sprite[] moveFrames,
            Sprite[] attackFrames,
            Sprite[] hurtFrames,
            Sprite[] deathFrames,
            float frameDuration = 0.10f)
        {
            _monsterName = monsterName;
            _maxHp = maxHp;
            _attackPower = attackPower;
            _goldReward = goldReward;
            _moveSpeed = moveSpeed;
            _patrolRadius = patrolRadius;
            _aggroRange = aggroRange;
            _attackRange = attackRange;
            _attackCooldown = attackCooldown;
            _idleFrames = idleFrames;
            _moveFrames = moveFrames;
            _attackFrames = attackFrames;
            _hurtFrames = hurtFrames;
            _deathFrames = deathFrames;
            _frameDuration = frameDuration;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_idleFrames != null && _idleFrames.Length > 0 && _spriteRenderer != null)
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
            _collider = GetComponent<BoxCollider2D>();
            _collider.isTrigger = true;
            _spawnPosition = transform.position;
            _currentHp = _maxHp;
            _player = FindAnyObjectByType<PlayerController>();
        }

        private void OnEnable()
        {
            if (_spawnPosition != Vector3.zero)
            {
                Respawn();
            }
        }

        public void Respawn()
        {
            transform.position = _spawnPosition;
            _currentHp = _maxHp;
            _state = MonsterState.Idle;
            _frameIndex = 0;
            _frameTimer = 0f;
            _attackCooldownTimer = 0.4f;
            if (_collider != null)
            {
                _collider.enabled = true;
            }
            if (_spriteRenderer != null && _idleFrames != null && _idleFrames.Length > 0)
            {
                _spriteRenderer.sprite = _idleFrames[0];
            }
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController>();
            }

            float dt = Time.deltaTime;
            if (_attackCooldownTimer > 0f)
            {
                _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - dt);
            }

            if (_state != MonsterState.Dead)
            {
                UpdateAI(dt);
            }

            UpdateAnimation(dt);
        }

        private void UpdateAI(float dt)
        {
            if (_state == MonsterState.Hurt || _state == MonsterState.Attack)
            {
                return;
            }

            if (_player != null && !_player.IsInputLocked && _player.CurrentHp > 0)
            {
                float dx = _player.transform.position.x - transform.position.x;
                float absDx = Mathf.Abs(dx);

                if (absDx <= _aggroRange)
                {
                    _facingDir = dx >= 0f ? 1 : -1;
                    _spriteRenderer.flipX = _facingDir < 0;

                    if (absDx <= _attackRange)
                    {
                        if (_attackCooldownTimer <= 0f)
                        {
                            EnterState(MonsterState.Attack);
                        }
                        else
                        {
                            EnterState(MonsterState.Idle);
                        }
                        return;
                    }

                    EnterState(MonsterState.Move);
                    Vector3 pos = transform.position;
                    pos.x += _facingDir * _moveSpeed * dt;
                    transform.position = pos;
                    return;
                }
            }

            // Patrol around _spawnPosition.x
            if (_patrolIdleTimer > 0f)
            {
                _patrolIdleTimer -= dt;
                EnterState(MonsterState.Idle);
                return;
            }

            EnterState(MonsterState.Move);
            _facingDir = _patrolDir;
            _spriteRenderer.flipX = _facingDir < 0;

            Vector3 p = transform.position;
            p.x += _patrolDir * (_moveSpeed * 0.65f) * dt;
            if (p.x > _spawnPosition.x + _patrolRadius)
            {
                p.x = _spawnPosition.x + _patrolRadius;
                _patrolDir = -1;
                _patrolIdleTimer = 1.1f;
            }
            else if (p.x < _spawnPosition.x - _patrolRadius)
            {
                p.x = _spawnPosition.x - _patrolRadius;
                _patrolDir = 1;
                _patrolIdleTimer = 1.1f;
            }
            transform.position = p;
        }

        private void EnterState(MonsterState newState)
        {
            if (_state == newState)
            {
                return;
            }
            _state = newState;
            _frameIndex = 0;
            _frameTimer = 0f;
            _attackDealtDamage = false;

            Sprite[] frames = GetActiveFrames();
            if (frames != null && frames.Length > 0 && _spriteRenderer != null)
            {
                _spriteRenderer.sprite = frames[0];
            }
        }

        private Sprite[] GetActiveFrames()
        {
            switch (_state)
            {
                case MonsterState.Move: return _moveFrames;
                case MonsterState.Attack: return _attackFrames;
                case MonsterState.Hurt: return _hurtFrames;
                case MonsterState.Dead: return _deathFrames;
                default: return _idleFrames;
            }
        }

        private void UpdateAnimation(float dt)
        {
            Sprite[] frames = GetActiveFrames();
            if (frames == null || frames.Length == 0 || _spriteRenderer == null)
            {
                return;
            }

            _frameTimer += dt;
            if (_frameTimer < _frameDuration)
            {
                return;
            }
            _frameTimer -= _frameDuration;
            _frameIndex++;

            if (_state == MonsterState.Attack)
            {
                int hitFrame = Mathf.Clamp(Mathf.RoundToInt(frames.Length * _attackHitNormalizedTime), 1, frames.Length - 1);
                if (!_attackDealtDamage && _frameIndex >= hitFrame)
                {
                    _attackDealtDamage = true;
                    TryDealAttackDamageToPlayer();
                }

                if (_frameIndex >= frames.Length)
                {
                    _attackCooldownTimer = _attackCooldown;
                    EnterState(MonsterState.Idle);
                    return;
                }
            }
            else if (_state == MonsterState.Hurt)
            {
                if (_frameIndex >= frames.Length)
                {
                    EnterState(MonsterState.Idle);
                    return;
                }
            }
            else if (_state == MonsterState.Dead)
            {
                if (_frameIndex >= frames.Length)
                {
                    _frameIndex = frames.Length - 1;
                }
            }
            else
            {
                _frameIndex %= frames.Length;
            }

            _spriteRenderer.sprite = frames[_frameIndex];
        }

        private void TryDealAttackDamageToPlayer()
        {
            if (_player == null || _player.CurrentHp <= 0 || _player.IsInputLocked)
            {
                return;
            }

            float dist = Mathf.Abs(_player.transform.position.x - transform.position.x);
            float dy = Mathf.Abs(_player.transform.position.y - transform.position.y);
            if (dist <= _attackRange + 0.45f && dy <= 1.8f)
            {
                _player.TakeDamage(_attackPower);
                if (_player.LastHitWasParried)
                {
                    // 플레이어가 타이밍 맞춰 패링 성공 시 몬스터에게 반격 피해!
                    TakeDamage(_player.CurrentAttackPower * 2);
                }
            }
        }

        public void TakeDamage(int damage)
        {
            if (_state == MonsterState.Dead || damage <= 0)
            {
                return;
            }

            _currentHp = Mathf.Max(0, _currentHp - damage);
            if (_currentHp <= 0)
            {
                if (_collider != null)
                {
                    _collider.enabled = false;
                }
                if (_player != null)
                {
                    _player.AddGold(_goldReward);
                }
                EnterState(MonsterState.Dead);
            }
            else
            {
                EnterState(MonsterState.Hurt);
            }
        }

        private void OnGUI()
        {
            if (_state == MonsterState.Dead || _currentHp >= _maxHp || _player == null || _player.IsInputLocked)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 worldPos = new Vector3(transform.position.x, -0.65f, 0f);
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f)
            {
                return;
            }

            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
            }

            float barW = 54f;
            float barH = 7f;
            float sx = screenPos.x - barW * 0.5f;
            float sy = Screen.height - screenPos.y - barH * 0.5f;

            Color prev = GUI.color;
            GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);
            GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, barW + 2f, barH + 2f), _whiteTex);
            GUI.color = new Color(0.85f, 0.18f, 0.18f, 1f);
            GUI.DrawTexture(new Rect(sx, sy, barW * Mathf.Clamp01((float)_currentHp / _maxHp), barH), _whiteTex);
            GUI.color = prev;
        }
    }
}
