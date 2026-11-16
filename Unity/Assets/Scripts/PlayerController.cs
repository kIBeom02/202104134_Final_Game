using UnityEngine;
using UnityEngine.InputSystem;

namespace GodOfPickaxe
{
    [System.Serializable]
    public struct WeaponShopItem
    {
        [SerializeField] private string _weaponName;
        [SerializeField] private Sprite _weaponSprite;
        [SerializeField] private int _attackPower;
        [SerializeField] private int _priceGold;

        public string WeaponName => _weaponName;
        public Sprite WeaponSprite => _weaponSprite;
        public int AttackPower => _attackPower;
        public int PriceGold => _priceGold;

        public WeaponShopItem(string weaponName, Sprite weaponSprite, int attackPower, int priceGold)
        {
            _weaponName = weaponName;
            _weaponSprite = weaponSprite;
            _attackPower = attackPower;
            _priceGold = priceGold;
        }
    }

    public enum PotionType
    {
        Heal,
        SpeedBoost,
        DefenseBoost
    }

    [System.Serializable]
    public struct PotionShopItem
    {
        [SerializeField] private string _potionName;
        [SerializeField] private string _effectDescription;
        [SerializeField] private Sprite _potionSprite;
        [SerializeField] private PotionType _potionType;
        [SerializeField] private int _effectValue;
        [SerializeField] private float _durationSeconds;
        [SerializeField] private int _priceGold;

        public string PotionName => _potionName;
        public string EffectDescription => _effectDescription;
        public Sprite PotionSprite => _potionSprite;
        public PotionType Type => _potionType;
        public int EffectValue => _effectValue;
        public float DurationSeconds => _durationSeconds;
        public int PriceGold => _priceGold;

        public PotionShopItem(
            string potionName,
            string effectDescription,
            Sprite potionSprite,
            PotionType potionType,
            int effectValue,
            float durationSeconds,
            int priceGold)
        {
            _potionName = potionName;
            _effectDescription = effectDescription;
            _potionSprite = potionSprite;
            _potionType = potionType;
            _effectValue = effectValue;
            _durationSeconds = durationSeconds;
            _priceGold = priceGold;
        }
    }

    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float _moveSpeed = 6.0f;
        [SerializeField] private float _dashSpeed = 10.5f;
        [SerializeField] private float _jumpForce = 12.0f;
        [SerializeField] private float _doubleTapWindow = 0.26f;
        [SerializeField] private float _groundY = -0.75f;

        [Header("Combat & Stats")]
        [SerializeField] private float _attackDuration = 0.30f;
        [SerializeField] private float _parryWindowDuration = 0.35f;
        [SerializeField] private float _parryCounterDuration = 0.69f;
        [SerializeField] private float _guardDamageReduction = 0.70f;
        [SerializeField] private int _maxHp = 100;
        [SerializeField] private int _currentHp = 100;
        [SerializeField] private int _baseDefense = 10;
        [SerializeField] private int _gold = 8933;
        [SerializeField] private float _pickaxeGauge = 0.65f;
        [SerializeField] private int _currentAttackPower = 15;
        [SerializeField] private string _currentWeaponName = "기본 흑기사 검 (Lv.1)";

        [Header("Black Knight Animator References")]
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private float _rigBaseScale = 1.0f;
        [SerializeField] private Animator _animator;
        [SerializeField] private SpriteRenderer _spriteRenderer;

        [Header("Blacksmith Weapon Shop (Stat Upgrade)")]
        [SerializeField] private Sprite _blacksmithDialoguePortrait;
        [SerializeField] private WeaponShopItem[] _topFiveWeapons;

        [Header("Merchant Potion Shop & Quickslots")]
        [SerializeField] private Sprite _merchantDialoguePortrait;
        [SerializeField] private PotionShopItem[] _merchantPotions;

        [Header("Camera Follow")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private float _cameraSmoothSpeed = 10f;
        [SerializeField] private float _cameraMinX = -5.0f;
        [SerializeField] private float _cameraMaxX = 11.5f;

        private static readonly int AnimIdleHash = Animator.StringToHash("Idle");
        private static readonly int AnimRunHash = Animator.StringToHash("Run");
        private static readonly int AnimDashRollHash = Animator.StringToHash("DashRoll");
        private static readonly int AnimJumpHash = Animator.StringToHash("Jump");
        private static readonly int AnimFallHash = Animator.StringToHash("Fall");
        private static readonly int AnimLandHash = Animator.StringToHash("Land");
        private static readonly int AnimAttack1Hash = Animator.StringToHash("Attack1");
        private static readonly int AnimAttack2Hash = Animator.StringToHash("Attack2");
        private static readonly int AnimAttack3Hash = Animator.StringToHash("Attack3");
        private static readonly int AnimAttack4Hash = Animator.StringToHash("Attack4");
        private static readonly int AnimHeavyAttack1Hash = Animator.StringToHash("HeavyAttack1");
        private static readonly int AnimHeavyAttack2Hash = Animator.StringToHash("HeavyAttack2");
        private static readonly int AnimHeavyAttack3Hash = Animator.StringToHash("HeavyAttack3");
        private static readonly int AnimWeaponArtHash = Animator.StringToHash("WeaponArt");
        private static readonly int AnimParryStartHash = Animator.StringToHash("ParryStart");
        private static readonly int AnimParryCounterHash = Animator.StringToHash("ParryCounter");
        private static readonly int AnimParryEndHash = Animator.StringToHash("ParryEnd");
        private static readonly int AnimBuffHash = Animator.StringToHash("Buff");
        private static readonly int AnimHurtHash = Animator.StringToHash("Hurt");
        private static readonly int AnimDeathHash = Animator.StringToHash("Death");
        private static readonly int ParamRunSpeedHash = Animator.StringToHash("RunSpeed");
        private static readonly int ParamIsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int ParamIsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int ParamVelocityYHash = Animator.StringToHash("VelocityY");

        private Rigidbody2D _rigidbody;
        private Camera _mainCamera;
        private bool[] _ownedWeapons;
        private int _equippedShopIndex = -1;
        private int[] _potionCounts;

        private float _horizontalInput;
        private bool _isDashing;
        private bool _isGrounded = true;
        private bool _wasGrounded = true;
        private int _facingDirection = 1;

        private float _lastLeftTapTime = -10f;
        private float _lastRightTapTime = -10f;

        private bool _isAttacking;
        private float _attackTimer;
        private int _comboIndex;
        private float _comboResetTimer;
        private float _specialSkillTimer;
        private int _activeSpecialSkillHash;
        private bool _isGuarding;
        private bool _isInputLocked;
        private float _parryWindowTimer;
        private bool _isParryCountering;
        private float _parryCounterTimer;
        private float _parryEndTimer;
        private bool _lastWasParried;
        private float _dashRollTimer;
        private float _landTimer;
        private float _buffAnimTimer;
        private float _hurtAnimTimer;
        private int _currentAnimStateHash;
        private float _lastAnimatorRunSpeed = -1f;

        private InteractableZone _currentZone;
        private SwampZone _currentSwampZone;
        private readonly Collider2D[] _hitBuffer = new Collider2D[16];
        private ZoneType _activeShopType = ZoneType.Blacksmith;
        private bool _isShowingDialogue;
        private bool _isShopOpen;
        private string _activeSpeaker = "대장장이";
        private string _activeDialogue = "어서 오게! 마음에 드는 무기를 골라 보게나!";
        private Sprite _activePortrait;
        private string _shopStatusMessage = "원하는 무기를 구매하세요";

        private float _speedBuffRemaining;
        private float _speedBuffMultiplier = 1f;
        private float _defenseBuffRemaining;
        private int _defenseBuffBonus;
        private float _toastTimer;
        private string _toastMessage = string.Empty;

        private string _cachedGoldText = "Gold: 8933";
        private int _lastDisplayedGold = -1;
        private readonly string[] _potionCountLabels = { "x0", "x0", "x0" };
        private readonly string[] _potionSlotOwnedTexts = { "보유: 0개", "보유: 0개", "보유: 0개" };
        private readonly int[] _lastDisplayedPotionCounts = { -1, -1, -1 };
        private int _lastSpeedBuffSec = -1;
        private string _cachedSpeedBuffText = string.Empty;
        private int _lastDefenseBuffSec = -1;
        private string _cachedDefenseBuffText = string.Empty;

        private Texture2D _whiteTex;
        private GUIStyle _hudLabelStyle;
        private GUIStyle _dialogueSpeakerStyle;
        private GUIStyle _dialogueBodyStyle;
        private GUIStyle _dialogueTextStyle;
        private GUIStyle _promptStyle;
        private GUIStyle _shopTitleStyle;
        private GUIStyle _shopItemStyle;
        private GUIStyle _shopButtonStyle;
        private GUIStyle _potionHotkeyStyle;
        private GUIStyle _potionCountStyle;
        private GUIStyle _buffBadgeStyle;
        private GUIStyle _toastStyle;

        public InteractableZone CurrentZone => _currentZone;
        public bool IsShowingDialogue => _isShowingDialogue;
        public bool IsShopOpen => _isShopOpen;
        public ZoneType ActiveShopType => _activeShopType;
        public int Gold => _gold;
        public int CurrentHp => _currentHp;
        public int CurrentAttackPower => _currentAttackPower;
        public string CurrentWeaponName => _currentWeaponName;
        public int CurrentComboIndex => _comboIndex;
        public bool IsUsingSpecialSkill => _specialSkillTimer > 0f;
        public int ActiveSpecialSkillHash => _activeSpecialSkillHash;
        public bool IsGuarding => _isGuarding;
        public bool IsParryWindowActive => _isGuarding && _parryWindowTimer > 0f;
        public bool IsParryCountering => _isParryCountering;
        public bool LastHitWasParried => _lastWasParried;
        public int CurrentAnimStateHash => _currentAnimStateHash;
        public int CurrentDefense => _baseDefense + (_defenseBuffRemaining > 0f ? _defenseBuffBonus : 0);
        public float CurrentSpeedMultiplier => _speedBuffRemaining > 0f ? _speedBuffMultiplier : 1f;
        public bool IsInSwamp => _currentSwampZone != null && _currentSwampZone.isActiveAndEnabled;
        public float CurrentSwampSpeedMultiplier => IsInSwamp ? _currentSwampZone.MoveSpeedMultiplier : 1f;
        public float CurrentSwampJumpMultiplier => IsInSwamp ? _currentSwampZone.JumpForceMultiplier : 1f;
        public float SpeedBuffRemaining => _speedBuffRemaining;
        public float DefenseBuffRemaining => _defenseBuffRemaining;

        public int GetPotionCount(int index)
        {
            if (_potionCounts == null || index < 0 || index >= _potionCounts.Length)
            {
                return 0;
            }
            return _potionCounts[index];
        }

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _rigidbody.gravityScale = 3.0f;
            _rigidbody.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (_cameraTransform != null)
            {
                _mainCamera = _cameraTransform.GetComponent<Camera>();
            }
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
            }

