using System.Collections.Generic;
using GameConfig.monster;
using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    public sealed class MonsterAI : MonoBehaviour
    {
        private const double PerceptionInterval = .10;
        private static readonly Color AlertTint = new(1f, .87f, .45f);
        private static readonly Color WindupTint = new(1f, .48f, .32f);
        private BehaviorTreeRunner _tree;
        private MonsterBlackboard _board;
        private IReadOnlyList<CharacterBase> _characters;
        private CharacterSpineView _view;
        private MonsterCue _appliedCue;
        private double _nextSenseTime;

        internal void Initialize(CharacterBase self, ConfMonsterAI profile, Transform[] patrolRoute,
            ShotTrace trace, IReadOnlyList<CharacterBase> characters, BehaviorTreeRunner tree)
        {
            _board = new MonsterBlackboard(self, profile, patrolRoute, trace);
            _characters = characters;
            _tree = tree;
            _view = self.GetComponentInChildren<CharacterSpineView>();
        }

        internal Vector2 ReadDirection() => _board.MoveDirection;

        private void Update()
        {
            _board.Now = Time.timeAsDouble;
            if (_board.Now >= _nextSenseTime)
            {
                _nextSenseTime = _board.Now + PerceptionInterval;
                RefreshTarget();
            }

            _board.MoveDirection = Vector2.zero;
            _board.Cue = MonsterCue.None;
            _tree.Tick(_board);
            if (_board.Cue == _appliedCue)
                return;

            _appliedCue = _board.Cue;
            _view.SetTint(_appliedCue switch
            {
                MonsterCue.Alert => AlertTint,
                MonsterCue.Windup => WindupTint,
                _ => Color.white
            });
        }

        private void RefreshTarget()
        {
            var range = _board.Profile.DetectionRange;
            var nearest = range * range;
            if (_board.TryReach(_board.Target, nearest, out _))
                return;

            CharacterBase target = null;
            for (var index = 0; index < _characters.Count; index++)
            {
                var candidate = _characters[index];
                if (!_board.TryReach(candidate, nearest, out var distance))
                    continue;

                nearest = distance;
                target = candidate;
            }

            _board.Target = target;
            _board.Alerted = false;
        }
    }
}
