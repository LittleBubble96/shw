Shader "Homestead/Painted Wood"
{
    Properties {
        _MainTex ("Painted faces", 2D) = "white" {}
        _EdgeColor ("Wood edge", Color) = (.57,.36,.19,1)
    }
    SubShader {
        Tags { "Queue"="Geometry+30" "RenderType"="Opaque" }
        Cull Off
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _EdgeColor;
            struct Input {
                float4 pos:POSITION;
                float2 uv:TEXCOORD0;
                float4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            Output vert(Input i) {
                UNITY_SETUP_INSTANCE_ID(i);
                Output o;
                o.pos = UnityObjectToClipPos(i.pos);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }
            fixed4 frag(Output i):SV_Target {
                if(i.color.r<.5) return fixed4(_EdgeColor.rgb*i.color.g,1);
                fixed4 paint = tex2D(_MainTex, i.uv);
                // Transparent ink reveals the solid wood underneath.
                return fixed4(lerp(_EdgeColor.rgb, paint.rgb, paint.a), 1);
            }
            ENDCG
        }
    }
}
