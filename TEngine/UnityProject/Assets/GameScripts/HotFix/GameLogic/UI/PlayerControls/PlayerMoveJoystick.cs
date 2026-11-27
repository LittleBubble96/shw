using UnityEngine;
using UnityEngine.EventSystems;

namespace GameLogic.UI
{
    public sealed class PlayerMoveJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        IInitializePotentialDragHandler
    {
        [SerializeField] private RectTransform _pad;
        [SerializeField] private RectTransform _handle;
        private const int NoPointer = int.MinValue;
        private const float DeadZone = .12f;

        private PlayerMoveInput _input;
        private int _pointerId = NoPointer;
        private Vector2 _restCenter;
        private Vector2 _pressCenter;

        private void Awake()
        {
            _restCenter = _pad.anchoredPosition;
        }

        internal void Bind(PlayerMoveInput input)
        {
            ResetStick();
            _input = input;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != NoPointer || _input == null || eventData.button != PointerEventData.InputButton.Left ||
                !TryGetPosition(eventData, out var point))
                return;

            _pointerId = eventData.pointerId;
            _pressCenter = point;
            _pad.anchoredPosition = point;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointerId != eventData.pointerId || _input == null || !TryGetPosition(eventData, out var point))
                return;

            var radius = Mathf.Max(1f, (_pad.rect.width - _handle.rect.width) * .5f);
            var direction = Vector2.ClampMagnitude((point - _pressCenter) / radius, 1f);
            _handle.anchoredPosition = direction * radius;
            var strength = Mathf.InverseLerp(DeadZone, 1f, direction.magnitude);
            _input.SetStickDirection(direction.normalized * strength);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                ResetStick();
        }

        private void OnDisable()
        {
            ResetStick();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ResetStick();
        }

        private bool TryGetPosition(PointerEventData eventData, out Vector2 point)
        {
            var area = (RectTransform)transform;
            var projected = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                area, eventData.position, eventData.pressEventCamera, out var localPoint);
            point = localPoint - area.rect.min;
            return projected;
        }

        private void ResetStick()
        {
            _pointerId = NoPointer;
            if (_pad != null)
                _pad.anchoredPosition = _restCenter;
            if (_handle != null)
                _handle.anchoredPosition = Vector2.zero;
            if (_input != null)
                _input.SetStickDirection(Vector2.zero);
        }
    }
}
