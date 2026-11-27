using System;
using System.Collections.Generic;
using System.Linq;
using GameConfig.weapon;
using UnityEngine;

namespace GameLogic
{
    public sealed class WeaponRuntime
    {
        private double _nextFireTime;
        private double _reloadEndTime;

        public WeaponRuntime(WeaponConfig config, IEnumerable<ConfWeaponCard> cards)
        {
            Config = config;
            Ammo = config.MagazineSize;
            EquippedCards = Array.AsReadOnly(cards.ToArray());
            DisplayName = EquippedCards.Count == 0
                ? Config.DisplayName
                : Config.DisplayName + " · " + string.Join("、", EquippedCards.Select(card => card.DisplayName));
            ReloadTimeMs = Mathf.Max(50, Mathf.RoundToInt(Config.ReloadTimeMs * (1f + EquippedCards.Sum(card => card.ReloadTimePercent))));
            FireIntervalMs = Mathf.Max(20, Mathf.RoundToInt(Config.FireIntervalMs / Mathf.Max(.01f, 1f + EquippedCards.Sum(card => card.FireRatePercent))));
            DamageMultiplier = Config.DamageMultiplier * Mathf.Max(0f, 1f + EquippedCards.Sum(card => card.DamagePercent));
        }

        public WeaponConfig Config { get; }
        public IReadOnlyList<ConfWeaponCard> EquippedCards { get; }
        public string DisplayName { get; }
        public int ReloadTimeMs { get; }
        public int FireIntervalMs { get; }
        public float DamageMultiplier { get; }
        public int Ammo { get; private set; }

        internal bool TryConsumeRound(double now)
        {
            if (Ammo == 0 || now < _nextFireTime)
                return false;

            Ammo--;
            _nextFireTime = now + FireIntervalMs * .001;
            if (Ammo == 0)
                _reloadEndTime = now + ReloadTimeMs * .001;
            return true;
        }

        internal bool UpdateReload(double now)
        {
            if (Ammo != 0 || now < _reloadEndTime)
                return false;

            Ammo = Config.MagazineSize;
            return true;
        }
    }
}
