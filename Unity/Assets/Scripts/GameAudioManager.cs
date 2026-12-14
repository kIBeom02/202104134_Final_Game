using UnityEngine;

namespace GodOfPickaxe
{
    /// <summary>
    /// 게임 전역 BGM(스테이지별 크로스페이드) 및 SFX(오프셋·피치 보정 풀링) 관리 매니저.
    /// </summary>
    public class GameAudioManager : MonoBehaviour
    {
        public static GameAudioManager Instance { get; private set; }

        [Header("BGM Clips")]
        [SerializeField] private AudioClip _bgmTitleAndTown;   // 1. Moonspire (Title + Stage 1 + Ending)
        [SerializeField] private AudioClip _bgmFieldStages;    // 2. Winds of Valor (Stage 2, 3, 4)
        [SerializeField] private AudioClip _bgmBossStage;      // 1. Echoes of Valhalla (Stage 5)

        [Header("SFX Clips")]
        [SerializeField] private AudioClip _sfxAttack;         // 공격소리 (A, Q, W, E, R)
        [SerializeField] private AudioClip _sfxPotion;         // 물약소리 (1, 2, 3)
        [SerializeField] private AudioClip _sfxGuard;          // 방어 (방어 중 피격)
        [SerializeField] private AudioClip _sfxParryAttack;    // 패링후_공격 (패링 반격 / S+A 반격)
        [SerializeField] private AudioClip _sfxHit;            // 타격소리 (몬스터/플레이어 피격 공통)

        [Header("Volume Settings")]
        [SerializeField, Range(0f, 1f)] private float _bgmVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float _attackSfxVolume = 0.68f;
        [SerializeField, Range(0f, 1f)] private float _potionSfxVolume = 0.74f;
        [SerializeField, Range(0f, 1f)] private float _guardSfxVolume = 0.68f;
        [SerializeField, Range(0f, 1f)] private float _parryAttackSfxVolume = 0.74f;
        [SerializeField, Range(0f, 1f)] private float _hitSfxVolume = 0.64f;

        [Header("Trim & Transition Settings")]
        [SerializeField] private float _attackStartOffset = 0.27f;
        [SerializeField] private float _hitStartOffset = 0.055f;
        [SerializeField] private float _bgmCrossfadeDuration = 0.65f;

        private const int SfxPoolSize = 10;
        private const string BgmVolumePrefKey = "GodOfPickaxe.BgmMasterVolumeV2";
        private const string SfxVolumePrefKey = "GodOfPickaxe.SfxMasterVolumeV2";
        private const float DefaultMasterSliderValue = 0.5f;

        private float _bgmMasterVolume = DefaultMasterSliderValue;
        private float _sfxMasterVolume = DefaultMasterSliderValue;

        private AudioSource _bgmSourceA;
        private AudioSource _bgmSourceB;
        private AudioSource _activeBgmSource;
        private AudioSource _fadingOutBgmSource;
        private float _fadeTimer;
        private float _fadeDuration;

        private AudioSource[] _sfxPool;
        private int _sfxPoolCursor;
        private float _lastHitSfxUnscaledTime = -10f;

