Shader "Homestead/Meadow Grass"
{
    Properties
    {
        _MainTex ("Grass Texture", 2D) = "white" {}
        _MeadowColor ("Meadow Color", Color) = (0.60, 0.69, 0.46, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MeadowColor;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                return o;
            }
            float4 frag(Varyings input) : SV_Target
            {
                float3 grass = tex2D(_MainTex, input.uv).rgb;
                float3 sourceMean = float3(0.848, 0.728, 0.356);
                #ifndef UNITY_COLORSPACE_GAMMA
                    sourceMean = GammaToLinearSpace(sourceMean);
                #endif
                return float4(saturate(grass * _MeadowColor.rgb / sourceMean), 1);
            }
            ENDCG
        }
    }
}
