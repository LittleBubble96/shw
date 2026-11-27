using System;
using System.Collections.Generic;
using System.Linq;

namespace GameLogic
{
    internal enum NodeStatus
    {
        Running,
        Success,
        Failure
    }

    internal abstract class BTNode
    {
        internal abstract NodeStatus Tick(MonsterBlackboard board);
        internal virtual void Reset() { }
    }

    internal sealed class BehaviorTreeRunner
    {
        private readonly BTNode _root;

        internal BehaviorTreeRunner(BehaviorTreeDefinition definition)
        {
            var nodes = definition.nodes.ToDictionary(node => node.id);
            _root = Build(definition.root, nodes, new HashSet<string>());
        }

        internal void Tick(MonsterBlackboard board) => _root.Tick(board);
        internal void Reset() => _root.Reset();

        private static BTNode Build(string id, Dictionary<string, BehaviorTreeDefinition.Node> nodes, HashSet<string> ancestors)
        {
            if (!ancestors.Add(id))
                throw new InvalidOperationException($"Behavior tree cycle at '{id}'.");

            var definition = nodes[id];
            var node = definition.type switch
            {
                "PrioritySelector" => (BTNode)new PrioritySelector(Children(definition, nodes, ancestors)),
                "Sequence" => new Sequence(Children(definition, nodes, ancestors)),
                "CanAttack" => new ConditionNode(board => board.Alerted && board.CanAttack(board.Target)),
                "HasAlertedTarget" => new ConditionNode(board => board.Target != null && board.Alerted),
                "HasNewTarget" => new ConditionNode(board => board.Target != null && !board.Alerted),
                "Patrol" => new PatrolNode(),
                "Alert" => new AlertNode(),
                "Chase" => new ChaseNode(),
                "Attack" => new AttackNode(),
                _ => throw new InvalidOperationException($"Unknown behavior tree node type '{definition.type}'.")
            };
            ancestors.Remove(id);
            return node;
        }

        private static BTNode[] Children(BehaviorTreeDefinition.Node definition,
            Dictionary<string, BehaviorTreeDefinition.Node> nodes, HashSet<string> ancestors)
        {
            return definition.children.Select(child => Build(child, nodes, ancestors)).ToArray();
        }
    }

    internal sealed class PrioritySelector : BTNode
    {
        private readonly BTNode[] _children;
        private BTNode _running;

        internal PrioritySelector(BTNode[] children)
        {
            _children = children;
        }

        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            foreach (var child in _children)
            {
                var result = child.Tick(board);
                if (result == NodeStatus.Failure)
                    continue;

                if (_running != child)
                    _running?.Reset();
                if (result == NodeStatus.Success)
                    child.Reset();
                _running = result == NodeStatus.Running ? child : null;
                return result;
            }
            Reset();
            return NodeStatus.Failure;
        }

        internal override void Reset()
        {
            _running?.Reset();
            _running = null;
        }
    }

    internal sealed class Sequence : BTNode
    {
        private readonly BTNode[] _children;
        private int _index;

        internal Sequence(BTNode[] children)
        {
            _children = children;
        }

        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            while (_index < _children.Length)
            {
                var child = _children[_index];
                var result = child.Tick(board);
                if (result == NodeStatus.Running)
                    return result;
                if (result == NodeStatus.Failure)
                {
                    Reset();
                    return result;
                }
                child.Reset();
                _index++;
            }
            _index = 0;
            return NodeStatus.Success;
        }

        internal override void Reset()
        {
            if (_index < _children.Length)
                _children[_index].Reset();
            _index = 0;
        }
    }

    internal sealed class ConditionNode : BTNode
    {
        private readonly Func<MonsterBlackboard, bool> _condition;

        internal ConditionNode(Func<MonsterBlackboard, bool> condition)
        {
            _condition = condition;
        }

        internal override NodeStatus Tick(MonsterBlackboard board)
        {
            return _condition(board) ? NodeStatus.Success : NodeStatus.Failure;
        }
    }
}
