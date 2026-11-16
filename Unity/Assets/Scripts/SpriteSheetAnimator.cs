using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteSheetAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private Sprite[] _frames;
        [SerializeField] private float _frameDuration = 0.22f;

        private float _timer;
        private int _currentFrame;

        public int CurrentFrame => _currentFrame;

        private void Awake()
        {
            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponent<SpriteRenderer>();
            }
            if (_frames != null && _frames.Length > 0 && _spriteRenderer != null)
            {
                _spriteRenderer.sprite = _frames[0];
            }
        }

        public void Configure(SpriteRenderer spriteRenderer, Sprite[] frames, float frameDuration)
        {
            _spriteRenderer = spriteRenderer;
            _frames = frames;
            _frameDuration = frameDuration > 0.01f ? frameDuration : 0.22f;
            if (_frames != null && _frames.Length > 0 && _spriteRenderer != null)
            {
                _spriteRenderer.sprite = _frames[0];
            }
        }

        private void Update()
        {
            if (_frames == null || _frames.Length <= 1 || _spriteRenderer == null)
            {
                return;
            }

            _timer += Time.deltaTime;
            if (_timer >= _frameDuration)
            {
                _timer -= _frameDuration;
                _currentFrame = (_currentFrame + 1) % _frames.Length;
                _spriteRenderer.sprite = _frames[_currentFrame];
            }
        }
    }
}
