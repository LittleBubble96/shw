using System;
using GameLogic.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace GameLogic
{
    [RequireComponent(typeof(Animator))]
    public sealed class PaperCharacterWalk : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 3f;
        [SerializeField, Min(1f)] private float runSpeedMultiplier = 1.7f;
        [SerializeField, Range(.15f, 1f)] private float joystickRunThreshold = .75f;
        private Animator animator;
        private SpriteRenderer sprite;
        [SerializeField] private GameObject joystickPrefab;
        private GameObject joystickCanvas;
        private PlayerMoveJoystick joystick;

        // Optional scene constraint. In an open scene the character moves freely.
        internal Func<Vector3, Vector3> ConstrainPosition { private get; set; }

        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int Running = Animator.StringToHash("Running");
        private static readonly int Direction = Animator.StringToHash("Direction");
        // Controller slots: front, front-right, right, back, back-right.
        private static readonly int[] FacingByOctant = { 0, 1, 2, 4, 3 };

        private void Awake()
        {
            animator = GetComponent<Animator>();
            sprite = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            joystickCanvas = Instantiate(joystickPrefab);
            SceneManager.MoveGameObjectToScene(joystickCanvas, gameObject.scene);
            joystick = joystickCanvas.transform.Find("MoveJoystick").gameObject.AddComponent<PlayerMoveJoystick>();
            // 独立场景也能接收触摸；家园沿用主场景已有的 EventSystem。
            if (!EventSystem.current)
            {
                var events = new GameObject("Joystick Events");
                events.transform.SetParent(joystickCanvas.transform, false);
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }
        }

        private void OnEnable()
        {
            if (joystickCanvas) joystickCanvas.SetActive(true);
        }

        private void OnDisable()
        {
            if (joystickCanvas) joystickCanvas.SetActive(false);
        }

        private void OnDestroy()
        {
            if (joystickCanvas) Destroy(joystickCanvas);
        }

        private void Update()
        {
            var camera = Camera.main;
            Vector3 forward = camera ? Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < .0001f)
                forward = Vector3.ProjectOnPlane(camera.transform.up, Vector3.up);
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector2 keyboard = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            Move(keyboard, shiftHeld, right, forward, Time.deltaTime);
        }

        private void Move(Vector2 keyboard, bool shiftHeld, Vector3 right, Vector3 forward, float deltaTime)
        {
            Vector2 stick = joystick.Direction;
            bool usingJoystick = stick != Vector2.zero;
            Vector2 input = usingJoystick ? stick : Vector2.ClampMagnitude(keyboard, 1f);
            if (input == Vector2.zero)
            {
                animator.SetBool(Moving, false);
                animator.SetBool(Running, false);
                return;
            }

            // 比较摇杆实际推开的比例，死区映射只影响移动力度。
            bool wantsToRun = usingJoystick ? joystick.Deflection >= joystickRunThreshold : shiftHeld;
            float moveSpeed = wantsToRun ? speed * runSpeedMultiplier : speed;

            Vector3 current = transform.position;
            Vector3 next = current + (right * input.x + forward * input.y) * (moveSpeed * deltaTime);
            if (ConstrainPosition != null)
                next = ConstrainPosition(next);
            transform.position = next;
            Vector3 step = next - current;
            bool moving = step.sqrMagnitude > .00000001f;
            animator.SetBool(Moving, moving);
            animator.SetBool(Running, moving && wantsToRun);
            if (!moving) return;

            float angle = Mathf.Atan2(Vector3.Dot(step, right), -Vector3.Dot(step, forward));
            int octant = Mathf.RoundToInt(angle / (Mathf.PI / 4f));
            animator.SetInteger(Direction, FacingByOctant[Mathf.Abs(octant)]);
            sprite.flipX = octant < 0 && octant > -4;
        }
    }
}