        public float BgmMasterVolume => _bgmMasterVolume;
        public float SfxMasterVolume => _sfxMasterVolume;
        // 슬라이더 50%(0.5) = 현재 기준 볼륨(1.0배), 0% = 음소거(0배), 100% = 2.0배(최대 1.0 클램프)
        private float EffectiveBgmVolume => Mathf.Clamp01(_bgmVolume * (_bgmMasterVolume * 2f));
        private float SfxGainMultiplier => _sfxMasterVolume * 2f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _bgmMasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumePrefKey, DefaultMasterSliderValue));
            _sfxMasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, DefaultMasterSliderValue));
            InitializeAudioSources();
        }

        public void SetBgmMasterVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Abs(_bgmMasterVolume - clamped) < 0.0005f)
            {
                return;
            }
            _bgmMasterVolume = clamped;
            PlayerPrefs.SetFloat(BgmVolumePrefKey, _bgmMasterVolume);
            PlayerPrefs.Save();

            if (_activeBgmSource != null && _activeBgmSource.isPlaying && _fadeTimer <= 0f)
            {
                _activeBgmSource.volume = EffectiveBgmVolume;
            }
        }

        public void SetSfxMasterVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Abs(_sfxMasterVolume - clamped) < 0.0005f)
            {
                return;
            }
            _sfxMasterVolume = clamped;
            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxMasterVolume);
            PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeAudioSources()
        {
            if (_bgmSourceA != null)
            {
                return;
            }

            _bgmSourceA = CreateChildAudioSource("BGM_A", true);
            _bgmSourceB = CreateChildAudioSource("BGM_B", true);
            _activeBgmSource = _bgmSourceA;

            _sfxPool = new AudioSource[SfxPoolSize];
            for (int i = 0; i < SfxPoolSize; i++)
            {
                _sfxPool[i] = CreateChildAudioSource("SFX_" + i, false);
            }
        }

        private AudioSource CreateChildAudioSource(string childName, bool isLoop)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = isLoop;
            source.spatialBlend = 0f;
            source.volume = isLoop ? 0f : 1f;
            return source;
        }

        private void Update()
        {
            if (_fadeTimer <= 0f)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _fadeTimer = Mathf.Max(0f, _fadeTimer - dt);
            float t = _fadeDuration > 0.001f ? 1f - (_fadeTimer / _fadeDuration) : 1f;
            float targetBgmVol = EffectiveBgmVolume;

            if (_activeBgmSource != null)
            {
                _activeBgmSource.volume = Mathf.Lerp(0f, targetBgmVol, t);
            }
            if (_fadingOutBgmSource != null)
            {
                _fadingOutBgmSource.volume = Mathf.Lerp(targetBgmVol, 0f, t);
                if (_fadeTimer <= 0f)
                {
                    _fadingOutBgmSource.Stop();
                    _fadingOutBgmSource.clip = null;
                    _fadingOutBgmSource = null;
                }
            }
        }

        public void PlayTitleAndTownBgm()
        {
            PlayBgmClip(_bgmTitleAndTown);
        }

        public void PlayBgmForStage(int stageIndex)
        {
            if (stageIndex <= 0)
            {
                PlayBgmClip(_bgmTitleAndTown);
            }
            else if (stageIndex <= 3)
            {
                PlayBgmClip(_bgmFieldStages);
            }
            else
            {
                PlayBgmClip(_bgmBossStage);
            }
        }

        public void PlayBgmClip(AudioClip targetClip)
        {
            InitializeAudioSources();
            if (targetClip == null)
            {
                return;
            }

            if (_activeBgmSource != null && _activeBgmSource.clip == targetClip && _activeBgmSource.isPlaying)
            {
                return;
            }

            bool hadPrevious = _activeBgmSource != null && _activeBgmSource.isPlaying && _activeBgmSource.clip != null;
            AudioSource nextSource = (_activeBgmSource == _bgmSourceA) ? _bgmSourceB : _bgmSourceA;

            if (_fadingOutBgmSource != null && _fadingOutBgmSource != nextSource)
            {
                _fadingOutBgmSource.Stop();
                _fadingOutBgmSource.clip = null;
            }

            _fadingOutBgmSource = hadPrevious ? _activeBgmSource : null;
            _activeBgmSource = nextSource;

            _activeBgmSource.Stop();
            _activeBgmSource.clip = targetClip;
            _activeBgmSource.loop = true;
            _activeBgmSource.time = 0f;
            _activeBgmSource.pitch = 1f;

            if (hadPrevious && _bgmCrossfadeDuration > 0.01f)
            {
                _activeBgmSource.volume = 0f;
                _activeBgmSource.Play();
                _fadeDuration = _bgmCrossfadeDuration;
                _fadeTimer = _bgmCrossfadeDuration;
            }
            else
            {
                _activeBgmSource.volume = EffectiveBgmVolume;
                _activeBgmSource.Play();
                _fadeTimer = 0f;
                _fadeDuration = 0f;
            }
        }

        public void PlayAttackSfx(bool isHeavyOrFinisher = false)
        {
            float pitch = isHeavyOrFinisher
                ? Random.Range(0.86f, 0.93f)
                : Random.Range(0.95f, 1.06f);
            float volume = isHeavyOrFinisher
                ? Mathf.Clamp01(_attackSfxVolume * 1.08f)
                : _attackSfxVolume;
            PlayPooledSfx(_sfxAttack, volume, pitch, _attackStartOffset);
        }

        public void PlayPotionSfx()
        {
            PlayPooledSfx(_sfxPotion, _potionSfxVolume, Random.Range(0.97f, 1.03f), 0f);
        }

        public void PlayGuardSfx()
        {
            PlayPooledSfx(_sfxGuard, _guardSfxVolume, Random.Range(0.95f, 1.05f), 0f);
        }

        public void PlayParryAttackSfx()
        {
            PlayPooledSfx(_sfxParryAttack, _parryAttackSfxVolume, Random.Range(0.97f, 1.03f), 0f);
        }

        public void PlayHitSfx(bool isPlayerVictim = false)
        {
            if (Time.unscaledTime - _lastHitSfxUnscaledTime < 0.03f)
            {
                return;
            }
            _lastHitSfxUnscaledTime = Time.unscaledTime;

            float pitch = isPlayerVictim
                ? Random.Range(0.86f, 0.94f)
                : Random.Range(0.96f, 1.06f);
            PlayPooledSfx(_sfxHit, _hitSfxVolume, pitch, _hitStartOffset);
        }

        private void PlayPooledSfx(AudioClip clip, float volume, float pitch, float startOffsetSeconds)
        {
            InitializeAudioSources();
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0)
            {
                return;
            }

            AudioSource source = null;
            for (int i = 0; i < _sfxPool.Length; i++)
            {
                int idx = (_sfxPoolCursor + i) % _sfxPool.Length;
                if (!_sfxPool[idx].isPlaying)
                {
                    source = _sfxPool[idx];
                    _sfxPoolCursor = (idx + 1) % _sfxPool.Length;
                    break;
                }
            }

            if (source == null)
            {
                source = _sfxPool[_sfxPoolCursor];
                _sfxPoolCursor = (_sfxPoolCursor + 1) % _sfxPool.Length;
            }

            float finalVolume = Mathf.Clamp01(volume * SfxGainMultiplier);
            if (finalVolume <= 0.0005f)
            {
                return;
            }

            source.Stop();
            source.clip = clip;
            source.volume = finalVolume;
            source.pitch = pitch;
            float clampedOffset = Mathf.Clamp(startOffsetSeconds, 0f, Mathf.Max(0f, clip.length - 0.02f));
            source.time = clampedOffset;
            source.Play();
        }
    }
}
