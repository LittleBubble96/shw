using GameConfig.monster;
using UnityEngine;

namespace GameLogic
{
    internal enum MonsterCue
    {
        None,
        Alert,
        Windup
    }

    internal sealed class MonsterBlackboard
    {
        internal readonly CharacterBase Self;
        internal readonly ConfMonsterAI Profile;
        internal readonly Transform[] PatrolRoute;
        private readonly ShotTrace _trace;

        internal CharacterBase Target;
        internal bool Alerted;
        internal Vector2 MoveDirection;
        internal MonsterCue Cue;
        internal double Now;

        internal MonsterBlackboard(CharacterBase self, ConfMonsterAI profile, Transform[] patrolRoute, ShotTrace trace)
        {
            Self = self;
            Profile = profile;
            PatrolRoute = patrolRoute;
            _trace = trace;
        }

        internal bool CanAttack(CharacterBase target)
        {
            var range = Profile.AttackRange;
            return TryReach(target, range * range, out _);
        }

        internal bool TryReach(CharacterBase target, float rangeSquared, out float distanceSquared)
        {
            distanceSquared = 0f;
            if (target == null || !target.CanBeTargetedBy(Self.Faction))
                return false;

            Vector2 origin = Self.transform.position;
            Vector2 destination = target.transform.position;
            distanceSquared = (destination - origin).sqrMagnitude;
            return distanceSquared <= rangeSquared && !_trace.IsWorldBlocked(origin, destination);
        }
    }
}
