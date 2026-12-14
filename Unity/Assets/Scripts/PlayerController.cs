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
        private struct PendingMeleeHit
        {
            public bool Active;
            public float DelayRemaining;
            public float SwordReach;
            public int Damage;
            public float Hitstop;
            public float ShakeAmplitude;
            public float ShakeDuration;
            public bool ShakeVerticalOnly;
            public bool PlayAttackSfx;
            public bool HeavyAttackSfx;
            public bool SwingSfxPlayed;
            public float SwingSfxLeadTime;
        }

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
        [SerializeField] private int _gold = 0;
        [SerializeField] private float _pickaxeGauge = 0f;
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

        [Header("Soldier Quest NPC")]
        [SerializeField] private Sprite _soldierDialoguePortrait;
        [SerializeField] private PotionShopItem[] _merchantPotions;

        [Header("Title Screen")]
        [SerializeField] private string _gameTitle = "흑기사의 여정";
        [SerializeField] private string _gameSubtitle = "DARK KNIGHT CHRONICLE";
        [SerializeField] private Font _uiFont;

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

        // Sakurai #116 (Quick Retry on Death) & BK_death leftover pixel cleanup
        private const float DeathAnimDissolveTime = 0.52f;
        private const float DeathTotalRespawnDelay = 1.35f;
        private float _deathElapsedTimer;

        // Sakurai #036, #077 (Attack Startup -> Impact Frame Synchronization)
        private readonly PendingMeleeHit[] _pendingHits = new PendingMeleeHit[6];

        // Sakurai #003, #047 (Hitstop + Attacker Micro-vibration), #103 (Camera Shake), #221 (Contrast Flash)
        private float _hitstopTimer;
        private float _hitstopDuration;
        private Vector3 _visualRootBaseLocalPos;
        private Color _spriteBaseColor = Color.white;
        private float _playerFlashTimer;
        private float _knockbackVelocityX;
        private float _cameraLogicalX;
        private float _cameraBaseY;
        private bool _cameraPositionInitialized;
        private float _cameraShakeTimer;
        private float _cameraShakeDuration;
        private float _cameraShakeAmplitude;
        private bool _cameraShakeVerticalOnly;

        public enum SoldierQuestState
        {
            NotAccepted = 0,
            InProgress = 1,
            Completed = 2
        }

        private const int SoldierQuestTargetCount = 5;
        private const int SoldierQuestRewardGold = 600;

        private InteractableZone _currentZone;
        private SwampZone _currentSwampZone;
        private readonly Collider2D[] _hitBuffer = new Collider2D[16];
        private ZoneType _activeShopType = ZoneType.Blacksmith;
        private bool _isShowingDialogue;
        private bool _isShopOpen;
        private bool _isQuestDialogueOpen;
        private bool _isPauseMenuOpen;
        private bool _isTitleScreenOpen = true;
        private bool _isEndingScreenOpen;
        private float _endingTriggerDelayTimer;
        private float _endingFadeAlpha;
        private bool _hasTitleSavePreview;
        private string _titleSavePreviewText = string.Empty;
        private int _titleSelectedIndex;
        private GUIStyle _titleMainStyle;
        private GUIStyle _titleSubStyle;
        private GUIStyle _titleBtnStyle;
        private int _initialGold;
        private int _initialAttackPower;
        private string _initialWeaponName;
        private string _lastSavedAtText = string.Empty;
        private SoldierQuestState _soldierQuestState = SoldierQuestState.NotAccepted;
        private int _soldierQuestKillCount;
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

        private string _cachedGoldText = "Gold: 0";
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
        public bool IsPauseMenuOpen => _isPauseMenuOpen;
        public bool IsTitleScreenOpen => _isTitleScreenOpen;
        public bool IsEndingScreenOpen => _isEndingScreenOpen;
        public bool IsEndingPending => _endingTriggerDelayTimer > 0f;
        public Font UiFont => _uiFont;
        public ZoneType ActiveShopType => _activeShopType;
        public SoldierQuestState CurrentSoldierQuestState => _soldierQuestState;
        public int SoldierQuestKillCount => _soldierQuestKillCount;
        public int Gold => _gold;
        public int CurrentHp => _currentHp;
        public bool IsDead => _currentHp <= 0;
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
        public bool IsInHitstop => _hitstopTimer > 0f;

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
                _cameraLogicalX = _cameraTransform.position.x;
                _cameraBaseY = _cameraTransform.position.y;
                _cameraPositionInitialized = true;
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
                _visualRootBaseLocalPos = _visualRoot.localPosition;
                if (_animator == null)
                {
                    _animator = _visualRoot.GetComponentInChildren<Animator>();
                }
                if (_spriteRenderer == null)
                {
                    _spriteRenderer = _visualRoot.GetComponentInChildren<SpriteRenderer>();
                }
            }
            if (_spriteRenderer != null)
            {
                _spriteBaseColor = _spriteRenderer.color;
            }

            _initialGold = _gold;
            _initialAttackPower = _currentAttackPower;
            _initialWeaponName = _currentWeaponName;
            _activePortrait = _blacksmithDialoguePortrait;
            InitOwnedWeapons();
            InitPotionCounts();
            RefreshHudStrings();
        }

        private void Start()
        {
            OpenTitleScreen();
        }

        public void OpenTitleScreen()
        {
            SetPauseMenuOpen(false);
            _isShopOpen = false;
            _isShowingDialogue = false;
            _isQuestDialogueOpen = false;
            _isEndingScreenOpen = false;
            _endingTriggerDelayTimer = 0f;
            _endingFadeAlpha = 0f;
            _isTitleScreenOpen = true;
            _horizontalInput = 0f;
            _isDashing = false;
            _isGuarding = false;

            StageManager stageManager = FindAnyObjectByType<StageManager>();
            if (stageManager != null && stageManager.CurrentStage != 0)
            {
                stageManager.ReturnToTownOnDeath();
            }
            TeleportTo(new Vector2(0f, -0.81f));

            RefreshTitleSavePreview();
            _titleSelectedIndex = _hasTitleSavePreview ? 0 : 1;
            GameAudioManager.Instance?.PlayTitleAndTownBgm();
        }

        private void RefreshTitleSavePreview()
        {
            if (GameSaveSystem.TryLoad(out GameSaveData data) && data != null)
            {
                _hasTitleSavePreview = true;
                _lastSavedAtText = data.savedAt ?? string.Empty;
                int unlockedStage = Mathf.Clamp(data.highestClearedStage + 2, 1, 5);
                _titleSavePreviewText = "저장 기록: " + _lastSavedAtText + "  |  Gold " + data.gold + "  |  Stage " + unlockedStage + " 해금";
            }
            else
            {
                _hasTitleSavePreview = false;
                _titleSavePreviewText = "저장된 게임 데이터가 없습니다.";
            }
        }

        private void StartContinueFromTitle()
        {
            if (!_hasTitleSavePreview)
            {
                return;
            }
            LoadGame(false);
            _isTitleScreenOpen = false;
            TeleportTo(new Vector2(0f, -0.81f));
        }

        private void StartNewGameFromTitle()
        {
            ResetSaveAndNewGame(false);
            _isTitleScreenOpen = false;
        }

        private static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDisable()
        {
            if (_isPauseMenuOpen)
            {
                _isPauseMenuOpen = false;
                Time.timeScale = 1f;
            }
        }

        public void SetPauseMenuOpen(bool open)
        {
            _isPauseMenuOpen = open;
            Time.timeScale = open ? 0f : 1f;
            if (open)
            {
                ClearPendingHits();
                _horizontalInput = 0f;
                _isDashing = false;
                _isGuarding = false;
            }
        }

        public void SaveGame(bool showToast = true)
        {
            InitOwnedWeapons();
            InitPotionCounts();

            StageManager stageManager = FindAnyObjectByType<StageManager>();
            GameSaveData data = new GameSaveData
            {
                gold = _gold,
                currentHp = Mathf.Clamp(_currentHp, 1, _maxHp),
                equippedShopIndex = _equippedShopIndex,
                ownedWeapons = _ownedWeapons != null ? (bool[])_ownedWeapons.Clone() : new bool[0],
                potionCounts = _potionCounts != null ? (int[])_potionCounts.Clone() : new int[0],
                soldierQuestState = (int)_soldierQuestState,
                soldierQuestKillCount = _soldierQuestKillCount,
                highestClearedStage = stageManager != null ? stageManager.HighestCleared : -1
            };

            if (GameSaveSystem.Save(data))
            {
                _lastSavedAtText = data.savedAt;
                if (showToast)
                {
                    ShowToast("게임이 저장되었습니다! (" + _lastSavedAtText + ")");
                }
            }
            else if (showToast)
            {
                ShowToast("저장에 실패했습니다.");
            }
        }

        public bool LoadGame(bool showToast = true)
        {
            if (!GameSaveSystem.TryLoad(out GameSaveData data) || data == null)
            {
                if (showToast)
                {
                    ShowToast("저장된 데이터가 없습니다.");
                }
                return false;
            }

            InitOwnedWeapons();
            InitPotionCounts();

            _gold = Mathf.Max(0, data.gold);
            _currentHp = Mathf.Clamp(data.currentHp > 0 ? data.currentHp : _maxHp, 1, _maxHp);
            _lastSavedAtText = data.savedAt ?? string.Empty;

            if (_ownedWeapons != null)
            {
                for (int i = 0; i < _ownedWeapons.Length; i++)
                {
                    _ownedWeapons[i] = data.ownedWeapons != null && i < data.ownedWeapons.Length && data.ownedWeapons[i];
                }
            }

            if (data.equippedShopIndex >= 0 &&
                _topFiveWeapons != null &&
                data.equippedShopIndex < _topFiveWeapons.Length &&
                _ownedWeapons != null &&
                _ownedWeapons[data.equippedShopIndex])
            {
                EquipShopWeapon(data.equippedShopIndex);
            }
            else
            {
                _equippedShopIndex = -1;
                _currentWeaponName = _initialWeaponName;
                _currentAttackPower = _initialAttackPower;
            }

            if (_potionCounts != null)
            {
                for (int i = 0; i < _potionCounts.Length; i++)
                {
                    _potionCounts[i] = (data.potionCounts != null && i < data.potionCounts.Length)
                        ? Mathf.Max(0, data.potionCounts[i])
                        : 0;
                }
            }

            _soldierQuestState = (SoldierQuestState)Mathf.Clamp(data.soldierQuestState, 0, 2);
            _soldierQuestKillCount = Mathf.Clamp(data.soldierQuestKillCount, 0, SoldierQuestTargetCount);

            StageManager stageManager = FindAnyObjectByType<StageManager>();
            if (stageManager != null)
            {
                stageManager.SetHighestClearedStage(data.highestClearedStage);
                if (showToast)
                {
                    stageManager.ReturnToTownOnDeath();
                    TeleportTo(new Vector2(0f, -0.81f));
                }
            }

            RefreshHudStrings();

            if (showToast)
            {
                SetPauseMenuOpen(false);
                ShowToast("저장 데이터를 불러왔습니다!");
            }
            return true;
        }

        public void ResetSaveAndNewGame(bool showToast = true)
        {
            GameSaveSystem.DeleteSave();
            _lastSavedAtText = string.Empty;
            _gold = _initialGold;
            _currentHp = _maxHp;
            _pickaxeGauge = 0f;
            _equippedShopIndex = -1;
            _currentWeaponName = _initialWeaponName;
            _currentAttackPower = _initialAttackPower;
            _speedBuffRemaining = 0f;
            _defenseBuffRemaining = 0f;
            _soldierQuestState = SoldierQuestState.NotAccepted;
            _soldierQuestKillCount = 0;
            ClearPendingHits();
            ClearHitstopState();
            _isAttacking = false;
            _isGuarding = false;
            _parryWindowTimer = 0f;
            _isParryCountering = false;
            _parryCounterTimer = 0f;
            _specialSkillTimer = 0f;
            _hurtAnimTimer = 0f;
            _deathElapsedTimer = 0f;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = true;
                _spriteRenderer.color = _spriteBaseColor;
            }

            InitOwnedWeapons();
            if (_ownedWeapons != null)
            {
                for (int i = 0; i < _ownedWeapons.Length; i++) _ownedWeapons[i] = false;
            }
            InitPotionCounts();
            if (_potionCounts != null)
            {
                for (int i = 0; i < _potionCounts.Length; i++) _potionCounts[i] = 0;
            }

            StageManager stageManager = FindAnyObjectByType<StageManager>();
            if (stageManager != null)
            {
                stageManager.ResetProgress();
                stageManager.ReturnToTownOnDeath();
            }

            TeleportTo(new Vector2(0f, -0.81f));
            RefreshHudStrings();
            SetPauseMenuOpen(false);
            if (showToast)
            {
                ShowToast("저장 데이터를 초기화하고 새로 시작합니다!");
            }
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
            ClearPendingHits();
            ClearHitstopState();
            _horizontalInput = 0f;
            _isDashing = false;
            _dashRollTimer = 0f;
            _isAttacking = false;
            _isGuarding = false;
            _parryWindowTimer = 0f;
            _isShopOpen = false;
            _isShowingDialogue = false;
            _isQuestDialogueOpen = false;
            SetPauseMenuOpen(false);
        }

        public void SetCameraMaxX(float maxX)
        {
            _cameraMaxX = maxX;
        }

        public void TeleportTo(Vector2 position)
        {
            ClearPendingHits();
            ClearHitstopState();
            _cameraShakeTimer = 0f;
            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.position = position;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            _currentZone = null;
            _currentSwampZone = null;
            _facingDirection = 1;
            if (_visualRoot != null)
            {
                _visualRoot.localScale = new Vector3(_rigBaseScale, _rigBaseScale, 1f);
                _visualRoot.localPosition = _visualRootBaseLocalPos;
            }
            if (_cameraTransform != null)
            {
                if (!_cameraPositionInitialized)
                {
                    _cameraBaseY = _cameraTransform.position.y;
                    _cameraPositionInitialized = true;
                }
                _cameraLogicalX = Mathf.Clamp(position.x, _cameraMinX, _cameraMaxX);
                _cameraTransform.position = new Vector3(_cameraLogicalX, _cameraBaseY, _cameraTransform.position.z);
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
            if (_visualRoot != null)
            {
                _visualRootBaseLocalPos = _visualRoot.localPosition;
            }
            _animator = animator;
            _spriteRenderer = spriteRenderer;
            if (_spriteRenderer != null)
            {
                _spriteBaseColor = _spriteRenderer.color;
            }
            _rigBaseScale = rigBaseScale > 0f ? rigBaseScale : 1.0f;
            _topFiveWeapons = topFiveWeapons;
            _cameraTransform = cameraTransform;
            if (_cameraTransform != null)
            {
                _cameraLogicalX = _cameraTransform.position.x;
                _cameraBaseY = _cameraTransform.position.y;
                _cameraPositionInitialized = true;
            }

            InitOwnedWeapons();
            RefreshHudStrings();
        }

        private void ClearPendingHits()
        {
            for (int i = 0; i < _pendingHits.Length; i++)
            {
                _pendingHits[i].Active = false;
            }
        }

        private void SchedulePendingHit(
            float delaySeconds,
            float swordReach,
            int damage,
            float hitstop,
            float shakeAmp,
            float shakeDur,
            bool shakeVerticalOnly,
            bool playAttackSfx = true,
            bool heavyAttackSfx = false,
            float swingSfxLeadTime = 0.08f)
        {
            for (int i = 0; i < _pendingHits.Length; i++)
            {
                if (!_pendingHits[i].Active)
                {
                    float clampedDelay = Mathf.Max(0f, delaySeconds);
                    bool fireSfxNow = playAttackSfx && clampedDelay <= swingSfxLeadTime;
                    if (fireSfxNow)
                    {
                        GameAudioManager.Instance?.PlayAttackSfx(heavyAttackSfx);
                    }

                    _pendingHits[i] = new PendingMeleeHit
                    {
                        Active = true,
                        DelayRemaining = clampedDelay,
                        SwordReach = swordReach,
                        Damage = damage,
                        Hitstop = hitstop,
                        ShakeAmplitude = shakeAmp,
                        ShakeDuration = shakeDur,
                        ShakeVerticalOnly = shakeVerticalOnly,
                        PlayAttackSfx = playAttackSfx,
                        HeavyAttackSfx = heavyAttackSfx,
                        SwingSfxPlayed = fireSfxNow,
                        SwingSfxLeadTime = swingSfxLeadTime
                    };
                    return;
                }
            }
        }

        private void UpdatePendingHits(float dt)
        {
            if (_hitstopTimer > 0f || IsDead)
            {
                return;
            }

            for (int i = 0; i < _pendingHits.Length; i++)
            {
                if (!_pendingHits[i].Active)
                {
                    continue;
                }

                _pendingHits[i].DelayRemaining -= dt;
                if (_pendingHits[i].PlayAttackSfx && !_pendingHits[i].SwingSfxPlayed &&
                    _pendingHits[i].DelayRemaining <= _pendingHits[i].SwingSfxLeadTime)
                {
                    _pendingHits[i].SwingSfxPlayed = true;
                    GameAudioManager.Instance?.PlayAttackSfx(_pendingHits[i].HeavyAttackSfx);
                }

                if (_pendingHits[i].DelayRemaining <= 0f)
                {
                    PendingMeleeHit hit = _pendingHits[i];
                    _pendingHits[i].Active = false;
                    PerformMeleeHitbox(
                        hit.SwordReach,
                        hit.Damage,
                        hit.Hitstop,
                        hit.ShakeAmplitude,
                        hit.ShakeDuration,
                        hit.ShakeVerticalOnly);
                }
            }
        }

        public void TriggerHitstop(float duration)
        {
            if (duration <= 0f)
            {
                return;
            }
            if (duration > _hitstopTimer)
            {
                _hitstopTimer = duration;
                _hitstopDuration = duration;
            }
            if (_animator != null)
            {
                // Sakurai #047: 攻撃側もごく微量だけ動かし続けると斬る手応えが出る
                _animator.speed = 0.04f;
            }
        }

        public void TriggerCameraShake(float amplitude, float duration, bool verticalOnly = false)
        {
            if (amplitude <= 0f || duration <= 0f)
            {
                return;
            }
            if (_cameraShakeTimer <= 0f || amplitude >= _cameraShakeAmplitude)
            {
                _cameraShakeAmplitude = amplitude;
                _cameraShakeDuration = duration;
                _cameraShakeTimer = duration;
                _cameraShakeVerticalOnly = verticalOnly;
            }
        }

        private void ClearHitstopState()
        {
            _hitstopTimer = 0f;
            _hitstopDuration = 0f;
            if (_animator != null)
            {
                _animator.speed = 1f;
            }
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _visualRootBaseLocalPos;
            }
        }

        private void UpdateHitstopAndFlash(float dt)
        {
            if (_playerFlashTimer > 0f && _spriteRenderer != null)
            {
                _playerFlashTimer = Mathf.Max(0f, _playerFlashTimer - dt);
                if (_playerFlashTimer <= 0f)
                {
                    _spriteRenderer.color = _spriteBaseColor;
                }
                else
                {
                    // Sakurai #221: 明暗を交互にして被弾やパリィ瞬間を際立たせる
                    bool bright = (Mathf.FloorToInt(Time.unscaledTime * 55f) % 2 == 0);
                    _spriteRenderer.color = bright
                        ? new Color(1f, 0.92f, 0.85f, 1f)
                        : new Color(0.32f, 0.14f, 0.18f, 1f);
                }
            }

            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - dt);
                if (_hitstopTimer <= 0f)
                {
                    ClearHitstopState();
                }
                else if (_visualRoot != null)
                {
                    // Sakurai #047: 与えた側を小さく震わせる（±0.032f → 0f 収束、当たり判定は固定してVisualRootのみ揺らす）
                    float ratio = _hitstopDuration > 0.001f ? Mathf.Clamp01(_hitstopTimer / _hitstopDuration) : 0f;
                    float sign = (Mathf.FloorToInt(Time.unscaledTime * 75f) % 2 == 0) ? 1f : -1f;
                    float offsetX = sign * 0.032f * ratio;
                    _visualRoot.localPosition = _visualRootBaseLocalPos + new Vector3(offsetX, 0f, 0f);
                }
            }
        }

        private void UpdateDeathAndRespawn(float dt)
        {
            _horizontalInput = 0f;
            _isDashing = false;
            _isAttacking = false;
            _isGuarding = false;
            _isParryCountering = false;
            _specialSkillTimer = 0f;
            _isShopOpen = false;
            _isShowingDialogue = false;
            ClearPendingHits();

            if (_animator != null && _currentAnimStateHash != AnimDeathHash)
            {
                _currentAnimStateHash = AnimDeathHash;
                _animator.speed = 1f;
                _animator.Play(AnimDeathHash, 0, 0f);
            }

            if (_hitstopTimer > 0f)
            {
                return;
            }

            _deathElapsedTimer += dt;

            // BK_death 마지막 프레임(0.53초)에 남아 있던 3개의 노란 잔여 픽셀('이상한 점')이 화면에 남지 않도록 렌더러 숨김
            if (_deathElapsedTimer >= DeathAnimDissolveTime && _spriteRenderer != null && _spriteRenderer.enabled)
            {
                _spriteRenderer.enabled = false;
            }

            // 1.35초 후 소지금의 절반을 잃고 Stage 1 마을에서 부활
            if (_deathElapsedTimer >= DeathTotalRespawnDelay)
            {
                ReviveInTownAfterDeath();
            }
        }

        private void ReviveInTownAfterDeath()
        {
            _deathElapsedTimer = 0f;
            _currentHp = _maxHp;
            _hurtAnimTimer = 0f;
            _playerFlashTimer = 0f;

            // 소지금 절반 상실
            int lostGold = _gold / 2;
            _gold -= lostGold;
            RefreshHudStrings();

            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = true;
                _spriteRenderer.color = _spriteBaseColor;
            }

            // Stage 1 (어스름 숲 마을)로 복귀
            StageManager stageManager = FindAnyObjectByType<StageManager>();
            if (stageManager != null)
            {
                stageManager.ReturnToTownOnDeath();
            }

            TeleportTo(new Vector2(-6.5f, -0.81f));

            if (_animator != null)
            {
                _animator.speed = 1f;
                _currentAnimStateHash = AnimIdleHash;
                _animator.Play(AnimIdleHash, 0, 0f);
            }

            SaveGame(false);
        }

        private void ToggleFullscreenWindowMode()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Screen.fullScreen = !Screen.fullScreen;
