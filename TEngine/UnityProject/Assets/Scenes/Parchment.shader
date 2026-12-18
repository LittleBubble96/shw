Shader "ForestMap/Parchment"
{
    Properties { _MainTex ("Map",2D)="white" {} _Paper ("Parchment",2D)="white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _Paper, _Sight, _Before;
            float4 _MainTex_TexelSize, _View, _Focus;
            float _Fade, _Span;
            float luminance(float3 rgb) { return dot(rgb,float3(.299,.587,.114)); }
            float4 frag(v2f_img i):SV_Target
            {
                float2 xy=i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if(_MainTex_TexelSize.y<0) xy.y=1-xy.y;
                #endif
                float2 world=_View.xy+(xy-.5)*_View.zw;
                float2 uv=world/_Span+.5;
                float2 mask=lerp(tex2D(_Before,uv).rg,tex2D(_Sight,uv).rg,_Fade);
                float3 base=tex2D(_MainTex,i.uv).rgb;
                float3 grain=tex2D(_Paper,world*.075).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                    grain=LinearToGammaSpace(grain);
                    base=LinearToGammaSpace(base);
                #endif
                float noise=(grain.g-.8)*1.4+.046*sin(world.x*5+sin(world.y*7));
                float3 paper=float3(.893,.817,.668)+noise*.26;
                float2 reveal=smoothstep(.13,.87,mask+noise*mask*(1-mask)*4);
                float pixel=_View.z*abs(_MainTex_TexelSize.x);
                float outline=saturate(1.55*fwidth(luminance(base)));
                float3 result=paper;
                if(reveal.x>0)
                {
                    float value=luminance(base);
                    
                    float hatch=(.5+.5*sin(46*world.x-35*world.y+noise*6))*saturate(1-pixel*23);
                    float shadow=saturate((.69-value)*2.0);
                    float ink=saturate(.09+shadow*(.48+.26*hatch)+outline*.82);
                    float3 print=lerp(paper,float3(.31,.20,.10),ink);
                    float blue=smoothstep(.015,.18,base.b-base.r);
                    print=lerp(print,float3(.45,.59,.61)+noise*.26-outline*.28,blue*.84);
                    result=lerp(paper,lerp(print,base,reveal.y),reveal.x);
                    result*=1-.115*4*reveal.x*(1-reveal.x);
                }
                // Fold into one sector and round the inset corners. Keep the
                // highlight away from the territory line on shared edges.
                float2 q=abs(world-_Focus.xy);
                if (_Focus.z>.5 && max(q.x,q.y)<1.05)
                {
                    float2 axis=float2(-.5,.8660254);
                    q-=2*max(0,dot(q,axis))*axis;
                    q.y=abs(q.y);
                    float2 tip=float2(.665,.665*.57735027);
                    float sd=length(q-min(q,tip))-.099;
                    float aa=min(.09,pixel*.72);
                    float inner=1-smoothstep(-aa,aa,sd);
                    float wash=.045+.13*smoothstep(.23,.68,q.x)+.22*smoothstep(-.15,0,sd);
                    float3 honey=lerp(float3(.92,.61,.19),float3(1,.87,.43),reveal.y);
                    result=lerp(result,honey,inner*wash);
                    float weight=clamp(pixel*.61,.008,.035);
                    float rim=1-smoothstep(weight-aa,weight+aa,abs(sd));
                    float accent=smoothstep(.23,.39,q.y);
                    float shadow=1-smoothstep(0,max(.048,pixel*2),abs(sd-.012));
                    result=lerp(result,float3(.41,.25,.08),shadow*.28);
                    result=lerp(result,float3(1,.965,.76),rim*(.58+.38*accent));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    result=GammaToLinearSpace(result);
                #endif
                return float4(result,1);
            }
            ENDCG
        }
    }
}


