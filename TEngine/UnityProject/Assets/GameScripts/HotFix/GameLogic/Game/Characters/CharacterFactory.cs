using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using GameConfig.monster;
using UnityEngine;

namespace GameLogic
{
    internal sealed class CharacterFactory
    {
        private readonly Transform _parent;
        private readonly ShotTrace _trace;
        private readonly BehaviorTreeLoader _behaviorTrees = new();
        private readonly List<CharacterBase> _characters = new();

        internal IReadOnlyList<CharacterBase> Characters => _characters;

        internal CharacterFactory(Transform parent, ShotTrace trace)
        {
            _parent = parent;
            _trace = trace;
        }

        internal async UniTask<CharacterBase> CreateAsync(string characterId, Transform spawn, FactionId faction,
            CharacterControl control, Transform[] patrolRoute = null)
        {
            var tables = ConfigSystem.Instance.Tables;
            await tables.TbMonsterAIAsync();
            await tables.TbCharacterAsync();
            var config = tables.TbCharacter.Get(characterId);
            ConfMonsterAI profile = null;
            BehaviorTreeRunner tree = null;
            if (control == CharacterControl.AI)
            {
                profile = config.AiId_Ref ?? throw new InvalidOperationException(
                    $"Character '{characterId}' needs an AI ID to use AI control.");
                tree = new BehaviorTreeRunner(await _behaviorTrees.LoadAsync(profile.TreeAddress));
            }

            var instance = await GameModule.Resource.LoadGameObjectAsync(config.PrefabAddress, _parent);
            if (instance == null)
                throw new InvalidOperationException($"Could not load '{config.PrefabAddress}' for character '{characterId}'.");

            instance.name = characterId;
            instance.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            if (!string.IsNullOrEmpty(config.SkinId))
                instance.GetComponentInChildren<CharacterSpineView>().ApplySkin(config.SkinId);

            var actor = instance.AddComponent<CharacterBase>();
            actor.Initialize(config, faction, control);
            Func<Vector2> readDirection = null;
            switch (control)
            {
                case CharacterControl.PlayerInput:
                    readDirection = instance.AddComponent<PlayerMoveInput>().ReadDirection;
                    break;
                case CharacterControl.AI:
                    var ai = instance.AddComponent<MonsterAI>();
                    ai.Initialize(actor, profile, patrolRoute ?? Array.Empty<Transform>(), _trace, _characters, tree);
                    readDirection = ai.ReadDirection;
                    break;
            }
            if (readDirection != null)
                instance.AddComponent<CharacterMovement>().Initialize(config.MoveSpeed, readDirection);
            else if (instance.TryGetComponent<Rigidbody2D>(out var body))
                body.bodyType = RigidbodyType2D.Static;

            _characters.Add(actor);
            return actor;
        }

    }
}
