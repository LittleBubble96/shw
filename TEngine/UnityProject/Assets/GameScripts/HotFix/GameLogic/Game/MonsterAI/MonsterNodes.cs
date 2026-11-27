using UnityEngine;

namespace GameLogic
{
    internal sealed class PatrolNode : BTNode
    {
        private const float ArrivalDistance = .08f;
        private int _waypoint;

        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            var route = board.PatrolRoute;
            if (route.Length == 0)
                return NodeStatus.Running;

            Vector2 offset = route[_waypoint].position - board.Self.transform.position;
            if (offset.sqrMagnitude <= ArrivalDistance * ArrivalDistance)
            {
                _waypoint = (_waypoint + 1) % route.Length;
                return NodeStatus.Running;
            }

            board.MoveDirection = offset.normalized;
            return NodeStatus.Running;
        }
    }

    internal sealed class AlertNode : BTNode
    {
        private CharacterBase _target;
        private double _endsAt;

        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            if (board.Target == null)
                return NodeStatus.Failure;

            if (_target != board.Target)
            {
                _target = board.Target;
                _endsAt = board.Now + board.Profile.AlertMs * .001;
            }

            if (board.Now < _endsAt)
            {
                board.Cue = MonsterCue.Alert;
                return NodeStatus.Running;
            }

            board.Alerted = true;
            return NodeStatus.Success;
        }

        internal override void Reset() => _target = null;
    }

    internal sealed class ChaseNode : BTNode
    {
        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            if (board.Target == null || !board.Alerted)
                return NodeStatus.Failure;

            Vector2 offset = board.Target.transform.position - board.Self.transform.position;
            board.MoveDirection = offset.normalized;
            return NodeStatus.Running;
        }
    }

    internal sealed class AttackNode : BTNode
    {
        private CharacterBase _target;
        private double _strikeAt;
        private double _readyAt;
        private bool _started;
        private bool _struck;

        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            if (!_started)
            {
                if (board.Target == null)
                    return NodeStatus.Failure;

                _started = true;
                _target = board.Target;
                _strikeAt = board.Now + board.Profile.WindupMs * .001;
            }

            if (!_struck)
            {
                if (board.Now < _strikeAt)
                {
                    board.Cue = MonsterCue.Windup;
                    return NodeStatus.Running;
                }

                if (board.CanAttack(_target))
                    _target.TryTakeDamage(board.Self.Faction, board.Profile.Damage);
                _struck = true;
                _readyAt = board.Now + board.Profile.RecoveryMs * .001;
            }

            return board.Now < _readyAt ? NodeStatus.Running : NodeStatus.Success;
        }

        internal override void Reset()
        {
            _target = null;
            _started = false;
            _struck = false;
        }
    }
}
