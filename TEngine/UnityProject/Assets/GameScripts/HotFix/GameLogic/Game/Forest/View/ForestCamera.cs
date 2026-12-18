using UnityEngine;

namespace ForestMap
{
    internal sealed class ForestCamera
    {
        readonly Camera view;
        readonly int radius;
        Transform transform => view.transform;

        public ForestCamera(Camera view, int radius)
        {
            this.view = view;
            this.radius = radius;
        }

        public float Fit => Mathf.Max(1.5f * radius + 1, HexGrid.Width * (radius + .5f) / view.aspect) * 1.06f;

        public void Home()
        {
            transform.position = new Vector3(0,0,-10);
            view.orthographicSize = Mathf.Min(Mathf.Max(7.65f,6.8f/view.aspect), Fit);
        }

        Vector2 World(Vector2 screen) => view.ScreenToWorldPoint(new Vector3(screen.x,screen.y,10));

        public Vector2Int Pick(Vector2 screen) => HexGrid.Pick(World(screen));

        public void Move(Vector2 from, Vector2 to, float factor)
        {
            Vector2 anchor = World(from);
            view.orthographicSize = Mathf.Clamp(view.orthographicSize * factor, 1.6f, Fit);
            Vector2 p = (Vector2)transform.position + anchor - World(to);
            float bound = Mathf.Max(0, Fit - view.orthographicSize);
            transform.position = new Vector3(Mathf.Clamp(p.x,-bound*view.aspect,bound*view.aspect),
                Mathf.Clamp(p.y,-bound,bound), -10);
        }
    }
}
