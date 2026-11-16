using UnityEngine;

namespace GodOfPickaxe
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class SwampZone : MonoBehaviour
    {
        [SerializeField] private float _moveSpeedMultiplier = 0.70f;
        [SerializeField] private float _jumpForceMultiplier = 0.70f;

        public float MoveSpeedMultiplier => _moveSpeedMultiplier;
        public float JumpForceMultiplier => _jumpForceMultiplier;

        private void Awake()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void Configure(float moveSpeedMultiplier, float jumpForceMultiplier)
        {
            _moveSpeedMultiplier = moveSpeedMultiplier;
            _jumpForceMultiplier = jumpForceMultiplier;
        }
    }
}
