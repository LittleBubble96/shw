using GameConfig.character;
using UnityEngine;

namespace GameLogic
{
    public enum FactionId
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2
    }

    public enum CharacterControl
    {
        Stationary = 0,
        PlayerInput = 1,
        AI = 2
    }

    [DisallowMultipleComponent]
    public sealed class CharacterBase : MonoBehaviour
    {
        public ConfCharacter Config { get; private set; }
        public FactionId Faction { get; private set; }
        public CharacterControl Control { get; private set; }
        public int CurrentHp { get; private set; }
        public Hurtbox Hurtbox { get; private set; }

        internal void Initialize(ConfCharacter config, FactionId faction, CharacterControl control)
        {
            Config = config;
            Faction = faction;
            Control = control;
            CurrentHp = config.MaxHp;
            Hurtbox = GetComponentInChildren<Hurtbox>();
            Hurtbox.Bind(this);
        }

        public bool CanBeTargetedBy(FactionId sourceFaction)
        {
            return isActiveAndEnabled && CurrentHp > 0 && Faction != sourceFaction &&
                   Faction != FactionId.Neutral && sourceFaction != FactionId.Neutral;
        }

        public bool TryTakeDamage(FactionId sourceFaction, int amount)
        {
            if (amount <= 0 || !CanBeTargetedBy(sourceFaction))
                return false;

            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            if (CurrentHp == 0)
                gameObject.SetActive(false);
            return true;
        }
    }
}
