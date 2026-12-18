Shader "ForestMap/River"
{
    Properties
    {
        _MainTex ("Paper grain", 2D) = "white" {}
        _WaterMask ("Shoreline", 2D) = "black" {}
        _Surface ("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+10" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _WaterMask;
            float4 _WaterMask_TexelSize;
            float _Surface;
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 tint:COLOR; };
            Output vert(float4 vertex:POSITION, float4 tint:COLOR)
            {
                Output o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = vertex.xy;
                o.tint = tint.rgb;
                return o;
            }
            float4 frag(Output i):SV_Target
            {
                float grain = tex2D(_MainTex,i.uv*.48).g;
                #ifndef UNITY_COLORSPACE_GAMMA
                    grain = LinearToGammaSpaceExact(grain);
                #endif
                float2 field = tex2D(_WaterMask,.5+i.uv*10*_WaterMask_TexelSize.xy).rg;
                float d = field.r + clamp((grain-.73)*.42,-.04,.04);
                float3 deep = lerp(float3(.19,.51,.67),float3(.18,.62,.64),field.g);
                float3 water = lerp(float3(.50,.85,.79),deep,smoothstep(.5,1,d));
                float2 w = i.uv*float2(2.8,11);
                float ripple = sin(w.y+.65*sin(w.x+_Time.y)+_Time.y*1.3);
                water += .105*smoothstep(.91,.99,ripple)*smoothstep(.42,.97,sin(w.x+w.y*.16))*(1-saturate(fwidth(w.y)*.45));
                float3 c;
                if (_Surface>.5)
                {
                    clip(d-.32);
                    c = lerp(float3(.61,.51,.33),float3(.92,.81,.56),smoothstep(.32,.365,d));
                    c = lerp(c,float3(.92,.98,.84),smoothstep(.43,.48,d));
                    c = lerp(c,water,smoothstep(.49,.54,d));
                }
                else
                {
                    // Fade the channel's bank into shallows at the outlet.
                    c = lerp(i.tint,water,smoothstep(.31,.65,d));
                }
                c = saturate(c * (1 + (grain-.73)*.92));
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = GammaToLinearSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
