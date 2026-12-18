using System.Collections.Generic;
using UnityEngine;

namespace ForestMap
{
    // Stamp soft visibility only when sources change. Blend the old and new masks on the GPU.
    internal sealed class FogView
    {
        const int Density=6;
        readonly int size;
        readonly Color32[] pixels;
        readonly Material material;
        Texture2D current,previous;
        bool initialized;
        float started;

        public FogView(int radius,Material target)
        {
            size=(radius+2)*4*Density;
            pixels=new Color32[size*size];
            material=target;
            material.SetFloat("_Span",size/(float)Density);
            current=Create();
            previous=Create();
        }

        Texture2D Create() => new Texture2D(size,size,TextureFormat.RGBA32,false,true)
            {name="Map sight",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};

        public void Refresh(Vision vision,List<Vector2Int> cells)
        {
            System.Array.Clear(pixels,0,pixels.Length);
            foreach(var p in cells)
            {
                var state=vision.At(p);
                if(state==Visibility.Unseen) continue;
                Vector2 center=HexGrid.Center(p)*Density+Vector2.one*((size-1)*.5f);
                int x=Mathf.RoundToInt(center.x), y=Mathf.RoundToInt(center.y);
                for(int j=y-10;j<=y+10;j++)
                for(int i=x-10;i<=x+10;i++)
                {
                    float distance=(new Vector2(i,j)-center).magnitude/Density;
                    byte value=(byte)Mathf.RoundToInt(255*Mathf.SmoothStep(1,0,(distance-.74f)/.91f));
                    int idx=j*size+i;
                    if(value>pixels[idx].r) pixels[idx].r=value;
                    if(state==Visibility.Visible && value>pixels[idx].g) pixels[idx].g=value;
                }
            }
            (previous,current)=(current,previous);
            current.SetPixels32(pixels);
            current.Apply(false);
            material.SetTexture("_Before",initialized ? previous : current);
            material.SetTexture("_Sight",current);
            started=Time.time;
            initialized=true;
            Tick();
        }
        public void Tick() => material.SetFloat("_Fade",Mathf.Clamp01((Time.time-started)/.23f));
        public void Dispose()
        {
            Object.Destroy(current);
            Object.Destroy(previous);
        }
    }
}
