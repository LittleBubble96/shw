using UnityEngine;

namespace GameLogic
{
    public sealed class HomesteadLevel : MonoBehaviour
    {
        private const float HalfWidth = 10f;
        private const float HalfDepth = 7f;
        private const float EdgeDeadZone = .16f;

        [SerializeField] private Animator player;
        [SerializeField] private Camera previewCamera;
        [SerializeField] private Transform[] obstacles;
        [SerializeField] private float[] radii;

        private MeadowBoardEntrance entrances;
        private Camera view;
        private Vector3 oldPosition, cameraVelocity;
        private Quaternion oldRotation;
        private float oldSize;
        private bool oldOrthographic;
        private void Start()
        {
            player.GetComponent<PaperCharacterWalk>().ConstrainPosition = ResolveMovement;
            view = Camera.main;
            if (!view)
            {
                view = previewCamera;
                view.tag = "MainCamera";
                view.enabled = true;
            }
            oldPosition = view.transform.position;
            oldRotation = view.transform.rotation;
            oldSize = view.orthographicSize;
            oldOrthographic = view.orthographic;
            view.orthographic = true;
            view.orthographicSize = previewCamera.orthographicSize;
            view.transform.SetPositionAndRotation(previewCamera.transform.position, previewCamera.transform.rotation);
            entrances = new MeadowBoardEntrance(transform, view);
        }

        // The meadow owns its walkable bounds and the footprints of its props.
        private Vector3 ResolveMovement(Vector3 current, Vector3 candidate)
        {
            Vector3 next = ClampToMeadow(candidate);
            bool pushingEdge = next != candidate;
            // Reject sideways thumb drift only when pushing into an edge.
            // An intentional diagonal keeps its tangential component at the same speed.
            Vector3 delta = candidate - current;
            if (Mathf.Abs(candidate.z) > HalfDepth && Mathf.Abs(delta.x) < EdgeDeadZone * Mathf.Abs(delta.z))
                next.x = current.x;
            if (Mathf.Abs(candidate.x) > HalfWidth && Mathf.Abs(delta.z) < EdgeDeadZone * Mathf.Abs(delta.x))
                next.z = current.z;

            Vector3 edgeTarget = next;
            for (int i = 0; i < obstacles.Length; ++i)
            {
                Vector3 away = next - obstacles[i].position;
                away.y = 0f;
                if (away.sqrMagnitude < radii[i] * radii[i])
                    next = obstacles[i].position + away.normalized * radii[i];
            }
            next = ClampToMeadow(next);
            // A prop overlapping the edge can push a stationary player sideways by a few pixels.
            if (pushingEdge && next != edgeTarget &&
                (next - current).sqrMagnitude < delta.sqrMagnitude * EdgeDeadZone * EdgeDeadZone)
                return current;
            return next;
        }

        private static Vector3 ClampToMeadow(Vector3 pos)
        {
            return new Vector3(Mathf.Clamp(pos.x, -HalfWidth, HalfWidth), 0f,
                Mathf.Clamp(pos.z, -HalfDepth, HalfDepth));
        }

        private static float FollowAxis(float coordinate, float limit, float halfView)
        {
            // Ease from full tracking to a fixed focus before the player reaches the edge.
            float band = Mathf.Min(halfView * .22f, limit * .2f);
            float start = limit - 3f * band;
            float distance = Mathf.Abs(coordinate);
            if (distance <= start) return coordinate;
            float t = Mathf.Clamp01((distance - start) / (2f * band));
            return Mathf.Sign(coordinate) * (start + band * t * (2f - t));
        }

        private Vector3 CameraFocus(Vector3 position)
        {
            // Project the orthographic height onto the meadow for the tilted camera.
            float halfWidth = view.orthographicSize * view.aspect;
            float halfDepth = view.orthographicSize / Mathf.Max(.01f, Mathf.Abs(view.transform.up.z));
            return new Vector3(FollowAxis(position.x, HalfWidth, halfWidth), .6f,
                FollowAxis(position.z, HalfDepth, halfDepth));
        }

        private void LateUpdate()
        {
            Vector3 focus = CameraFocus(player.transform.position);
            Vector3 target = focus - view.transform.forward * 18f;
            view.transform.position = Vector3.SmoothDamp(view.transform.position, target, ref cameraVelocity, .16f);
            entrances.Update(view, Time.deltaTime, player.transform.position);
        }

        private void OnDestroy()
        {
            if (!view || view == previewCamera) return;
            view.transform.SetPositionAndRotation(oldPosition, oldRotation);
            view.orthographic = oldOrthographic;
            view.orthographicSize = oldSize;
        }
    }
}
