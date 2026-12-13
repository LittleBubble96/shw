using System.Collections.Generic;
using UnityEngine;

namespace GameLogic
{
    // 入画动画只作用于木板模型，碰撞和地面阴影保持在原位。
    internal sealed class MeadowBoardEntrance
    {
        private sealed class Board
        {
            public Transform visual;
            public MeshRenderer renderer;
            public Bounds standingBounds;
            public Vector3 restPosition;
            public Quaternion upright;
            public Quaternion start;
            public float elapsed;
            public float duration;
            public float rockTilt;
            public Vector3[] rockVertices;
            public bool tree;
            public bool visible;
        }

        private readonly List<Board> boards = new List<Board>();
        private readonly Plane[] planes = new Plane[6];
        private readonly Dictionary<Mesh, Vector3[]> rockGeometry = new Dictionary<Mesh, Vector3[]>();
        private Vector3 lastCameraPosition;
        private readonly List<Plant> plants = new List<Plant>();
        private float windTime;

        private sealed class Plant
        {
            public Transform root;
            public Quaternion rest;
            public float bend, velocity, side;
        }

        private void RegisterPlants(Transform group)
        {
            foreach (Transform root in group)
                plants.Add(new Plant { root = root, rest = root.localRotation });
        }

        private float Breeze(Vector3 position)
        {
            float phase = windTime - .28f * position.x - .12f * position.z;
            float gust = Mathf.Pow(.5f + .5f * Mathf.Cos(phase), 4f);
            return (.14f + gust) * Mathf.Sin(3.4f * phase);
        }

        private void AnimatePlants(Vector3 player, float dt)
        {
            windTime += dt;
            foreach (var plant in plants)
            {
                Vector3 position = plant.root.position;
                Vector3 away = position - player;
                away.y = 0f;
                float weight = Mathf.Clamp01(1f - away.sqrMagnitude / (.48f * .48f));
                if (weight <= 0f) plant.side = 0f;
                else if (plant.side == 0f) plant.side = Mathf.Sign(away.x);

                // Damped spring, integrated in small steps so a slow frame cannot kick the board over.
                float target = -plant.side * weight * 32f;
                if (weight > 0f || Mathf.Abs(plant.bend) + Mathf.Abs(plant.velocity) > .01f)
                {
                    for (float left = Mathf.Min(dt, .1f); left > 0f; left -= .016f)
                    {
                        float h = Mathf.Min(left, .016f);
                        plant.velocity += ((target - plant.bend) * 360f - plant.velocity * 19f) * h;
                        plant.bend += plant.velocity * h;
                    }
                }
                float angle = plant.bend + 5f * Breeze(position);
                plant.root.localRotation = plant.rest * Quaternion.AngleAxis(angle, Vector3.forward);
            }
        }

        public MeadowBoardEntrance(Transform meadow, Camera camera)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            RegisterPlants(meadow.Find("GrassTuft Group"));
            RegisterPlants(meadow.Find("Wildflowers Group"));
            Register(meadow.Find("PlumTree Group"), true);
            Register(meadow.Find("MossRock Group"), false);
            lastCameraPosition = camera.transform.position;
        }

        private void Register(Transform group, bool tree)
        {
            foreach (Transform item in group)
            {
                var renderer = item.GetComponentInChildren<MeshRenderer>();
                var board = new Board
                {
                    visual = renderer.transform,
                    renderer = renderer,
                    standingBounds = renderer.bounds,
                    restPosition = renderer.transform.position,
                    upright = renderer.transform.rotation,
                    tree = tree,
                    duration = tree ? .48f : .34f
                };
                if (!tree)
                {
                    var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    if (!rockGeometry.TryGetValue(mesh, out var vertices))
                    {
                        vertices = mesh.vertices;
                        rockGeometry.Add(mesh, vertices);
                    }
                    board.rockVertices = vertices;
                }
                board.visible = GeometryUtility.TestPlanesAABB(planes, board.standingBounds);
                board.elapsed = board.duration;
                renderer.enabled = board.visible;
                boards.Add(board);
            }
        }

