using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class MonsterController : MonoBehaviour
    {
        private enum MonsterState
        {
            HiddenInSky,
            SwoopDive,
            AscendingToSky,
            Idle,
            Move,
            Attack,
            Hurt,
            FallingDead,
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

        [Header("Aerial Ambush & Ground Death (Bat)")]
        [SerializeField] private bool _isAerialAmbush;
        [SerializeField] private float _ambushTriggerRange = 4.6f;
        [SerializeField] private float _skyStartHeight = 3.8f;
        [SerializeField] private float _combatFlightY = -0.85f;
        [SerializeField] private float _groundDeathY = -1.45f;
        [SerializeField] private float _swoopDiveSpeed = 10.5f;
        [SerializeField] private float _lowAltitudeStayDuration = 2.1f;
        [SerializeField] private float _ascendSpeed = 9.0f;
        [SerializeField] private Sprite[] _fallFrames;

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
        private bool _spawnPositionInitialized;
        private Vector2 _baseColliderOffset;
        private Color _baseColor = Color.white;
        private int _currentHp;
        private MonsterState _state = MonsterState.Idle;

        private int _facingDir = -1;
        private int _patrolDir = 1;
        private float _patrolIdleTimer;
        private float _attackCooldownTimer;
        private bool _attackDealtDamage;
        private float _fallVelocityY;
        private float _flightBobPhase;
        private float _lowAltitudeStayTimer;
        private float _skyPoiseTimer;
        private Vector3 _ascendTargetPos;

        private int _frameIndex;
        private float _frameTimer;

        // Sakurai #003, #047 (Hitstop + Victim Vibration) & #221 (Contrast Flash)
        private float _hitstopTimer;
        private float _hitstopDuration;
        private float _shakeOffsetX;
        private float _flashTimer;

        private Texture2D _whiteTex;

        public string MonsterName => _monsterName;
        public int CurrentHp => _currentHp;
        public int MaxHp => _maxHp;
        public bool IsDead => _state == MonsterState.Dead || _state == MonsterState.FallingDead;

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
            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
                if (_idleFrames != null && _idleFrames.Length > 0)
                {
                    _spriteRenderer.sprite = _idleFrames[0];
                }
            }
        }

        public void ConfigureAerialAmbush(
            bool isAerialAmbush,
            float ambushTriggerRange,
            float skyStartHeight,
            float combatFlightY,
            float groundDeathY,
            float swoopDiveSpeed,
            Sprite[] fallFrames)
        {
            _isAerialAmbush = isAerialAmbush;
            _ambushTriggerRange = ambushTriggerRange;
            _skyStartHeight = skyStartHeight;
            _combatFlightY = combatFlightY;
            _groundDeathY = groundDeathY;
            _swoopDiveSpeed = swoopDiveSpeed;
            _fallFrames = fallFrames;
        }

        private void EnsureSpawnPositionInitialized()
        {
            if (_spawnPositionInitialized)
            {
                return;
            }
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (_spriteRenderer != null)
            {
                _baseColor = _spriteRenderer.color;
            }
            if (_collider == null)
            {
                _collider = GetComponent<BoxCollider2D>();
                if (_collider != null)
                {
                    _collider.isTrigger = true;
                    _baseColliderOffset = _collider.offset;
                }
            }
            _spawnPosition = transform.position;
            _spawnPositionInitialized = true;
        }

        private void Awake()
        {
            EnsureSpawnPositionInitialized();
            _flightBobPhase = Random.Range(0f, Mathf.PI * 2f);
            _player = FindAnyObjectByType<PlayerController>();
            Respawn();
        }

        private void OnEnable()
        {
            if (_spawnPositionInitialized)
            {
                Respawn();
            }
        }

        public void Respawn()
        {
            EnsureSpawnPositionInitialized();
            ClearHitstopVisualOffset();
            _hitstopTimer = 0f;
            _hitstopDuration = 0f;
            _flashTimer = 0f;
            _fallVelocityY = 0f;
            _lowAltitudeStayTimer = 0f;
            _skyPoiseTimer = 0f;
            _currentHp = _maxHp;
            _frameIndex = 0;
            _frameTimer = 0f;
            _attackCooldownTimer = 0.4f;

            if (_isAerialAmbush)
            {
                // 평소에는 화면 위 높은 하늘(수풀 그늘)에 숨어 보이지 않다가 플레이어 접근 시 기습 활공
                _state = MonsterState.HiddenInSky;
                transform.position = new Vector3(_spawnPosition.x, _skyStartHeight, _spawnPosition.z);
                if (_collider != null)
                {
                    _collider.enabled = false;
                    _collider.offset = _baseColliderOffset;
                }
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.color = _baseColor;
                    _spriteRenderer.enabled = false;
                }
            }
            else
            {
                _state = MonsterState.Idle;
                transform.position = _spawnPosition;
                if (_collider != null)
                {
                    _collider.enabled = true;
                    _collider.offset = _baseColliderOffset;
                }
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.enabled = true;
                    _spriteRenderer.color = _baseColor;
                    if (_idleFrames != null && _idleFrames.Length > 0)
                    {
                        _spriteRenderer.sprite = _idleFrames[0];
                    }
                }
            }
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController>();
            }

            float dt = Time.deltaTime;

            UpdateFlashEffect(dt);

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - dt);
                UpdateHitstopVibration();
                if (_hitstopTimer <= 0f)
                {
                    ClearHitstopVisualOffset();
                }
                return;
            }

            if (_state == MonsterState.HiddenInSky)
            {
                CheckAerialAmbushTrigger();
                return;
            }

            if (_state == MonsterState.FallingDead)
            {
                UpdateFallingDead(dt);
                UpdateAnimation(dt);
                return;
            }

            if (_attackCooldownTimer > 0f)
            {
                _attackCooldownTimer = Mathf.Max(0f, _attackCooldownTimer - dt);
            }

            if (_isAerialAmbush && _lowAltitudeStayTimer > 0f && _state != MonsterState.SwoopDive && _state != MonsterState.AscendingToSky)
            {
                _lowAltitudeStayTimer = Mathf.Max(0f, _lowAltitudeStayTimer - dt);
            }

            if (_state != MonsterState.Dead)
            {
                UpdateAI(dt);
            }

            UpdateAnimation(dt);
        }

        private void CheckAerialAmbushTrigger()
        {
            if (_player == null || _player.IsInputLocked || _player.CurrentHp <= 0)
            {
                return;
            }

            float dxToSpawn = Mathf.Abs(_player.transform.position.x - _spawnPosition.x);
            if (dxToSpawn <= _ambushTriggerRange)
            {
                // 플레이어 머리 위 대각선 상공에서 갑자기 나타나 급강하 활공!
                float ambushOffset = (_spawnPosition.x >= _player.transform.position.x) ? 3.4f : -3.4f;
                float startX = _player.transform.position.x + ambushOffset;
                transform.position = new Vector3(startX, _skyStartHeight, _spawnPosition.z);

                _facingDir = (_player.transform.position.x >= startX) ? 1 : -1;
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.enabled = true;
                    _spriteRenderer.flipX = _facingDir < 0;
                }
                if (_collider != null)
                {
                    _collider.enabled = true;
                }

                _attackCooldownTimer = 0f;
                EnterState(MonsterState.SwoopDive);
            }
        }

        private void BeginAscendToSky()
        {
            float baseTargetX = _player != null ? _player.transform.position.x : transform.position.x;
            float retreatSide = (transform.position.x >= baseTargetX) ? 1f : -1f;
            _ascendTargetPos = new Vector3(baseTargetX + retreatSide * 3.2f, _skyStartHeight, transform.position.z);
            _skyPoiseTimer = 0.45f;
            _facingDir = retreatSide >= 0f ? 1 : -1;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.flipX = _facingDir < 0;
            }
            EnterState(MonsterState.AscendingToSky);
        }

        private void UpdateAscendingToSky(float dt)
        {
            if (_player != null && _player.CurrentHp > 0 && !_player.IsInputLocked)
            {
                float retreatSide = (_ascendTargetPos.x >= _player.transform.position.x) ? 1f : -1f;
                _ascendTargetPos = new Vector3(_player.transform.position.x + retreatSide * 3.2f, _skyStartHeight, transform.position.z);
            }

            if (transform.position.y < _skyStartHeight - 0.1f)
            {
                Vector3 toSky = _ascendTargetPos - transform.position;
                if (Mathf.Abs(toSky.x) > 0.05f)
                {
                    _facingDir = toSky.x >= 0f ? 1 : -1;
                    if (_spriteRenderer != null)
                    {
                        _spriteRenderer.flipX = _facingDir < 0;
                    }
                }
                transform.position = Vector3.MoveTowards(transform.position, _ascendTargetPos, _ascendSpeed * dt);
                return;
            }

            // 상공에 도달한 뒤 잠깐 목표를 조준하고 다시 급강하 활강!
            if (_player != null)
            {
                _facingDir = (_player.transform.position.x >= transform.position.x) ? 1 : -1;
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.flipX = _facingDir < 0;
                }
            }

            _skyPoiseTimer -= dt;
            if (_skyPoiseTimer <= 0f)
            {
                _attackCooldownTimer = 0f;
                EnterState(MonsterState.SwoopDive);
            }
        }

        private void UpdateFallingDead(float dt)
        {
            _fallVelocityY += 24.0f * dt;
            Vector3 pos = transform.position;
            pos.y -= _fallVelocityY * dt;

            if (pos.y <= _groundDeathY)
            {
                pos.y = _groundDeathY;
                transform.position = pos;
                EnterState(MonsterState.Dead);
            }
            else
            {
                transform.position = pos;
            }
        }

        private void UpdateHitstopVibration()
        {
            float ratio = _hitstopDuration > 0.001f ? Mathf.Clamp01(_hitstopTimer / _hitstopDuration) : 0f;
            float sign = (Mathf.FloorToInt(Time.unscaledTime * 75f) % 2 == 0) ? 1f : -1f;
            float targetOffset = sign * 0.095f * ratio;

            float deltaX = targetOffset - _shakeOffsetX;
            transform.position += new Vector3(deltaX, 0f, 0f);
            _shakeOffsetX = targetOffset;

            if (_collider != null)
            {
                _collider.offset = _baseColliderOffset - new Vector2(_shakeOffsetX, 0f);
            }
        }

        private void ClearHitstopVisualOffset()
        {
            if (Mathf.Abs(_shakeOffsetX) > 0.0001f)
            {
                transform.position -= new Vector3(_shakeOffsetX, 0f, 0f);
                _shakeOffsetX = 0f;
            }
            if (_collider != null)
            {
                _collider.offset = _baseColliderOffset;
            }
        }

        private void UpdateFlashEffect(float dt)
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - dt);
                if (_flashTimer <= 0f)
                {
                    _spriteRenderer.color = _baseColor;
                }
                else
                {
                    bool brightPhase = (Mathf.FloorToInt(Time.unscaledTime * 55f) % 2 == 0);
                    _spriteRenderer.color = brightPhase
                        ? new Color(1f, 0.94f, 0.86f, 1f)
                        : new Color(0.28f, 0.10f, 0.14f, 1f);
                }
            }
        }

        private void UpdateAI(float dt)
        {
            if (_state == MonsterState.SwoopDive)
            {
                UpdateSwoopDive(dt);
                return;
            }

            if (_state == MonsterState.AscendingToSky)
            {
                UpdateAscendingToSky(dt);
                return;
            }

            if (_state == MonsterState.Hurt || _state == MonsterState.Attack)
            {
                if (_isAerialAmbush && _state == MonsterState.Attack && _player != null)
                {
                    Vector3 atkPos = transform.position;
                    atkPos.x += _facingDir * (_moveSpeed * 0.55f) * dt;
                    atkPos.y = Mathf.Lerp(atkPos.y, _combatFlightY, 8f * dt);
                    transform.position = atkPos;
                }
                return;
            }

            // 박쥐는 활강 후 일정 시간(_lowAltitudeStayDuration, 약 2.1초) 동안만 저공에 머무른 뒤 다시 하늘로 치솟아 재활강!
            if (_isAerialAmbush && _lowAltitudeStayTimer <= 0f)
            {
                BeginAscendToSky();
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
                            if (_isAerialAmbush)
                            {
                                Vector3 hoverPos = transform.position;
                                float targetHoverY = _combatFlightY + Mathf.Sin(Time.time * 8f + _flightBobPhase) * 0.12f;
                                hoverPos.y = Mathf.Lerp(hoverPos.y, targetHoverY, 6f * dt);
                                transform.position = hoverPos;
                            }
                        }
                        return;
                    }

                    EnterState(MonsterState.Move);
                    Vector3 pos = transform.position;
                    pos.x += _facingDir * _moveSpeed * dt;
                    if (_isAerialAmbush)
                    {
                        float chaseY = _combatFlightY + Mathf.Sin(Time.time * 8f + _flightBobPhase) * 0.14f;
                        pos.y = Mathf.Lerp(pos.y, chaseY, 6f * dt);
                    }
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
            if (_isAerialAmbush)
            {
                p.y = Mathf.Lerp(p.y, _combatFlightY + Mathf.Sin(Time.time * 6f + _flightBobPhase) * 0.14f, 5f * dt);
            }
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

        private void UpdateSwoopDive(float dt)
        {
            if (_player == null || _player.CurrentHp <= 0 || _player.IsInputLocked)
            {
                _lowAltitudeStayTimer = _lowAltitudeStayDuration;
                EnterState(MonsterState.Idle);
                return;
            }

            Vector3 target = new Vector3(_player.transform.position.x, _combatFlightY, transform.position.z);
            Vector3 toTarget = target - transform.position;
            float dist = toTarget.magnitude;

            if (Mathf.Abs(toTarget.x) > 0.05f)
            {
                _facingDir = toTarget.x >= 0f ? 1 : -1;
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.flipX = _facingDir < 0;
                }
            }

            transform.position = Vector3.MoveTowards(transform.position, target, _swoopDiveSpeed * dt);

            // 플레이어 앞 저공 높이에 도달하면 즉시 급습 공격 발동 후 저공 체류 타이머(_lowAltitudeStayDuration) 시작!
            if (Mathf.Abs(target.x - transform.position.x) <= _attackRange && Mathf.Abs(transform.position.y - _combatFlightY) <= 0.45f)
            {
                Vector3 landedFlight = transform.position;
                landedFlight.y = _combatFlightY;
                transform.position = landedFlight;
                _lowAltitudeStayTimer = _lowAltitudeStayDuration;
                EnterState(MonsterState.Attack);
            }
            else if (dist <= 0.15f)
            {
                _lowAltitudeStayTimer = _lowAltitudeStayDuration;
                EnterState(MonsterState.Attack);
            }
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
                case MonsterState.SwoopDive:
                case MonsterState.AscendingToSky:
                case MonsterState.Move: return _moveFrames;
                case MonsterState.Attack: return _attackFrames;
                case MonsterState.Hurt: return _hurtFrames;
                case MonsterState.FallingDead: return (_fallFrames != null && _fallFrames.Length > 0) ? _fallFrames : _hurtFrames;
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

            float activeFrameDur = (_state == MonsterState.SwoopDive || _state == MonsterState.AscendingToSky)
                ? (_frameDuration * 0.6f)
                : _frameDuration;
            _frameTimer += dt;
            if (_frameTimer < activeFrameDur)
            {
                return;
            }
            _frameTimer -= activeFrameDur;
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
            else if (_state == MonsterState.FallingDead || _state == MonsterState.Dead)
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
                    TakeDamage(_player.CurrentAttackPower * 2, 0.13f);
                }
            }
        }

        public void TakeDamage(int damage, float hitstopDuration = 0.065f)
        {
            if (IsDead || _state == MonsterState.HiddenInSky || damage <= 0)
            {
                return;
            }

            ClearHitstopVisualOffset();

            _currentHp = Mathf.Max(0, _currentHp - damage);
            bool killed = _currentHp <= 0;

            float finalHitstop = killed ? Mathf.Max(hitstopDuration, 0.125f) : Mathf.Max(0.04f, hitstopDuration);
            _hitstopDuration = finalHitstop;
            _hitstopTimer = finalHitstop;
            _flashTimer = finalHitstop + 0.055f;

            if (killed)
            {
                if (_collider != null)
                {
                    _collider.enabled = false;
                }
                if (_player != null)
                {
                    _player.AddGold(_goldReward);
                }

                if (_isAerialAmbush && transform.position.y > _groundDeathY + 0.02f)
                {
                    _fallVelocityY = 1.8f;
                    EnterState(MonsterState.FallingDead);
                }
                else
                {
                    if (_isAerialAmbush)
                    {
                        Vector3 pos = transform.position;
                        pos.y = _groundDeathY;
                        transform.position = pos;
                    }
                    EnterState(MonsterState.Dead);
                }
            }
            else
            {
                EnterState(MonsterState.Hurt);
            }
        }

        private void OnGUI()
        {
            if (IsDead || _state == MonsterState.HiddenInSky || _currentHp >= _maxHp || _player == null || _player.IsInputLocked)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            float barWorldY = _isAerialAmbush ? (transform.position.y + 0.55f) : -0.65f;
            Vector3 worldPos = new Vector3(transform.position.x - _shakeOffsetX, barWorldY, 0f);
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
