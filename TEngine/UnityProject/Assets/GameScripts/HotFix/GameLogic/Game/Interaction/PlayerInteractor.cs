using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(WeaponController))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        private readonly Dictionary<Collider2D, IInteractable> _nearby = new();
        private Collider2D _body;
        private IInteractable _target;

        public WeaponController Weapons { get; private set; }
        public string Prompt { get; private set; }
        public event Action PromptChanged;

        private void Awake()
        {
            _body = GetComponent<Collider2D>();
            Weapons = GetComponent<WeaponController>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.isTrigger && other.TryGetComponent<IInteractable>(out var interactable))
            {
                _nearby[other] = interactable;
                RefreshTarget();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_nearby.Remove(other))
                RefreshTarget();
        }

        private void LateUpdate()
        {
            RefreshTarget();
        }

        private void OnDisable()
        {
            _nearby.Clear();
            RefreshTarget();
        }

        public bool TryInteract()
        {
            if (!isActiveAndEnabled || _body == null)
                return false;

            RefreshTarget();
            var success = _target != null && _target.TryInteract(this);
            RefreshTarget();
            return success;
        }

        private void RefreshTarget()
        {
            var nearest = float.PositiveInfinity;
            _target = null;
            foreach (var candidate in _nearby)
            {
                var area = candidate.Key;
                if (!area || !area.enabled || !area.gameObject.activeInHierarchy || !candidate.Value.CanInteract(this))
                    continue;

                var distance = (area.bounds.center - transform.position).sqrMagnitude;
                if (distance >= nearest || _body == null || !_body.Distance(area).isOverlapped)
                    continue;

                nearest = distance;
                _target = candidate.Value;
            }

            var prompt = _target?.Prompt;
            if (Prompt == prompt)
                return;
            Prompt = prompt;
            PromptChanged?.Invoke();
        }
    }
}
