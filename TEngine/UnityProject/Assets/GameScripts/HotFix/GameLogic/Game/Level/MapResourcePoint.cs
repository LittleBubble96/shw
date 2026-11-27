using Cysharp.Threading.Tasks;
using UnityEngine;

namespace GameLogic
{
    public abstract class MapResourcePoint : MonoBehaviour
    {
        private bool _spawned;
        private bool _spawning;

        public abstract string EditorLabel { get; }

        internal async UniTask SpawnOnceAsync()
        {
            if (_spawned || _spawning || !isActiveAndEnabled)
                return;

            _spawning = true;
            try
            {
                _spawned = await SpawnResourceAsync();
            }
            finally
            {
                _spawning = false;
            }
        }

        protected abstract UniTask<bool> SpawnResourceAsync();
    }
}
