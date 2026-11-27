using System;
using Cysharp.Threading.Tasks;
using GameConfig.interaction;
using UnityEngine;
using YooAsset;

namespace GameLogic
{
    [DisallowMultipleComponent]
    public sealed class WeaponResourcePoint : MapResourcePoint
    {
        [SerializeField] private string _interactableId;
        [SerializeField] private SpriteRenderer _editorPreview;

        private AssetHandle _prefabHandle;

        public string InteractableId => _interactableId;
        public override string EditorLabel => string.IsNullOrWhiteSpace(_interactableId) ? "武器资源点" : _interactableId;

        protected override async UniTask<bool> SpawnResourceAsync()
        {
            if (_editorPreview != null)
                _editorPreview.enabled = false;

            var tables = ConfigSystem.Instance.Tables;
            await tables.TbWeaponCardAsync();
            await tables.TbInteractableAsync();
            var interaction = tables.TbInteractable.Get(_interactableId);
            if (interaction.Type != InteractableType.PickupWeapon)
                throw new InvalidOperationException($"'{_interactableId}' is not a weapon pickup.");
            await tables.TbWeaponAsync();

            var row = tables.TbWeapon.Get(interaction.WeaponId);
            var handle = GameModule.Resource.LoadAssetAsyncHandle<GameObject>(row.PrefabAddress);
            try
            {
                await handle.ToUniTask();
                if (this == null || !isActiveAndEnabled)
                    return false;
                if (handle.AssetObject is not GameObject prefab)
                    throw new InvalidOperationException($"Pickup '{_interactableId}' could not load '{row.PrefabAddress}'.");

                var weapon = new WeaponRuntime(new WeaponConfig(row, prefab), interaction.InitialCardIds_Ref);
                WeaponPickup.Spawn(transform, weapon, interaction.Radius, interaction.Prompt);
                _prefabHandle = handle;
                return true;
            }
            finally
            {
                if (_prefabHandle != handle)
                    handle.Release();
            }
        }

        private void OnDestroy()
        {
            _prefabHandle?.Release();
        }
    }
}
