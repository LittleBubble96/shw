using System;
using Cysharp.Threading.Tasks;
using GameLogic.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using YooAsset;

namespace GameLogic
{
    internal static class BattleSession
    {

        private static bool _entering;
        private static Scene _currentScene;

        internal static async UniTask EnterLevelAsync(int levelId)
        {
            if (_entering || _currentScene.isLoaded)
                throw new InvalidOperationException("A level session is already active.");

            _entering = true;
            var scene = default(Scene);
            string sceneAddress = null;
            var controlsOpened = false;
            try
            {
                using var configHandle = GameModule.Resource.LoadAssetAsyncHandle<LevelConfig>($"LevelConfig_{levelId}");
                await configHandle.ToUniTask();
                if (configHandle.Status != EOperationStatus.Succeed ||
                    configHandle.AssetObject is not LevelConfig config ||
                    config.LevelId != levelId || string.IsNullOrWhiteSpace(config.SceneAddress))
                    throw new InvalidOperationException($"Level {levelId} has no valid configuration.");

                sceneAddress = config.SceneAddress;
                scene = await GameModule.Scene.LoadSceneAsync(sceneAddress, LoadSceneMode.Additive);
                if (!scene.isLoaded)
                    throw new InvalidOperationException($"Could not load {sceneAddress}.");

                LevelRoot level = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.TryGetComponent(out level))
                        break;
                }
                if (level == null || level.PlayerSpawn == null || level.RuntimeActors == null)
                    throw new InvalidOperationException($"{sceneAddress} is missing its spawn configuration.");

                var projectiles = level.gameObject.AddComponent<ProjectileManager>();
                await projectiles.PrepareAsync();
                var factory = new CharacterFactory(level.RuntimeActors, projectiles.Trace);
                var player = await factory.CreateAsync(config.PlayerCharacterId, level.PlayerSpawn,
                    FactionId.Player, CharacterControl.PlayerInput);
                var interactor = player.gameObject.AddComponent<PlayerInteractor>();
                interactor.Weapons.BindCombat(projectiles, factory.Characters);
                await level.SpawnFixedCharactersAsync(factory);
                await level.SpawnFixedResourcesAsync();
                var input = player.GetComponent<PlayerMoveInput>();
                controlsOpened = await GameModule.UI.ShowUIAsyncAwait<UIPlayerControls>(input, interactor) != null;
                if (!controlsOpened)
                    throw new InvalidOperationException("Could not open the player controls.");

                CameraManager.Instance.Follow(player.transform, config.CameraSize);
                _currentScene = scene;
            }
            catch
            {
                if (controlsOpened)
                    GameModule.UI.CloseUI<UIPlayerControls>();
                if (scene.isLoaded)
                    await GameModule.Scene.UnloadAsync(sceneAddress);
                throw;
            }
            finally
            {
                _entering = false;
            }
        }
    }
}
