using UnityEngine;

namespace GodOfPickaxe
{
    public class BossSpellPortal : MonoBehaviour
    {
        private SpriteRenderer _spriteRenderer;
        private Sprite[] _frames;
        private PlayerController _player;
        private int _damage;
        private float _frameDuration = 0.085f;
        private float _hitRadiusX = 1.35f;
        private float _timer;
        private int _frameIndex;
        private bool _hasDealtDamage;

        public void Initialize(
            Sprite[] spellFrames,
            PlayerController player,
            int damage,
            float frameDuration = 0.085f,
            float hitRadiusX = 1.35f)
        {
            _frames = spellFrames;
            _player = player;
            _damage = damage;
            _frameDuration = frameDuration;
            _hitRadiusX = hitRadiusX;
            _timer = 0f;
            _frameIndex = 0;
            _hasDealtDamage = false;

            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null)
            {
                _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            _spriteRenderer.sortingOrder = 8;
            if (_frames != null && _frames.Length > 0)
            {
                _spriteRenderer.sprite = _frames[0];
            }
        }

        private void Update()
        {
            if (_frames == null || _frames.Length == 0 ||
                _player == null || _player.IsTitleScreenOpen || _player.IsEndingScreenOpen || _player.IsEndingPending)
            {
                Destroy(gameObject);
                return;
            }

            _timer += Time.deltaTime;
            if (_timer < _frameDuration)
            {
                return;
            }

            _timer -= _frameDuration;
            _frameIndex++;

            if (_frameIndex >= _frames.Length)
            {
                Destroy(gameObject);
                return;
            }

            if (_spriteRenderer != null)
            {
                _spriteRenderer.sprite = _frames[_frameIndex];
            }

            // Spell frames 0..3 (48..51): Portal opening warning
            // Spell frames 4..10 (52..58): Giant dark hand slams down to the ground!
            if (!_hasDealtDamage && _frameIndex >= 6 && _frameIndex <= 9)
            {
                if (_player != null && !_player.IsDead && !_player.IsInputLocked)
                {
                    float dx = Mathf.Abs(_player.transform.position.x - transform.position.x);
                    float dy = Mathf.Abs(_player.transform.position.y - transform.position.y);
                    if (dx <= _hitRadiusX && dy <= 2.4f)
                    {
                        _hasDealtDamage = true;
                        _player.TakeDamage(_damage, transform.position.x);
                        if (!_player.LastHitWasParried)
                        {
                            int knockDir = (_player.transform.position.x >= transform.position.x) ? 1 : -1;
                            _player.ApplyKnockback(knockDir, 7.2f, 2.5f);
                        }
                    }
                }
            }
        }
    }
}
