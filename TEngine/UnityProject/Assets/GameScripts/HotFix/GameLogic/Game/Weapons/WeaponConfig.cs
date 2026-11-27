using GameConfig.projectile;
using GameConfig.weapon;
using UnityEngine;

namespace GameLogic
{
    public sealed class WeaponConfig
    {
        private readonly ConfWeapon _row;

        internal WeaponConfig(ConfWeapon row, GameObject prefab)
        {
            _row = row;
            Prefab = prefab;
        }

        public string Id => _row.Id;
        public string DisplayName => _row.DisplayName;
        public GameObject Prefab { get; }
        public int ReloadTimeMs => _row.ReloadTimeMs;
        public int FireIntervalMs => _row.FireIntervalMs;
        public float DamageMultiplier => _row.DamageMultiplier;
        public int MagazineSize => _row.MagazineSize;
        public float AttackRange => _row.AttackRange;
        public ConfProjectile DefaultProjectile => _row.ProjectileIds_Ref[0];
        public float EffectiveRange => Mathf.Min(AttackRange, DefaultProjectile.MaxDistance);
    }
}