            if (_rigBaseScale <= 0f)
            {
                _rigBaseScale = 1.0f;
            }

            if (_visualRoot != null)
            {
                if (_animator == null)
                {
                    _animator = _visualRoot.GetComponentInChildren<Animator>();
                }
                if (_spriteRenderer == null)
                {
                    _spriteRenderer = _visualRoot.GetComponentInChildren<SpriteRenderer>();
                }
            }

            _activePortrait = _blacksmithDialoguePortrait;
            InitOwnedWeapons();
            InitPotionCounts();
            RefreshHudStrings();
        }

        private void InitOwnedWeapons()
        {
            int count = _topFiveWeapons != null ? _topFiveWeapons.Length : 0;
            if (_ownedWeapons == null || _ownedWeapons.Length != count)
            {
                _ownedWeapons = new bool[count];
            }
        }

        private void InitPotionCounts()
        {
            int count = _merchantPotions != null ? _merchantPotions.Length : 0;
            if (_potionCounts == null || _potionCounts.Length != count)
            {
                _potionCounts = new int[count];
            }
        }

        public void SetBlacksmithDialoguePortrait(Sprite portrait)
        {
            _blacksmithDialoguePortrait = portrait;
            _activePortrait = portrait;
        }

        public void SetMerchantSettings(Sprite portrait, PotionShopItem[] potions)
        {
            _merchantDialoguePortrait = portrait;
            _merchantPotions = potions;
            InitPotionCounts();
            RefreshHudStrings();
        }

        public bool IsInputLocked => _isInputLocked;

        public void SetInputLocked(bool locked)
        {
            _isInputLocked = locked;
            if (!locked)
            {
                return;
            }
            _horizontalInput = 0f;
            _isDashing = false;
            _dashRollTimer = 0f;
            _isAttacking = false;
            _isGuarding = false;
            _parryWindowTimer = 0f;
            _isShopOpen = false;
            _isShowingDialogue = false;
        }

        public void SetCameraMaxX(float maxX)
        {
            _cameraMaxX = maxX;
        }

        public void TeleportTo(Vector2 position)
        {
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _currentZone = null;
            _currentSwampZone = null;
            _facingDirection = 1;
            if (_visualRoot != null)
            {
                _visualRoot.localScale = new Vector3(_rigBaseScale, _rigBaseScale, 1f);
            }
            if (_cameraTransform != null)
            {
                Vector3 camPos = _cameraTransform.position;
                _cameraTransform.position = new Vector3(Mathf.Clamp(position.x, _cameraMinX, _cameraMaxX), camPos.y, camPos.z);
            }
        }

        public void SetupBlackKnightVisuals(
            Transform visualRoot,
            Animator animator,
            SpriteRenderer spriteRenderer,
            float rigBaseScale,
            WeaponShopItem[] topFiveWeapons,
            Transform cameraTransform)
        {
            _visualRoot = visualRoot;
            _animator = animator;
            _spriteRenderer = spriteRenderer;
            _rigBaseScale = rigBaseScale > 0f ? rigBaseScale : 1.0f;
            _topFiveWeapons = topFiveWeapons;
            _cameraTransform = cameraTransform;

            InitOwnedWeapons();
            RefreshHudStrings();
        }

        private void Update()
        {
            UpdateBuffAndToastTimers(Time.deltaTime);

            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (_isInputLocked)
            {
                _horizontalInput = 0f;
                _isDashing = false;
                UpdateAnimationAndWeapon(Time.deltaTime);
                return;
            }

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                _isShopOpen = !_isShopOpen;
                _isShowingDialogue = _isShopOpen;
                if (_isShopOpen)
                {
                    if (_currentZone != null && (_currentZone.Type == ZoneType.Blacksmith || _currentZone.Type == ZoneType.Shop))
                    {
                        _activeShopType = _currentZone.Type;
                    }
                    if (_activePortrait == null)
                    {
                        _activePortrait = _activeShopType == ZoneType.Shop
                            ? _merchantDialoguePortrait
                            : _blacksmithDialoguePortrait;
                    }
                }
            }

            if (_isShopOpen)
            {
                if (_activeShopType == ZoneType.Blacksmith)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame) BuyOrEquipWeapon(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame) BuyOrEquipWeapon(1);
                    else if (keyboard.digit3Key.wasPressedThisFrame) BuyOrEquipWeapon(2);
                    else if (keyboard.digit4Key.wasPressedThisFrame) BuyOrEquipWeapon(3);
                    else if (keyboard.digit5Key.wasPressedThisFrame) BuyOrEquipWeapon(4);
                }
                else if (_activeShopType == ZoneType.Shop)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame) BuyPotion(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame) BuyPotion(1);
                    else if (keyboard.digit3Key.wasPressedThisFrame) BuyPotion(2);
                }

                HandleShopKeyboardInput(keyboard);
            }
            else if (_isShowingDialogue)
            {
                HandleShopKeyboardInput(keyboard);
            }
            else
            {
                HandleSpecialSkillInput(keyboard);
                HandleGuardAndParryInput(keyboard);
                HandleMovementInput(keyboard);
                HandleJumpInput(keyboard);
                HandleAttackInput(keyboard);
                HandlePotionHotkeyInput(keyboard);
            }

            HandleInteractionInput(keyboard);
            UpdateAnimationAndWeapon(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (_isShopOpen || _isShowingDialogue || _isInputLocked)
            {
                _rigidbody.linearVelocity = new Vector2(0f, _rigidbody.linearVelocity.y);
                return;
            }

            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                _rigidbody.linearVelocity = new Vector2(0f, _rigidbody.linearVelocity.y);
            }
            else
            {
                float currentSpeed = (_isDashing ? _dashSpeed : _moveSpeed) * CurrentSpeedMultiplier * CurrentSwampSpeedMultiplier;
                float vx = _isAttacking ? _horizontalInput * (currentSpeed * 0.55f) : _horizontalInput * currentSpeed;
                _rigidbody.linearVelocity = new Vector2(vx, _rigidbody.linearVelocity.y);
            }

            if (transform.position.y <= _groundY && Mathf.Abs(_rigidbody.linearVelocity.y) <= 0.05f)
            {
                _isGrounded = true;
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null)
            {
                return;
            }

            float targetX = Mathf.Clamp(transform.position.x, _cameraMinX, _cameraMaxX);
            Vector3 currentPos = _cameraTransform.position;
            float nextX = Mathf.Lerp(currentPos.x, targetX, _cameraSmoothSpeed * Time.deltaTime);
            _cameraTransform.position = new Vector3(nextX, currentPos.y, currentPos.z);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (Mathf.Abs(_rigidbody.linearVelocity.y) <= 0.05f)
            {
                _isGrounded = true;
            }
        }

        private void HandleShopKeyboardInput(Keyboard keyboard)
        {
            _horizontalInput = 0f;
            _isDashing = false;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                _isShopOpen = false;
                _isShowingDialogue = false;
            }
        }

        public void SetShopOpen(bool open)
        {
            _activeShopType = ZoneType.Blacksmith;
            _isShopOpen = open;
            _isShowingDialogue = open;
            if (open)
            {
                _activePortrait = _blacksmithDialoguePortrait;
                _activeDialogue = "어서 오게! 마음에 드는 무기를 골라 보게나!";
                _shopStatusMessage = "원하는 무기를 구매하세요";
            }
        }

        public void SetMerchantShopOpen(bool open)
        {
            _activeShopType = ZoneType.Shop;
            _isShopOpen = open;
            _isShowingDialogue = open;
            if (open)
            {
                _activePortrait = _merchantDialoguePortrait;
                _activeDialogue = "어서 오게! 던전에 들어가기 전에 물약부터 챙겨 가시게!";
                _shopStatusMessage = "원하는 물약을 구매하세요";
            }
        }

        public void BuyOrEquipWeapon(int index)
        {
            InitOwnedWeapons();
            if (_topFiveWeapons == null || index < 0 || index >= _topFiveWeapons.Length)
            {
                return;
            }

            WeaponShopItem item = _topFiveWeapons[index];

            if (_ownedWeapons[index])
            {
                EquipShopWeapon(index);
                _shopStatusMessage = "[" + item.WeaponName + "] 장착 완료! (공격력 " + item.AttackPower + ")";
                _activeDialogue = "오호, [" + item.WeaponName + "]을(를) 다시 들었군!\n자네 손에 착 감기는 게 아주 든든하네!";
                return;
            }

            if (_gold < item.PriceGold)
            {
                _shopStatusMessage = "골드가 부족합니다! (필요: " + item.PriceGold + " Gold / 보유: " + _gold + " Gold)";
                _activeDialogue = "흠, 골드가 조금 모자라는구먼! (필요: " + item.PriceGold + " Gold)\n던전에서 골드를 더 모아 오게나!";
                return;
            }

            _gold -= item.PriceGold;
            _ownedWeapons[index] = true;
            EquipShopWeapon(index);
            _shopStatusMessage = "[" + item.WeaponName + "] 구매 및 장착 성공! A키로 휘둘러 보세요!";
            _activeDialogue = "허허, 보는 눈이 있군! 내가 심혈을 기울여 벼려낸 [" + item.WeaponName + "]일세!\n나가서 A키로 마음껏 휘둘러 보게!";
        }

        private void EquipShopWeapon(int index)
        {
            WeaponShopItem item = _topFiveWeapons[index];
            _equippedShopIndex = index;
            _currentWeaponName = item.WeaponName;
            _currentAttackPower = item.AttackPower;
            RefreshHudStrings();
        }

        public void BuyPotion(int index)
        {
            InitPotionCounts();
            if (_merchantPotions == null || index < 0 || index >= _merchantPotions.Length)
            {
                return;
            }

            PotionShopItem item = _merchantPotions[index];
            if (_gold < item.PriceGold)
            {
                _shopStatusMessage = "골드가 부족합니다! (필요: " + item.PriceGold + " Gold / 보유: " + _gold + " Gold)";
                _activeDialogue = "흠, 골드가 조금 모자라네! (필요: " + item.PriceGold + " Gold)\n조금 더 벌어서 다시 오시게!";
                return;
            }

            _gold -= item.PriceGold;
            _potionCounts[index]++;
            RefreshHudStrings();
            _shopStatusMessage = "[" + item.PotionName + "] 구매 완료! (보유: " + _potionCounts[index] + "개) — [" + (index + 1) + "]키로 사용";
            _activeDialogue = "고맙네! [" + item.PotionName + "]을(를) 잘 챙겨 두었네.\n전투 중 언제든 [" + (index + 1) + "]키를 눌러 마시면 된다네!";
        }

        public bool UsePotion(int index)
        {
            InitPotionCounts();
            if (_merchantPotions == null || index < 0 || index >= _merchantPotions.Length)
            {
                return false;
            }

            PotionShopItem item = _merchantPotions[index];
            if (_potionCounts[index] <= 0)
            {
                ShowToast("[" + item.PotionName + "] 보유한 물약이 없습니다! 상인에게 구매하세요.");
                return false;
            }

            switch (item.Type)
            {
                case PotionType.Heal:
                    if (_currentHp >= _maxHp)
                    {
                        ShowToast("이미 체력이 가득 차 있습니다! (HP " + _currentHp + "/" + _maxHp + ")");
                        return false;
                    }
                    _potionCounts[index]--;
                    int beforeHp = _currentHp;
                    Heal(item.EffectValue);
                    ShowToast(item.PotionName + " 사용! HP +" + (_currentHp - beforeHp));
                    break;

                case PotionType.SpeedBoost:
                    _potionCounts[index]--;
                    _speedBuffMultiplier = 1f + (item.EffectValue * 0.01f);
                    _speedBuffRemaining = item.DurationSeconds;
                    _lastSpeedBuffSec = -1;
                    ShowToast(item.PotionName + " 사용! " + Mathf.CeilToInt(item.DurationSeconds) + "초간 이동속도 +" + item.EffectValue + "%");
                    break;

                case PotionType.DefenseBoost:
                    _potionCounts[index]--;
                    _defenseBuffBonus = item.EffectValue;
                    _defenseBuffRemaining = item.DurationSeconds;
                    _lastDefenseBuffSec = -1;
                    ShowToast(item.PotionName + " 사용! " + Mathf.CeilToInt(item.DurationSeconds) + "초간 방어력 +" + item.EffectValue);
                    break;
            }

            _buffAnimTimer = 0.48f;
            RefreshHudStrings();
            RefreshBuffStringsIfNeeded();
            return true;
        }

        public void Heal(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            _currentHp = Mathf.Clamp(_currentHp + amount, 0, _maxHp);
        }

        public void AddGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            _gold += amount;
            RefreshHudStrings();
        }

        private void PerformMeleeHitbox(float range, int damage)
        {
            Vector2 hitCenter = new Vector2(transform.position.x + _facingDirection * (range * 0.55f), transform.position.y);
            int count = Physics2D.OverlapCircleNonAlloc(hitCenter, range, _hitBuffer);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitBuffer[i];
                if (col != null && col.TryGetComponent(out MonsterController monster))
                {
                    monster.TakeDamage(damage);
                }
            }
        }

        public int TakeDamage(int rawDamage)
        {
            if (rawDamage <= 0)
            {
                return 0;
            }

            if (_isParryCountering)
            {
                _lastWasParried = true;
                return 0;
            }

            if (_isGuarding && _parryWindowTimer > 0f)
            {
                _lastWasParried = true;
                TriggerParryCounter(true);
                return 0;
            }

            if (_isGuarding)
            {
                _lastWasParried = false;
                int afterDefense = Mathf.Max(1, rawDamage - CurrentDefense);
                int guardedDamage = Mathf.Max(1, Mathf.RoundToInt(afterDefense * (1f - _guardDamageReduction)));
                _currentHp = Mathf.Max(0, _currentHp - guardedDamage);
                return guardedDamage;
            }

            _lastWasParried = false;
            int finalDamage = Mathf.Max(1, rawDamage - CurrentDefense);
            _currentHp = Mathf.Max(0, _currentHp - finalDamage);
            _hurtAnimTimer = _currentHp > 0 ? 0.25f : 0f;
            return finalDamage;
        }

        public void TriggerParryCounter(bool fromEnemyHit = false)
        {
            _isGuarding = false;
            _parryWindowTimer = 0f;
            _parryEndTimer = 0f;
            _isAttacking = false;
            _isDashing = false;
            _dashRollTimer = 0f;
            _landTimer = 0f;
            _buffAnimTimer = 0f;
            _isParryCountering = true;
            _parryCounterTimer = _parryCounterDuration;
            _pickaxeGauge = Mathf.Clamp01(_pickaxeGauge + (fromEnemyHit ? 0.15f : 0.06f));

            if (_animator != null)
            {
                _currentAnimStateHash = AnimParryCounterHash;
                _animator.Play(AnimParryCounterHash, 0, 0f);
            }

            PerformMeleeHitbox(2.65f, _currentAttackPower * 2);
        }

        private void ShowToast(string message)
        {
            _toastMessage = message;
            _toastTimer = 2.4f;
        }

        private void UpdateBuffAndToastTimers(float deltaTime)
        {
            bool changed = false;

            if (_speedBuffRemaining > 0f)
            {
                _speedBuffRemaining = Mathf.Max(0f, _speedBuffRemaining - deltaTime);
                changed = true;
            }

            if (_defenseBuffRemaining > 0f)
            {
                _defenseBuffRemaining = Mathf.Max(0f, _defenseBuffRemaining - deltaTime);
                changed = true;
            }

            if (_toastTimer > 0f)
            {
                _toastTimer = Mathf.Max(0f, _toastTimer - deltaTime);
            }

            if (changed)
            {
                RefreshBuffStringsIfNeeded();
            }
        }

        private void RefreshBuffStringsIfNeeded()
        {
            if (_speedBuffRemaining > 0f)
            {
                int sec = Mathf.CeilToInt(_speedBuffRemaining);
                if (sec != _lastSpeedBuffSec)
                {
                    _lastSpeedBuffSec = sec;
                    int pct = Mathf.RoundToInt((_speedBuffMultiplier - 1f) * 100f);
                    _cachedSpeedBuffText = "이동속도 +" + pct + "% (" + sec + "초)";
                }
            }
            else if (_lastSpeedBuffSec != 0)
            {
                _lastSpeedBuffSec = 0;
                _cachedSpeedBuffText = string.Empty;
            }

            if (_defenseBuffRemaining > 0f)
            {
                int sec = Mathf.CeilToInt(_defenseBuffRemaining);
                if (sec != _lastDefenseBuffSec)
                {
                    _lastDefenseBuffSec = sec;
                    _cachedDefenseBuffText = "방어력 +" + _defenseBuffBonus + " (" + sec + "초)";
                }
            }
            else if (_lastDefenseBuffSec != 0)
            {
                _lastDefenseBuffSec = 0;
                _cachedDefenseBuffText = string.Empty;
            }
        }

        private void RefreshHudStrings()
        {
            if (_lastDisplayedGold != _gold)
            {
                _lastDisplayedGold = _gold;
                _cachedGoldText = "Gold: " + _gold;
            }

            InitPotionCounts();
            if (_potionCounts != null)
            {
                int slotCount = Mathf.Min(_potionCounts.Length, _potionCountLabels.Length);
                for (int i = 0; i < slotCount; i++)
                {
                    int c = _potionCounts[i];
                    if (_lastDisplayedPotionCounts[i] != c)
                    {
                        _lastDisplayedPotionCounts[i] = c;
                        _potionCountLabels[i] = "x" + c;
                        _potionSlotOwnedTexts[i] = "보유: " + c + "개";
                    }
                }
            }
        }

        private void HandlePotionHotkeyInput(Keyboard keyboard)
        {
            if (keyboard.digit1Key.wasPressedThisFrame) UsePotion(0);
            else if (keyboard.digit2Key.wasPressedThisFrame) UsePotion(1);
            else if (keyboard.digit3Key.wasPressedThisFrame) UsePotion(2);
        }

        private void HandleGuardAndParryInput(Keyboard keyboard)
        {
            if (_isParryCountering)
            {
                _isGuarding = false;
                _parryWindowTimer = 0f;
                return;
            }

            if (!_isGrounded)
            {
                if (_isGuarding)
                {
                    _isGuarding = false;
                    _parryWindowTimer = 0f;
                }
                return;
            }

            if (keyboard.sKey.wasPressedThisFrame || (keyboard.sKey.isPressed && !_isGuarding))
            {
                _isGuarding = true;
                _parryWindowTimer = _parryWindowDuration;
                _parryEndTimer = 0f;
                _isAttacking = false;
                _isDashing = false;
                _dashRollTimer = 0f;
                _landTimer = 0f;
                _buffAnimTimer = 0f;
                _horizontalInput = 0f;

                if (_animator != null)
                {
                    _currentAnimStateHash = AnimParryStartHash;
                    _animator.Play(AnimParryStartHash, 0, 0f);
                }
                return;
            }

            if (keyboard.sKey.isPressed)
            {
                _isGuarding = true;
                _horizontalInput = 0f;
                _isDashing = false;
                _dashRollTimer = 0f;

                if (keyboard.aKey.wasPressedThisFrame)
                {
                    TriggerParryCounter(false);
                }
            }
            else if (_isGuarding)
            {
                _isGuarding = false;
                _parryWindowTimer = 0f;
                _parryEndTimer = 0.14f;
            }
        }

        private void HandleMovementInput(Keyboard keyboard)
        {
            bool leftHeld = keyboard.leftArrowKey.isPressed;
            bool rightHeld = keyboard.rightArrowKey.isPressed;

            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                _horizontalInput = 0f;
                _isDashing = false;
                _dashRollTimer = 0f;

                if (leftHeld && !rightHeld)
                {
                    _facingDirection = -1;
                }
                else if (rightHeld && !leftHeld)
                {
                    _facingDirection = 1;
                }

                if (_visualRoot != null)
                {
                    _visualRoot.localScale = new Vector3(_facingDirection * _rigBaseScale, _rigBaseScale, 1f);
                }
                return;
            }

            bool leftDown = keyboard.leftArrowKey.wasPressedThisFrame;
            bool rightDown = keyboard.rightArrowKey.wasPressedThisFrame;
            bool wasDashing = _isDashing;

            if (leftDown)
            {
                if (Time.time - _lastLeftTapTime <= _doubleTapWindow)
                {
                    _isDashing = true;
                }
                _lastLeftTapTime = Time.time;
            }

            if (rightDown)
            {
                if (Time.time - _lastRightTapTime <= _doubleTapWindow)
                {
                    _isDashing = true;
                }
                _lastRightTapTime = Time.time;
            }

            if (leftHeld && !rightHeld)
            {
                _horizontalInput = -1f;
                _facingDirection = -1;
            }
            else if (rightHeld && !leftHeld)
            {
                _horizontalInput = 1f;
                _facingDirection = 1;
            }
            else
            {
                _horizontalInput = 0f;
                _isDashing = false;
                _dashRollTimer = 0f;
            }

            if (!wasDashing && _isDashing && _isGrounded && Mathf.Abs(_horizontalInput) > 0.01f && !_isAttacking)
            {
                _dashRollTimer = 0.34f;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localScale = new Vector3(_facingDirection * _rigBaseScale, _rigBaseScale, 1f);
            }
        }

        private void HandleJumpInput(Keyboard keyboard)
        {
            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                return;
            }

            if (keyboard.upArrowKey.wasPressedThisFrame && _isGrounded)
            {
                _isGrounded = false;
                _wasGrounded = false;
                _landTimer = 0f;
                _dashRollTimer = 0f;
                _buffAnimTimer = 0f;
                _parryEndTimer = 0f;
                _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, _jumpForce * CurrentSwampJumpMultiplier);
            }
        }

        private void HandleSpecialSkillInput(Keyboard keyboard)
        {
            if (keyboard.qKey.wasPressedThisFrame)
            {
                TriggerSpecialSkill(AnimHeavyAttack1Hash, 1.05f);
            }
            else if (keyboard.wKey.wasPressedThisFrame)
            {
                TriggerSpecialSkill(AnimHeavyAttack2Hash, 0.45f);
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                TriggerSpecialSkill(AnimHeavyAttack3Hash, 0.72f);
            }
            else if (keyboard.rKey.wasPressedThisFrame)
            {
                TriggerSpecialSkill(AnimWeaponArtHash, 1.94f);
            }
        }

        public void TriggerSpecialSkill(int animHash, float duration)
        {
            _isGuarding = false;
            _parryWindowTimer = 0f;
            _parryEndTimer = 0f;
            _isParryCountering = false;
            _parryCounterTimer = 0f;
            _isAttacking = false;
            _isDashing = false;
            _dashRollTimer = 0f;
            _landTimer = 0f;
            _buffAnimTimer = 0f;
            _horizontalInput = 0f;

            _activeSpecialSkillHash = animHash;
            _specialSkillTimer = duration;

            if (_animator != null)
            {
                _currentAnimStateHash = animHash;
                _animator.Play(animHash, 0, 0f);
            }

            float skillRange = animHash == AnimWeaponArtHash ? 3.30f : 2.75f;
            int skillDamage = animHash == AnimWeaponArtHash
                ? _currentAttackPower * 3
                : Mathf.RoundToInt(_currentAttackPower * 1.8f);
            PerformMeleeHitbox(skillRange, skillDamage);
        }

        private void HandleAttackInput(Keyboard keyboard)
        {
            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                return;
            }

            if (keyboard.aKey.isPressed && !_isAttacking)
            {
                _comboIndex = _comboResetTimer > 0f ? (_comboIndex + 1) % 4 : 0;
                _isAttacking = true;
                _attackTimer = 0f;
                _attackDuration = GetComboAttackDuration(_comboIndex);
                _comboResetTimer = _attackDuration + 0.55f;
                _dashRollTimer = 0f;
                _landTimer = 0f;
                _buffAnimTimer = 0f;
                _parryEndTimer = 0f;
                _pickaxeGauge = Mathf.Clamp01(_pickaxeGauge + 0.04f);
                PerformMeleeHitbox(2.35f, _currentAttackPower);
            }
        }

        private static float GetComboAttackDuration(int comboIndex)
        {
            switch (comboIndex)
            {
                case 0: return 0.375f;
                case 1: return 0.375f;
                case 2: return 0.455f;
                default: return 0.485f;
            }
        }

        private void HandleInteractionInput(Keyboard keyboard)
        {
            if (!keyboard.fKey.wasPressedThisFrame)
            {
                return;
            }

            if (_isShopOpen || _isShowingDialogue)
            {
                _isShopOpen = false;
                _isShowingDialogue = false;
                return;
            }

            if (_currentZone == null)
            {
                return;
            }

            _isGuarding = false;
            _parryWindowTimer = 0f;
            _isParryCountering = false;
            _parryCounterTimer = 0f;

            _activeSpeaker = _currentZone.SpeakerName;
            _activeDialogue = _currentZone.DialogueText;

            if (_currentZone.Type == ZoneType.Blacksmith)
            {
                _activeShopType = ZoneType.Blacksmith;
                _activePortrait = _currentZone.DialoguePortrait != null
                    ? _currentZone.DialoguePortrait
                    : _blacksmithDialoguePortrait;
                _isShopOpen = true;
                _isShowingDialogue = true;
                _shopStatusMessage = "원하는 무기를 구매하세요";
            }
            else if (_currentZone.Type == ZoneType.Shop)
            {
                _activeShopType = ZoneType.Shop;
                _activePortrait = _currentZone.DialoguePortrait != null
                    ? _currentZone.DialoguePortrait
                    : _merchantDialoguePortrait;
                _isShopOpen = true;
                _isShowingDialogue = true;
                _shopStatusMessage = "원하는 물약을 구매하세요";
            }
            else
            {
                _activePortrait = _currentZone.DialoguePortrait;
                _isShopOpen = false;
                _isShowingDialogue = true;
            }
        }

        private void UpdateAnimationAndWeapon(float deltaTime)
        {
            if (_comboResetTimer > 0f)
            {
                _comboResetTimer = Mathf.Max(0f, _comboResetTimer - deltaTime);
            }
            if (_specialSkillTimer > 0f)
            {
                _specialSkillTimer = Mathf.Max(0f, _specialSkillTimer - deltaTime);
            }
            if (_parryWindowTimer > 0f)
            {
                _parryWindowTimer = Mathf.Max(0f, _parryWindowTimer - deltaTime);
            }
            if (_parryCounterTimer > 0f)
            {
                _parryCounterTimer = Mathf.Max(0f, _parryCounterTimer - deltaTime);
                if (_parryCounterTimer <= 0f)
                {
                    _isParryCountering = false;
                }
            }
            if (_parryEndTimer > 0f)
            {
                _parryEndTimer = Mathf.Max(0f, _parryEndTimer - deltaTime);
            }
            if (_dashRollTimer > 0f)
            {
                _dashRollTimer = Mathf.Max(0f, _dashRollTimer - deltaTime);
            }
            if (_landTimer > 0f)
            {
                _landTimer = Mathf.Max(0f, _landTimer - deltaTime);
            }
            if (_buffAnimTimer > 0f)
            {
                _buffAnimTimer = Mathf.Max(0f, _buffAnimTimer - deltaTime);
            }
            if (_hurtAnimTimer > 0f)
            {
                _hurtAnimTimer = Mathf.Max(0f, _hurtAnimTimer - deltaTime);
            }

            if (_isGrounded && !_wasGrounded && Mathf.Abs(_horizontalInput) <= 0.01f && !_isAttacking && !_isGuarding && !_isParryCountering)
            {
                _landTimer = 0.20f;
            }
            _wasGrounded = _isGrounded;

            if (_isAttacking)
            {
                _attackTimer += deltaTime;
                if (_attackTimer >= _attackDuration)
                {
                    _isAttacking = false;
                }
            }

            if (Mathf.Abs(_horizontalInput) > 0.01f || _isAttacking || !_isGrounded || _isGuarding || _isParryCountering)
            {
                _landTimer = 0f;
                _buffAnimTimer = 0f;
                if (_isGuarding || _isParryCountering || _isAttacking || !_isGrounded)
                {
                    _parryEndTimer = 0f;
                }
            }

            if (_animator == null)
            {
                return;
            }

            bool isMoving = Mathf.Abs(_horizontalInput) > 0.01f;
            float runSpeed = (_isDashing ? 1.45f : 1.0f) * (1f + (CurrentSpeedMultiplier - 1f) * 0.6f) * CurrentSwampSpeedMultiplier;
            if (Mathf.Abs(runSpeed - _lastAnimatorRunSpeed) > 0.01f)
            {
                _lastAnimatorRunSpeed = runSpeed;
                _animator.SetFloat(ParamRunSpeedHash, runSpeed);
            }

            _animator.SetBool(ParamIsGroundedHash, _isGrounded);
            _animator.SetBool(ParamIsMovingHash, isMoving);
            _animator.SetFloat(ParamVelocityYHash, _rigidbody.linearVelocity.y);

            int targetHash = SelectTargetAnimationHash(isMoving);
            if (targetHash != _currentAnimStateHash)
            {
                _currentAnimStateHash = targetHash;
                _animator.Play(targetHash, 0, 0f);
            }
        }

        private int SelectTargetAnimationHash(bool isMoving)
        {
            if (_currentHp <= 0)
            {
                return AnimDeathHash;
            }
            if (_isParryCountering)
            {
                return AnimParryCounterHash;
            }
            if (_hurtAnimTimer > 0f)
            {
                return AnimHurtHash;
            }
            if (_isGuarding)
            {
                return AnimParryStartHash;
            }
            if (_specialSkillTimer > 0f && _activeSpecialSkillHash != 0)
            {
                return _activeSpecialSkillHash;
            }
            if (_isAttacking)
            {
                switch (_comboIndex)
                {
                    case 0: return AnimAttack1Hash;
                    case 1: return AnimAttack2Hash;
                    case 2: return AnimAttack3Hash;
                    default: return AnimAttack4Hash;
                }
            }
            if (!_isGrounded)
            {
                return _rigidbody.linearVelocity.y > 0.25f ? AnimJumpHash : AnimFallHash;
            }
            if (_dashRollTimer > 0f && isMoving)
            {
                return AnimDashRollHash;
            }
            if (isMoving)
            {
                return AnimRunHash;
            }
            if (_parryEndTimer > 0f)
            {
                return AnimParryEndHash;
            }
            if (_landTimer > 0f)
            {
                return AnimLandHash;
            }
            if (_buffAnimTimer > 0f)
            {
                return AnimBuffHash;
            }
            return AnimIdleHash;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out SwampZone swampZone))
            {
                _currentSwampZone = swampZone;
            }
            if (other.TryGetComponent(out InteractableZone zone))
            {
                _currentZone = zone;
                _activeSpeaker = zone.SpeakerName;
                _activeDialogue = zone.DialogueText;
                if (zone.DialoguePortrait != null)
                {
                    _activePortrait = zone.DialoguePortrait;
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_currentSwampZone == null && other.TryGetComponent(out SwampZone swampZone))
            {
                _currentSwampZone = swampZone;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out SwampZone swampZone) && _currentSwampZone == swampZone)
            {
                _currentSwampZone = null;
            }
            if (other.TryGetComponent(out InteractableZone zone) && _currentZone == zone)
            {
                _currentZone = null;
                _isShowingDialogue = false;
                _isShopOpen = false;
            }
        }

        private void EnsureGuiStyles()
        {
            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
            }

            if (_hudLabelStyle == null)
            {
                _hudLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold
                };
                _hudLabelStyle.normal.textColor = new Color(0.95f, 0.95f, 0.92f, 1f);
            }

            if (_dialogueSpeakerStyle == null)
            {
                _dialogueSpeakerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                _dialogueSpeakerStyle.normal.textColor = new Color(1f, 0.86f, 0.38f, 1f);
            }

            if (_dialogueBodyStyle == null)
            {
                _dialogueBodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 21,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = true
                };
                _dialogueBodyStyle.normal.textColor = new Color(0.96f, 0.96f, 0.96f, 1f);
            }

            if (_dialogueTextStyle == null)
            {
                _dialogueTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 19,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                _dialogueTextStyle.normal.textColor = new Color(0.96f, 0.94f, 0.88f, 1f);
            }

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(1f, 0.92f, 0.4f, 1f);
            }

            if (_shopTitleStyle == null)
            {
                _shopTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _shopTitleStyle.normal.textColor = new Color(1f, 0.85f, 0.35f, 1f);
            }

            if (_shopItemStyle == null)
            {
                _shopItemStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                _shopItemStyle.normal.textColor = Color.white;
            }

            if (_shopButtonStyle == null)
            {
                _shopButtonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_potionHotkeyStyle == null)
            {
                _potionHotkeyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.UpperLeft
                };
                _potionHotkeyStyle.normal.textColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            }

            if (_potionCountStyle == null)
            {
                _potionCountStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.LowerRight
                };
                _potionCountStyle.normal.textColor = Color.white;
            }

            if (_buffBadgeStyle == null)
            {
                _buffBadgeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _buffBadgeStyle.normal.textColor = Color.white;
            }

            if (_toastStyle == null)
            {
                _toastStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _toastStyle.normal.textColor = Color.white;
            }
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = prev;
        }

        private void DrawCroppedTexture(Rect targetRect, Texture tex, Rect uv)
        {
            if (tex == null)
            {
                return;
            }

            float aspect = (tex.width * uv.width) / Mathf.Max(1f, tex.height * uv.height);
            float drawH = targetRect.height;
            float drawW = drawH * aspect;
            if (drawW > targetRect.width)
            {
                drawW = targetRect.width;
                drawH = drawW / aspect;
            }

            Rect drawRect = new Rect(
                targetRect.x + (targetRect.width - drawW) * 0.5f,
                targetRect.y + (targetRect.height - drawH) * 0.5f,
                drawW,
                drawH);
            GUI.DrawTextureWithTexCoords(drawRect, tex, uv, true);
        }

        private void OnGUI()
        {
            if (_isInputLocked)
            {
                return;
            }

            EnsureGuiStyles();

            Matrix4x4 prevMatrix = GUI.matrix;
            float uiScale = Mathf.Min(Screen.width / 1120f, Screen.height / 630f);
            if (uiScale <= 0.01f)
            {
                uiScale = 1f;
            }
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));

            float vw = Screen.width / uiScale;
            float vh = Screen.height / uiScale;

            // 1. Top-Left HUD Panel (HP + Gold: 숫자)
            DrawRect(new Rect(14f, 12f, 412f, 74f), new Color(0.08f, 0.09f, 0.12f, 0.86f));
            GUI.Label(new Rect(24f, 16f, 80f, 26f), "HP", _hudLabelStyle);
            DrawRect(new Rect(66f, 22f, 340f, 14f), new Color(0.25f, 0.1f, 0.1f, 0.9f));
            float hpRatio = Mathf.Clamp01((float)_currentHp / _maxHp);
            DrawRect(new Rect(66f, 22f, 340f * hpRatio, 14f), new Color(0.85f, 0.18f, 0.18f, 1f));

            GUI.Label(new Rect(24f, 48f, 384f, 26f), _cachedGoldText, _hudLabelStyle);

            // 1-B. Top-Right Potion Quickslots [1] [2] [3]
            if (_merchantPotions != null && _merchantPotions.Length > 0)
            {
                DrawPotionQuickslotsHud(vw);
            }

            // 1-C. Active Buff Badges & Potion Usage Toast (hidden when shop modal is open)
            if (!_isShopOpen && !_isShowingDialogue)
            {
                DrawActiveBuffBadges();
                if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastMessage))
                {
                    float toastW = 540f;
                    float toastH = 38f;
                    Rect toastRect = new Rect((vw - toastW) * 0.5f, vh - 106f, toastW, toastH);
                    DrawRect(new Rect(toastRect.x - 2f, toastRect.y - 2f, toastRect.width + 4f, toastRect.height + 4f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
                    DrawRect(toastRect, new Color(0.11f, 0.12f, 0.16f, 0.94f));
                    GUI.Label(toastRect, _toastMessage, _toastStyle);
                }
            }

            // 2. Floating Overhead Interaction Prompt when standing near Blacksmith / Merchant / NPC
            if (_currentZone != null && !_isShopOpen && !_isShowingDialogue)
            {
                DrawOverheadZonePrompt(_currentZone, uiScale);
            }

            // 3. NPC Portrait + Dialogue Box + Shop Modal (Blacksmith Weapon Shop OR Merchant Potion Shop)
            if (_isShopOpen)
            {
                if (_activeShopType == ZoneType.Shop && _merchantPotions != null && _merchantPotions.Length > 0)
                {
                    DrawMerchantShopModal(vw, vh);
                }
                else if (_topFiveWeapons != null && _topFiveWeapons.Length > 0)
                {
                    DrawBlacksmithShopModal(vw, vh);
                }
            }
            else if (_isShowingDialogue)
            {
                DrawSimpleNpcDialogueModal(vw, vh);
            }

            // 4. Bottom Skill / Controls Footer Bar
            DrawRect(new Rect(0f, vh - 56f, vw, 56f), new Color(0.11f, 0.12f, 0.15f, 0.92f));
            GUI.Label(new Rect(24f, vh - 42f, 80f, 28f), "SKILL", _hudLabelStyle);
            DrawRect(new Rect(96f, vh - 34f, 240f, 14f), new Color(0.25f, 0.25f, 0.3f, 1f));
            DrawRect(new Rect(96f, vh - 34f, 240f * _pickaxeGauge, 14f), new Color(0.95f, 0.68f, 0.18f, 1f));
            GUI.Label(new Rect(350f, vh - 46f, vw - 364f, 36f), "이동: ←/→ | 점프: ↑ | 공격: A | 방어: S | 스킬: Q/W/E/R | 대화: F | 물약: 1/2/3", _promptStyle);

            GUI.matrix = prevMatrix;
        }

        private void DrawPotionQuickslotsHud(float vw)
        {
            InitPotionCounts();
            int count = Mathf.Min(3, _merchantPotions.Length);
            float slotW = 76f;
            float slotH = 60f;
            float slotGap = 8f;
            float totalW = count * slotW + (count - 1) * slotGap;
            float startX = vw - 14f - totalW;
            float startY = 12f;

            Rect panelRect = new Rect(startX - 8f, startY - 2f, totalW + 16f, slotH + 14f);
            DrawRect(new Rect(panelRect.x - 2f, panelRect.y - 2f, panelRect.width + 4f, panelRect.height + 4f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(panelRect, new Color(0.08f, 0.09f, 0.12f, 0.88f));

            Rect potionUv = new Rect(0.04f, 0.25f, 0.94f, 0.48f);

            for (int i = 0; i < count; i++)
            {
                PotionShopItem item = _merchantPotions[i];
                Rect slotRect = new Rect(startX + i * (slotW + slotGap), startY + 5f, slotW, slotH);

                bool isBuffActive =
                    (item.Type == PotionType.SpeedBoost && _speedBuffRemaining > 0f) ||
                    (item.Type == PotionType.DefenseBoost && _defenseBuffRemaining > 0f);

                Color borderColor = isBuffActive
                    ? (item.Type == PotionType.SpeedBoost ? new Color(0.24f, 0.86f, 0.36f, 1f) : new Color(0.72f, 0.42f, 0.95f, 1f))
                    : new Color(0.02f, 0.02f, 0.03f, 0.98f);

                DrawRect(new Rect(slotRect.x - 2f, slotRect.y - 2f, slotRect.width + 4f, slotRect.height + 4f), borderColor);
                DrawRect(slotRect, new Color(0.14f, 0.16f, 0.21f, 0.96f));

                if (! _isShopOpen && !_isShowingDialogue)
                {
                    if (GUI.Button(slotRect, GUIContent.none, GUIStyle.none))
                    {
                        UsePotion(i);
                    }
                }

                if (item.PotionSprite != null && item.PotionSprite.texture != null)
                {
                    Rect iconRect = new Rect(slotRect.x + 12f, slotRect.y + 6f, slotRect.width - 24f, slotRect.height - 14f);
                    DrawCroppedTexture(iconRect, item.PotionSprite.texture, potionUv);
                }

                string keyLabel = i == 0 ? "[1]" : (i == 1 ? "[2]" : "[3]");
                GUI.Label(new Rect(slotRect.x + 4f, slotRect.y + 2f, 30f, 18f), keyLabel, _potionHotkeyStyle);
                GUI.Label(new Rect(slotRect.x + 4f, slotRect.y + slotRect.height - 20f, slotRect.width - 8f, 18f), _potionCountLabels[i], _potionCountStyle);
            }
        }

        private void DrawActiveBuffBadges()
        {
            float bx = 14f;
            float by = 94f;
            float badgeW = 192f;
            float badgeH = 30f;

            if (_speedBuffRemaining > 0f)
            {
                Rect rect = new Rect(bx, by, badgeW, badgeH);
                DrawRect(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
                DrawRect(rect, new Color(0.12f, 0.30f, 0.18f, 0.94f));
                GUI.Label(rect, _cachedSpeedBuffText, _buffBadgeStyle);
                bx += badgeW + 10f;
            }

            if (_defenseBuffRemaining > 0f)
            {
                Rect rect = new Rect(bx, by, badgeW, badgeH);
                DrawRect(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
                DrawRect(rect, new Color(0.24f, 0.14f, 0.36f, 0.94f));
                GUI.Label(rect, _cachedDefenseBuffText, _buffBadgeStyle);
            }
        }

        private void DrawOverheadZonePrompt(InteractableZone zone, float uiScale)
        {
            if (_mainCamera == null)
            {
                return;
            }

            Vector3 worldPos = zone.transform.position + new Vector3(0f, 2.35f, 0f);
            Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0f)
            {
                return;
            }

            float guiX = screenPos.x / uiScale;
            float guiY = (Screen.height - screenPos.y) / uiScale;
            float boxW = 248f;
            float boxH = 36f;
            Rect boxRect = new Rect(guiX - boxW * 0.5f, guiY - boxH * 0.5f, boxW, boxH);

            DrawRect(new Rect(boxRect.x - 2f, boxRect.y - 2f, boxRect.width + 4f, boxRect.height + 4f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(boxRect, new Color(0.11f, 0.12f, 0.16f, 0.94f));
            GUI.Label(boxRect, zone.PromptMessage, _promptStyle);
        }

        private void DrawModalPortraitAndDialogue(
            float vw,
            float vh,
            Sprite fallbackPortrait,
            Rect portraitUv,
            out float rightX,
            out float rightW,
            out float shopY,
            out float shopH)
        {
            // Darken background slightly so the detailed NPC illustration & dialogue pop
            DrawRect(new Rect(0f, 0f, vw, vh - 56f), new Color(0.03f, 0.03f, 0.05f, 0.62f));

            float totalW = Mathf.Min(1070f, vw - 28f);
            float totalH = 468f;
            float startX = (vw - totalW) * 0.5f;
            float startY = (vh - 56f - totalH) * 0.5f + 22f;

            Sprite portrait = _activePortrait != null ? _activePortrait : fallbackPortrait;
            float portraitW = portrait != null ? 336f : 0f;
            float gap = portrait != null ? 10f : 0f;

            // 1. Left Column: Frameless, Larger Detailed NPC Illustration
            if (portrait != null && portrait.texture != null)
            {
                Rect imgArea = new Rect(startX - 24f, startY - 38f, portraitW + 34f, totalH + 46f);
                float aspect = (portrait.texture.width * portraitUv.width) / Mathf.Max(1f, portrait.texture.height * portraitUv.height);
                float drawH = imgArea.height;
                float drawW = drawH * aspect;
                if (drawW > imgArea.width)
                {
                    drawW = imgArea.width;
                    drawH = drawW / aspect;
                }
                Rect finalImgRect = new Rect(
                    imgArea.x + (imgArea.width - drawW) * 0.5f,
                    imgArea.y + (imgArea.height - drawH),
                    drawW,
                    drawH);
                GUI.DrawTextureWithTexCoords(finalImgRect, portrait.texture, portraitUv, true);
            }

            // 2. Right Column: Top Dialogue Window + Bottom Shop Box bounds
            rightX = startX + portraitW + gap;
            rightW = totalW - portraitW - gap;
            float dialogueH = 92f;
            shopY = startY + dialogueH + 12f;
            shopH = totalH - dialogueH - 12f;

            // 2-A. Dialogue Box (black border, dialogue line only)
            DrawRect(new Rect(rightX - 3f, startY - 3f, rightW + 6f, dialogueH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(rightX, startY, rightW, dialogueH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

            GUI.Label(new Rect(rightX + 22f, startY + 10f, rightW - 170f, dialogueH - 20f), _activeDialogue, _dialogueBodyStyle);

            if (GUI.Button(new Rect(rightX + rightW - 140f, startY + 12f, 128f, 34f), "닫기 [F/ESC]", _shopButtonStyle))
            {
                _isShopOpen = false;
                _isShowingDialogue = false;
            }

            // 2-B. Shop Box Container (black border)
            DrawRect(new Rect(rightX - 3f, shopY - 3f, rightW + 6f, shopH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(rightX, shopY, rightW, shopH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

            GUI.Label(new Rect(rightX + 12f, shopY + 10f, rightW - 24f, 28f), _shopStatusMessage, _dialogueTextStyle);
        }

        private void DrawBlacksmithShopModal(float vw, float vh)
        {
            DrawModalPortraitAndDialogue(
                vw,
                vh,
                _blacksmithDialoguePortrait,
                new Rect(0.18f, 0.0f, 0.64f, 0.94f),
                out float rightX,
                out float rightW,
                out float shopY,
                out float shopH);

            int count = Mathf.Min(5, _topFiveWeapons.Length);
            float cardGap = 10f;
            float cardW = (rightW - 28f - cardGap * (count - 1)) / count;
            float cardY = shopY + 46f;
            float cardH = shopH - 58f;
            float cardStartX = rightX + 14f;

            InitOwnedWeapons();

            for (int i = 0; i < count; i++)
            {
                WeaponShopItem item = _topFiveWeapons[i];
                float cx = cardStartX + i * (cardW + cardGap);
                bool isEquipped = (_equippedShopIndex == i);
                bool isOwned = _ownedWeapons[i];

                Color cardBg = isEquipped
                    ? new Color(0.28f, 0.24f, 0.12f, 0.96f)
                    : new Color(0.16f, 0.18f, 0.23f, 0.96f);
                DrawRect(new Rect(cx, cardY, cardW, cardH), cardBg);

                if (item.WeaponSprite != null && item.WeaponSprite.texture != null)
                {
                    Rect iconRect = new Rect(cx + 8f, cardY + 10f, cardW - 16f, 146f);
                    GUI.DrawTexture(iconRect, item.WeaponSprite.texture, ScaleMode.ScaleToFit, true);
                }

                string info = item.WeaponName + "\nATK +" + item.AttackPower + "\n" + item.PriceGold + " Gold";
                GUI.Label(new Rect(cx + 2f, cardY + 160f, cardW - 4f, 84f), info, _shopItemStyle);

                string btnText = isEquipped ? "장착중" : (isOwned ? "장착하기" : "구매");
                if (GUI.Button(new Rect(cx + 8f, cardY + cardH - 44f, cardW - 16f, 34f), btnText, _shopButtonStyle))
                {
                    BuyOrEquipWeapon(i);
                }
            }
        }

        private void DrawMerchantShopModal(float vw, float vh)
        {
            DrawModalPortraitAndDialogue(
                vw,
                vh,
                _merchantDialoguePortrait,
                new Rect(0.17f, 0.0f, 0.66f, 0.96f),
                out float rightX,
                out float rightW,
                out float shopY,
                out float shopH);

            int count = Mathf.Min(3, _merchantPotions.Length);
            float cardGap = 14f;
            float cardW = (rightW - 28f - cardGap * (count - 1)) / count;
            float cardY = shopY + 46f;
            float cardH = shopH - 58f;
            float cardStartX = rightX + 14f;
            Rect potionUv = new Rect(0.04f, 0.25f, 0.94f, 0.48f);

            InitPotionCounts();

            for (int i = 0; i < count; i++)
            {
                PotionShopItem item = _merchantPotions[i];
                float cx = cardStartX + i * (cardW + cardGap);

                DrawRect(new Rect(cx, cardY, cardW, cardH), new Color(0.16f, 0.18f, 0.23f, 0.96f));

                if (item.PotionSprite != null && item.PotionSprite.texture != null)
                {
                    Rect iconRect = new Rect(cx + 12f, cardY + 10f, cardW - 24f, 134f);
                    DrawCroppedTexture(iconRect, item.PotionSprite.texture, potionUv);
                }

                string info = item.PotionName + "\n" + item.EffectDescription + "\n" + item.PriceGold + " Gold (" + _potionSlotOwnedTexts[i] + ")";
                GUI.Label(new Rect(cx + 6f, cardY + 148f, cardW - 12f, 102f), info, _shopItemStyle);

                if (GUI.Button(new Rect(cx + 14f, cardY + cardH - 44f, cardW - 28f, 34f), "구매", _shopButtonStyle))
                {
                    BuyPotion(i);
                }
            }
        }

        private void DrawSimpleNpcDialogueModal(float vw, float vh)
        {
            float boxW = Mathf.Min(780f, vw - 40f);
            float boxH = 170f;
            float boxX = (vw - boxW) * 0.5f;
            float boxY = vh - 56f - boxH - 20f;

            DrawRect(new Rect(boxX - 3f, boxY - 3f, boxW + 6f, boxH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(boxX, boxY, boxW, boxH), new Color(0.11f, 0.12f, 0.16f, 0.96f));

            float textX = boxX + 20f;
            if (_activePortrait != null && _activePortrait.texture != null)
            {
                GUI.DrawTexture(new Rect(boxX + 12f, boxY + 12f, 140f, boxH - 24f), _activePortrait.texture, ScaleMode.ScaleToFit, true);
                textX = boxX + 168f;
            }

            GUI.Label(new Rect(textX, boxY + 14f, boxW - (textX - boxX) - 120f, 28f), _activeSpeaker, _dialogueSpeakerStyle);
            GUI.Label(new Rect(textX, boxY + 48f, boxW - (textX - boxX) - 24f, boxH - 60f), _activeDialogue, _dialogueBodyStyle);

            if (GUI.Button(new Rect(boxX + boxW - 114f, boxY + 12f, 102f, 30f), "닫기 [F/ESC]", _shopButtonStyle))
            {
                _isShowingDialogue = false;
            }
        }
    }
}
