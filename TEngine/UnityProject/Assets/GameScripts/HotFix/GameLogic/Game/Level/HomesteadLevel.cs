using UnityEngine;

namespace GameLogic
{
    public sealed class HomesteadLevel : MonoBehaviour
    {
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
        private Vector3 ResolveMovement(Vector3 candidate)
        {
            Vector3 next = ClampToMeadow(candidate);
            for (int i = 0; i < obstacles.Length; ++i)
            {
                Vector3 away = next - obstacles[i].position;
                away.y = 0f;
                if (away.sqrMagnitude < radii[i] * radii[i])
                    next = obstacles[i].position + away.normalized * radii[i];
            }
            return ClampToMeadow(next);
        }

        private static Vector3 ClampToMeadow(Vector3 pos)
        {
            return new Vector3(Mathf.Clamp(pos.x, -10f, 10f), 0f, Mathf.Clamp(pos.z, -7f, 7f));
        }

        private void LateUpdate()
        {
            Vector3 focus = player.transform.position + Vector3.up * .6f;
            Vector3 target = focus - view.transform.forward * 18f;
            view.transform.position = Vector3.SmoothDamp(view.transform.position, target, ref cameraVelocity, .16f);
            entrances.Update(view, Time.deltaTime);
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

