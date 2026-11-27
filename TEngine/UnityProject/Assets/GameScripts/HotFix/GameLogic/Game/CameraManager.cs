using System;
using UnityEngine;

namespace GameLogic
{
    public sealed class CameraManager : Singleton<CameraManager>, ILateUpdate
    {
        private const float FollowSmoothTime = .12f;
        private Camera _camera;
        private Transform _target;
        private Vector2 _followVelocity;

        public void SetOrthographicView(Vector2 center, float size)
        {
            if (float.IsNaN(size) || float.IsInfinity(size) || size <= 0f)
                throw new ArgumentOutOfRangeException(nameof(size));

            var camera = Camera.main;
            if (camera == null)
                throw new InvalidOperationException("The scene requires a main camera.");

            var transform = camera.transform;
            transform.position = new Vector3(center.x, center.y, transform.position.z);
            camera.orthographic = true;
            camera.orthographicSize = size;
            _camera = camera;
            _target = null;
            _followVelocity = Vector2.zero;
        }

        public void Follow(Transform target, float size)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            SetOrthographicView(target.position, size);
            _target = target;
        }

        public void OnLateUpdate()
        {
            if (_target == null || _camera == null)
                return;

            var cameraTransform = _camera.transform;
            var position = cameraTransform.position;
            var center = Vector2.SmoothDamp(position, _target.position, ref _followVelocity, FollowSmoothTime);
            cameraTransform.position = new Vector3(center.x, center.y, position.z);
        }
    }
}
