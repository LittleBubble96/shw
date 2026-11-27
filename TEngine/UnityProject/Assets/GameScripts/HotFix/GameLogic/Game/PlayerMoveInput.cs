using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    public sealed class PlayerMoveInput : MonoBehaviour
    {
        private Vector2 _stickDirection;

        internal Vector2 ReadDirection()
        {
            if (_stickDirection.sqrMagnitude > 0f)
                return _stickDirection;

            var keyboard = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            return Vector2.ClampMagnitude(keyboard, 1f);
        }

        public void SetStickDirection(Vector2 direction)
        {
            _stickDirection = Vector2.ClampMagnitude(direction, 1f);
        }

        private void OnDisable()
        {
            _stickDirection = Vector2.zero;
        }
    }
}
