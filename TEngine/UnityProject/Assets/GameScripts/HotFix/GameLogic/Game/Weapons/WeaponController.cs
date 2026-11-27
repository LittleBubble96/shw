using System;
using System.Collections.Generic;
using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(100)]
    public sealed class WeaponController : MonoBehaviour
    {
        private const float AimLerpSpeed = 24f;
        private const float AimSettleAngle = .2f;
        private static readonly int FireTrigger = Animator.StringToHash("Fire");

        private readonly struct AimPose
        {
            internal readonly Quaternion Rotation;
            internal readonly float VerticalScale;
            internal readonly Vector3 Origin;
            internal readonly Vector2 Direction;

            internal AimPose(Quaternion rotation, float verticalScale, Vector3 origin, Vector2 direction)
            {
                Rotation = rotation;
                VerticalScale = verticalScale;
                Origin = origin;
                Direction = direction;
            }
        }

        private CharacterBase _owner;
        private CharacterSpineView _spine;
        private SpriteRenderer _view;
        private Animator _animator;
        private Transform _muzzle;
        private ProjectileManager _projectiles;
        private IReadOnlyList<CharacterBase> _characters;
        private float _aimAngle;

        public WeaponRuntime Equipped { get; private set; }
        public event Action StateChanged;

        private void Awake()
        {
            _owner = GetComponent<CharacterBase>();
            _spine = GetComponentInChildren<CharacterSpineView>();
        }

        internal void BindCombat(ProjectileManager projectiles, IReadOnlyList<CharacterBase> characters)
        {
            _projectiles = projectiles;
            _characters = characters;
        }

        public bool CanEquip(WeaponRuntime weapon)
        {
            return weapon != null && weapon != Equipped && _spine != null && _spine.WeaponSocket != null &&
                   weapon.Config.Prefab != null && weapon.Config.Prefab.TryGetComponent<SpriteRenderer>(out _);
        }

        internal bool TrySwap(WeaponRuntime weapon, out WeaponRuntime previous)
        {
            previous = null;
            if (!CanEquip(weapon))
                return false;

            var view = Instantiate(weapon.Config.Prefab, _spine.WeaponSocket, false);
            view.transform.localPosition = Vector3.zero;
            view.transform.localRotation = Quaternion.identity;
            view.transform.localScale = Vector3.one;
            if (_view != null)
            {
                _view.gameObject.SetActive(false);
                Destroy(_view.gameObject);
            }

            previous = Equipped;
            if (previous == null)
                _aimAngle = _spine.FacingX > 0f ? 0f : 180f;
            Equipped = weapon;
            Equipped.UpdateReload(Time.timeAsDouble);
            _view = view.GetComponent<SpriteRenderer>();
            _animator = view.GetComponent<Animator>();
            _muzzle = view.transform.Find("Muzzle");
            ApplyPose(PoseForDirection(DirectionFromAngle(_aimAngle)));
            return true;
        }

        internal void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }

        public bool TryFire()
        {
            if (!isActiveAndEnabled || Equipped == null || !Equipped.TryConsumeRound(Time.timeAsDouble))
                return false;

            var config = Equipped.Config;
            var projectile = config.DefaultProjectile;
            var damage = Mathf.RoundToInt(projectile.BaseDamage * Equipped.DamageMultiplier);
            var direction = ((Vector2)_view.transform.TransformVector(Vector3.right)).normalized;
            _projectiles.Launch(projectile, _muzzle.position, direction, config.EffectiveRange, damage,
                _owner.Faction, _view.sortingOrder + 1);
            _animator.SetTrigger(FireTrigger);
            NotifyStateChanged();
            return true;
        }

        private void Update()
        {
            if (Equipped != null && Equipped.UpdateReload(Time.timeAsDouble))
                NotifyStateChanged();
        }

        private void LateUpdate()
        {
            if (_view == null)
                return;

            var desired = ResolveAim();
            var desiredAngle = Mathf.Atan2(desired.Direction.y, desired.Direction.x) * Mathf.Rad2Deg;
            var blend = 1f - Mathf.Exp(-AimLerpSpeed * Time.deltaTime);
            _aimAngle = Mathf.LerpAngle(_aimAngle, desiredAngle, blend);

            if (Mathf.Abs(Mathf.DeltaAngle(_aimAngle, desiredAngle)) <= AimSettleAngle)
            {
                _aimAngle = desiredAngle;
                ApplyPose(desired);
            }
            else
            {
                ApplyPose(PoseForDirection(DirectionFromAngle(_aimAngle)));
            }
        }

        private void ApplyPose(AimPose aim)
        {
            _view.transform.localRotation = aim.Rotation;
            _view.transform.localScale = new Vector3(1f, aim.VerticalScale, 1f);
            _view.sortingOrder = _spine.SortingOrder + 1;
        }

        private AimPose ResolveAim()
        {
            var best = PoseForDirection(Vector2.right * _spine.FacingX);
            var nearest = Equipped.Config.EffectiveRange;
            for (var index = 0; index < _characters.Count; index++)
            {
                var actor = _characters[index];
                if (actor == null || !actor.CanBeTargetedBy(_owner.Faction) ||
                    !TryAimAt(actor.Hurtbox.AimPoint, out var aim))
                    continue;

                var distance = Vector2.Distance(aim.Origin, actor.Hurtbox.AimPoint);
                if (distance > nearest || !_projectiles.Trace.CanReach(actor.Hurtbox, _owner.Faction, aim.Origin, aim.Direction, distance))
                    continue;

                best = aim;
                nearest = distance;
            }

            return best;
        }

        private AimPose PoseForDirection(Vector2 direction)
        {
            var local = _spine.WeaponSocket.InverseTransformVector(direction);
            var rotation = FlatRotation(Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg);
            return CreatePose(rotation, VerticalScale(rotation));
        }

        private bool TryAimAt(Vector2 target, out AimPose aim)
        {
            var localTarget = (Vector2)_spine.WeaponSocket.InverseTransformPoint(target);
            var muzzle = (Vector2)_muzzle.localPosition;
            if (localTarget.sqrMagnitude <= muzzle.sqrMagnitude)
            {
                aim = default;
                return false;
            }

            // In grip space, place the target on the barrel line with its original vertical offset.
            var centerAngle = Mathf.Atan2(localTarget.y, localTarget.x) * Mathf.Rad2Deg;
            var barrelAngle = Mathf.Asin(muzzle.y / localTarget.magnitude) * Mathf.Rad2Deg;
            var rotation = FlatRotation(centerAngle - barrelAngle);
            var verticalScale = VerticalScale(rotation);
            if (verticalScale < 0f)
                rotation = FlatRotation(centerAngle + barrelAngle);
            aim = CreatePose(rotation, verticalScale);
            return true;
        }

        private float VerticalScale(Quaternion rotation)
        {
            return _spine.WeaponSocket.TransformVector(rotation * Vector3.up).y < 0f ? -1f : 1f;
        }

        private AimPose CreatePose(Quaternion rotation, float verticalScale)
        {
            var socket = _spine.WeaponSocket;
            var muzzle = _muzzle.localPosition;
            muzzle.y *= verticalScale;
            var origin = socket.TransformPoint(rotation * muzzle);
            var direction = ((Vector2)socket.TransformVector(rotation * Vector3.right)).normalized;
            return new AimPose(rotation, verticalScale, origin, direction);
        }

        private static Quaternion FlatRotation(float angle)
        {
            return Quaternion.Euler(0f, 0f, angle);
        }

        private static Vector2 DirectionFromAngle(float angle)
        {
            var radians = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
