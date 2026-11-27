using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using YooAsset;

namespace GameLogic
{
    [Serializable]
    internal sealed class BehaviorTreeDefinition
    {
        [Serializable]
        internal sealed class Node
        {
            public string id;
            public string type;
            public string[] children;
        }

        public string root;
        public Node[] nodes;
    }

    internal sealed class BehaviorTreeLoader
    {
        private readonly Dictionary<string, BehaviorTreeDefinition> _definitions = new();

        internal async UniTask<BehaviorTreeDefinition> LoadAsync(string address)
        {
            if (_definitions.TryGetValue(address, out var definition))
                return definition;

            using var handle = GameModule.Resource.LoadAssetAsyncHandle<TextAsset>(address);
            await handle.ToUniTask();
            if (handle.AssetObject is not TextAsset json)
                throw new InvalidOperationException($"Could not load behavior tree '{address}'.");

            definition = JsonUtility.FromJson<BehaviorTreeDefinition>(json.text);
            if (definition?.nodes == null || string.IsNullOrEmpty(definition.root))
                throw new InvalidOperationException($"Behavior tree '{address}' needs a root and nodes.");

            _definitions.Add(address, definition);
            return definition;
        }
    }
}
