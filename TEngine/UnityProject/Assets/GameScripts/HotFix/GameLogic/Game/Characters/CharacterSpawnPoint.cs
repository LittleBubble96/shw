using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    public sealed class CharacterSpawnPoint : MonoBehaviour
    {
        [SerializeField] private string _characterId;
        [SerializeField] private FactionId _faction;
        [SerializeField] private CharacterControl _control;
        [SerializeField] private Transform[] _patrolRoute = Array.Empty<Transform>();

        public string CharacterId => _characterId;

        internal async UniTask SpawnAsync(CharacterFactory factory)
        {
            var actor = await factory.CreateAsync(_characterId, transform, _faction, _control, _patrolRoute);
            if (TryGetComponent<SpriteRenderer>(out var preview))
            {
                if (actor.TryGetComponent<SpriteRenderer>(out var sprite))
                    sprite.sortingOrder = preview.sortingOrder;
                preview.enabled = false;
            }
        }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying && !TryGetComponent<SpriteRenderer>(out _))
                Gizmos.DrawWireSphere(transform.position, .2f);
        }

        private void OnDrawGizmosSelected()
        {
            if (Application.isPlaying || _control != CharacterControl.AI)
                return;

            Gizmos.color = new Color(1f, .72f, .25f);
            var previous = transform.position;
            foreach (var waypoint in _patrolRoute)
            {
                if (waypoint == null)
                    continue;
                Gizmos.DrawLine(previous, waypoint.position);
                Gizmos.DrawSphere(waypoint.position, .06f);
                previous = waypoint.position;
            }
        }
    }
}
