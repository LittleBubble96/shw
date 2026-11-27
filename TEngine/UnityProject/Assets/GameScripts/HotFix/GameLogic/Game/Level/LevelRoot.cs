using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameLogic
{
    public sealed class LevelRoot : MonoBehaviour
    {
        [SerializeField] private Transform _playerSpawn;
        [SerializeField] private Transform _runtimeActors;

        public Transform PlayerSpawn => _playerSpawn;
        public Transform RuntimeActors => _runtimeActors;

        internal async UniTask SpawnFixedCharactersAsync(CharacterFactory factory)
        {
            foreach (var point in GetComponentsInChildren<CharacterSpawnPoint>())
            {
                if (point.isActiveAndEnabled)
                    await point.SpawnAsync(factory);
            }
        }

        internal async UniTask SpawnFixedResourcesAsync()
        {
            foreach (var point in GetComponentsInChildren<MapResourcePoint>())
            {
                if (point != null)
                    await point.SpawnOnceAsync();
            }
        }
    }
}
