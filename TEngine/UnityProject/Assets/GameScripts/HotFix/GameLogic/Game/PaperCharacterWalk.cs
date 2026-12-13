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
        [SerializeField, Min(0f)] private float minWalkSpeed = 1.2f;
        [SerializeField, Min(0f)] private float speed = 2.2f;
        [SerializeField, Min(.01f)] private float runSpeed = 3.4f;
        [SerializeField, Range(.15f, 1f)] private float joystickRunThreshold = .78f;
        [Serializable]
        private struct BlinkFrame
        {
            public Sprite open, half, closed;
        }

        [SerializeField] private BlinkFrame[] blinks;
        [SerializeField] private Sprite[] effects;
        private const float WalkCycle = .7f;
        private const float WalkStride = 1.2f; // World units per pair of steps at cruising speed.
        private const float BrakeDuration = .26f;
        private const float TurnDuration = .09f;
        private const float MinRunRate = .68f;
        private Animator animator;
        private Transform shadow;
        private Vector3 shadowScale, travel, restScale;
        private Quaternion rest;
        private float velocity, idleTime, brake, blinkAt, glanceAt, runDistance, moveTime;
        private float turn, lean, leanVelocity, breath;
        private bool running, moving, runHeld, repeatBlink;
        private int octant, glance;
        private Sprite openEyes;
        private readonly SpriteRenderer[] trail = new SpriteRenderer[5];
        private readonly Vector3[] origins = new Vector3[5];
        private readonly float[] ages = new float[5];
        private int leaf;
        private SpriteRenderer sprite;
        [SerializeField] private GameObject joystickPrefab;
        private GameObject joystickCanvas;
        private PlayerMoveJoystick joystick;

        // Optional scene constraint. In an open scene the character moves freely.
        internal Func<Vector3, Vector3, Vector3> ConstrainPosition { private get; set; }

        private static readonly int Moving = Animator.StringToHash("Moving");
        private static readonly int Running = Animator.StringToHash("Running");
        private static readonly int Direction = Animator.StringToHash("Direction");
        // Controller slots: front, front-right, right, back, back-right.
        private static readonly int[] FacingByOctant = { 0, 1, 2, 4, 3 };

        private void Awake()
        {
            animator = GetComponent<Animator>();
            sprite = GetComponentInChildren<SpriteRenderer>();
            rest = sprite.transform.localRotation;
            restScale = sprite.transform.localScale;
            shadow = transform.Find("BaiLuFootShadow");
            if (shadow) shadowScale = shadow.localScale;
            for (int i = 0; i < trail.Length; i++)
            {
                var go = new GameObject(i == 4 ? "Dust" : "Leaf");
                go.layer = sprite.gameObject.layer;
                go.transform.SetParent(transform, false);
                var fx = go.AddComponent<SpriteRenderer>();
                fx.sharedMaterial = sprite.sharedMaterial;
                fx.sortingLayerID = sprite.sortingLayerID;
                fx.sortingOrder = sprite.sortingOrder + 1;
                fx.enabled = false;
                trail[i] = fx;
            }
            ResetIdle();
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
            if (Time.deltaTime <= 0f) return;
            if (openEyes)
            {
                sprite.sprite = openEyes;
                openEyes = null;
            }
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
            bool pressed = input.sqrMagnitude > 0f;
            runHeld = pressed && (usingJoystick
                ? joystick.Deflection >= joystickRunThreshold - (runHeld ? .13f : 0f)
                : shiftHeld);
            float target = 0f;
            if (pressed)
            {
                // Use the whole walking range before the stick switches to running.
                float walkAmount = usingJoystick
                    ? Mathf.InverseLerp(PlayerMoveJoystick.DeadZone, joystickRunThreshold, joystick.Deflection)
                    : input.magnitude;
                target = runHeld ? input.magnitude * runSpeed : Mathf.Lerp(minWalkSpeed, speed, walkAmount);
                travel = (right * input.x + forward * input.y).normalized;
                brake = 0f;
            }
            else if (running && brake <= 0f)
            {
                brake = BrakeDuration;
                Emit(4, transform.position + travel * .22f);
            }

            velocity = Mathf.MoveTowards(velocity, target, runSpeed * deltaTime / (pressed ? .12f : .09f));
            Vector3 current = transform.position;
            float requestedDistance = velocity * deltaTime;
            Vector3 next = current + travel * requestedDistance;
            if (ConstrainPosition != null) next = ConstrainPosition(current, next);
            transform.position = next;
            Vector3 step = next - current;
            float distance = step.magnitude;
            bool wasMoving = moving;
            bool wasRunning = running;
            int oldOctant = octant;
            moving = distance > .000001f && brake <= 0f;
            // When only a small part of the intended stride survives a collision, walk along it.
            running = moving && runHeld && distance >= requestedDistance * (wasRunning ? .5f : .6f);
            if (moving || pressed)
            {
                // A blocked player still turns towards the stick. Sliding faces the actual path.
                Vector3 facing = moving ? step : travel;
                float angle = Mathf.Atan2(Vector3.Dot(facing, right), -Vector3.Dot(facing, forward)) * Mathf.Rad2Deg;
                if (moving != wasMoving || Mathf.Abs(Mathf.DeltaAngle(octant * 45f, angle)) > 29f)
                    octant = Mathf.RoundToInt(angle / 45f);
            }
            if (moving)
            {
                moveTime = (wasMoving ? moveTime : 0f) + deltaTime;
                // Only a direct reversal needs a short board turn. Input changes direction immediately.
                if (wasMoving && oldOctant * octant < 0 && Mathf.Abs(oldOctant) < 4 && Mathf.Abs(octant) < 4)
                    turn = TurnDuration;
                if (running)
                {
                    runDistance += distance;
                    float stepLength = runSpeed * .23f;
                    if (runDistance >= stepLength)
                    {
                        runDistance %= stepLength;
                        Emit(leaf, current - travel * .08f);
                        leaf = (leaf + 1) % 4;
                    }
                }
            }
            if (!running) runDistance = 0f;
            if (wasMoving && !moving) ResetIdle();
            if (!moving && brake <= 0f) idleTime += deltaTime;

            if (!moving || octant == 0 || Mathf.Abs(octant) == 4) turn = 0f;
            turn = Mathf.Max(0f, turn - deltaTime);
            if (turn <= TurnDuration * .5f) sprite.flipX = octant < 0 && octant > -4;
            int direction = FacingByOctant[Mathf.Abs(octant)];
            animator.SetInteger(Direction, direction);
            // Plant the leading shoe while the root decelerates, then bring the feet together.
            bool planting = brake > 0f && distance > .000001f;
            animator.SetBool(Moving, moving || planting);
            animator.SetBool(Running, running);
            float actualSpeed = distance / Mathf.Max(deltaTime, .00001f);
            if (planting)
            {
                if (wasRunning)
                {
                    float phase = Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                    float contact = phase >= 1f / 3f && phase < 5f / 6f ? .5f : 0f;
                    animator.Play("Walk_" + Directions[direction], 0, contact);
                }
                animator.speed = 0f;
            }
            else if (!moving) animator.speed = .62f;
            else if (running) animator.speed = Mathf.Clamp(actualSpeed / runSpeed, MinRunRate, 1.2f);
            else animator.speed = Mathf.Clamp(actualSpeed * WalkCycle / WalkStride, .9f, 1.28f);
            if (wasMoving && moving && (Mathf.Abs(oldOctant) != Mathf.Abs(octant) || wasRunning != running))
            {
                float phase = Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f);
                animator.Play((running ? "Run_" : "Walk_") + Directions[direction], 0, phase);
            }
        }

        private static readonly string[] Directions = { "Front", "DownRight", "Right", "Back", "UpRight" };

        private void ScheduleGlance()
        {
            glanceAt = idleTime + UnityEngine.Random.Range(5f, 10f);
            glance = UnityEngine.Random.value < .5f ? -1 : 1;
        }

        private void ResetIdle()
        {
            idleTime = 0f;
            repeatBlink = false;
            blinkAt = UnityEngine.Random.Range(2f, 5f);
            ScheduleGlance();
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f) return;
            UpdatePosture(Time.deltaTime);
            UpdateTrail(Time.deltaTime);
        }

        private void UpdatePosture(float dt)
        {
            // All offsets are relative to the original board tilt and pivot at the shoes.
            float side = Mathf.Sin(octant * Mathf.PI / 4f);
            float targetLean = 0f, pitch = 0f, yaw = 0f, shadowShrink = 0f, inhale = 0f;
            if (brake > 0f)
            {
                brake = Mathf.Max(0f, brake - dt);
                float t = 1f - brake / BrakeDuration;
                float recoil = Mathf.Sin(2f * Mathf.PI * t) * (1f - t);
                targetLean = side * 7f * recoil;
                pitch = Mathf.Cos(octant * Mathf.PI / 4f) * 5f * recoil;
            }
            else if (moving)
            {
                float phase = Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime * 2f, 1f);
                float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01(moveTime / .16f));
                targetLean = -side * (1.5f * push + (running ? 2f : 0f));
                yaw = 22f * side * Mathf.Sin(Mathf.PI * turn / TurnDuration);
                // The third pose of each stride already includes the airborne offset.
                if (running && phase >= 2f / 3f)
                    shadowShrink = .175f * Mathf.Sin((phase * 3f - 2f) * Mathf.PI);
            }
            else
            {
                // Keep the idle clip and blink pair intact while looking around.
                float look = Mathf.Clamp01((idleTime - glanceAt) / 1.2f);
                float glanceWeight = .5f - .5f * Mathf.Cos(2f * Mathf.PI * look);
                targetLean = -glance * 2.4f * glanceWeight;
                yaw = glance * 12f * glanceWeight;
                if (look >= 1f) ScheduleGlance();
                inhale = .004f * (1f - Mathf.Cos(2f * Mathf.PI * idleTime / 2.25f));
                Blink();
            }
            lean = Mathf.SmoothDamp(lean, targetLean, ref leanVelocity, .04f, Mathf.Infinity, dt);
            breath = Mathf.MoveTowards(breath, inhale, dt * .065f);
            sprite.transform.localRotation = rest * Quaternion.Euler(pitch, yaw, lean);
            sprite.transform.localScale = new Vector3(restScale.x, restScale.y * (1f + breath), restScale.z);
            if (shadow) shadow.localScale = shadowScale * (1f - shadowShrink);
        }

        private void Blink()
        {
            float t = idleTime - blinkAt;
            if (t < 0f) return;
            if (t >= .16f)
            {
                repeatBlink = !repeatBlink && UnityEngine.Random.value < .15f;
                blinkAt = idleTime + (repeatBlink ? .12f : UnityEngine.Random.Range(2f, 5f));
                return;
            }
            foreach (var frame in blinks)
            {
                if (frame.open != sprite.sprite) continue;
                openEyes = frame.open;
                sprite.sprite = t < .04f || t >= .12f ? frame.half : frame.closed;
                return;
            }
        }

        private void Emit(int i, Vector3 position)
        {
            origins[i] = position;
            ages[i] = 0f;
            trail[i].enabled = true;
            trail[i].sprite = effects[i == 4 ? 3 : UnityEngine.Random.Range(0, 3)];
        }

        private void UpdateTrail(float dt)
        {
            for (int i = 0; i < trail.Length; i++)
            {
                var fx = trail[i];
                if (!fx.enabled) continue;
                bool dust = i == 4;
                ages[i] += dt;
                float t = ages[i] / (dust ? .28f : .36f);
                if (t >= 1f) { fx.enabled = false; continue; }
                float side = (i % 2 == 0 ? 1f : -1f);
                if (dust) fx.sprite = effects[3 + (int)(t * 5f)];
                fx.transform.position = origins[i] + (dust ? Vector3.up * (.1f + .08f * t) :
                    Vector3.up * (.04f + .16f * Mathf.Sin(t * Mathf.PI)) + Vector3.right * (side * .2f * t));
                fx.transform.localRotation = rest * Quaternion.AngleAxis(dust ? 0f : side * 140f * t, Vector3.forward);
                fx.transform.localScale = Vector3.one * (dust ? .84f : .5f);
                fx.color = new Color(1f, 1f, 1f, 1f - t * t);
            }
        }
    }
}
