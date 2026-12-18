using System;
using UnityEngine;

namespace ForestMap
{
    internal sealed class ForestMapInput
    {
        Vector2 start, last;
        bool tracking, dragged;

        readonly ForestCamera camera;
        readonly Action<Vector2Int> choose;

        public ForestMapInput(ForestCamera camera, Action<Vector2Int> choose)
        {
            this.camera = camera;
            this.choose = choose;
        }

        public void ReadPointer(float scale, Func<Vector2,bool> blocked)
        {
            if (Input.touchCount >= 2)
            {
                tracking = false;
                var a = Input.GetTouch(0);
                var b = Input.GetTouch(1);
                if (blocked != null && (blocked(a.position) || blocked(b.position))) return;
                Vector2 mid = (a.position+b.position)*.5f, delta = a.position-b.position;
                camera.Move(mid-(a.deltaPosition+b.deltaPosition)*.5f,mid,
                    (delta-a.deltaPosition+b.deltaPosition).magnitude / Mathf.Max(1,delta.magnitude));
                return;
            }
            bool touch = Input.touchCount == 1;
            Touch t = touch ? Input.GetTouch(0) : default;
            Vector2 p = touch ? t.position : (Vector2)Input.mousePosition;
            if (!touch && Input.mouseScrollDelta.y != 0 && blocked?.Invoke(p) != true)
                camera.Move(p,p,Mathf.Pow(.85f,Input.mouseScrollDelta.y));
            if (touch ? t.phase == TouchPhase.Began : Input.GetMouseButtonDown(0))
            {
                start = last = p;
                dragged = false;
                tracking = blocked?.Invoke(p) != true;
            }
            if (!tracking) return;
            if (touch && t.phase == TouchPhase.Canceled) { tracking = false; return; }
            dragged |= Vector2.Distance(start,p) > 6 * scale;
            if (dragged) camera.Move(last,p,1);
            last = p;
            if (touch ? t.phase == TouchPhase.Ended : Input.GetMouseButtonUp(0))
            {
                if (!dragged && blocked?.Invoke(p) != true) choose(camera.Pick(p));
                tracking = false;
            }
        }
    }
}
