using UnityEngine;
using UnityEngine.EventSystems;

namespace GameLogic.UI
{
    public sealed class PlayerMoveJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler,
        IInitializePotentialDragHandler
    {
        private RectTransform _pad;
        private RectTransform _handle;
        private const int NoPointer = int.MinValue;
        internal const float DeadZone = .12f;

        internal Vector2 Direction { get; private set; }
        internal float Deflection { get; private set; }
        private int _pointerId = NoPointer;
        private Vector2 _restCenter;
        private Vector2 _pressCenter;

        private void Awake()
        {
            _pad = (RectTransform)transform.Find("Pad");
            _handle = (RectTransform)_pad.Find("Handle");
            _restCenter = _pad.anchoredPosition;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != NoPointer || eventData.button != PointerEventData.InputButton.Left ||
                !TryGetPosition(eventData, out var point))
                return;

            // 锁定起手的触点，右手操作不会接管移动。
            _pointerId = eventData.pointerId;
            _pressCenter = point;
            _pad.anchoredPosition = point;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointerId != eventData.pointerId || !TryGetPosition(eventData, out var point))
                return;

            var radius = Mathf.Max(1f, (_pad.rect.width - _handle.rect.width) * .5f);
            var direction = Vector2.ClampMagnitude((point - _pressCenter) / radius, 1f);
            _handle.anchoredPosition = direction * radius;
            Deflection = direction.magnitude;
            var strength = Mathf.InverseLerp(DeadZone, 1f, Deflection);
            Direction = direction.normalized * strength;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
                ResetStick();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ResetStick();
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
            Direction = Vector2.zero;
            Deflection = 0f;
        }
    }
}