#else
            if (Screen.fullScreenMode != FullScreenMode.Windowed)
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
            else
            {
                int fullW = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : 1920;
                int fullH = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : 1080;
                Screen.SetResolution(fullW, fullH, FullScreenMode.FullScreenWindow);
            }
#endif
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null &&
                (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed) &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                ToggleFullscreenWindowMode();
                return;
            }

            float dt = Time.deltaTime;
            UpdateBuffAndToastTimers(Time.unscaledDeltaTime);
            UpdateHitstopAndFlash(dt);

            if (IsDead)
            {
                UpdateDeathAndRespawn(dt);
                return;
            }

            if (keyboard == null)
            {
                return;
            }

            if (_isTitleScreenOpen)
            {
                _horizontalInput = 0f;
                _isDashing = false;
                HandleTitleScreenKeyboard(keyboard);
                UpdateAnimationAndWeapon(dt);
                return;
            }

            if (_isEndingScreenOpen)
            {
                _horizontalInput = 0f;
                _isDashing = false;
                _endingFadeAlpha = Mathf.MoveTowards(_endingFadeAlpha, 1f, Time.unscaledDeltaTime * 1.4f);
                if (_endingFadeAlpha >= 0.85f &&
                    (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                {
                    OpenTitleScreen();
                }
                UpdateAnimationAndWeapon(dt);
                return;
            }

            if (_endingTriggerDelayTimer > 0f)
            {
                _endingTriggerDelayTimer -= dt;
                if (_endingTriggerDelayTimer <= 0f)
                {
                    _isEndingScreenOpen = true;
                    _endingFadeAlpha = 0f;
                    _isShopOpen = false;
                    _isShowingDialogue = false;
                    _isQuestDialogueOpen = false;
                    SetPauseMenuOpen(false);
                    ClearPendingHits();
                    GameAudioManager.Instance?.PlayTitleAndTownBgm();
                }
            }

            if (_isInputLocked)
            {
                _horizontalInput = 0f;
                _isDashing = false;
                UpdateAnimationAndWeapon(dt);
                return;
            }

            if (_isPauseMenuOpen)
            {
                _horizontalInput = 0f;
                _isDashing = false;
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    SetPauseMenuOpen(false);
                }
                else if (keyboard.f5Key.wasPressedThisFrame)
                {
                    SaveGame(true);
                }
                return;
            }

            if (_hitstopTimer > 0f)
            {
                return;
            }

            UpdatePendingHits(dt);

            if (!_isShopOpen && !_isShowingDialogue)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    SetPauseMenuOpen(true);
                    return;
                }
                if (keyboard.f5Key.wasPressedThisFrame)
                {
                    SaveGame(true);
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
            UpdateAnimationAndWeapon(dt);
        }

        private void FixedUpdate()
        {
            if (_hitstopTimer > 0f || IsDead)
            {
                _rigidbody.linearVelocity = new Vector2(0f, IsDead ? _rigidbody.linearVelocity.y : 0f);
                return;
            }

            if (_isShopOpen || _isShowingDialogue || _isInputLocked || _isPauseMenuOpen || _isTitleScreenOpen || _isEndingScreenOpen)
            {
                _knockbackVelocityX = 0f;
                _rigidbody.linearVelocity = new Vector2(0f, _rigidbody.linearVelocity.y);
                return;
            }

            if (Mathf.Abs(_knockbackVelocityX) > 0.05f)
            {
                _knockbackVelocityX = Mathf.MoveTowards(_knockbackVelocityX, 0f, 34f * Time.fixedDeltaTime);
            }
            else
            {
                _knockbackVelocityX = 0f;
            }

            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                _rigidbody.linearVelocity = new Vector2(_knockbackVelocityX * 0.45f, _rigidbody.linearVelocity.y);
            }
            else
            {
                float currentSpeed = (_isDashing ? _dashSpeed : _moveSpeed) * CurrentSpeedMultiplier * CurrentSwampSpeedMultiplier;
                float vx = _isAttacking ? _horizontalInput * (currentSpeed * 0.55f) : _horizontalInput * currentSpeed;
                _rigidbody.linearVelocity = new Vector2(vx + _knockbackVelocityX, _rigidbody.linearVelocity.y);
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

            if (!_cameraPositionInitialized)
            {
                _cameraLogicalX = _cameraTransform.position.x;
                _cameraBaseY = _cameraTransform.position.y;
                _cameraPositionInitialized = true;
            }

            float dt = Time.deltaTime;
            float targetX = Mathf.Clamp(transform.position.x, _cameraMinX, _cameraMaxX);
            _cameraLogicalX = Mathf.Lerp(_cameraLogicalX, targetX, _cameraSmoothSpeed * dt);

            float shakeX = 0f;
            float shakeY = 0f;
            if (_cameraShakeTimer > 0f)
            {
                _cameraShakeTimer = Mathf.Max(0f, _cameraShakeTimer - dt);
                // Sakurai #103: 最初に強く、徐々に収束し、小は縦揺れのみ・中〜大は横も加える
                float decay = _cameraShakeDuration > 0.001f ? Mathf.Clamp01(_cameraShakeTimer / _cameraShakeDuration) : 0f;
                float currentAmp = _cameraShakeAmplitude * decay;
                float signY = (Mathf.FloorToInt(Time.unscaledTime * 70f) % 2 == 0) ? 1f : -1f;
                shakeY = signY * currentAmp * Random.Range(0.75f, 1.0f);
                if (!_cameraShakeVerticalOnly)
                {
                    float signX = (Mathf.FloorToInt(Time.unscaledTime * 55f) % 2 == 0) ? 1f : -1f;
                    shakeX = signX * currentAmp * Random.Range(0.65f, 1.0f);
                }
            }

            Vector3 currentPos = _cameraTransform.position;
            _cameraTransform.position = new Vector3(_cameraLogicalX + shakeX, _cameraBaseY + shakeY, currentPos.z);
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
                _isQuestDialogueOpen = false;
                return;
            }

            if (_isQuestDialogueOpen && _isShowingDialogue && !_isShopOpen &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                if (_soldierQuestState == SoldierQuestState.NotAccepted)
                {
                    AcceptSoldierQuest();
                }
                else if (_soldierQuestState == SoldierQuestState.InProgress && _soldierQuestKillCount >= SoldierQuestTargetCount)
                {
                    CompleteSoldierQuest();
                }
            }
        }

        public void AcceptSoldierQuest()
        {
            if (_soldierQuestState == SoldierQuestState.NotAccepted)
            {
                _soldierQuestState = SoldierQuestState.InProgress;
                _soldierQuestKillCount = 0;
                _isShowingDialogue = false;
                _isQuestDialogueOpen = false;
                SaveGame(false);
            }
        }

        public void CompleteSoldierQuest()
        {
            if (_soldierQuestState == SoldierQuestState.InProgress && _soldierQuestKillCount >= SoldierQuestTargetCount)
            {
                _soldierQuestState = SoldierQuestState.Completed;
                AddGold(SoldierQuestRewardGold);
                _isShowingDialogue = false;
                _isQuestDialogueOpen = false;
                SaveGame(false);
                ShowToast("퀘스트 완료! 보상 +" + SoldierQuestRewardGold + " Gold");
            }
        }

        public void NotifyMonsterKilled(MonsterController monster)
        {
            if (monster == null)
            {
                return;
            }

            if (monster.IsBoss && !_isEndingScreenOpen && _endingTriggerDelayTimer <= 0f)
            {
                StageManager stageManager = FindAnyObjectByType<StageManager>();
                if (stageManager != null)
                {
                    stageManager.MarkCurrentStageCleared();
                }
                SaveGame(false);
                _endingTriggerDelayTimer = 1.35f;
                return;
            }

            if (_soldierQuestState != SoldierQuestState.InProgress)
            {
                return;
            }

            bool isStage2Monster = monster.transform.parent != null && monster.transform.parent.name == "Stage2Props";
            if (!isStage2Monster)
            {
                StageManager stageManager = FindAnyObjectByType<StageManager>();
                if (stageManager != null && stageManager.CurrentStage == 1)
                {
                    isStage2Monster = true;
                }
            }

            if (isStage2Monster && _soldierQuestKillCount < SoldierQuestTargetCount)
            {
                _soldierQuestKillCount++;
                SaveGame(false);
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
                SaveGame(false);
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
            SaveGame(false);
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
            SaveGame(false);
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
                return false;
            }

            switch (item.Type)
            {
                case PotionType.Heal:
                    if (_currentHp >= _maxHp)
                    {
                        return false;
                    }
                    _potionCounts[index]--;
                    Heal(item.EffectValue);
                    break;

                case PotionType.SpeedBoost:
                    _potionCounts[index]--;
                    _speedBuffMultiplier = 1f + (item.EffectValue * 0.01f);
                    _speedBuffRemaining = item.DurationSeconds;
                    _lastSpeedBuffSec = -1;
                    break;

                case PotionType.DefenseBoost:
                    _potionCounts[index]--;
                    _defenseBuffBonus = item.EffectValue;
                    _defenseBuffRemaining = item.DurationSeconds;
                    _lastDefenseBuffSec = -1;
                    break;
            }

            _buffAnimTimer = 0.48f;
            GameAudioManager.Instance?.PlayPotionSfx();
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

        private void PerformMeleeHitbox(
            float swordReach,
            int damage,
            float baseHitstop = 0.06f,
            float shakeAmplitude = 0.045f,
            float shakeDuration = 0.085f,
            bool shakeVerticalOnly = true)
        {
            if (IsDead)
            {
                return;
            }

            const float startOffsetFromCenter = 0.08f;
            float clampedReach = Mathf.Max(0.6f, swordReach);
            float boxWidth = clampedReach - startOffsetFromCenter;
            float boxCenterOffset = startOffsetFromCenter + boxWidth * 0.5f;

            Vector2 boxCenter = new Vector2(
                transform.position.x + _facingDirection * boxCenterOffset,
                transform.position.y - 0.08f);
            Vector2 boxSize = new Vector2(boxWidth, 1.35f);

            int count = Physics2D.OverlapBox(boxCenter, boxSize, 0f, new ContactFilter2D().NoFilter(), _hitBuffer);
            bool anyHit = false;
            bool anyKilled = false;

            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hitBuffer[i];
                if (col != null && col.TryGetComponent(out MonsterController monster) && !monster.IsDead && !monster.IsInvincible)
                {
                    float dx = (monster.transform.position.x - transform.position.x) * _facingDirection;
                    if (dx < -0.15f || dx > clampedReach + 0.30f)
                    {
                        continue;
                    }

                    anyHit = true;
                    monster.TakeDamage(damage, baseHitstop);
                    if (monster.IsDead)
                    {
                        anyKilled = true;
                    }
                }
            }

            if (anyHit)
            {
                float finalHitstop = anyKilled ? Mathf.Max(baseHitstop + 0.035f, 0.125f) : baseHitstop;
                TriggerHitstop(finalHitstop);

                float finalShakeAmp = anyKilled ? Mathf.Max(shakeAmplitude, 0.16f) : shakeAmplitude;
                float finalShakeDur = anyKilled ? Mathf.Max(shakeDuration, 0.20f) : shakeDuration;
                TriggerCameraShake(finalShakeAmp, finalShakeDur, anyKilled ? false : shakeVerticalOnly);
            }
        }

        public int TakeDamage(int rawDamage, float attackerX = float.NaN)
        {
            if (rawDamage <= 0 || IsDead || _isTitleScreenOpen || _isEndingScreenOpen || _endingTriggerDelayTimer > 0f)
            {
                _lastWasParried = false;
                return 0;
            }

            if (IsUsingSpecialSkill)
            {
                _lastWasParried = false;
                return 0;
            }

            if (_isParryCountering)
            {
                _lastWasParried = false;
                return 0;
            }

            if (_isGuarding && _parryWindowTimer > 0f)
            {
                if (!float.IsNaN(attackerX))
                {
                    _facingDirection = attackerX >= transform.position.x ? 1 : -1;
                    if (_visualRoot != null)
                    {
                        _visualRoot.localScale = new Vector3(_facingDirection * _rigBaseScale, _rigBaseScale, 1f);
                    }
                }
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
                if (_currentHp <= 0)
                {
                    _deathElapsedTimer = 0f;
                    ClearPendingHits();
                }
                GameAudioManager.Instance?.PlayGuardSfx();
                TriggerHitstop(0.045f);
                TriggerCameraShake(0.06f, 0.09f, true);
                return guardedDamage;
            }

            _lastWasParried = false;
            ClearPendingHits();
            int finalDamage = Mathf.Max(1, rawDamage - CurrentDefense);
            _currentHp = Mathf.Max(0, _currentHp - finalDamage);
            _hurtAnimTimer = _currentHp > 0 ? 0.25f : 0f;
            if (_currentHp <= 0)
            {
                _deathElapsedTimer = 0f;
            }

            // Sakurai #003, #103, #221: 被弾時のヒットストップ・画面振動・明暗フラッシュ
            GameAudioManager.Instance?.PlayHitSfx(true);
            TriggerHitstop(_currentHp <= 0 ? 0.14f : 0.07f);
            TriggerCameraShake(_currentHp <= 0 ? 0.18f : 0.12f, _currentHp <= 0 ? 0.24f : 0.15f, false);
            _playerFlashTimer = 0.14f;

            return finalDamage;
        }

        public void ApplyKnockback(int direction, float speed = 9.5f, float upwardBoost = 3.2f)
        {
            if (IsDead || _isParryCountering || IsUsingSpecialSkill || _isTitleScreenOpen || _isEndingScreenOpen || _endingTriggerDelayTimer > 0f)
            {
                return;
            }
            int dir = direction >= 0 ? 1 : -1;
            _knockbackVelocityX = dir * speed;
            if (_rigidbody != null && _isGrounded && upwardBoost > 0f && !_isGuarding)
            {
                _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, upwardBoost);
                _isGrounded = false;
            }
        }

        public void TriggerParryCounter(bool fromEnemyHit = false)
        {
            if (IsDead)
            {
                return;
            }

            ClearPendingHits();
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
            _pickaxeGauge = Mathf.Clamp01(_pickaxeGauge + (fromEnemyHit ? 0.15f : 0.04f));

            if (_animator != null)
            {
                _currentAnimStateHash = AnimParryCounterHash;
                _animator.Play(AnimParryCounterHash, 0, 0f);
            }

            if (fromEnemyHit)
            {
                _playerFlashTimer = 0.12f;
                TriggerHitstop(0.08f);
                TriggerCameraShake(0.11f, 0.14f, false);
            }

            GameAudioManager.Instance?.PlayParryAttackSfx();
            float counterReach = fromEnemyHit ? 2.85f : 2.05f;
            SchedulePendingHit(0.16f, counterReach, _currentAttackPower * 2, 0.125f, 0.15f, 0.18f, false, false);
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
                ClearPendingHits();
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
            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                return;
            }

            if (keyboard.qKey.wasPressedThisFrame)
            {
                TryTriggerSpecialSkill(AnimHeavyAttack1Hash, 1.05f, 0.30f);
            }
            else if (keyboard.wKey.wasPressedThisFrame)
            {
                TryTriggerSpecialSkill(AnimHeavyAttack2Hash, 0.45f, 0.30f);
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                TryTriggerSpecialSkill(AnimHeavyAttack3Hash, 0.72f, 0.30f);
            }
            else if (keyboard.rKey.wasPressedThisFrame)
            {
                TryTriggerSpecialSkill(AnimWeaponArtHash, 1.94f, 0.70f);
            }
        }

        private void TryTriggerSpecialSkill(int animHash, float duration, float gaugeCost)
        {
            if (IsDead)
            {
                return;
            }

            if (_pickaxeGauge + 0.0001f < gaugeCost)
            {
                return;
            }

            _pickaxeGauge = Mathf.Clamp01(_pickaxeGauge - gaugeCost);
            TriggerSpecialSkill(animHash, duration);
        }

        public void TriggerSpecialSkill(int animHash, float duration)
        {
            if (IsDead)
            {
                return;
            }

            ClearPendingHits();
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

            if (animHash == AnimHeavyAttack1Hash)
            {
                int dmg = Mathf.RoundToInt(_currentAttackPower * 1.8f);
                SchedulePendingHit(0.38f, 1.95f, dmg, 0.11f, 0.12f, 0.16f, false, true, true);
            }
            else if (animHash == AnimHeavyAttack2Hash)
            {
                int dmg = Mathf.RoundToInt(_currentAttackPower * 1.6f);
                SchedulePendingHit(0.15f, 1.80f, dmg, 0.095f, 0.105f, 0.14f, false, true, true);
            }
            else if (animHash == AnimHeavyAttack3Hash)
            {
                int dmg = Mathf.RoundToInt(_currentAttackPower * 1.9f);
                SchedulePendingHit(0.26f, 1.95f, dmg, 0.11f, 0.12f, 0.16f, false, true, true);
            }
            else if (animHash == AnimWeaponArtHash)
            {
                int totalDmg = Mathf.RoundToInt(_currentAttackPower * 3.5f);
                int hitDmg = Mathf.Max(1, Mathf.RoundToInt(_currentAttackPower * 0.7f));
                int finisherDmg = Mathf.Max(1, totalDmg - hitDmg * 3);
                SchedulePendingHit(0.17f, 2.05f, hitDmg, 0.075f, 0.09f, 0.12f, false, true, false);
                SchedulePendingHit(0.56f, 2.05f, hitDmg, 0.080f, 0.10f, 0.13f, false, true, false);
                SchedulePendingHit(0.83f, 2.05f, hitDmg, 0.085f, 0.11f, 0.14f, false, true, false);
                SchedulePendingHit(1.50f, 2.15f, finisherDmg, 0.14f, 0.17f, 0.22f, false, true, true);
            }
            else
            {
                int dmg = Mathf.RoundToInt(_currentAttackPower * 1.8f);
                SchedulePendingHit(Mathf.Min(0.25f, duration * 0.35f), 1.90f, dmg, 0.105f, 0.115f, 0.15f, false, true, true);
            }
        }

        private void HandleAttackInput(Keyboard keyboard)
        {
            if (_isGuarding || _isParryCountering || _specialSkillTimer > 0f)
            {
                return;
            }

            if (keyboard.aKey.isPressed && !_isAttacking)
            {
                ClearPendingHits();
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

                bool isComboFinisher = _comboIndex == 3;
                float hitDelay = GetComboAttackHitDelay(_comboIndex);
                float swordReach = isComboFinisher ? 1.82f : 1.62f;
                float hitstop = isComboFinisher ? 0.085f : 0.058f;
                float shakeAmp = isComboFinisher ? 0.095f : 0.045f;
                float shakeDur = isComboFinisher ? 0.13f : 0.08f;

                SchedulePendingHit(hitDelay, swordReach, _currentAttackPower, hitstop, shakeAmp, shakeDur, !isComboFinisher, true, isComboFinisher);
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

        private static float GetComboAttackHitDelay(int comboIndex)
        {
            switch (comboIndex)
            {
                case 0: return 0.11f;
                case 1: return 0.11f;
                case 2: return 0.15f;
                default: return 0.17f;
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
                _isQuestDialogueOpen = false;
                return;
            }

            if (_currentZone == null)
            {
                return;
            }

            ClearPendingHits();
            _isGuarding = false;
            _parryWindowTimer = 0f;
            _isParryCountering = false;
            _parryCounterTimer = 0f;

            _activeSpeaker = _currentZone.SpeakerName;
            _activeDialogue = _currentZone.DialogueText;
            _isQuestDialogueOpen = false;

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
            else if (_currentZone.Type == ZoneType.QuestNpc)
            {
                _activePortrait = _currentZone.DialoguePortrait != null
                    ? _currentZone.DialoguePortrait
                    : _soldierDialoguePortrait;
                _isShopOpen = false;
                _isShowingDialogue = true;
                _isQuestDialogueOpen = true;
                _shopStatusMessage = "의뢰: 다친 병사의 복수";

                if (_soldierQuestState == SoldierQuestState.NotAccepted)
                {
                    _activeDialogue = "쥐와 슬라임 때문에 다리를 잃었어...\n복수를 위해서 쥐와 슬라임 5마리를 잡아줘.";
                }
                else if (_soldierQuestState == SoldierQuestState.InProgress)
                {
                    if (_soldierQuestKillCount >= SoldierQuestTargetCount)
                    {
                        _activeDialogue = "쥐와 슬라임 5마리를 다 잡았군! 이제 한을 풀었어...\n고맙네, 보답으로 " + SoldierQuestRewardGold + " Gold를 받아주게!";
                    }
                    else
                    {
                        _activeDialogue = "쥐와 슬라임을 아직 다 잡지 못했군... (" + SoldierQuestTargetCount + "/" + _soldierQuestKillCount + ")\n복수를 위해서 쥐와 슬라임 5마리를 잡아줘.";
                    }
                }
                else
                {
                    _activeDialogue = "자네 덕분에 쥐와 슬라임에게 복수했어. 정말 고맙네!";
                }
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
                _isQuestDialogueOpen = false;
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
                Color dTextColor = new Color(0.96f, 0.94f, 0.88f, 1f);
                _dialogueTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 19,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true
                };
                _dialogueTextStyle.normal.textColor = dTextColor;
                _dialogueTextStyle.hover.textColor = dTextColor;
                _dialogueTextStyle.active.textColor = dTextColor;
                _dialogueTextStyle.focused.textColor = dTextColor;
            }

            if (_promptStyle == null)
            {
                Color promptColor = new Color(1f, 0.92f, 0.4f, 1f);
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = promptColor;
                _promptStyle.hover.textColor = promptColor;
                _promptStyle.active.textColor = promptColor;
                _promptStyle.focused.textColor = promptColor;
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

            Font prevSkinFont = GUI.skin.font;
            if (_uiFont != null)
            {
                GUI.skin.font = _uiFont;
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

            if (_isTitleScreenOpen)
            {
                DrawTitleScreen(vw, vh);
                GUI.matrix = prevMatrix;
                GUI.skin.font = prevSkinFont;
                return;
            }

            if (_isEndingScreenOpen)
            {
                DrawEndingScreen(vw, vh);
                GUI.matrix = prevMatrix;
                GUI.skin.font = prevSkinFont;
                return;
            }

            // 1. Top-Left HUD Panel (HP + Gold: 숫자)
            DrawRect(new Rect(14f, 12f, 412f, 74f), new Color(0.08f, 0.09f, 0.12f, 0.86f));
            GUI.Label(new Rect(24f, 16f, 80f, 26f), "HP", _hudLabelStyle);
            DrawRect(new Rect(66f, 22f, 340f, 14f), new Color(0.25f, 0.1f, 0.1f, 0.9f));
            float hpRatio = Mathf.Clamp01((float)_currentHp / _maxHp);
            DrawRect(new Rect(66f, 22f, 340f * hpRatio, 14f), new Color(0.85f, 0.18f, 0.18f, 1f));

            GUI.Label(new Rect(24f, 48f, 384f, 26f), _cachedGoldText, _hudLabelStyle);

            // 1-A. Quest Progress Tracker right underneath the HP/Gold Status Panel
            if (_soldierQuestState == SoldierQuestState.InProgress)
            {
                Rect qRect = new Rect(14f, 92f, 412f, 34f);
                bool readyToComplete = _soldierQuestKillCount >= SoldierQuestTargetCount;
                Color qBorder = readyToComplete
                    ? new Color(0.95f, 0.78f, 0.25f, 0.96f)
                    : new Color(0.02f, 0.02f, 0.03f, 0.96f);
                DrawRect(new Rect(qRect.x - 2f, qRect.y - 2f, qRect.width + 4f, qRect.height + 4f), qBorder);
                DrawRect(qRect, new Color(0.08f, 0.09f, 0.12f, 0.88f));

                string questText = readyToComplete
                    ? "퀘스트: 쥐와 슬라임 처치  " + SoldierQuestTargetCount + "/" + _soldierQuestKillCount + " (완료)"
                    : "퀘스트: 쥐와 슬라임 처치  " + SoldierQuestTargetCount + "/" + _soldierQuestKillCount;
                Color prevColor = GUI.color;
                GUI.color = readyToComplete ? new Color(1f, 0.88f, 0.35f, 1f) : new Color(0.96f, 0.95f, 0.88f, 1f);
                GUI.Label(new Rect(24f, 95f, 392f, 28f), questText, _hudLabelStyle);
                GUI.color = prevColor;
            }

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
            if (!IsDead && _currentZone != null && !_isShopOpen && !_isShowingDialogue && !_isPauseMenuOpen)
            {
                DrawOverheadZonePrompt(_currentZone, uiScale);
            }

            // 3. NPC Portrait + Dialogue Box + Shop Modal (Blacksmith Weapon Shop OR Merchant Potion Shop)
            if (!IsDead && _isPauseMenuOpen)
            {
                DrawPauseSaveMenuModal(vw, vh);
            }
            else if (!IsDead && _isShopOpen)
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
            else if (!IsDead && _isShowingDialogue)
            {
                if (_isQuestDialogueOpen)
                {
                    DrawSoldierQuestModal(vw, vh);
                }
                else
                {
                    DrawSimpleNpcDialogueModal(vw, vh);
                }
            }

            // 4. Bottom Skill / Controls Footer Bar
            DrawRect(new Rect(0f, vh - 56f, vw, 56f), new Color(0.11f, 0.12f, 0.15f, 0.92f));
            GUI.Label(new Rect(24f, vh - 42f, 80f, 28f), "SKILL", _hudLabelStyle);
            DrawRect(new Rect(96f, vh - 34f, 240f, 14f), new Color(0.25f, 0.25f, 0.3f, 1f));
            DrawRect(new Rect(96f, vh - 34f, 240f * _pickaxeGauge, 14f), new Color(0.95f, 0.68f, 0.18f, 1f));
            // 30%(Q/W/E) · 70%(R) 눈금선 표시
            DrawRect(new Rect(96f + 240f * 0.30f, vh - 34f, 1.5f, 14f), new Color(0.08f, 0.08f, 0.10f, 0.85f));
            DrawRect(new Rect(96f + 240f * 0.70f, vh - 34f, 1.5f, 14f), new Color(0.08f, 0.08f, 0.10f, 0.85f));
            GUI.Label(new Rect(350f, vh - 46f, vw - 364f, 36f), "이동: ←/→ | 점프: ↑ | 공격: A | 방어: S | 스킬: Q/W/E/R | 대화: F | 물약: 1/2/3 | 저장/메뉴: ESC", _promptStyle);

            GUI.matrix = prevMatrix;
            GUI.skin.font = prevSkinFont;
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

                if (!IsDead && !_isShopOpen && !_isShowingDialogue)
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
            float by = _soldierQuestState == SoldierQuestState.InProgress ? 134f : 94f;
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
            out float shopH,
            bool showLowerPanel = true)
        {
            DrawRect(new Rect(0f, 0f, vw, vh - 56f), new Color(0.03f, 0.03f, 0.05f, 0.62f));

            float totalW = Mathf.Min(1070f, vw - 28f);
            float totalH = 468f;
            float startX = (vw - totalW) * 0.5f;
            float startY = (vh - 56f - totalH) * 0.5f + 22f;

            Sprite portrait = _activePortrait != null ? _activePortrait : fallbackPortrait;
            float portraitW = portrait != null ? 336f : 0f;
            float gap = portrait != null ? 10f : 0f;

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

            rightX = startX + portraitW + gap;
            rightW = totalW - portraitW - gap;
            float dialogueH = showLowerPanel ? 108f : 152f;
            float dialogueY = showLowerPanel ? startY : (startY + totalH - dialogueH);
            shopY = dialogueY + dialogueH + 12f;
            shopH = totalH - dialogueH - 12f;

            DrawRect(new Rect(rightX - 3f, dialogueY - 3f, rightW + 6f, dialogueH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(rightX, dialogueY, rightW, dialogueH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

            GUI.Label(new Rect(rightX + 22f, dialogueY + 10f, rightW - 178f, dialogueH - 20f), _activeDialogue, _dialogueBodyStyle);

            if (GUI.Button(new Rect(rightX + rightW - 148f, dialogueY + 12f, 136f, 34f), "닫기 [F/ESC]", _shopButtonStyle))
            {
                _isShopOpen = false;
                _isShowingDialogue = false;
                _isQuestDialogueOpen = false;
            }

            if (showLowerPanel)
            {
                DrawRect(new Rect(rightX - 3f, shopY - 3f, rightW + 6f, shopH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
                DrawRect(new Rect(rightX, shopY, rightW, shopH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

                GUI.Label(new Rect(rightX + 12f, shopY + 10f, rightW - 24f, 28f), _shopStatusMessage, _dialogueTextStyle);
            }
        }

        private void DrawBlacksmithShopModal(float vw, float vh)
        {
            DrawModalPortraitAndDialogue(
                vw,
                vh,
                _blacksmithDialoguePortrait,
                new Rect(0f, 0f, 1f, 1f),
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
                new Rect(0f, 0f, 1f, 1f),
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

        private void DrawSoldierQuestModal(float vw, float vh)
        {
            bool showQuestPanel = _soldierQuestState != SoldierQuestState.Completed;

            DrawModalPortraitAndDialogue(
                vw,
                vh,
                _soldierDialoguePortrait,
                new Rect(0f, 0f, 1f, 1f),
                out float rightX,
                out float rightW,
                out float shopY,
                out float shopH,
                showQuestPanel);

            if (!showQuestPanel)
            {
                return;
            }

            float cardX = rightX + 18f;
            float cardY = shopY + 48f;
            float cardW = rightW - 36f;
            float cardH = shopH - 64f;

            DrawRect(new Rect(cardX, cardY, cardW, cardH), new Color(0.16f, 0.18f, 0.23f, 0.96f));

            string statusLine;
            if (_soldierQuestState == SoldierQuestState.NotAccepted)
            {
                statusLine = "상태: 수락 대기";
            }
            else if (_soldierQuestState == SoldierQuestState.InProgress)
            {
                statusLine = _soldierQuestKillCount >= SoldierQuestTargetCount
                    ? "진행도: " + SoldierQuestTargetCount + "/" + _soldierQuestKillCount + " (완료)"
                    : "진행도: " + SoldierQuestTargetCount + "/" + _soldierQuestKillCount;
            }
            else
            {
                statusLine = "상태: 완료됨";
            }

            string questBody =
                "목표: Stage 2 (안개 늪) 쥐와 슬라임 5마리 처치\n\n" +
                statusLine + "\n\n" +
                "보상: " + SoldierQuestRewardGold + " Gold";

            GUI.Label(new Rect(cardX + 24f, cardY + 26f, cardW - 48f, cardH - 102f), questBody, _dialogueTextStyle);

            if (_soldierQuestState == SoldierQuestState.NotAccepted)
            {
                float btnW = 240f;
                float btnH = 42f;
                if (GUI.Button(new Rect(cardX + (cardW - btnW) * 0.5f, cardY + cardH - btnH - 22f, btnW, btnH), "퀘스트 수락 [Enter]", _shopButtonStyle))
                {
                    AcceptSoldierQuest();
                }
            }
            else if (_soldierQuestState == SoldierQuestState.InProgress && _soldierQuestKillCount >= SoldierQuestTargetCount)
            {
                float btnW = 280f;
                float btnH = 42f;
                if (GUI.Button(new Rect(cardX + (cardW - btnW) * 0.5f, cardY + cardH - btnH - 22f, btnW, btnH), "퀘스트 완료 (+600G) [Enter]", _shopButtonStyle))
                {
                    CompleteSoldierQuest();
                }
            }
            else
            {
                float btnW = 200f;
                float btnH = 40f;
                if (GUI.Button(new Rect(cardX + (cardW - btnW) * 0.5f, cardY + cardH - btnH - 22f, btnW, btnH), "닫기 [F/ESC]", _shopButtonStyle))
                {
                    _isShowingDialogue = false;
                    _isQuestDialogueOpen = false;
                }
            }
        }

        private void DrawSimpleNpcDialogueModal(float vw, float vh)
        {
            float boxW = Mathf.Min(780f, vw - 40f);
            float boxH = 178f;
            float boxX = (vw - boxW) * 0.5f;
            float boxY = vh - 56f - boxH - 20f;

            DrawRect(new Rect(boxX - 3f, boxY - 3f, boxW + 6f, boxH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(boxX, boxY, boxW, boxH), new Color(0.11f, 0.12f, 0.16f, 0.96f));

            float textX = boxX + 20f;
            if (_activePortrait != null && _activePortrait.texture != null)
            {
                Texture tex = _activePortrait.texture;
                Rect r = _activePortrait.rect;
                Rect uv = new Rect(
                    r.x / Mathf.Max(1f, tex.width),
                    r.y / Mathf.Max(1f, tex.height),
                    r.width / Mathf.Max(1f, tex.width),
                    r.height / Mathf.Max(1f, tex.height));
                DrawCroppedTexture(new Rect(boxX + 16f, boxY + 14f, 128f, boxH - 28f), tex, uv);
                textX = boxX + 160f;
            }

            GUI.Label(new Rect(textX, boxY + 14f, boxW - (textX - boxX) - 160f, 28f), _activeSpeaker, _dialogueSpeakerStyle);
            GUI.Label(new Rect(textX, boxY + 46f, boxW - (textX - boxX) - 24f, boxH - 96f), _activeDialogue, _dialogueBodyStyle);

            if (GUI.Button(new Rect(boxX + boxW - 148f, boxY + 12f, 136f, 34f), "닫기 [F/ESC]", _shopButtonStyle))
            {
                _isShowingDialogue = false;
                _isQuestDialogueOpen = false;
            }

            if (_isQuestDialogueOpen)
            {
                if (_soldierQuestState == SoldierQuestState.NotAccepted)
                {
                    if (GUI.Button(new Rect(boxX + boxW - 228f, boxY + boxH - 48f, 216f, 38f), "퀘스트 수락 [Enter]", _shopButtonStyle))
                    {
                        AcceptSoldierQuest();
                    }
                }
                else if (_soldierQuestState == SoldierQuestState.InProgress && _soldierQuestKillCount >= SoldierQuestTargetCount)
                {
                    if (GUI.Button(new Rect(boxX + boxW - 276f, boxY + boxH - 48f, 264f, 38f), "퀘스트 완료 (+600G) [Enter]", _shopButtonStyle))
                    {
                        CompleteSoldierQuest();
                    }
                }
            }
        }

        private void HandleTitleScreenKeyboard(Keyboard keyboard)
        {
            if (keyboard.upArrowKey.wasPressedThisFrame)
            {
                _titleSelectedIndex = (_titleSelectedIndex + 2) % 3;
                if (_titleSelectedIndex == 0 && !_hasTitleSavePreview)
                {
                    _titleSelectedIndex = 2;
                }
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame)
            {
                _titleSelectedIndex = (_titleSelectedIndex + 1) % 3;
                if (_titleSelectedIndex == 0 && !_hasTitleSavePreview)
                {
                    _titleSelectedIndex = 1;
                }
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                if (_titleSelectedIndex == 0 && _hasTitleSavePreview)
                {
                    StartContinueFromTitle();
                }
                else if (_titleSelectedIndex == 1)
                {
                    StartNewGameFromTitle();
                }
                else if (_titleSelectedIndex == 2)
                {
                    QuitApplication();
                }
            }
        }

        private void DrawTitleScreen(float vw, float vh)
        {
            if (_titleMainStyle == null)
            {
                Color titleColor = new Color(0.98f, 0.92f, 0.76f, 1f);
                _titleMainStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 54,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleMainStyle.normal.textColor = titleColor;
                _titleMainStyle.hover.textColor = titleColor;
                _titleMainStyle.active.textColor = titleColor;
                _titleMainStyle.focused.textColor = titleColor;
            }
            if (_titleSubStyle == null)
            {
                Color subColor = new Color(0.84f, 0.72f, 0.44f, 0.95f);
                _titleSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleSubStyle.normal.textColor = subColor;
                _titleSubStyle.hover.textColor = subColor;
                _titleSubStyle.active.textColor = subColor;
                _titleSubStyle.focused.textColor = subColor;
            }
            if (_titleBtnStyle == null)
            {
                _titleBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            // Solid pure black background
            DrawRect(new Rect(0f, 0f, vw, vh), Color.black);

            // Title Header
            float titleW = 680f;
            float titleX = (vw - titleW) * 0.5f;
            float titleY = vh * 0.17f;

            DrawRect(new Rect(titleX + 120f, titleY - 12f, titleW - 240f, 2f), new Color(0.85f, 0.68f, 0.30f, 0.85f));
            DrawRect(new Rect(titleX + 120f, titleY + 104f, titleW - 240f, 2f), new Color(0.85f, 0.68f, 0.30f, 0.85f));

            GUI.Label(new Rect(titleX, titleY, titleW, 72f), _gameTitle, _titleMainStyle);
            GUI.Label(new Rect(titleX, titleY + 72f, titleW, 26f), _gameSubtitle, _titleSubStyle);

            // Menu Box (이어하기 / 새로 시작하기 / 게임 종료)
            float panelW = 360f;
            float panelH = 228f;
            float px = (vw - panelW) * 0.5f;
            float py = titleY + 138f;

            DrawRect(new Rect(px - 3f, py - 3f, panelW + 6f, panelH + 6f), new Color(0.55f, 0.42f, 0.18f, 0.90f));
            DrawRect(new Rect(px, py, panelW, panelH), new Color(0.08f, 0.09f, 0.13f, 0.94f));

            float btnW = panelW - 56f;
            float btnH = 50f;
            float btnX = px + 28f;
            float startY = py + 24f;
            float gap = 15f;

            // 1. 이어하기
            Rect continueRect = new Rect(btnX, startY, btnW, btnH);
            if (_titleSelectedIndex == 0 && _hasTitleSavePreview)
            {
                DrawRect(new Rect(continueRect.x - 3f, continueRect.y - 3f, continueRect.width + 6f, continueRect.height + 6f), new Color(0.96f, 0.78f, 0.28f, 1f));
            }
            bool prevEnabled = GUI.enabled;
            GUI.enabled = _hasTitleSavePreview;
            string continueLabel = _hasTitleSavePreview ? "이어하기" : "이어하기 (저장 없음)";
            if (GUI.Button(continueRect, continueLabel, _titleBtnStyle))
            {
                StartContinueFromTitle();
            }
            GUI.enabled = prevEnabled;

            // 2. 새로 시작하기
            Rect newGameRect = new Rect(btnX, startY + (btnH + gap), btnW, btnH);
            if (_titleSelectedIndex == 1)
            {
                DrawRect(new Rect(newGameRect.x - 3f, newGameRect.y - 3f, newGameRect.width + 6f, newGameRect.height + 6f), new Color(0.96f, 0.78f, 0.28f, 1f));
            }
            if (GUI.Button(newGameRect, "새로 시작하기", _titleBtnStyle))
            {
                StartNewGameFromTitle();
            }

            // 3. 게임 종료
            Rect quitRect = new Rect(btnX, startY + (btnH + gap) * 2f, btnW, btnH);
            if (_titleSelectedIndex == 2)
            {
                DrawRect(new Rect(quitRect.x - 3f, quitRect.y - 3f, quitRect.width + 6f, quitRect.height + 6f), new Color(0.96f, 0.78f, 0.28f, 1f));
            }
            if (GUI.Button(quitRect, "게임 종료", _titleBtnStyle))
            {
                QuitApplication();
            }

            // Save data summary line below menu
            GUI.Label(new Rect((vw - 680f) * 0.5f, py + panelH + 14f, 680f, 26f), _titleSavePreviewText, _promptStyle);

            // Bottom Controls Hint
            GUI.Label(new Rect(0f, vh - 46f, vw, 30f), "선택: ↑/↓  |  확인: Enter / 클릭", _promptStyle);
        }

        private void DrawEndingScreen(float vw, float vh)
        {
            if (_titleMainStyle == null)
            {
                Color titleColor = new Color(0.98f, 0.92f, 0.76f, 1f);
                _titleMainStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 54,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleMainStyle.normal.textColor = titleColor;
                _titleMainStyle.hover.textColor = titleColor;
                _titleMainStyle.active.textColor = titleColor;
                _titleMainStyle.focused.textColor = titleColor;
            }
            if (_titleSubStyle == null)
            {
                Color subColor = new Color(0.84f, 0.72f, 0.44f, 0.95f);
                _titleSubStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleSubStyle.normal.textColor = subColor;
                _titleSubStyle.hover.textColor = subColor;
                _titleSubStyle.active.textColor = subColor;
                _titleSubStyle.focused.textColor = subColor;
            }
            if (_titleBtnStyle == null)
            {
                _titleBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            // Smooth fade into pure black ending screen
            float a = Mathf.Clamp01(_endingFadeAlpha);
            DrawRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, a));

            if (a < 0.25f)
            {
                return;
            }

            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01((a - 0.25f) / 0.75f));

            float boxW = 720f;
            float boxX = (vw - boxW) * 0.5f;
            float centerY = vh * 0.24f;

            DrawRect(new Rect(boxX + 120f, centerY - 14f, boxW - 240f, 2f), new Color(0.85f, 0.68f, 0.30f, 0.9f));
            GUI.Label(new Rect(boxX, centerY, boxW, 74f), "ENDING", _titleMainStyle);
            GUI.Label(new Rect(boxX, centerY + 72f, boxW, 28f), "—  " + _gameTitle + "  클리어  —", _titleSubStyle);
            DrawRect(new Rect(boxX + 120f, centerY + 110f, boxW - 240f, 2f), new Color(0.85f, 0.68f, 0.30f, 0.9f));

            GUI.Label(
                new Rect(boxX, centerY + 136f, boxW, 78f),
                "죽음의 인도자를 쓰러뜨리고 어둠을 끝냈습니다.\n플레이해 주셔서 감사합니다!",
                _dialogueTextStyle);

            GUI.Label(
                new Rect(boxX, centerY + 216f, boxW, 28f),
                "최종 골드: " + _gold + " Gold  |  장착 무기: " + _currentWeaponName,
                _promptStyle);

            float btnW = 280f;
            float btnH = 52f;
            Rect btnRect = new Rect((vw - btnW) * 0.5f, centerY + 266f, btnW, btnH);
            DrawRect(new Rect(btnRect.x - 3f, btnRect.y - 3f, btnRect.width + 6f, btnRect.height + 6f), new Color(0.96f, 0.78f, 0.28f, 1f));
            if (GUI.Button(btnRect, "타이틀 화면으로 [Enter]", _titleBtnStyle))
            {
                OpenTitleScreen();
            }

            GUI.color = prevColor;
        }

        private void DrawPauseSaveMenuModal(float vw, float vh)
        {
            DrawRect(new Rect(0f, 0f, vw, vh - 56f), new Color(0.02f, 0.02f, 0.04f, 0.68f));

            float panelW = 420f;
            float panelH = 424f;
            float px = (vw - panelW) * 0.5f;
            float py = (vh - 56f - panelH) * 0.5f;

            DrawRect(new Rect(px - 3f, py - 3f, panelW + 6f, panelH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(px, py, panelW, panelH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

            GUI.Label(new Rect(px + 16f, py + 14f, panelW - 32f, 30f), "게임 메뉴", _shopTitleStyle);

            string saveInfo = !string.IsNullOrEmpty(_lastSavedAtText)
                ? "마지막 저장: " + _lastSavedAtText
                : (GameSaveSystem.HasSaveFile() ? "저장 파일이 존재합니다." : "아직 저장되지 않았습니다.");
            GUI.Label(new Rect(px + 16f, py + 46f, panelW - 32f, 24f), saveInfo, _promptStyle);

            // Sound settings box (BGM & SFX independent sliders)
            float audioBoxX = px + 24f;
            float audioBoxY = py + 82f;
            float audioBoxW = panelW - 48f;
            float audioBoxH = 138f;
            DrawRect(new Rect(audioBoxX - 1f, audioBoxY - 1f, audioBoxW + 2f, audioBoxH + 2f), new Color(0.32f, 0.34f, 0.42f, 0.7f));
            DrawRect(new Rect(audioBoxX, audioBoxY, audioBoxW, audioBoxH), new Color(0.07f, 0.08f, 0.11f, 0.96f));

            GUI.Label(new Rect(audioBoxX + 12f, audioBoxY + 8f, audioBoxW - 24f, 24f), "사운드 설정", _dialogueSpeakerStyle);

            GameAudioManager audio = GameAudioManager.Instance;
            float bgmVol = audio != null ? audio.BgmMasterVolume : 1f;
            float sfxVol = audio != null ? audio.SfxMasterVolume : 1f;

            float newBgmVol = DrawVolumeSliderRow(audioBoxX + 12f, audioBoxY + 42f, audioBoxW - 24f, "BGM", bgmVol, new Color(0.35f, 0.72f, 0.95f, 0.95f));
            if (audio != null && Mathf.Abs(newBgmVol - bgmVol) > 0.001f)
            {
                audio.SetBgmMasterVolume(newBgmVol);
            }

            float newSfxVol = DrawVolumeSliderRow(audioBoxX + 12f, audioBoxY + 88f, audioBoxW - 24f, "효과음", sfxVol, new Color(0.95f, 0.72f, 0.24f, 0.95f));
            if (audio != null && Mathf.Abs(newSfxVol - sfxVol) > 0.001f)
            {
                audio.SetSfxMasterVolume(newSfxVol);
            }

            float btnW = panelW - 72f;
            float btnH = 46f;
            float btnX = px + 36f;
            float startY = py + 238f;
            float gap = 12f;

            if (GUI.Button(new Rect(btnX, startY, btnW, btnH), "계속하기 [ESC]", _shopButtonStyle))
            {
                SetPauseMenuOpen(false);
            }

            if (GUI.Button(new Rect(btnX, startY + (btnH + gap), btnW, btnH), "지금 저장하기 [F5]", _shopButtonStyle))
            {
                SaveGame(true);
            }

            if (GUI.Button(new Rect(btnX, startY + (btnH + gap) * 2f, btnW, btnH), "타이틀 화면으로", _shopButtonStyle))
            {
                OpenTitleScreen();
            }
        }

        private float DrawVolumeSliderRow(float x, float y, float width, string label, float currentValue, Color fillColor)
        {
            float labelW = 62f;
            float stepBtnW = 28f;
            float pctW = 50f;
            float sliderX = x + labelW + stepBtnW + 10f;
            float sliderW = Mathf.Max(80f, width - labelW - stepBtnW * 2f - pctW - 24f);
            float plusX = sliderX + sliderW + 6f;
            float pctX = plusX + stepBtnW + 4f;

            GUI.Label(new Rect(x, y, labelW, 28f), label, _hudLabelStyle);

            float nextVal = currentValue;
            if (GUI.Button(new Rect(x + labelW + 4f, y + 2f, stepBtnW, 24f), "-", _shopButtonStyle))
            {
                nextVal = Mathf.Clamp01(Mathf.Round((currentValue - 0.10f) * 10f) / 10f);
            }

            // Visual gauge bar behind slider for crisp readability
            Rect barBg = new Rect(sliderX, y + 10f, sliderW, 8f);
            DrawRect(barBg, new Color(0.20f, 0.22f, 0.28f, 1f));
            DrawRect(new Rect(barBg.x, barBg.y, barBg.width * Mathf.Clamp01(nextVal), barBg.height), fillColor);

            float dragged = GUI.HorizontalSlider(new Rect(sliderX, y + 7f, sliderW, 18f), nextVal, 0f, 1f);
            if (Mathf.Abs(dragged - nextVal) > 0.001f)
            {
                nextVal = dragged;
            }

            if (GUI.Button(new Rect(plusX, y + 2f, stepBtnW, 24f), "+", _shopButtonStyle))
            {
                nextVal = Mathf.Clamp01(Mathf.Round((currentValue + 0.10f) * 10f) / 10f);
            }

            int pct = Mathf.RoundToInt(Mathf.Clamp01(nextVal) * 100f);
            GUI.Label(new Rect(pctX, y, pctW, 28f), pct + "%", _promptStyle);
            return nextVal;
        }
    }
}
