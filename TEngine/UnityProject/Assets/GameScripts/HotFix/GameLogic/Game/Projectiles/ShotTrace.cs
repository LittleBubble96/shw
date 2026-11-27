using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameLogic
{
    internal sealed class ShotTrace
    {
        internal readonly struct Hit
        {
            internal readonly RaycastHit2D Contact;
            internal readonly Hurtbox Hurtbox;

            internal Hit(RaycastHit2D contact, Hurtbox hurtbox)
            {
                Contact = contact;
                Hurtbox = hurtbox;
            }
        }

        private readonly Scene _scene;
        private readonly List<RaycastHit2D> _contacts = new();
        private readonly List<Hit> _results = new();
        private readonly ContactFilter2D _filter = new() { useTriggers = true };

        internal ShotTrace(Scene scene)
        {
            _scene = scene;
        }

        internal IReadOnlyList<Hit> Cast(Vector2 origin, Vector2 direction, float distance)
        {
            _results.Clear();
            if (Physics2D.Raycast(origin, direction, _filter, _contacts, distance) == 0)
                return _results;

            _contacts.Sort(static (left, right) => left.distance.CompareTo(right.distance));
            foreach (var contact in _contacts)
            {
                var collider = contact.collider;
                if (collider.gameObject.scene != _scene)
                    continue;

                if (collider.TryGetComponent<Hurtbox>(out var hurtbox))
                    _results.Add(new Hit(contact, hurtbox));
                else if (!collider.isTrigger && collider.GetComponentInParent<CharacterBase>() == null)
                    _results.Add(new Hit(contact, null));
            }
            return _results;
        }

        internal bool CanReach(Hurtbox target, FactionId faction, Vector2 origin, Vector2 direction, float distance)
        {
            var hits = Cast(origin, direction, distance);
            for (var index = 0; index < hits.Count; index++)
            {
                var hurtbox = hits[index].Hurtbox;
                if (hurtbox == null)
                    return false;
                if (hurtbox.Owner.CanBeTargetedBy(faction))
                    return hurtbox == target;
            }

            return false;
        }

        internal bool IsWorldBlocked(Vector2 origin, Vector2 destination)
        {
            var offset = destination - origin;
            var distance = offset.magnitude;
            if (distance == 0f)
                return false;

            var hits = Cast(origin, offset / distance, distance);
            for (var index = 0; index < hits.Count; index++)
            {
                if (hits[index].Hurtbox == null)
                    return true;
            }
            return false;
        }
    }
}
