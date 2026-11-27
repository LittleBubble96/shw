using System;
using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class CharacterMovement : MonoBehaviour
    {
        private float _speed;
        private Rigidbody2D _body;
        private Func<Vector2> _readDirection;

        internal void Initialize(float speed, Func<Vector2> readDirection)
        {
            _body = GetComponent<Rigidbody2D>();
            _speed = speed;
            _readDirection = readDirection;
        }

        private void FixedUpdate()
        {
            _body.velocity = _readDirection() * _speed;
        }

        private void OnDisable()
        {
            if (_body != null)
                _body.velocity = Vector2.zero;
        }
    }
}
