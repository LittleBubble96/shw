using TEngine;
using TMPro;
using UnityEngine.UI;

namespace GameLogic.UI
{
    [Window(UILayer.UI, location: "UIPlayerControls")]
    public sealed class UIPlayerControls : UIWindow
    {
        private PlayerInteractor _interactor;
        private Button _interactionButton;
        private Button _fireButton;
        private TMP_Text _interactionLabel;
        private TMP_Text _equippedLabel;

        protected override void OnCreate()
        {
            base.OnCreate();
            _interactionButton = transform.Find("InteractButton").GetComponent<Button>();
            _fireButton = transform.Find("FireButton").GetComponent<Button>();
            _interactionLabel = _interactionButton.GetComponentInChildren<TMP_Text>(true);
            _equippedLabel = transform.Find("EquippedWeapon").GetComponent<TMP_Text>();
            _interactionButton.onClick.AddListener(OnInteractPressed);
            _fireButton.onClick.AddListener(OnFirePressed);
        }

        protected override void OnRefresh()
        {
            base.OnRefresh();
            var joystick = transform.Find("MoveJoystick").GetComponent<PlayerMoveJoystick>();
            joystick.Bind((PlayerMoveInput)UserDatas[0]);
            UnbindInteraction();
            _interactor = UserDatas.Length > 1 ? UserDatas[1] as PlayerInteractor : null;
            if (_interactor != null)
            {
                _interactor.PromptChanged += RefreshPrompt;
                _interactor.Weapons.StateChanged += RefreshWeapon;
            }
            RefreshPrompt();
            RefreshWeapon();
        }

        protected override void OnClose()
        {
            UnbindInteraction();
            base.OnClose();
        }

        private void UnbindInteraction()
        {
            if (_interactor != null)
            {
                _interactor.PromptChanged -= RefreshPrompt;
                _interactor.Weapons.StateChanged -= RefreshWeapon;
            }
            _interactor = null;
        }

        private void OnInteractPressed()
        {
            if (!UIInteractionLock.IsLocked && _interactor != null)
                _interactor.TryInteract();
        }

        private void OnFirePressed()
        {
            if (!UIInteractionLock.IsLocked && _interactor != null)
                _interactor.Weapons.TryFire();
        }

        private void RefreshPrompt()
        {
            var prompt = _interactor != null ? _interactor.Prompt : null;
            _interactionLabel.text = prompt ?? string.Empty;
            _interactionButton.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
        }

        private void RefreshWeapon()
        {
            var weapon = _interactor != null ? _interactor.Weapons.Equipped : null;
            _fireButton.interactable = weapon != null && weapon.Ammo > 0;
            _equippedLabel.text = weapon == null ? string.Empty
                : $"已装备  {weapon.DisplayName}   {weapon.Ammo} 弹";
        }
    }
}
