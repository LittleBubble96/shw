Shader "Homestead/Ground Shadow"
{
    SubShader
    {
        Tags { "Queue"="Geometry+20" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct Varying { float4 position:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            Varying vert(Input v) {
                Varying o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }
            fixed4 frag(Varying i):SV_Target {
                float2 p=i.uv*2-1;
                p.x += 0.18*p.y;
                float radius=length(p);
                float edge=1-smoothstep(0.42,1,radius);
                return fixed4(i.color.rgb,edge*i.color.a);
            }
            ENDCG
        }
    }
}
