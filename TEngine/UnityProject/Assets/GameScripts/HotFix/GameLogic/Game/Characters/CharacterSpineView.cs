using Spine.Unity;
using UnityEngine;

namespace GameLogic
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SkeletonRenderer), typeof(SkeletonAnimation))]
    public sealed class CharacterSpineView : MonoBehaviour
    {
        private const float MoveThreshold = .05f;
        private const float MixDuration = .10f;

        private Rigidbody2D _body;
        private SkeletonRenderer _renderer;
        private SkeletonAnimation _animation;
        private MeshRenderer _mesh;
        private float _rightFacingScale;
        private bool _running;

        internal Transform WeaponSocket { get; private set; }
        internal float FacingX => _renderer.Skeleton.ScaleX == _rightFacingScale ? 1f : -1f;
        internal int SortingOrder => _mesh.sortingOrder;

        private void Awake()
        {
            _body = GetComponentInParent<Rigidbody2D>();
            _renderer = GetComponent<SkeletonRenderer>();
            _animation = GetComponent<SkeletonAnimation>();
            _mesh = GetComponent<MeshRenderer>();
            _renderer.Initialize(false);
            _animation.Initialize(false);
            _rightFacingScale = _renderer.Skeleton.ScaleX;
            foreach (var bone in GetComponentsInChildren<SkeletonUtilityBone>(true))
            {
                if (bone.boneName != "basket_bone")
                    continue;
                WeaponSocket = bone.transform;
                break;
            }
        }

        internal void ApplySkin(string skinId)
        {
            var skeleton = _renderer.Skeleton;
            skeleton.SetSkin(skinId);
            skeleton.SetupPoseSlots();
            _animation.AnimationState.Apply(skeleton);
        }

        internal void SetTint(Color tint) => _renderer.Skeleton.SetColor(tint);

        private void Update()
        {
            var velocity = _body.velocity;
            if (Mathf.Abs(velocity.x) > MoveThreshold)
                _renderer.Skeleton.ScaleX = velocity.x > 0f ? _rightFacingScale : -_rightFacingScale;

            var running = velocity.sqrMagnitude > MoveThreshold * MoveThreshold;
            if (running != _running)
            {
                _running = running;
                var track = _animation.AnimationState.SetAnimation(0, running ? "run" : "idle", true);
                track.MixDuration = MixDuration;
            }

            _mesh.sortingOrder = Mathf.Clamp(-Mathf.RoundToInt(_body.transform.position.y * 100f), -9000, 9000);
        }
    }
}
