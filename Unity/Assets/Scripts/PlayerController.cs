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
        [SerializeField] private int _maxHp = 100;
        [SerializeField] private int _currentHp = 100;
        [SerializeField] private int _gold = 8933;
        [SerializeField] private float _pickaxeGauge = 0.65f;
        [SerializeField] private int _currentAttackPower = 15;
        [SerializeField] private string _currentWeaponName = "기본 닌자도 (Lv.1)";

        [Header("Ninja Parts Rig References (Ninja PNG/Parts)")]
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private float _rigBaseScale = 0.5f;
        [SerializeField] private Transform _pelvis;
        [SerializeField] private Transform _torsoPivot;
        [SerializeField] private Transform _headPivot;
        [SerializeField] private Transform _frontArmPivot;
        [SerializeField] private Transform _frontHandPivot;
        [SerializeField] private Transform _backArmPivot;
        [SerializeField] private Transform _frontLegPivot;
        [SerializeField] private Transform _frontKneePivot;
        [SerializeField] private Transform _backLegPivot;
        [SerializeField] private Transform _backKneePivot;

        [Header("Equipped Weapon & Blacksmith Shop (Top 5 Evolving Weapons)")]
        [SerializeField] private Transform _weaponPivot;
        [SerializeField] private SpriteRenderer _equippedWeaponRenderer;
        [SerializeField] private SpriteRenderer _slashEffectRenderer;
        [SerializeField] private Sprite _starterWeaponSprite;
        [SerializeField] private Sprite _blacksmithDialoguePortrait;
        [SerializeField] private WeaponShopItem[] _topFiveWeapons;

        [Header("Camera Follow")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private float _cameraSmoothSpeed = 10f;
        [SerializeField] private float _cameraMinX = -5.0f;
        [SerializeField] private float _cameraMaxX = 5.0f;

        private const float BasePelvisY = 1.26f;

        private Rigidbody2D _rigidbody;
        private Camera _mainCamera;
        private bool[] _ownedWeapons;
        private int _equippedShopIndex = -1;

        private float _horizontalInput;
        private bool _isDashing;
        private bool _isGrounded = true;
        private int _facingDirection = 1;

        private float _lastLeftTapTime = -10f;
        private float _lastRightTapTime = -10f;

        private bool _isAttacking;
        private float _attackTimer;
        private float _animTimer;
        private float _runPhase;

        private InteractableZone _currentZone;
        private bool _isShowingDialogue;
        private bool _isShopOpen;
        private string _activeSpeaker = "대장장이";
        private string _activeDialogue = "어서 오게! 마음에 드는 무기를 골라 보게나!";
        private Sprite _activePortrait;
        private string _shopStatusMessage = "원하는 무기를 구매하세요";

        private string _cachedGoldText = "Gold: 8933";
        private int _lastDisplayedGold = -1;

        private Texture2D _whiteTex;
        private GUIStyle _hudLabelStyle;
        private GUIStyle _dialogueSpeakerStyle;
        private GUIStyle _dialogueBodyStyle;
        private GUIStyle _dialogueTextStyle;
        private GUIStyle _promptStyle;
        private GUIStyle _shopTitleStyle;
        private GUIStyle _shopItemStyle;
        private GUIStyle _shopButtonStyle;

        public InteractableZone CurrentZone => _currentZone;
        public bool IsShowingDialogue => _isShowingDialogue;
        public bool IsShopOpen => _isShopOpen;
        public int Gold => _gold;
        public int CurrentAttackPower => _currentAttackPower;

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

            _activePortrait = _blacksmithDialoguePortrait;
            InitOwnedWeapons();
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

        public void SetBlacksmithDialoguePortrait(Sprite portrait)
        {
            _blacksmithDialoguePortrait = portrait;
            _activePortrait = portrait;
        }

        public void SetupPartsRigAndWeapons(
            Transform visualRoot,
            Transform pelvis,
            Transform torsoPivot,
            Transform headPivot,
            Transform frontArmPivot,
            Transform frontHandPivot,
            Transform backArmPivot,
            Transform frontLegPivot,
            Transform frontKneePivot,
            Transform backLegPivot,
            Transform backKneePivot,
            Transform weaponPivot,
            SpriteRenderer equippedWeaponRenderer,
            SpriteRenderer slashEffectRenderer,
            Sprite starterWeaponSprite,
            WeaponShopItem[] topFiveWeapons,
            Transform cameraTransform)
        {
            _visualRoot = visualRoot;
            _pelvis = pelvis;
            _torsoPivot = torsoPivot;
            _headPivot = headPivot;
            _frontArmPivot = frontArmPivot;
            _frontHandPivot = frontHandPivot;
            _backArmPivot = backArmPivot;
            _frontLegPivot = frontLegPivot;
            _frontKneePivot = frontKneePivot;
            _backLegPivot = backLegPivot;
            _backKneePivot = backKneePivot;
            _weaponPivot = weaponPivot;
            _equippedWeaponRenderer = equippedWeaponRenderer;
            _slashEffectRenderer = slashEffectRenderer;
            _starterWeaponSprite = starterWeaponSprite;
            _topFiveWeapons = topFiveWeapons;
            _cameraTransform = cameraTransform;

            if (_equippedWeaponRenderer != null && _starterWeaponSprite != null)
            {
                _equippedWeaponRenderer.sprite = _starterWeaponSprite;
            }
            InitOwnedWeapons();
            RefreshHudStrings();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.tabKey.wasPressedThisFrame)
            {
                _isShopOpen = !_isShopOpen;
                _isShowingDialogue = _isShopOpen;
                if (_isShopOpen && _activePortrait == null)
                {
                    _activePortrait = _blacksmithDialoguePortrait;
                }
            }

            if (_isShopOpen)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) BuyOrEquipWeapon(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) BuyOrEquipWeapon(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) BuyOrEquipWeapon(2);
                else if (keyboard.digit4Key.wasPressedThisFrame) BuyOrEquipWeapon(3);
                else if (keyboard.digit5Key.wasPressedThisFrame) BuyOrEquipWeapon(4);

                HandleShopKeyboardInput(keyboard);
            }
            else if (_isShowingDialogue)
            {
                HandleShopKeyboardInput(keyboard);
            }
            else
            {
                HandleMovementInput(keyboard);
                HandleJumpInput(keyboard);
                HandleAttackInput(keyboard);
            }

            HandleInteractionInput(keyboard);
            UpdateAnimationAndWeapon(Time.deltaTime);
        }

        private void FixedUpdate()
        {
            if (_isShopOpen || _isShowingDialogue)
            {
                _rigidbody.linearVelocity = new Vector2(0f, _rigidbody.linearVelocity.y);
                return;
            }

            float currentSpeed = _isDashing ? _dashSpeed : _moveSpeed;
            float vx = _isAttacking ? _horizontalInput * (currentSpeed * 0.55f) : _horizontalInput * currentSpeed;
            _rigidbody.linearVelocity = new Vector2(vx, _rigidbody.linearVelocity.y);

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
            _isShopOpen = open;
            _isShowingDialogue = open;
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

            if (_equippedWeaponRenderer != null && item.WeaponSprite != null)
            {
                _equippedWeaponRenderer.sprite = item.WeaponSprite;
            }

            RefreshHudStrings();
        }

        private void RefreshHudStrings()
        {
            if (_lastDisplayedGold != _gold)
            {
                _lastDisplayedGold = _gold;
                _cachedGoldText = "Gold: " + _gold;
            }
        }

        private void HandleMovementInput(Keyboard keyboard)
        {
            bool leftDown = keyboard.leftArrowKey.wasPressedThisFrame;
            bool rightDown = keyboard.rightArrowKey.wasPressedThisFrame;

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

            bool leftHeld = keyboard.leftArrowKey.isPressed;
            bool rightHeld = keyboard.rightArrowKey.isPressed;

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
                _runPhase = 0f;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localScale = new Vector3(_facingDirection * _rigBaseScale, _rigBaseScale, 1f);
            }
        }

        private void HandleJumpInput(Keyboard keyboard)
        {
            if ((keyboard.sKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) && _isGrounded)
            {
                _isGrounded = false;
                _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, _jumpForce);
            }
        }

        private void HandleAttackInput(Keyboard keyboard)
        {
            if (keyboard.aKey.isPressed && !_isAttacking)
            {
                _isAttacking = true;
                _attackTimer = 0f;
                _pickaxeGauge = Mathf.Clamp01(_pickaxeGauge + 0.04f);
            }
        }

        private void HandleInteractionInput(Keyboard keyboard)
        {
            if (!keyboard.dKey.wasPressedThisFrame)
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

            _activeSpeaker = _currentZone.SpeakerName;
            _activeDialogue = _currentZone.DialogueText;
            _activePortrait = _currentZone.DialoguePortrait != null
                ? _currentZone.DialoguePortrait
                : _blacksmithDialoguePortrait;

            if (_currentZone.Type == ZoneType.Blacksmith)
            {
                _isShopOpen = true;
                _isShowingDialogue = true;
                _shopStatusMessage = "원하는 무기를 구매하세요";
            }
            else
            {
                _isShopOpen = false;
                _isShowingDialogue = true;
            }
        }

        private void UpdateAnimationAndWeapon(float deltaTime)
        {
            if (_pelvis == null)
            {
                return;
            }
            if (_slashEffectRenderer != null)
            {
                _slashEffectRenderer.enabled = false;
            }

            _animTimer += deltaTime;

            float pelvisOffsetY = 0f;
            float torsoZ = 0f;
            float headZ = 0f;
            float frontArmPosX = -0.445f;
            float frontArmPosY = 0.345f;
            float frontArmZ = 6f;
            float frontHandZ = 8f;
            float weaponZ = -80f;
            float backArmZ = -6f;
            float frontLegZ = 0f;
            float frontKneeZ = 0f;
            float backLegZ = 0f;
            float backKneeZ = 0f;

            // 1. Base Locomotion Pose (Jump / Run & Dash / Idle)
            if (!_isGrounded)
            {
                float vy = _rigidbody.linearVelocity.y;
                float airT = Mathf.Clamp(vy / 10f, -1f, 1f);
                torsoZ = -8f + airT * 6f;
                headZ = 5f;
                frontArmZ = -18f + airT * 14f;
                frontHandZ = 14f;
                weaponZ = -76f;
                backArmZ = 24f;
                frontLegZ = 26f;
                frontKneeZ = -34f;
                backLegZ = -18f;
                backKneeZ = -28f;
            }
            else if (Mathf.Abs(_horizontalInput) > 0.01f)
            {
                float cycleSpeed = _isDashing ? 18.0f : 12.5f;
                _runPhase += deltaTime * cycleSpeed;

                float sin = Mathf.Sin(_runPhase);
                float cos = Mathf.Cos(_runPhase);
                float bounce = Mathf.Abs(sin);

                pelvisOffsetY = bounce * (_isDashing ? 0.11f : 0.07f) - 0.03f;
                torsoZ = (_isDashing ? -20f : -11f) + cos * 2.5f;
                headZ = (_isDashing ? 13f : 7f) - cos * 1.5f;

                float legAmp = _isDashing ? 42f : 30f;
                frontLegZ = sin * legAmp;
                backLegZ = -sin * legAmp;

                frontKneeZ = -Mathf.Max(0f, Mathf.Cos(_runPhase - 0.35f)) * 28f - 5f;
                backKneeZ = -Mathf.Max(0f, -Mathf.Cos(_runPhase - 0.35f)) * 28f - 5f;

                frontArmZ = -sin * (_isDashing ? 22f : 14f) - (_isDashing ? 16f : 6f);
                frontHandZ = 10f + Mathf.Max(0f, -sin) * 8f;
                weaponZ = -84f;
                backArmZ = sin * (_isDashing ? 34f : 24f);
            }
            else
            {
                float breath = Mathf.Sin(_animTimer * 3.2f);
                pelvisOffsetY = breath * 0.025f;
                torsoZ = breath * 1.5f;
                headZ = -breath * 1.2f;
                frontArmZ = 6f + breath * 3.5f;
                frontHandZ = 8f + breath * 2.0f;
                weaponZ = -80f + breath * 1.5f;
                backArmZ = -4f - breath * 2.5f;
            }

            // 2. Upper-Body Attack Overlay (Swings FrontArm + FrontHand + EquippedWeapon cleanly!)
            if (_isAttacking)
            {
                _attackTimer += deltaTime;
                float normalized = Mathf.Clamp01(_attackTimer / _attackDuration);

                if (normalized < 0.22f)
                {
                    float t = normalized / 0.22f;
                    torsoZ = Mathf.Lerp(torsoZ, 10f, t);
                    headZ = Mathf.Lerp(headZ, -6f, t);
                    frontArmPosX = Mathf.Lerp(-0.445f, -0.05f, t);
                    frontArmPosY = Mathf.Lerp(0.345f, 0.38f, t);
                    frontArmZ = Mathf.Lerp(frontArmZ, 128f, t);
                    frontHandZ = Mathf.Lerp(frontHandZ, 24f, t);
                    weaponZ = Mathf.LerpAngle(weaponZ, -110f, t);
                    backArmZ = Mathf.Lerp(backArmZ, -32f, t);
                }
                else if (normalized < 0.72f)
                {
                    float rawT = (normalized - 0.22f) / 0.50f;
                    float t = 1f - (1f - rawT) * (1f - rawT);
                    torsoZ = Mathf.Lerp(10f, -22f, t);
                    headZ = Mathf.Lerp(-6f, 12f, t);
                    frontArmPosX = Mathf.Lerp(-0.05f, 0.18f, t);
                    frontArmPosY = Mathf.Lerp(0.38f, 0.30f, t);
                    frontArmZ = Mathf.Lerp(128f, 50f, t);
                    frontHandZ = Mathf.Lerp(24f, 12f, t);
                    weaponZ = Mathf.Lerp(-110f, -180f, t);
                    backArmZ = Mathf.Lerp(-32f, -54f, t);
                }
                else
                {
                    float t = (normalized - 0.72f) / 0.28f;
                    torsoZ = Mathf.Lerp(-22f, torsoZ, t);
                    headZ = Mathf.Lerp(12f, headZ, t);
                    frontArmPosX = Mathf.Lerp(0.18f, -0.445f, t);
                    frontArmPosY = Mathf.Lerp(0.30f, 0.345f, t);
                    frontArmZ = Mathf.Lerp(50f, frontArmZ, t);
                    frontHandZ = Mathf.Lerp(12f, frontHandZ, t);
                    weaponZ = Mathf.LerpAngle(-180f, weaponZ, t);
                    backArmZ = Mathf.Lerp(-54f, backArmZ, t);
                }

                if (_attackTimer >= _attackDuration)
                {
                    _isAttacking = false;
                }
            }

            // 3. Apply Joint Transforms
            _pelvis.localPosition = new Vector3(0f, BasePelvisY + pelvisOffsetY, 0f);

            if (_torsoPivot != null) _torsoPivot.localRotation = Quaternion.Euler(0f, 0f, torsoZ);
            if (_headPivot != null) _headPivot.localRotation = Quaternion.Euler(0f, 0f, headZ);
            if (_frontArmPivot != null)
            {
                _frontArmPivot.localPosition = new Vector3(frontArmPosX, frontArmPosY, 0f);
                _frontArmPivot.localRotation = Quaternion.Euler(0f, 0f, frontArmZ);
            }
            if (_frontHandPivot != null) _frontHandPivot.localRotation = Quaternion.Euler(0f, 0f, frontHandZ);
            if (_weaponPivot != null) _weaponPivot.localRotation = Quaternion.Euler(0f, 0f, weaponZ);
            if (_backArmPivot != null) _backArmPivot.localRotation = Quaternion.Euler(0f, 0f, backArmZ);
            if (_frontLegPivot != null) _frontLegPivot.localRotation = Quaternion.Euler(0f, 0f, frontLegZ);
            if (_frontKneePivot != null) _frontKneePivot.localRotation = Quaternion.Euler(0f, 0f, frontKneeZ);
            if (_backLegPivot != null) _backLegPivot.localRotation = Quaternion.Euler(0f, 0f, backLegZ);
            if (_backKneePivot != null) _backKneePivot.localRotation = Quaternion.Euler(0f, 0f, backKneeZ);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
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

        private void OnTriggerExit2D(Collider2D other)
        {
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
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = prev;
        }

        private void OnGUI()
        {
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

            // 2. Floating Overhead Interaction Prompt when standing near Blacksmith / NPC
            if (_currentZone != null && !_isShopOpen && !_isShowingDialogue)
            {
                DrawOverheadZonePrompt(_currentZone, uiScale);
            }

            // 3. Blacksmith Portrait + Dialogue Box + Top 5 Evolving Weapons Shop Modal
            if (_isShopOpen && _topFiveWeapons != null && _topFiveWeapons.Length > 0)
            {
                DrawBlacksmithShopModal(vw, vh);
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
            GUI.Label(new Rect(350f, vh - 46f, vw - 364f, 36f), "이동: ←/→ (2번: 대시) | 점프: S/Space | 공격: A | 대화/상점: 대장장이 앞에서 D", _promptStyle);

            GUI.matrix = prevMatrix;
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

        private void DrawBlacksmithShopModal(float vw, float vh)
        {
            // Darken background slightly so the detailed Blacksmith illustration & dialogue pop
            DrawRect(new Rect(0f, 0f, vw, vh - 56f), new Color(0.03f, 0.03f, 0.05f, 0.62f));

            float totalW = Mathf.Min(1070f, vw - 28f);
            float totalH = 468f;
            float startX = (vw - totalW) * 0.5f;
            float startY = (vh - 56f - totalH) * 0.5f + 22f;

            Sprite portrait = _activePortrait != null ? _activePortrait : _blacksmithDialoguePortrait;
            float portraitW = portrait != null ? 336f : 0f;
            float gap = portrait != null ? 10f : 0f;

            // 1. Left Column: Frameless, Larger Detailed Blacksmith Illustration (대장장이_대화.png)
            if (portrait != null && portrait.texture != null)
            {
                Rect imgArea = new Rect(startX - 24f, startY - 38f, portraitW + 34f, totalH + 46f);
                Rect uv = new Rect(0.18f, 0.0f, 0.64f, 0.94f);
                float aspect = (portrait.texture.width * uv.width) / Mathf.Max(1f, portrait.texture.height * uv.height);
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
                GUI.DrawTextureWithTexCoords(finalImgRect, portrait.texture, uv, true);
            }

            // 2. Right Column: Top Dialogue Window + Bottom Top-5 Evolving Weapons Shop
            float rightX = startX + portraitW + gap;
            float rightW = totalW - portraitW - gap;
            float dialogueH = 92f;
            float shopY = startY + dialogueH + 12f;
            float shopH = totalH - dialogueH - 12f;

            // 2-A. Dialogue Box (black border, dialogue line only)
            DrawRect(new Rect(rightX - 3f, startY - 3f, rightW + 6f, dialogueH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(rightX, startY, rightW, dialogueH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

            GUI.Label(new Rect(rightX + 22f, startY + 10f, rightW - 170f, dialogueH - 20f), _activeDialogue, _dialogueBodyStyle);

            if (GUI.Button(new Rect(rightX + rightW - 140f, startY + 12f, 128f, 34f), "닫기 [D/ESC]", _shopButtonStyle))
            {
                _isShopOpen = false;
                _isShowingDialogue = false;
            }

            // 2-B. Top 5 Evolving Weapons Shop Box (black border)
            DrawRect(new Rect(rightX - 3f, shopY - 3f, rightW + 6f, shopH + 6f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(rightX, shopY, rightW, shopH), new Color(0.11f, 0.12f, 0.16f, 0.97f));

            GUI.Label(new Rect(rightX + 12f, shopY + 10f, rightW - 24f, 28f), _shopStatusMessage, _dialogueTextStyle);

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

            if (GUI.Button(new Rect(boxX + boxW - 114f, boxY + 12f, 102f, 30f), "닫기 [D/ESC]", _shopButtonStyle))
            {
                _isShowingDialogue = false;
            }
        }
    }
}
