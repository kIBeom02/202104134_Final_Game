using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class MonsterController : MonoBehaviour
    {
        public enum SpecialGimmick
        {
            None = 0,
            FlyingEyeSpinDash = 1,
            GoblinTumbleAmbush = 2,
            MushroomArmorSpore = 3,
            BringerOfDeathBoss = 4
        }

        private enum MonsterState
        {
            HiddenInSky,
            SwoopDive,
            AscendingToSky,
            SpecialWindup,
            SpecialDash,
            Backstep,
            BossCast,
            BossTeleportOut,
            BossTeleportIn,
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

        [Header("Stage 4 & Stage 5 Boss Special Gimmick")]
        [SerializeField] private SpecialGimmick _specialGimmick = SpecialGimmick.None;
        [SerializeField] private Sprite[] _specialAttackFrames;
        [SerializeField] private Sprite[] _spellEffectFrames;
        [SerializeField] private bool _invertFlipX;
        [SerializeField] private float _bossArenaCenterX = 40.25f;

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

        // Special gimmick runtime variables
        private float _specialCooldownTimer;
        private float _specialStateTimer;
        private float _specialDashSpeed;
        private float _specialDashTargetX;
        private bool _isSuperArmorActive;
        private float _bossTeleportCooldownTimer;
        private int _bossConsecutiveHitsTaken;
        private int _bossPortalsRemaining;
        private float _bossPortalSpawnTimer;
        private bool _bossPhase2Active;
        private bool _isBossPhaseTransitioning;
        private GUIStyle _bossTitleStyle;
        private GUIStyle _bossPhaseStyle;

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
        public bool IsBoss => _specialGimmick == SpecialGimmick.BringerOfDeathBoss;
        public bool IsBossPhase2 => IsBoss && _bossPhase2Active;
        public bool IsInvincible => IsBoss && (_isBossPhaseTransitioning || _state == MonsterState.BossTeleportOut || _state == MonsterState.BossTeleportIn);
        private bool IsFlyingUnit => _isAerialAmbush || _specialGimmick == SpecialGimmick.FlyingEyeSpinDash;

        private void ApplyFacingFlip()
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.flipX = _invertFlipX ? (_facingDir > 0) : (_facingDir < 0);
            }
        }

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

        public void ConfigureSpecialGimmick(
            SpecialGimmick gimmick,
            Sprite[] specialAttackFrames,
            float combatFlightY = -0.78f,
            float groundDeathY = -0.81f)
        {
            _specialGimmick = gimmick;
            _specialAttackFrames = specialAttackFrames;
            if (gimmick == SpecialGimmick.FlyingEyeSpinDash)
            {
                _combatFlightY = combatFlightY;
                _groundDeathY = groundDeathY;
            }
        }

        public void ConfigureBossGimmick(
            Sprite[] castFrames,
            Sprite[] spellEffectFrames,
            bool invertFlipX = true,
            float attackHitNormalizedTime = 0.44f)
        {
            _specialGimmick = SpecialGimmick.BringerOfDeathBoss;
            _specialAttackFrames = castFrames;
            _spellEffectFrames = spellEffectFrames;
            _invertFlipX = invertFlipX;
            _attackHitNormalizedTime = attackHitNormalizedTime;
            ApplyFacingFlip();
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
            _specialCooldownTimer = 0.6f;
            _specialStateTimer = 0f;
            _isSuperArmorActive = false;
            _bossTeleportCooldownTimer = 1.5f;
            _bossConsecutiveHitsTaken = 0;
            _bossPortalsRemaining = 0;
            _bossPortalSpawnTimer = 0f;
            _bossPhase2Active = false;
            _isBossPhaseTransitioning = false;
            _currentHp = _maxHp;
            _frameIndex = 0;
            _frameTimer = 0f;
            _attackCooldownTimer = 0.4f;
            _facingDir = -1;
            ApplyFacingFlip();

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
                Vector3 pos = _spawnPosition;
                if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
                {
                    pos.y = _combatFlightY;
                }
                transform.position = pos;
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

            if (_specialCooldownTimer > 0f)
            {
                _specialCooldownTimer = Mathf.Max(0f, _specialCooldownTimer - dt);
            }

            if (_bossTeleportCooldownTimer > 0f)
            {
                _bossTeleportCooldownTimer = Mathf.Max(0f, _bossTeleportCooldownTimer - dt);
            }

            if (IsBoss && _bossPortalsRemaining > 0 && !IsDead)
            {
                _bossPortalSpawnTimer -= dt;
                if (_bossPortalSpawnTimer <= 0f)
                {
                    _bossPortalsRemaining--;
                    _bossPortalSpawnTimer = 0.52f;
                    SpawnBossSpellPortalAbovePlayer();
                }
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
                return;
            }

            // 예고(SpecialWindup) 또는 슈퍼아머 상태일 때 시각적 발광 연출
            if (_state == MonsterState.SpecialWindup)
            {
                bool pulse = (Mathf.FloorToInt(Time.time * 24f) % 2 == 0);
                if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
                {
                    _spriteRenderer.color = pulse ? new Color(1f, 0.42f, 0.42f, 1f) : _baseColor;
                }
                else if (_specialGimmick == SpecialGimmick.MushroomArmorSpore)
                {
                    _spriteRenderer.color = pulse ? new Color(1f, 0.52f, 0.22f, 1f) : _baseColor;
                }
                else
                {
                    _spriteRenderer.color = _baseColor;
                }
            }
            else if (_isBossPhaseTransitioning)
            {
                bool invPulse = (Mathf.FloorToInt(Time.time * 18f) % 2 == 0);
                _spriteRenderer.color = invPulse
                    ? new Color(0.95f, 0.88f, 1f, 1f)
                    : new Color(0.75f, 0.45f, 1f, 1f);
            }
            else if (_isSuperArmorActive)
            {
                _spriteRenderer.color = IsBossPhase2
                    ? new Color(1f, 0.45f, 0.65f, 1f)
                    : new Color(1f, 0.68f, 0.36f, 1f);
            }
            else if (IsBossPhase2)
            {
                bool phasePulse = (Mathf.FloorToInt(Time.time * 8f) % 2 == 0);
                _spriteRenderer.color = phasePulse
                    ? new Color(1f, 0.72f, 0.88f, 1f)
                    : _baseColor;
            }
            else
            {
                _spriteRenderer.color = _baseColor;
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

            if (_state == MonsterState.SpecialWindup)
            {
                UpdateSpecialWindup(dt);
                return;
            }

            if (_state == MonsterState.SpecialDash)
            {
                UpdateSpecialDash(dt);
                return;
            }

            if (_state == MonsterState.Backstep)
            {
                UpdateBackstep(dt);
                return;
            }

            if (_state == MonsterState.BossCast)
            {
                return;
            }

            if (_state == MonsterState.BossTeleportOut || _state == MonsterState.BossTeleportIn)
            {
                return;
            }

            if (_state == MonsterState.Hurt || _state == MonsterState.Attack)
            {
                if (IsFlyingUnit && _state == MonsterState.Attack && _player != null)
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
                    ApplyFacingFlip();

                    // 0. Stage 5 Boss: Bringer Of Death (죽음의 인도자)
                    if (_specialGimmick == SpecialGimmick.BringerOfDeathBoss)
                    {
                        UpdateBossCombatAI(dt, absDx);
                        return;
                    }

                    // 1. Flying Eye: 수평 회전 탄환 돌진 & 백스텝 거리 유지형
                    if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
                    {
                        UpdateFlyingEyeCombatAI(dt, absDx);
                        return;
                    }

                    // 2. Goblin: 일정 거리(2.2 ~ 4.4u)에서 앞구르기(Attack2) 배후/근접 급습
                    if (_specialGimmick == SpecialGimmick.GoblinTumbleAmbush &&
                        _specialCooldownTimer <= 0f &&
                        absDx >= 2.1f && absDx <= 4.4f)
                    {
                        BeginGoblinTumbleAmbush();
                        return;
                    }

                    if (absDx <= _attackRange)
                    {
                        if (_attackCooldownTimer <= 0f)
                        {
                            // 3. Mushroom: 근접 공격 시 슈퍼아머 헤드버트(Attack2 박치기 + 넉백) 발동!
                            if (_specialGimmick == SpecialGimmick.MushroomArmorSpore && _specialCooldownTimer <= 0f)
                            {
                                BeginMushroomSuperArmorHeadbutt();
                            }
                            else
                            {
                                EnterState(MonsterState.Attack);
                            }
                        }
                        else
                        {
                            EnterState(MonsterState.Idle);
                            if (IsFlyingUnit)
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
                    if (IsFlyingUnit)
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
                if (IsFlyingUnit)
                {
                    Vector3 hp = transform.position;
                    hp.y = Mathf.Lerp(hp.y, _combatFlightY + Mathf.Sin(Time.time * 5.5f + _flightBobPhase) * 0.16f, 5f * dt);
                    transform.position = hp;
                }
                return;
            }

            EnterState(MonsterState.Move);
            _facingDir = _patrolDir;
            ApplyFacingFlip();

            Vector3 p = transform.position;
            p.x += _patrolDir * (_moveSpeed * 0.65f) * dt;
            if (IsFlyingUnit)
            {
                p.y = Mathf.Lerp(p.y, _combatFlightY + Mathf.Sin(Time.time * 6f + _flightBobPhase) * 0.16f, 5f * dt);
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

        private void UpdateBossCombatAI(float dt, float absDx)
        {
            // 패턴 ③: 플레이어와 너무 멀어졌거나(>= 7.5u), 플레이어에게 연속 3회 이상 피격당했을 때 그림자 순간이동 발동!
            if (_bossTeleportCooldownTimer <= 0f && (absDx >= 7.5f || _bossConsecutiveHitsTaken >= 3))
            {
                BeginBossTeleportOut();
                return;
            }

            // 패턴 ②: 중거리(2.6u 이상)에서 공허의 사신 손 소환(Cast) 쿨타임이 돌아오면 영창 시작!
            if (_specialCooldownTimer <= 0f && absDx >= 2.5f && absDx <= 11.5f)
            {
                BeginBossCastSpell();
                return;
            }

            // 패턴 ①: 근접 사거리에 들어오면 암흑 낫 내려베기(Attack, 슈퍼아머 + 넉백)
            if (absDx <= _attackRange)
            {
                if (_attackCooldownTimer <= 0f)
                {
                    _isSuperArmorActive = true;
                    EnterState(MonsterState.Attack);
                }
                else if (_specialCooldownTimer <= 0f)
                {
                    BeginBossCastSpell();
                }
                else
                {
                    EnterState(MonsterState.Idle);
                }
                return;
            }

            EnterState(MonsterState.Move);
            float speedMult = IsBossPhase2 ? 1.25f : 1.0f;
            Vector3 pos = transform.position;
            pos.x += _facingDir * (_moveSpeed * speedMult) * dt;
            transform.position = pos;
        }

        private void BeginBossCastSpell()
        {
            _isSuperArmorActive = true;
            _specialCooldownTimer = IsBossPhase2 ? 3.8f : 4.8f;
            EnterState(MonsterState.BossCast);
        }

        private void BeginBossPhaseTransitionTeleport()
        {
            _isBossPhaseTransitioning = true;
            _bossConsecutiveHitsTaken = 0;
            _bossPortalsRemaining = 0;
            _bossTeleportCooldownTimer = 4.5f;
            _isSuperArmorActive = false;
            if (_collider != null)
            {
                _collider.enabled = false;
            }
            EnterState(MonsterState.BossTeleportOut);
        }

        private void BeginBossTeleportOut()
        {
            _bossConsecutiveHitsTaken = 0;
            _bossTeleportCooldownTimer = IsBossPhase2 ? 4.5f : 6.0f;
            _isSuperArmorActive = true;
            if (_collider != null)
            {
                _collider.enabled = false;
            }
            EnterState(MonsterState.BossTeleportOut);
        }

        private void CompleteBossTeleportRelocation()
        {
            if (_isBossPhaseTransitioning)
            {
                // 2페이즈 전환 시 보스 아레나 정중앙으로 순간이동!
                float centerX = Mathf.Clamp(_bossArenaCenterX, -3.5f, 59.5f);
                transform.position = new Vector3(centerX, transform.position.y, transform.position.z);
                if (_player != null)
                {
                    _facingDir = (_player.transform.position.x >= centerX) ? 1 : -1;
                    ApplyFacingFlip();
                }
            }
            else if (_player != null)
            {
                float playerX = _player.transform.position.x;
                float playerFacing = (_player.transform.localScale.x >= 0f) ? 1f : -1f;
                // 플레이어 등 뒤(또는 반대편) 약 2.3u 지점으로 순간이동!
                float offset = (transform.position.x >= playerX) ? -2.35f : 2.35f;
                float targetX = Mathf.Clamp(playerX + offset, -3.5f, 59.5f);
                transform.position = new Vector3(targetX, transform.position.y, transform.position.z);

                _facingDir = (playerX >= targetX) ? 1 : -1;
                ApplyFacingFlip();
            }

            EnterState(MonsterState.BossTeleportIn);
            if (_deathFrames != null && _deathFrames.Length > 0 && _spriteRenderer != null)
            {
                _frameIndex = _deathFrames.Length - 1;
                _spriteRenderer.sprite = _deathFrames[_frameIndex];
            }
        }

        private void SpawnBossSpellPortalAbovePlayer()
        {
            if (_spellEffectFrames == null || _spellEffectFrames.Length == 0 || _player == null)
            {
                return;
            }

            float targetX = _player.transform.position.x;
            // Bring-of-Death Spell 프레임(48..63)은 140x93, PPU 100, Pivot (70, 46.5), Scale 4.0 기준
            // 사신의 손 바닥(y=1px -> -45.5px = -1.82u)이 지면(-1.75)에 닿도록 Y = +0.07f에 소환
            Vector3 spawnPos = new Vector3(targetX, 0.07f, 0f);
            GameObject portalObj = new GameObject("BossSpellPortal_VFX");
            if (transform.parent != null)
            {
                portalObj.transform.SetParent(transform.parent, true);
            }
            portalObj.transform.position = spawnPos;
            portalObj.transform.localScale = new Vector3(4.0f, 4.0f, 1f);

            BossSpellPortal portal = portalObj.AddComponent<BossSpellPortal>();
            int spellDamage = Mathf.RoundToInt(_attackPower * (IsBossPhase2 ? 1.05f : 0.95f));
            portal.Initialize(_spellEffectFrames, _player, spellDamage, IsBossPhase2 ? 0.075f : 0.085f, 1.35f);
        }

        private void ClearActiveBossPortals()
        {
            BossSpellPortal[] portals = FindObjectsByType<BossSpellPortal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < portals.Length; i++)
            {
                if (portals[i] != null)
                {
                    Destroy(portals[i].gameObject);
                }
            }
        }

        private void UpdateFlyingEyeCombatAI(float dt, float absDx)
        {
            Vector3 pos = transform.position;
            float hoverY = _combatFlightY + Mathf.Sin(Time.time * 7.5f + _flightBobPhase) * 0.18f;
            pos.y = Mathf.Lerp(pos.y, hoverY, 7f * dt);

            // 스핀 대시 쿨타임이 돌아왔고 사거리(5.4u 이내)에 들어오면 제자리 회전 예열(0.45초) 후 수평 탄환 돌진!
            if (_specialCooldownTimer <= 0f && absDx <= 5.4f && absDx >= 1.35f)
            {
                transform.position = pos;
                BeginFlyingEyeSpinWindup();
                return;
            }

            // 플레이어가 너무 가까이 붙으면 뒤로 슬쩍 물러나며(백스텝 호버링) 거리를 유지
            if (absDx < 2.55f)
            {
                if (absDx <= _attackRange && _attackCooldownTimer <= 0f)
                {
                    transform.position = pos;
                    EnterState(MonsterState.Attack);
                    return;
                }

                EnterState(MonsterState.Move);
                pos.x -= _facingDir * (_moveSpeed * 0.92f) * dt;
                transform.position = pos;
                return;
            }

            // 적정 중거리(2.55 ~ 3.6u)에서는 위아래로 일렁이며 간을 봄
            if (absDx <= 3.6f)
            {
                EnterState(MonsterState.Idle);
                transform.position = pos;
                return;
            }

            // 멀리 있으면 적정 거리까지 접근
            EnterState(MonsterState.Move);
            pos.x += _facingDir * _moveSpeed * dt;
            transform.position = pos;
        }

        private void BeginFlyingEyeSpinWindup()
        {
            _specialStateTimer = 0.45f;
            _specialDashSpeed = 13.5f;
            float playerX = _player != null ? _player.transform.position.x : (transform.position.x + _facingDir * 4f);
            _specialDashTargetX = playerX + _facingDir * 2.6f;
            EnterState(MonsterState.SpecialWindup);
        }

        private void BeginGoblinTumbleAmbush()
        {
            _specialStateTimer = 0.44f;
            _specialDashSpeed = 9.6f;
            float playerX = _player != null ? _player.transform.position.x : (transform.position.x + _facingDir * 3f);
            // 플레이어를 살짝 스쳐 뒤쪽(또는 코앞)으로 파고든 뒤 기습 찌르기
            _specialDashTargetX = playerX + _facingDir * 0.85f;
            _specialCooldownTimer = 3.2f;
            EnterState(MonsterState.SpecialDash);
        }

        private void BeginMushroomSuperArmorHeadbutt()
        {
            _isSuperArmorActive = true;
            _specialStateTimer = 0.42f;
            _specialDashSpeed = 6.4f;
            _specialCooldownTimer = 2.8f;
            EnterState(MonsterState.SpecialWindup);
        }

        private void UpdateSpecialWindup(float dt)
        {
            if (_player != null && _player.CurrentHp > 0)
            {
                float dx = _player.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.05f)
                {
                    _facingDir = dx >= 0f ? 1 : -1;
                    _spriteRenderer.flipX = _facingDir < 0;
                }
            }

            if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
            {
                // 회전 예열 중 살짝 뒤로 몸을 당기며 에너지를 모음
                Vector3 pos = transform.position;
                pos.x -= _facingDir * 0.85f * dt;
                pos.y = Mathf.Lerp(pos.y, _combatFlightY, 10f * dt);
                transform.position = pos;
            }

            _specialStateTimer -= dt;
            if (_specialStateTimer <= 0f)
            {
                if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
                {
                    float playerX = _player != null ? _player.transform.position.x : (transform.position.x + _facingDir * 4f);
                    _specialDashTargetX = playerX + _facingDir * 2.6f;
                    _specialStateTimer = 0.50f;
                    _specialCooldownTimer = 2.7f;
                    EnterState(MonsterState.SpecialDash);
                }
                else if (_specialGimmick == SpecialGimmick.MushroomArmorSpore)
                {
                    _specialStateTimer = 0.36f;
                    EnterState(MonsterState.SpecialDash);
                }
            }
        }

        private void UpdateSpecialDash(float dt)
        {
            _specialStateTimer -= dt;
            Vector3 pos = transform.position;

            if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
            {
                // 수평 일직선으로 총알처럼 관통 돌진!
                pos.x += _facingDir * _specialDashSpeed * dt;
                pos.y = Mathf.Lerp(pos.y, _combatFlightY, 12f * dt);
                transform.position = pos;

                if (!_attackDealtDamage && _player != null && _player.CurrentHp > 0 && !_player.IsInputLocked)
                {
                    float dist = Mathf.Abs(_player.transform.position.x - pos.x);
                    float dy = Mathf.Abs(_player.transform.position.y - pos.y);
                    if (dist <= 1.25f && dy <= 1.55f)
                    {
                        _attackDealtDamage = true;
                        int spinDmg = Mathf.RoundToInt(_attackPower * 1.15f);
                        _player.TakeDamage(spinDmg, pos.x);
                        if (_player.LastHitWasParried)
                        {
                            _isSuperArmorActive = false;
                            _attackCooldownTimer = _attackCooldown;
                            EnterState(MonsterState.Hurt);
                            return;
                        }
                    }
                }

                bool passedTarget = (_facingDir > 0 && pos.x >= _specialDashTargetX) || (_facingDir < 0 && pos.x <= _specialDashTargetX);
                if (_specialStateTimer <= 0f || passedTarget)
                {
                    _attackCooldownTimer = _attackCooldown * 0.7f;
                    EnterState(MonsterState.Idle);
                }
                return;
            }

            if (_specialGimmick == SpecialGimmick.GoblinTumbleAmbush)
            {
                // 앞구르기로 빠르게 파고든 뒤 마지막 프레임 구간에서 기습 찌르기!
                pos.x = Mathf.MoveTowards(pos.x, _specialDashTargetX, _specialDashSpeed * dt);
                transform.position = pos;

                if (!_attackDealtDamage && _specialStateTimer <= 0.18f && _player != null && _player.CurrentHp > 0 && !_player.IsInputLocked)
                {
                    float dx = _player.transform.position.x - pos.x;
                    if (Mathf.Abs(dx) > 0.02f)
                    {
                        _facingDir = dx >= 0f ? 1 : -1;
                        _spriteRenderer.flipX = _facingDir < 0;
                    }
                    float dist = Mathf.Abs(dx);
                    float dy = Mathf.Abs(_player.transform.position.y - pos.y);
                    if (dist <= _attackRange + 0.35f && dy <= 1.6f)
                    {
                        _attackDealtDamage = true;
                        _player.TakeDamage(Mathf.RoundToInt(_attackPower * 1.15f), pos.x);
                        if (_player.LastHitWasParried)
                        {
                            _isSuperArmorActive = false;
                            _attackCooldownTimer = _attackCooldown;
                            EnterState(MonsterState.Hurt);
                            return;
                        }
                    }
                }

                if (_specialStateTimer <= 0f)
                {
                    // 공격 직후 뒤로 재빠르게 빠지는 히트 앤 런 백스텝!
                    BeginGoblinBackstep();
                }
                return;
            }

            if (_specialGimmick == SpecialGimmick.MushroomArmorSpore)
            {
                // 슈퍼아머 박치기 전진 + 넉백
                pos.x += _facingDir * _specialDashSpeed * dt;
                transform.position = pos;

                if (!_attackDealtDamage && _specialStateTimer <= 0.22f)
                {
                    _attackDealtDamage = true;

                    if (_player != null && _player.CurrentHp > 0 && !_player.IsInputLocked)
                    {
                        float dist = Mathf.Abs(_player.transform.position.x - pos.x);
                        float dy = Mathf.Abs(_player.transform.position.y - pos.y);
                        if (dist <= _attackRange + 0.45f && dy <= 1.85f)
                        {
                            int dmg = Mathf.RoundToInt(_attackPower * 1.20f);
                            _player.TakeDamage(dmg, pos.x);
                            if (_player.LastHitWasParried)
                            {
                                _isSuperArmorActive = false;
                                _attackCooldownTimer = _attackCooldown;
                                EnterState(MonsterState.Hurt);
                                return;
                            }
                            int knockDir = (_player.transform.position.x >= pos.x) ? 1 : -1;
                            _player.ApplyKnockback(knockDir, 9.2f, 3.0f);
                        }
                    }
                }

                if (_specialStateTimer <= 0f)
                {
                    _isSuperArmorActive = false;
                    _attackCooldownTimer = _attackCooldown;
                    EnterState(MonsterState.Idle);
                }
            }
        }

        private void BeginGoblinBackstep()
        {
            if (_player != null)
            {
                _facingDir = (_player.transform.position.x >= transform.position.x) ? 1 : -1;
                if (_spriteRenderer != null)
                {
                    _spriteRenderer.flipX = _facingDir < 0;
                }
            }
            _specialStateTimer = 0.34f;
            _attackCooldownTimer = _attackCooldown * 0.85f;
            EnterState(MonsterState.Backstep);
        }

        private void UpdateBackstep(float dt)
        {
            _specialStateTimer -= dt;
            Vector3 pos = transform.position;
            pos.x -= _facingDir * (_moveSpeed * 1.65f) * dt;
            transform.position = pos;

            if (_specialStateTimer <= 0f)
            {
                EnterState(MonsterState.Idle);
            }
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
                case MonsterState.Backstep:
                case MonsterState.Move: return _moveFrames;
                case MonsterState.BossCast:
                case MonsterState.SpecialWindup:
                case MonsterState.SpecialDash:
                    return (_specialAttackFrames != null && _specialAttackFrames.Length > 0) ? _specialAttackFrames : _attackFrames;
                case MonsterState.BossTeleportOut:
                case MonsterState.BossTeleportIn:
                    return _deathFrames;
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

            float activeFrameDur = (_state == MonsterState.SwoopDive || _state == MonsterState.AscendingToSky || _state == MonsterState.SpecialDash || _state == MonsterState.BossTeleportOut || _state == MonsterState.BossTeleportIn)
                ? (_frameDuration * 0.58f)
                : (IsBossPhase2 && _state == MonsterState.Attack ? _frameDuration * 0.82f : _frameDuration);
            _frameTimer += dt;
            if (_frameTimer < activeFrameDur)
            {
                return;
            }
            _frameTimer -= activeFrameDur;

            if (_state == MonsterState.BossTeleportIn)
            {
                _frameIndex--;
                if (_frameIndex < 0)
                {
                    _frameIndex = 0;
                    if (_collider != null)
                    {
                        _collider.enabled = true;
                    }

                    if (_isBossPhaseTransitioning)
                    {
                        _isBossPhaseTransitioning = false;
                        _bossPhase2Active = true;
                        _isSuperArmorActive = false;
                        _bossTeleportCooldownTimer = 4.5f;
                        _specialCooldownTimer = 0f;
                        _attackCooldownTimer = 0.45f;
                        if (_player != null)
                        {
                            _facingDir = (_player.transform.position.x >= transform.position.x) ? 1 : -1;
                            ApplyFacingFlip();
                            _player.TriggerCameraShake(0.20f, 0.28f, false);
                        }
                        BeginBossCastSpell();
                        return;
                    }

                    _isSuperArmorActive = true;
                    // 순간이동 등장 직후 즉시 낫 내려베기 또는 사신 손 소환 연계!
                    if (_player != null && Mathf.Abs(_player.transform.position.x - transform.position.x) <= _attackRange + 0.5f)
                    {
                        EnterState(MonsterState.Attack);
                    }
                    else
                    {
                        BeginBossCastSpell();
                    }
                    return;
                }
                _spriteRenderer.sprite = frames[_frameIndex];
                return;
            }

            _frameIndex++;

            if (_state == MonsterState.BossTeleportOut)
            {
                if (_frameIndex >= frames.Length)
                {
                    CompleteBossTeleportRelocation();
                    return;
                }
                _spriteRenderer.sprite = frames[_frameIndex];
                return;
            }

            if (_state == MonsterState.BossCast)
            {
                // Cast 애니메이션 5번째 프레임(손을 위로 들어 균열을 여는 순간)에 플레이어 머리 위 사신의 손 포탈 소환!
                int castTriggerFrame = Mathf.Clamp(5, 1, frames.Length - 1);
                if (!_attackDealtDamage && _frameIndex >= castTriggerFrame)
                {
                    _attackDealtDamage = true;
                    SpawnBossSpellPortalAbovePlayer();
                    // 2페이즈(HP 50% 이하)에서는 플레이어를 추적하며 3연속 사신 손 포탈 폭격!
                    _bossPortalsRemaining = IsBossPhase2 ? 2 : 0;
                    _bossPortalSpawnTimer = 0.52f;
                }

                if (_frameIndex >= frames.Length)
                {
                    _isSuperArmorActive = false;
                    _attackCooldownTimer = IsBossPhase2 ? (_attackCooldown * 0.65f) : (_attackCooldown * 0.85f);
                    EnterState(MonsterState.Idle);
                    return;
                }
                _spriteRenderer.sprite = frames[_frameIndex];
                return;
            }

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
                    _isSuperArmorActive = false;
                    if (_specialGimmick == SpecialGimmick.GoblinTumbleAmbush)
                    {
                        BeginGoblinBackstep();
                    }
                    else
                    {
                        _attackCooldownTimer = IsBossPhase2 ? (_attackCooldown * 0.75f) : _attackCooldown;
                        EnterState(MonsterState.Idle);
                    }
                    return;
                }
            }
            else if (_state == MonsterState.SpecialWindup)
            {
                if (_specialGimmick == SpecialGimmick.MushroomArmorSpore)
                {
                    // Attack2 앞부분(머리 뒤로 젖히며 입 벌리는 예고 프레임 0~4)에서 대기
                    int maxWindupFrame = Mathf.Min(4, frames.Length - 1);
                    if (_frameIndex > maxWindupFrame)
                    {
                        _frameIndex = maxWindupFrame;
                    }
                }
                else
                {
                    _frameIndex %= frames.Length;
                }
            }
            else if (_state == MonsterState.SpecialDash)
            {
                if (_specialGimmick == SpecialGimmick.FlyingEyeSpinDash)
                {
                    // Attack2 후반 회전 프레임(4~7) 루프
                    if (frames.Length >= 8)
                    {
                        _frameIndex = 4 + ((_frameIndex - 4) % 4);
                    }
                    else
                    {
                        _frameIndex %= frames.Length;
                    }
                }
                else
                {
                    if (_frameIndex >= frames.Length)
                    {
                        _frameIndex = frames.Length - 1;
                    }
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
                _player.TakeDamage(_attackPower, transform.position.x);
                if (_player.LastHitWasParried)
                {
                    _isSuperArmorActive = false;
                    _attackCooldownTimer = IsBossPhase2 ? (_attackCooldown * 0.75f) : _attackCooldown;
                    if (!IsInvincible)
                    {
                        EnterState(MonsterState.Hurt);
                    }
                }
                else if (IsBoss && !_player.IsParryCountering)
                {
                    int knockDir = (_player.transform.position.x >= transform.position.x) ? 1 : -1;
                    _player.ApplyKnockback(knockDir, 8.8f, 2.8f);
                }
            }
        }

        public void TakeDamage(int damage, float hitstopDuration = 0.065f)
        {
            if (IsDead || _state == MonsterState.HiddenInSky || IsInvincible || damage <= 0)
            {
                return;
            }

            ClearHitstopVisualOffset();
            GameAudioManager.Instance?.PlayHitSfx(false);

            if (IsBoss && !_bossPhase2Active && !_isBossPhaseTransitioning)
            {
                int phase2Threshold = _maxHp / 2;
                if (_currentHp - damage <= phase2Threshold)
                {
                    _currentHp = phase2Threshold;
                    float transitionHitstop = Mathf.Max(0.05f, Mathf.Min(hitstopDuration, 0.08f));
                    _hitstopDuration = transitionHitstop;
                    _hitstopTimer = transitionHitstop;
                    _flashTimer = transitionHitstop + 0.08f;
                    BeginBossPhaseTransitionTeleport();
                    return;
                }
            }

            _currentHp = Mathf.Max(0, _currentHp - damage);
            bool killed = _currentHp <= 0;

            float finalHitstop = killed ? Mathf.Max(hitstopDuration, 0.125f) : Mathf.Max(0.04f, hitstopDuration);
            _hitstopDuration = finalHitstop;
            _hitstopTimer = finalHitstop;
            _flashTimer = finalHitstop + 0.055f;

            if (killed)
            {
                _isSuperArmorActive = false;
                _bossPortalsRemaining = 0;
                if (IsBoss)
                {
                    ClearActiveBossPortals();
                }
                if (_collider != null)
                {
                    _collider.enabled = false;
                }
                if (_player != null)
                {
                    _player.AddGold(_goldReward);
                    _player.NotifyMonsterKilled(this);
                }

                if (IsFlyingUnit && transform.position.y > _groundDeathY + 0.02f)
                {
                    _fallVelocityY = 1.8f;
                    EnterState(MonsterState.FallingDead);
                }
                else
                {
                    if (IsFlyingUnit)
                    {
                        Vector3 pos = transform.position;
                        pos.y = _groundDeathY;
                        transform.position = pos;
                    }
                    EnterState(MonsterState.Dead);
                }
                return;
            }

            if (IsBoss)
            {
                _bossConsecutiveHitsTaken++;
            }

            // 슈퍼아머 상태에서는 피격 경직(Hurt)에 걸리지 않고 공격 동작을 그대로 밀고 나감!
            if (_isSuperArmorActive)
            {
                return;
            }

            EnterState(MonsterState.Hurt);
        }

        private void OnGUI()
        {
            if (_player == null || _player.IsInputLocked || _player.IsTitleScreenOpen || _player.IsEndingScreenOpen)
            {
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
            }

            if (IsBoss)
            {
                if (!IsDead && (Mathf.Abs(_player.transform.position.x - transform.position.x) <= _aggroRange + 4.5f || _isBossPhaseTransitioning || _bossPhase2Active))
                {
                    DrawBossTopHealthBar();
                }
                return;
            }

            if (IsDead || _state == MonsterState.HiddenInSky || _currentHp >= _maxHp)
            {
                return;
            }

            float barWorldY = IsFlyingUnit ? (transform.position.y + 0.55f) : -0.65f;
            Vector3 worldPos = new Vector3(transform.position.x - _shakeOffsetX, barWorldY, 0f);
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f)
            {
                return;
            }

            float barW = 54f;
            float barH = 7f;
            float sx = screenPos.x - barW * 0.5f;
            float sy = Screen.height - screenPos.y - barH * 0.5f;

            Color prev = GUI.color;
            GUI.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);
            GUI.DrawTexture(new Rect(sx - 1f, sy - 1f, barW + 2f, barH + 2f), _whiteTex);
            GUI.color = _isSuperArmorActive
                ? new Color(1f, 0.58f, 0.14f, 1f)
                : new Color(0.85f, 0.18f, 0.18f, 1f);
            GUI.DrawTexture(new Rect(sx, sy, barW * Mathf.Clamp01((float)_currentHp / _maxHp), barH), _whiteTex);
            GUI.color = prev;
        }

        private void DrawBossTopHealthBar()
        {
            Font activeFont = _player != null ? _player.UiFont : null;
            if (_bossTitleStyle == null)
            {
                _bossTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false
                };
                _bossTitleStyle.normal.textColor = new Color(0.96f, 0.90f, 1.0f, 1f);
            }
            if (activeFont != null && _bossTitleStyle.font != activeFont)
            {
                _bossTitleStyle.font = activeFont;
            }

            Matrix4x4 prevMatrix = GUI.matrix;
            float uiScale = Mathf.Min(Screen.width / 1120f, Screen.height / 630f);
            if (uiScale <= 0.01f)
            {
                uiScale = 1f;
            }
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

            float vw = Screen.width / uiScale;

            // 좌측 플레이어 HUD(x: 14 ~ 426)와 우측 물약 슬롯(x: vw - 266 ~ vw - 14) 사이의 빈 중앙 공간에 정확히 배치
            float leftSafeX = 438f;
            float rightSafeX = vw - 278f;
            float availableW = Mathf.Max(340f, rightSafeX - leftSafeX);
            float panelW = Mathf.Min(410f, availableW);
            float panelH = 54f;
            float px = leftSafeX + (availableW - panelW) * 0.5f;
            float py = 12f;

            Color prev = GUI.color;
            GUI.color = new Color(0.02f, 0.01f, 0.04f, 0.96f);
            GUI.DrawTexture(new Rect(px - 2f, py - 2f, panelW + 4f, panelH + 4f), _whiteTex);
            GUI.color = new Color(0.08f, 0.06f, 0.13f, 0.92f);
            GUI.DrawTexture(new Rect(px, py, panelW, panelH), _whiteTex);

            string title = _isBossPhaseTransitioning
                ? "【 " + _monsterName + " · 2페이즈 전환 (무적) 】"
                : (IsBossPhase2
                    ? "【 " + _monsterName + " · 2페이즈 】"
                    : "【 " + _monsterName + " 】");
            _bossTitleStyle.normal.textColor = _isBossPhaseTransitioning
                ? new Color(0.92f, 0.94f, 1f, 1f)
                : (IsBossPhase2
                    ? new Color(1f, 0.52f, 0.78f, 1f)
                    : new Color(0.92f, 0.85f, 1f, 1f));
            GUI.color = Color.white;
            GUI.Label(new Rect(px + 6f, py + 4f, panelW - 12f, 24f), title, _bossTitleStyle);

            float barW = panelW - 24f;
            float barH = 12f;
            float bx = px + 12f;
            float by = py + 32f;

            GUI.color = new Color(0.18f, 0.08f, 0.22f, 0.95f);
            GUI.DrawTexture(new Rect(bx - 1f, by - 1f, barW + 2f, barH + 2f), _whiteTex);

            float ratio = Mathf.Clamp01((float)_currentHp / _maxHp);
            GUI.color = _isBossPhaseTransitioning
                ? new Color(0.86f, 0.90f, 1f, 1f)
                : (_isSuperArmorActive
                    ? new Color(1f, 0.58f, 0.16f, 1f)
                    : (IsBossPhase2 ? new Color(0.82f, 0.20f, 0.68f, 1f) : new Color(0.88f, 0.16f, 0.24f, 1f)));
            GUI.DrawTexture(new Rect(bx, by, barW * ratio, barH), _whiteTex);

            GUI.color = prev;
            GUI.matrix = prevMatrix;
        }
    }
}
