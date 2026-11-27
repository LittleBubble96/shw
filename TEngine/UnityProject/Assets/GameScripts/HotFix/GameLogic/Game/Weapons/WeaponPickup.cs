using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class WeaponPickup : MonoBehaviour, IInteractable
    {
        private SpriteRenderer _renderer;
        private string _actionPrompt;

        public WeaponRuntime Weapon { get; private set; }
        public string Prompt { get; private set; }

        internal static void Spawn(Transform point, WeaponRuntime weapon, float radius, string actionPrompt)
        {
            var drop = new GameObject("WeaponPickup");
            drop.transform.SetParent(point, false);
            var pickup = drop.AddComponent<WeaponPickup>();
            pickup._actionPrompt = actionPrompt;
            var visual = new GameObject("WeaponSprite").transform;
            visual.SetParent(drop.transform, false);
            visual.localScale = Vector3.one * .5f;
            pickup._renderer = visual.gameObject.AddComponent<SpriteRenderer>();
            var range = drop.GetComponent<CircleCollider2D>();
            range.radius = radius;
            range.isTrigger = true;
            pickup.SetWeapon(weapon);
        }

        public bool CanInteract(PlayerInteractor actor)
        {
            return isActiveAndEnabled && Weapon != null && actor.Weapons.CanEquip(Weapon);
        }

        public bool TryInteract(PlayerInteractor actor)
        {
            if (!CanInteract(actor) || !actor.Weapons.TrySwap(Weapon, out var previous))
                return false;

            if (previous != null)
            {
                SetWeapon(previous);
            }
            else
            {
                Weapon = null;
                gameObject.SetActive(false);
                Destroy(gameObject);
            }

            actor.Weapons.NotifyStateChanged();
            return true;
        }

        private void SetWeapon(WeaponRuntime weapon)
        {
            Weapon = weapon;
            Prompt = _actionPrompt + "\n" + weapon.DisplayName;
            var source = weapon.Config.Prefab.GetComponent<SpriteRenderer>();
            _renderer.sprite = source.sprite;
            _renderer.sortingOrder = Mathf.Clamp(-Mathf.RoundToInt(transform.position.y * 100f), -9000, 9000);
        }
    }
}