        public void Update(Camera camera, float deltaTime, Vector3 player)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, planes);
            AnimatePlants(player, deltaTime);
            Vector3 travel = Vector3.ProjectOnPlane(camera.transform.position - lastCameraPosition, Vector3.up);
            lastCameraPosition = camera.transform.position;
            Vector3 screenRight = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
            Vector3 screenUp = Vector3.Cross(screenRight, Vector3.up);

            foreach (var board in boards)
            {
                // 用直立轮廓检测入场，避免动画改变包围盒后反复触发。
                bool inView = GeometryUtility.TestPlanesAABB(planes, board.standingBounds);
                if (!inView && (!board.visible || !GeometryUtility.TestPlanesAABB(planes, board.renderer.bounds)))
                {
                    if (board.visible)
                    {
                        board.visible = false;
                        board.renderer.enabled = false;
                        board.visual.SetPositionAndRotation(board.restPosition, board.upright);
                    }
                    continue;
                }

                if (!board.visible)
                {
                    Vector3 approach = travel.sqrMagnitude > 0.000001f ? travel : board.restPosition - camera.transform.position;
                    float angle = Mathf.Atan2(Vector3.Dot(approach, screenUp), Vector3.Dot(approach, screenRight));
                    float octant = Mathf.Round(angle / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
                    Vector3 direction = screenRight * Mathf.Cos(octant) + screenUp * Mathf.Sin(octant);
                    BeginRise(board, direction);
                    board.elapsed = 0f;
                    board.visible = true;
                    board.renderer.enabled = true;
                }
                if (board.elapsed >= board.duration)
                {
                    if (board.tree)
                        board.visual.rotation = board.upright * Quaternion.AngleAxis(
                            1.4f * Breeze(board.restPosition), Vector3.forward);
                    continue;
                }

                board.elapsed = Mathf.Min(board.elapsed + deltaTime, board.duration);
                float t = board.elapsed / board.duration;
                if (t >= 1f)
                {
                    board.visual.SetPositionAndRotation(board.restPosition, board.upright);
                    continue;
                }

                float lift = 1f - (1f - t) * (1f - t);
                var rotation = Quaternion.Slerp(board.start, board.upright, lift);
                if (board.tree)
                    board.visual.rotation = rotation;
                else
                    PlaceRock(board, rotation, 4f * t * (1f - t));
            }
        }

        private static void BeginRise(Board board, Vector3 direction)
        {
            if (board.tree)
            {
                board.start = Quaternion.AngleAxis(82f, Vector3.Cross(Vector3.up, direction)) * board.upright;
                return;
            }

            // 石板绕底部长边翻起。横向进场时，用一点侧倾表现哪一端先抬。
            Vector3 longEdge = board.upright * Vector3.right;
            Vector3 normal = board.upright * Vector3.forward;
            float side = Vector3.Dot(direction, longEdge);
            float depth = Vector3.Dot(direction, normal);
            float pitch = Mathf.Abs(depth) > Mathf.Abs(side) && depth < 0f ? -78f : 78f;
            board.start = Quaternion.AngleAxis(pitch, longEdge) * board.upright;
            board.rockTilt = -7f * side;
        }

        private static void PlaceRock(Board board, Quaternion rotation, float lean)
        {
            rotation *= Quaternion.AngleAxis(board.rockTilt * lean, Vector3.forward);
            board.visual.SetPositionAndRotation(board.restPosition, rotation);

            // 抬起朝下的一端到原来的接地高度，避免侧倾时穿过草地。
            var matrix = board.visual.localToWorldMatrix;
            var row = matrix.GetRow(1);
            var vertical = new Vector3(row.x, row.y, row.z);
            float lowest = float.PositiveInfinity;
            foreach (Vector3 vertex in board.rockVertices)
                lowest = Mathf.Min(lowest, Vector3.Dot(vertical, vertex));
            float lift = board.standingBounds.min.y - (lowest + row.w);
            board.visual.position = board.restPosition + Vector3.up * lift;
        }
    }
}
