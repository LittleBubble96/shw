using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CapsuleCollider2D))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _impactRadius = .12f;

        private Renderer _visual;

        public CharacterBase Owner { get; private set; }
        public Vector2 AimPoint => transform.position;

        internal void Bind(CharacterBase owner)
        {
            Owner = owner;
            _visual = owner.GetComponentInChildren<Renderer>();
        }

        internal Vector2 ImpactPosition(Vector2 contactPoint)
        {
            return AimPoint + Vector2.ClampMagnitude(contactPoint - AimPoint, _impactRadius);
        }

        internal int SortingOrder => _visual.sortingOrder;
    }
}
