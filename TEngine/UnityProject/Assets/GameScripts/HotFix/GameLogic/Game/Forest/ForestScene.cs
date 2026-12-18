using System;
using Cysharp.Threading.Tasks;
using ForestMap;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameLogic
{
    internal static class ForestScene
    {
        const string Location = "MeadowMap";

        public static async UniTask EnterAsync()
        {
            var previous = Camera.main;
            void Restore()
            {
                if (previous) previous.enabled = true;
            }

            Scene scene = default;
            try
            {
                scene = await GameModule.Scene.LoadSceneAsync(Location, LoadSceneMode.Additive);
                if (!scene.isLoaded) throw new InvalidOperationException("森林地图加载失败");
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (!root.TryGetComponent<ForestLevel>(out var level) || !level.Ready) continue;
                    if (previous) previous.enabled = false;
                    level.RestoreCamera = Restore;
                    level.ReturnHome = () => ExitAsync(level).Forget();
                    if (await GameModule.UI.ShowUIAsyncAwait<UIForestMain>(level) == null)
                        throw new InvalidOperationException("森林界面加载失败");
                    return;
                }
                throw new InvalidOperationException("森林地图未完成初始化，请检查场景组件和资源引用");
            }
            catch
            {
                GameModule.UI.CloseUI<UIForestMain>();
                Restore();
                if (scene.isLoaded) await GameModule.Scene.UnloadAsync(Location);
                throw;
            }
        }

        static async UniTask ExitAsync(ForestLevel level)
        {
            // Stop map input while the additive scene unloads.
            level.enabled = false;
            try
            {
                await UniTask.NextFrame();
                if (!await GameModule.Scene.UnloadAsync(Location))
                    throw new InvalidOperationException("森林地图卸载失败");
            }
            finally
            {
                if (level) level.enabled = true;
            }
            GameModule.UI.CloseUI<UIForestMain>();
            await GameModule.UI.ShowUIAsyncAwait<UITop>();
            await GameModule.UI.ShowUIAsyncAwait<UIHome>();
        }
    }
}
