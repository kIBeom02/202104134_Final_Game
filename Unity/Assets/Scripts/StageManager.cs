using UnityEngine;
using UnityEngine.InputSystem;

namespace GodOfPickaxe
{
    [System.Serializable]
    public struct StageDefinition
    {
        [SerializeField] private string _stageName;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private Color _tint;
        [SerializeField] private Color _cameraBackground;
        [SerializeField] private bool _showTownProps;

        public string StageName => _stageName;
        public string Description => _description;
        public Color Tint => _tint;
        public Color CameraBackground => _cameraBackground;
        public bool ShowTownProps => _showTownProps;

        public StageDefinition(string stageName, string description, Color tint, Color cameraBackground, bool showTownProps)
        {
            _stageName = stageName;
            _description = description;
            _tint = tint;
            _cameraBackground = cameraBackground;
            _showTownProps = showTownProps;
        }
    }

    /// <summary>
    /// 스테이지 선택 지도 + 해금 진행도.
    /// 오른쪽 끝(이 오브젝트의 Trigger)에 도달하면 현재 스테이지를 클리어 처리하고 지도를 연다.
    /// shortcut: 클리어 조건 = 오른쪽 끝 도달. 몬스터/보스가 생기면 MarkCurrentStageCleared() 호출 지점만 옮기면 된다.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class StageManager : MonoBehaviour
    {
        private const string ProgressKey = "GodOfPickaxe.HighestClearedStage";
        private const float FadeDuration = 0.5f;
        private const float LeftExitTriggerX = -7.30f;

        [SerializeField] private PlayerController _player;
        [SerializeField] private Transform _forestBackground;
        [SerializeField] private SpriteRenderer _groundVisual;
        [SerializeField] private GameObject[] _townProps;
        [SerializeField] private GameObject _stage2PropsRoot;
        [SerializeField] private GameObject _stage3PropsRoot;
        [SerializeField] private GameObject _stage4PropsRoot;
        [SerializeField] private GameObject _stage5PropsRoot;
        [SerializeField] private Transform _rightWall;
        [SerializeField] private Camera _camera;
        [SerializeField] private Sprite _pickaxeMarkerSprite;
        [SerializeField] private Font _uiFont;
        [SerializeField] private float _stageStartX = -6.5f;
        [SerializeField] private float _mapCloseRetreatX = 12.6f;
        [SerializeField] private StageDefinition[] _stages =
        {
            new StageDefinition("어스름 숲 마을",
                "대장장이의 화로가 꺼지지 않는 숲속 마을.\n모험은 언제나 이곳에서 시작된다.",
                new Color(1f, 1f, 1f, 1f), new Color(0.047f, 0.067f, 0.133f, 1f), true),
            new StageDefinition("안개 늪",
                "짙은 독안개와 이끼가 발목을 붙잡는 늪지대.\n축축한 진흙 속에 슬라임과 쥐들이 도사리고 있다.",
                new Color(0.62f, 0.98f, 0.16f, 1f), new Color(0.03f, 0.08f, 0.02f, 1f), false),
            new StageDefinition("잿빛 폐허",
                "불타 무너진 옛 왕국의 잔해.\n잿가루 속에 녹슨 칼날이 잠들어 있다.",
                new Color(0.70f, 0.68f, 0.76f, 1f), new Color(0.08f, 0.08f, 0.10f, 1f), false),
            new StageDefinition("불타는 협곡",
                "땅이 갈라져 용암이 솟구치는 협곡.\n흑기사의 불꽃조차 이곳에선 미약하다.",
                new Color(1f, 0.60f, 0.42f, 1f), new Color(0.16f, 0.05f, 0.03f, 1f), false),
            new StageDefinition("흑기사의 성",
                "모든 빛이 삼켜진 검은 성채.\n끝없는 어둠의 주인이 기다리고 있다.",
                new Color(0.52f, 0.42f, 0.70f, 1f), new Color(0.04f, 0.02f, 0.07f, 1f), false)
        };

        private SpriteRenderer[] _tintRenderers;
        private Color[] _tintBaseColors;
        private Sprite[] _layerSprites;
        private SpriteRenderer _playerSprite;

        private int _currentStage;
        private int _highestCleared = -1;
        private int _selectedStage;
        private bool _isMapOpen;
        private bool _openedFromLeftExit;
        private int _justClearedStage = -1;
        private float _fadeTimer;
        private float _lockedMessageTimer;

        private string[] _stageNumberLabels;
        private string[] _hudLabels;

        private Texture2D _whiteTex;
        private GUIStyle _titleStyle;
        private GUIStyle _nameStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _statusStyle;
        private GUIStyle _nodeStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _hudStyle;

        public int CurrentStage => _currentStage;
        public int HighestCleared => _highestCleared;
        public int SelectedStage => _selectedStage;
        public bool IsMapOpen => _isMapOpen;
        public int StageCount => _stages != null ? _stages.Length : 0;

        public bool IsStageUnlocked(int index) => index >= 0 && index < StageCount && index <= _highestCleared + 1;

        public void ConfigureReferences(
            PlayerController player,
            Transform forestBackground,
            SpriteRenderer groundVisual,
            GameObject[] townProps,
            Camera targetCamera,
            Sprite pickaxeMarkerSprite)
        {
            _player = player;
            _forestBackground = forestBackground;
            _groundVisual = groundVisual;
            _townProps = townProps;
            _camera = targetCamera;
            _pickaxeMarkerSprite = pickaxeMarkerSprite;
        }

        public void SetStage2PropsRoot(GameObject stage2PropsRoot)
        {
            _stage2PropsRoot = stage2PropsRoot;
        }

        public void SetStage3PropsRoot(GameObject stage3PropsRoot)
        {
            _stage3PropsRoot = stage3PropsRoot;
        }

        public void SetStage4PropsRoot(GameObject stage4PropsRoot)
        {
            _stage4PropsRoot = stage4PropsRoot;
        }

        public void SetStage5PropsRoot(GameObject stage5PropsRoot)
        {
            _stage5PropsRoot = stage5PropsRoot;
        }

        public void SetRightWall(Transform rightWall)
        {
            _rightWall = rightWall;
        }

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            if (_camera == null)
            {
                _camera = Camera.main;
            }
            if (_player != null)
            {
                _playerSprite = _player.GetComponentInChildren<SpriteRenderer>();
            }

            _highestCleared = Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey, -1), -1, StageCount - 1);

            CacheBackgroundRenderers();
            CacheLabels();
            ApplyStageVisuals(_currentStage);
        }

        private void CacheBackgroundRenderers()
        {
            SpriteRenderer[] forest = _forestBackground != null
                ? _forestBackground.GetComponentsInChildren<SpriteRenderer>(true)
                : new SpriteRenderer[0];
            int extra = _groundVisual != null ? 1 : 0;
            _tintRenderers = new SpriteRenderer[forest.Length + extra];
            _tintBaseColors = new Color[_tintRenderers.Length];
            for (int i = 0; i < forest.Length; i++)
            {
                _tintRenderers[i] = forest[i];
            }
            if (extra == 1)
            {
                _tintRenderers[forest.Length] = _groundVisual;
            }
            for (int i = 0; i < _tintRenderers.Length; i++)
            {
                _tintBaseColors[i] = _tintRenderers[i].color;
            }

            // 지도/미리보기용: 각 패럴랙스 레이어(타일 묶음)의 대표 스프라이트
            int layerCount = 0;
            Sprite[] temp = new Sprite[_forestBackground != null ? _forestBackground.childCount : 0];
            for (int i = 0; i < temp.Length; i++)
            {
                Transform layer = _forestBackground.GetChild(i);
                if (layer.childCount == 0)
                {
                    continue;
                }
                SpriteRenderer sr = layer.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null && sr.sprite != null)
                {
                    temp[layerCount++] = sr.sprite;
                }
            }
            _layerSprites = new Sprite[layerCount];
            System.Array.Copy(temp, _layerSprites, layerCount);
        }

        private void CacheLabels()
        {
            _stageNumberLabels = new string[StageCount];
            _hudLabels = new string[StageCount];
            for (int i = 0; i < StageCount; i++)
            {
                _stageNumberLabels[i] = "STAGE " + (i + 1);
                _hudLabels[i] = "STAGE " + (i + 1) + "  ·  " + _stages[i].StageName;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isMapOpen || !other.TryGetComponent(out PlayerController player) || player != _player)
            {
                return;
            }
            if (_currentStage == 4 && _stage5PropsRoot != null && !AreAllBossesDefeated(_stage5PropsRoot))
            {
                player.TeleportTo(new Vector2(_mapCloseRetreatX, player.transform.position.y));
                return;
            }
            MarkCurrentStageCleared();
            OpenMap();
        }

        private static bool AreAllBossesDefeated(GameObject stageRoot)
        {
            if (stageRoot == null)
            {
                return true;
            }
            MonsterController[] monsters = stageRoot.GetComponentsInChildren<MonsterController>(true);
            for (int i = 0; i < monsters.Length; i++)
            {
                if (monsters[i] != null && monsters[i].IsBoss && !monsters[i].IsDead)
                {
                    return false;
                }
            }
            return true;
        }

        public void MarkCurrentStageCleared()
        {
            if (_currentStage > _highestCleared)
            {
                _highestCleared = _currentStage;
                PlayerPrefs.SetInt(ProgressKey, _highestCleared);
                PlayerPrefs.Save();
                _justClearedStage = _currentStage;
                if (_player != null)
                {
                    _player.SaveGame(false);
                }
            }
        }

        public void SetHighestClearedStage(int highestCleared)
        {
            _highestCleared = Mathf.Clamp(highestCleared, -1, StageCount - 1);
            PlayerPrefs.SetInt(ProgressKey, _highestCleared);
            PlayerPrefs.Save();
        }

        public void OpenMap(bool fromLeftExit = false)
        {
            _isMapOpen = true;
            _openedFromLeftExit = fromLeftExit;
            _lockedMessageTimer = 0f;
            if (fromLeftExit)
            {
                _selectedStage = Mathf.Max(0, _currentStage - 1);
            }
            else
            {
                int next = _currentStage + 1;
                _selectedStage = IsStageUnlocked(next) ? next : _currentStage;
            }
            if (_player != null)
            {
                _player.SetInputLocked(true);
            }
        }

        public void CloseMap()
        {
            _isMapOpen = false;
            _justClearedStage = -1;
            float retreatX = _openedFromLeftExit ? _stageStartX : _mapCloseRetreatX;
            _openedFromLeftExit = false;
            if (_player != null)
            {
                _player.TeleportTo(new Vector2(retreatX, _player.transform.position.y));
                _player.SetInputLocked(false);
            }
        }

        public void SelectStage(int index)
        {
            _selectedStage = Mathf.Clamp(index, 0, StageCount - 1);
            _lockedMessageTimer = 0f;
        }

        public bool TryEnterSelectedStage()
        {
            if (!IsStageUnlocked(_selectedStage))
            {
                _lockedMessageTimer = 1.6f;
                return false;
            }

            _currentStage = _selectedStage;
            ApplyStageVisuals(_currentStage);
            _isMapOpen = false;
            _openedFromLeftExit = false;
            _justClearedStage = -1;
            _fadeTimer = FadeDuration;
            if (_player != null)
            {
                // Stage 1(마을)로 돌아올 때는 오른쪽 맨 끝(출구 바로 안쪽)에서 시작, Stage 2~5는 왼쪽 시작점에서 시작
                float spawnX = (_currentStage == 0) ? _mapCloseRetreatX : _stageStartX;
                _player.TeleportTo(new Vector2(spawnX, _player.transform.position.y));
                _player.SetInputLocked(false);
            }
            return true;
        }

        /// <summary>
        /// 플레이어 사망 시 Stage 1(어스름 숲 마을, index = 0)로 복귀 처리.
        /// </summary>
        public void ReturnToTownOnDeath()
        {
            _isMapOpen = false;
            _openedFromLeftExit = false;
            _justClearedStage = -1;
            _currentStage = 0;
            _selectedStage = 0;
            _fadeTimer = FadeDuration;
            ApplyStageVisuals(0);
        }

        [ContextMenu("Reset Stage Progress")]
        public void ResetProgress()
        {
            _highestCleared = -1;
            PlayerPrefs.DeleteKey(ProgressKey);
        }

        private static Color GetStageLayerMultiplier(int stageIndex, int sortingOrder, Color baseStageTint)
        {
            if (stageIndex == 1)
            {
                // Stage 2 (안개 늪): 푸른색을 강하게 죽이고 탁한 올리브·독안개·이끼 늪 색감으로 변환
                if (sortingOrder == -16 || sortingOrder == -13)
                {
                    return new Color(0.72f, 1.08f, 0.22f, 0.90f);
                }
                if (sortingOrder <= -18)
                {
                    return new Color(0.64f, 1.15f, 0.14f, 1f);
                }
                if (sortingOrder >= -10)
                {
                    return new Color(0.60f, 0.82f, 0.14f, 1f);
                }
                return new Color(0.54f, 0.90f, 0.12f, 1f);
            }

            if (stageIndex == 2)
            {
                // Stage 3 (잿빛 폐허): 불타 무너진 잿빛·보랏빛 안개와 어두운 숯빛 폐허 톤
                if (sortingOrder == -16 || sortingOrder == -13)
                {
                    return new Color(0.82f, 0.78f, 0.88f, 0.65f);
                }
                if (sortingOrder <= -18)
                {
                    return new Color(0.74f, 0.70f, 0.82f, 1f);
                }
                if (sortingOrder >= -10)
                {
                    return new Color(0.58f, 0.56f, 0.64f, 1f);
                }
                return new Color(0.64f, 0.62f, 0.70f, 1f);
            }

            return baseStageTint;
        }

        private static void RespawnStageMonsters(GameObject stageRoot)
        {
            if (stageRoot == null)
            {
                return;
            }
            MonsterController[] monsters = stageRoot.GetComponentsInChildren<MonsterController>(true);
            for (int i = 0; i < monsters.Length; i++)
            {
                if (monsters[i] != null)
                {
                    monsters[i].Respawn();
                }
            }
        }

        private void ApplyStageVisuals(int index)
        {
            if (index < 0 || index >= StageCount)
            {
                return;
            }
            StageDefinition stage = _stages[index];
            for (int i = 0; i < _tintRenderers.Length; i++)
            {
                SpriteRenderer sr = _tintRenderers[i];
                if (sr != null)
                {
                    Color mult = GetStageLayerMultiplier(index, sr.sortingOrder, stage.Tint);
                    sr.color = _tintBaseColors[i] * mult;
                }
            }
            if (_camera != null)
            {
                _camera.backgroundColor = stage.CameraBackground;
            }
            if (_townProps != null)
            {
                for (int i = 0; i < _townProps.Length; i++)
                {
                    if (_townProps[i] != null)
                    {
                        _townProps[i].SetActive(stage.ShowTownProps);
                    }
                }
            }
            if (_stage2PropsRoot != null)
            {
                _stage2PropsRoot.SetActive(index == 1);
                if (index == 1)
                {
                    RespawnStageMonsters(_stage2PropsRoot);
                }
            }
            if (_stage3PropsRoot != null)
            {
                _stage3PropsRoot.SetActive(index == 2);
                if (index == 2)
                {
                    RespawnStageMonsters(_stage3PropsRoot);
                }
            }
            if (_stage4PropsRoot != null)
            {
                _stage4PropsRoot.SetActive(index == 3);
                if (index == 3)
                {
                    RespawnStageMonsters(_stage4PropsRoot);
                }
            }
            if (_stage5PropsRoot != null)
            {
                _stage5PropsRoot.SetActive(index == 4);
                if (index == 4)
                {
                    RespawnStageMonsters(_stage5PropsRoot);
                }
            }

            // Stage 2 (안개 늪)를 기준으로 원정 스테이지(Stage 2~5) 길이를 전부 동일하게 확장 (61.50f)
            bool isExtendedStage = index >= 1;
            float exitX = isExtendedStage ? 61.50f : 14.35f;
            float rightWallX = isExtendedStage ? 63.00f : 15.50f;
            float camMaxX = isExtendedStage ? 58.50f : 11.50f;
            _mapCloseRetreatX = exitX - 1.75f;

            Vector3 myPos = transform.position;
            transform.position = new Vector3(exitX, myPos.y, myPos.z);

            if (_rightWall != null)
            {
                Vector3 rwPos = _rightWall.position;
                _rightWall.position = new Vector3(rightWallX, rwPos.y, rwPos.z);
            }
            if (_player != null)
            {
                _player.SetCameraMaxX(camMaxX);
            }
            GameAudioManager.Instance?.PlayBgmForStage(index);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_fadeTimer > 0f)
            {
                _fadeTimer = Mathf.Max(0f, _fadeTimer - dt);
            }
            if (_lockedMessageTimer > 0f)
            {
                _lockedMessageTimer = Mathf.Max(0f, _lockedMessageTimer - dt);
            }

            if (!_isMapOpen)
            {
                if (_currentStage >= 1 &&
                    _player != null &&
                    !_player.IsDead &&
                    !_player.IsInputLocked &&
                    !_player.IsPauseMenuOpen &&
                    !_player.IsTitleScreenOpen &&
                    !_player.IsEndingScreenOpen &&
                    !_player.IsEndingPending &&
                    _player.transform.position.x <= LeftExitTriggerX)
                {
                    OpenMap(true);
                }
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            bool altHeld = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
            if (keyboard.leftArrowKey.wasPressedThisFrame)
            {
                SelectStage(_selectedStage - 1);
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame)
            {
                SelectStage(_selectedStage + 1);
            }
            else if (keyboard.fKey.wasPressedThisFrame || (!altHeld && keyboard.enterKey.wasPressedThisFrame))
            {
                TryEnterSelectedStage();
            }
            else if (keyboard.escapeKey.wasPressedThisFrame)
            {
                CloseMap();
            }
        }

        // ───────────────────────── GUI ─────────────────────────

        private void EnsureStyles()
        {
            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
            }
            if (_titleStyle != null)
            {
                return;
            }

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            _titleStyle.normal.textColor = new Color(0.95f, 0.66f, 0.24f, 1f);

            _nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
            _nameStyle.normal.textColor = new Color(0.96f, 0.93f, 0.86f, 1f);

            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            _bodyStyle.normal.textColor = new Color(0.80f, 0.80f, 0.84f, 1f);

            _statusStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };

            _nodeStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

            _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _hintStyle.normal.textColor = new Color(1f, 0.92f, 0.4f, 1f);

            _hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _hudStyle.normal.textColor = new Color(0.95f, 0.88f, 0.70f, 1f);
        }

        private void OnGUI()
        {
            if (StageCount == 0 || (!_isMapOpen && _fadeTimer <= 0f))
            {
                return;
            }
            Font prevSkinFont = GUI.skin.font;
            Font activeFont = _uiFont != null ? _uiFont : (_player != null ? _player.UiFont : null);
            if (activeFont != null)
            {
                GUI.skin.font = activeFont;
            }

            EnsureStyles();
            GUI.depth = -100;

            Matrix4x4 prevMatrix = GUI.matrix;
            float uiScale = Mathf.Min(Screen.width / 1120f, Screen.height / 630f);
            if (uiScale <= 0.01f)
            {
                uiScale = 1f;
            }
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
            float vw = Screen.width / uiScale;
            float vh = Screen.height / uiScale;

            if (_isMapOpen)
            {
                DrawStageMap(vw, vh);
            }

            if (_fadeTimer > 0f)
            {
                DrawRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, _fadeTimer / FadeDuration));
            }

            GUI.matrix = prevMatrix;
            GUI.skin.font = prevSkinFont;
        }

        private void DrawStageMap(float vw, float vh)
        {
            StageDefinition selected = _stages[_selectedStage];
            bool unlocked = IsStageUnlocked(_selectedStage);

            // 1. 세계 풍경 배경 (숲 레이어를 어둡게) + 상단/하단 그늘
            DrawForestLayers(new Rect(0f, 0f, vw, vh), new Color(0.38f, 0.40f, 0.50f, 1f), -1);
            DrawRect(new Rect(0f, 0f, vw, vh), new Color(0.02f, 0.02f, 0.05f, 0.35f));
            DrawRect(new Rect(0f, 0f, vw, 70f), new Color(0.02f, 0.02f, 0.04f, 0.55f));
            DrawRect(new Rect(0f, vh - 170f, vw, 170f), new Color(0.02f, 0.02f, 0.04f, 0.55f));

            // 2. 스테이지 미리보기 창 (선택된 스테이지 분위기로 색보정)
            Rect preview = new Rect(vw * 0.5f - 470f, 96f, 420f, 240f);
            DrawRect(new Rect(preview.x - 6f, preview.y - 6f, preview.width + 12f, preview.height + 12f), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            DrawRect(new Rect(preview.x - 3f, preview.y - 3f, preview.width + 6f, preview.height + 6f), new Color(0.55f, 0.36f, 0.16f, 1f));
            DrawForestLayers(preview, unlocked ? selected.Tint : new Color(0.18f, 0.18f, 0.22f, 1f), unlocked ? _selectedStage : -1);
            if (!unlocked)
            {
                _statusStyle.normal.textColor = new Color(0.75f, 0.75f, 0.80f, 1f);
                _statusStyle.alignment = TextAnchor.MiddleCenter;
                GUI.Label(preview, "봉인된 지역", _statusStyle);
            }

            // 3. 스테이지 이름 / 설명 / 상태
            float textX = preview.xMax + 34f;
            float textW = vw * 0.5f + 470f - textX;
            GUI.Label(new Rect(textX, preview.y, textW, 26f), _stageNumberLabels[_selectedStage], _titleStyle);
            GUI.Label(new Rect(textX, preview.y + 26f, textW, 56f), selected.StageName, _nameStyle);
            DrawRect(new Rect(textX, preview.y + 88f, Mathf.Min(textW, 360f), 2f), new Color(0.55f, 0.36f, 0.16f, 0.9f));
            GUI.Label(new Rect(textX, preview.y + 100f, textW, 90f), selected.Description, _bodyStyle);

            _statusStyle.alignment = TextAnchor.MiddleLeft;
            string status;
            if (_selectedStage <= _highestCleared)
            {
                status = "◆ 클리어 완료";
                _statusStyle.normal.textColor = new Color(0.95f, 0.70f, 0.28f, 1f);
            }
            else if (unlocked)
            {
                status = "◇ 도전 가능";
                _statusStyle.normal.textColor = new Color(0.75f, 0.90f, 0.80f, 1f);
            }
            else
            {
                status = "■ 잠김 — 이전 스테이지를 클리어하세요";
                _statusStyle.normal.textColor = new Color(0.85f, 0.42f, 0.42f, 1f);
            }
            GUI.Label(new Rect(textX, preview.y + 200f, textW, 28f), status, _statusStyle);

            // 4. 상단 헤더 (방금 클리어한 스테이지 알림)
            _statusStyle.alignment = TextAnchor.MiddleCenter;
            _statusStyle.normal.textColor = new Color(1f, 0.85f, 0.45f, 1f);
            string header = _justClearedStage >= 0
                ? _stageNumberLabels[_justClearedStage] + " 클리어!  새로운 길이 열렸습니다"
                : "가야 할 곳을 선택하세요";
            GUI.Label(new Rect(0f, 20f, vw, 30f), header, _statusStyle);

            // 5. 하단 여정 경로 + 노드 + 흑기사
            DrawJourneyPath(vw, vh);

            // 6. 조작 안내 / 잠김 경고
            string hint = _lockedMessageTimer > 0f
                ? "아직 갈 수 없습니다! 이전 스테이지를 먼저 클리어하세요"
                : "←/→ 지역 선택   |   F / Enter 입장   |   ESC 닫기";
            GUI.Label(new Rect(0f, vh - 40f, vw, 30f), hint, _hintStyle);
        }

        private void DrawJourneyPath(float vw, float vh)
        {
            int count = StageCount;
            float pathY = vh - 92f;
            float margin = 150f;
            float step = count > 1 ? (vw - margin * 2f) / (count - 1) : 0f;

            // 경로 선
            for (int i = 0; i < count - 1; i++)
            {
                float x0 = margin + step * i;
                bool opened = i + 1 <= _highestCleared + 1;
                Color lineColor = opened ? new Color(0.78f, 0.52f, 0.22f, 0.95f) : new Color(0.30f, 0.30f, 0.36f, 0.8f);
                DrawRect(new Rect(x0, pathY - 2f, step, 4f), lineColor);
            }

            // 노드
            for (int i = 0; i < count; i++)
            {
                float x = margin + step * i;
                bool cleared = i <= _highestCleared;
                bool open = IsStageUnlocked(i);
                bool isSelected = i == _selectedStage;

                Color fill = cleared ? new Color(0.92f, 0.62f, 0.22f, 1f)
                    : open ? new Color(0.78f, 0.82f, 0.86f, 1f)
                    : new Color(0.22f, 0.22f, 0.27f, 1f);
                float size = isSelected ? 24f : 16f;
                DrawNodeMarker(new Vector2(x, pathY), size, fill, isSelected);

                Rect clickRect = new Rect(x - 60f, pathY - 90f, 120f, 135f);
                if (GUI.Button(clickRect, GUIContent.none, GUIStyle.none))
                {
                    if (_selectedStage == i && open)
                    {
                        TryEnterSelectedStage();
                    }
                    else
                    {
                        SelectStage(i);
                    }
                }

                _nodeStyle.normal.textColor = isSelected
                    ? new Color(1f, 0.90f, 0.45f, 1f)
                    : (open ? new Color(0.92f, 0.90f, 0.84f, 1f) : new Color(0.45f, 0.45f, 0.50f, 1f));
                GUI.Label(new Rect(x - 75f, pathY + 18f, 150f, 24f), open ? _stages[i].StageName : "???", _nodeStyle);
            }

            // 선택 노드 위의 흑기사
            float sx = margin + step * _selectedStage;
            if (_playerSprite != null && _playerSprite.sprite != null)
            {
                Sprite s = _playerSprite.sprite;
                Rect tr = s.textureRect;
                float h = 86f;
                float w = h * (tr.width / Mathf.Max(1f, tr.height));
                Rect r = new Rect(sx - w * 0.5f, pathY - 14f - h, w, h);
                Rect uv = new Rect(tr.x / s.texture.width, tr.y / s.texture.height, tr.width / s.texture.width, tr.height / s.texture.height);
                GUI.DrawTextureWithTexCoords(r, s.texture, uv, true);
            }
        }

        private void DrawNodeMarker(Vector2 center, float size, Color color, bool highlight)
        {
            float outer = size + 6f;
            DrawRect(new Rect(center.x - outer * 0.5f, center.y - outer * 0.5f, outer, outer), new Color(0.02f, 0.02f, 0.03f, 0.98f));
            if (highlight)
            {
                float ring = size + 2f;
                DrawRect(new Rect(center.x - ring * 0.5f, center.y - ring * 0.5f, ring, ring), new Color(1f, 0.88f, 0.42f, 1f));
            }
            DrawRect(new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), color);
        }

        private void DrawForestLayers(Rect area, Color tint, int stageIndex)
        {
            if (_layerSprites == null)
            {
                return;
            }
            Color bgFill = stageIndex == 1
                ? new Color(0.04f, 0.09f, 0.02f, 1f)
                : new Color(0.04f * tint.r, 0.06f * tint.g, 0.11f * tint.b, 1f);
            DrawRect(area, bgFill);
            Color prev = GUI.color;
            Rect uv = new Rect(0.12f, 0.0f, 0.76f, 0.46f);
            for (int i = 0; i < _layerSprites.Length; i++)
            {
                Sprite s = _layerSprites[i];
                if (s != null && s.texture != null)
                {
                    int approxOrder = -20 + i;
                    GUI.color = GetStageLayerMultiplier(stageIndex, approxOrder, tint);
                    GUI.DrawTextureWithTexCoords(area, s.texture, uv, true);
                }
            }
            GUI.color = prev;
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _whiteTex);
            GUI.color = prev;
        }
    }
}
