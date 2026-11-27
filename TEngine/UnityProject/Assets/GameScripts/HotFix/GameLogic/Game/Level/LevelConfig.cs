using UnityEngine;

namespace GameLogic
{
    [CreateAssetMenu(menuName = "JieMao/Level Config")]
    public sealed class LevelConfig : ScriptableObject
    {
        [SerializeField] private int _levelId = 1;
        [SerializeField] private string _sceneAddress;
        [SerializeField] private string _playerCharacterId;
        [SerializeField, Min(.01f)] private float _cameraSize = 2.5f;

        public int LevelId => _levelId;
        public string SceneAddress => _sceneAddress;
        public string PlayerCharacterId => _playerCharacterId;
        public float CameraSize => _cameraSize;
    }
}
