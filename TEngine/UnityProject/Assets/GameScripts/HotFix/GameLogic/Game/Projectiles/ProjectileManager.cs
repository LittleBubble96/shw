using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GameConfig.projectile;
using UnityEngine;
using YooAsset;

namespace GameLogic
{
    [DisallowMultipleComponent]
    public sealed class ProjectileManager : MonoBehaviour
    {
        private const string HitImpactAddress = "HitImpact";

        private sealed class ProjectilePool
        {
            internal readonly Stack<ProjectileFlight> Available = new();
            internal AssetHandle Handle;
        }

        private sealed class ProjectileFlight
        {
            internal SpriteRenderer View;
            internal ProjectilePool Pool;
            internal Vector2 Direction;
            internal float Speed;
            internal float DistanceLeft;
            internal int Damage;
            internal int PierceLeft;
            internal FactionId Faction;
            internal readonly HashSet<CharacterBase> HitTargets = new();
        }

        private readonly Dictionary<string, ProjectilePool> _pools = new();
        private readonly List<ProjectileFlight> _active = new();
        private readonly Stack<SpriteRenderer> _availableImpacts = new();
        private readonly List<(SpriteRenderer View, double EndTime)> _impacts = new();
        private AssetHandle _impactHandle;
        private float _impactDuration;

        internal ShotTrace Trace { get; private set; }

        internal async UniTask PrepareAsync()
        {
            Trace = new ShotTrace(gameObject.scene);
            var tables = ConfigSystem.Instance.Tables;
            await tables.TbProjectileAsync();
            foreach (var row in tables.TbProjectile.DataList)
            {
                var handle = GameModule.Resource.LoadAssetAsyncHandle<GameObject>(row.PrefabAddress);
                _pools.Add(row.Id, new ProjectilePool { Handle = handle });
                await handle.ToUniTask();
                if (handle.AssetObject is not GameObject prefab || !prefab.TryGetComponent<SpriteRenderer>(out _))
                    throw new InvalidOperationException($"Projectile '{row.Id}' needs a SpriteRenderer prefab at '{row.PrefabAddress}'.");
            }

            _impactHandle = GameModule.Resource.LoadAssetAsyncHandle<GameObject>(HitImpactAddress);
            await _impactHandle.ToUniTask();
            if (_impactHandle.AssetObject is not GameObject impact || !impact.TryGetComponent<Animator>(out var animator))
                throw new InvalidOperationException($"'{HitImpactAddress}' needs an Animator prefab.");
            _impactDuration = animator.runtimeAnimatorController.animationClips[0].length;
        }

        internal void Launch(ConfProjectile config, Vector3 position, Vector2 direction, float range, int damage,
            FactionId faction, int sortingOrder)
        {
            var pool = _pools[config.Id];
            if (!pool.Available.TryPop(out var flight))
            {
                var view = Instantiate((GameObject)pool.Handle.AssetObject, transform).GetComponent<SpriteRenderer>();
                flight = new ProjectileFlight { View = view, Pool = pool };
            }

            flight.Direction = direction;
            flight.Speed = config.Speed;
            flight.DistanceLeft = range;
            flight.Damage = damage;
            flight.PierceLeft = config.PierceCount;
            flight.Faction = faction;
            var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            flight.View.transform.SetPositionAndRotation(position, rotation);
            flight.View.sortingOrder = sortingOrder;
            flight.View.gameObject.SetActive(true);
            _active.Add(flight);
        }

        private void FixedUpdate()
        {
            for (var index = _active.Count - 1; index >= 0; index--)
            {
                var flight = _active[index];
                if (Advance(flight))
                    continue;

                flight.View.gameObject.SetActive(false);
                flight.HitTargets.Clear();
                flight.Pool.Available.Push(flight);
                var last = _active.Count - 1;
                _active[index] = _active[last];
                _active.RemoveAt(last);
            }
        }

        private bool Advance(ProjectileFlight flight)
        {
            var position = flight.View.transform.position;
            var distance = Mathf.Min(flight.Speed * Time.fixedDeltaTime, flight.DistanceLeft);
            var hits = Trace.Cast(position, flight.Direction, distance);
            for (var index = 0; index < hits.Count; index++)
            {
                var hit = hits[index];
                var hurtbox = hit.Hurtbox;
                if (hurtbox == null)
                {
                    var renderer = hit.Contact.collider.GetComponentInParent<Renderer>();
                    var sortingOrder = renderer != null ? renderer.sortingOrder : flight.View.sortingOrder;
                    PlayImpact(hit.Contact.point, Mathf.Max(sortingOrder, flight.View.sortingOrder) + 1);
                    return false;
                }

                var target = hurtbox.Owner;
                if (flight.HitTargets.Contains(target) || !target.TryTakeDamage(flight.Faction, flight.Damage))
                    continue;

                PlayImpact(hurtbox.ImpactPosition(hit.Contact.point), Mathf.Max(hurtbox.SortingOrder, flight.View.sortingOrder) + 1);
                if (flight.PierceLeft == 0)
                    return false;

                flight.PierceLeft--;
                flight.HitTargets.Add(target);
            }

            flight.View.transform.position = position + (Vector3)(flight.Direction * distance);
            flight.DistanceLeft -= distance;
            return flight.DistanceLeft > 0f;
        }

        private void PlayImpact(Vector2 position, int sortingOrder)
        {
            if (!_availableImpacts.TryPop(out var view))
                view = Instantiate((GameObject)_impactHandle.AssetObject, transform).GetComponent<SpriteRenderer>();

            view.transform.position = position;
            view.sortingOrder = sortingOrder;
            view.gameObject.SetActive(true);
            _impacts.Add((view, Time.timeAsDouble + _impactDuration));
        }

        private void Update()
        {
            for (var index = _impacts.Count - 1; index >= 0; index--)
            {
                var impact = _impacts[index];
                if (Time.timeAsDouble < impact.EndTime)
                    continue;

                impact.View.gameObject.SetActive(false);
                _availableImpacts.Push(impact.View);
                _impacts.RemoveAt(index);
            }
        }

        private void OnDestroy()
        {
            _impactHandle?.Release();
            foreach (var pool in _pools.Values)
                pool.Handle.Release();
        }
    }
}
