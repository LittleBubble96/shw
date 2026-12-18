Shader "ForestMap/Hex Overlay"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Ground, _Territory;
            float _Grid, _Resources;
            struct Output
            {
                float4 pos:SV_POSITION;
                float3 cell:TEXCOORD0;
                float2 world:TEXCOORD1;
                float3 survey:TEXCOORD2;
                float3 border:COLOR;
            };
            Output vert(float4 vertex:POSITION,float3 cell:TEXCOORD1,float3 survey:TEXCOORD2,float4 color:COLOR)
            {
                Output o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = vertex.xy;
                o.cell = cell;
                o.survey = survey;
                o.border = color.rgb;
                return o;
            }
            // Silhouettes in ResourceKind order.
            float3 badge(float2 p,float kind)
            {
                float2 a=abs(p);
                float3 ink;
                bool mark;
                if(kind<1.5) {
                    ink=float3(.13,.39,.24);
                    mark=(a.x<.09 && a.y<.56) || (p.y>-.28 && a.x<(.63-p.y)*.56);
                } else if(kind<2.5) {
                    ink=float3(.72,.25,.17);
                    mark=length(float2(a.x-.14,p.y+.1))<.36 || length((p-float2(.14,.39))*float2(1,1.65))<.19;
                } else if(kind<3.5) {
                    ink=float3(.38,.36,.32);
                    mark=p.y>-.34 && p.y<.38 && a.x<.61-abs(p.y+.16)*.7;
                } else if(kind<4.5) {
                    ink=float3(.38,.26,.53);
                    mark=a.x*.93+a.y*.76<.48;
                } else {
                    ink=float3(.10,.42,.57);
                    mark=length((p-float2(.08,0))*float2(1,1.5))<.48 || (p.x<-.22-a.y && p.x>-.59);
                }
                return mark ? float3(1,.96,.78) : ink;
            }
            float4 frag(Output i):SV_Target
            {
                float edge = i.cell.z / max(fwidth(i.cell.z), .00001);
                float2 local=i.world-float2(1.73205081*(i.cell.x+i.cell.y*.5),1.5*i.cell.y);
                float pixel=max(.00001,fwidth(i.world.x));
                if (_Ground>.5)
                {
                    if (i.survey.x<.5) return 0;
                    float stroke=_Grid*saturate(1.3-edge);
                    if (_Territory>.5 && i.survey.z>.5)
                    {
                        // Distance to each finite exterior edge, measured inside the owning cell.
                        float2 normal=float2(1,0);
                        float nearest=2;
                        float mask=floor(i.survey.z+.5);
                        [unroll] for(int side=0;side<6;side++)
                        {
                            float across=.8660254-dot(local,normal);
                            float beyond=max(0,abs(dot(local,float2(-normal.y,normal.x)))-.5);
                            if(fmod(mask,2)>.5) nearest=min(nearest,length(float2(across,beyond)));
                            mask=floor(mask*.5);
                            normal=float2(.5*normal.x-.8660254*normal.y,.8660254*normal.x+.5*normal.y);
                        }
                        float width=clamp(pixel*3.2,.058,.14);
                        float t=nearest/width;
                        // A darker outside edge keeps the pale rim legible on grass.
                        float core=smoothstep(.02,.42,t);
                        float3 rim=lerp(i.border*float3(.29,.48,.44),i.border,core);
                        rim=lerp(rim,float3(1,.99,.86),.27*(1-smoothstep(0,.34,abs(t-.52))));
                        float alpha=.94*(1-smoothstep(.58,1.3,t))+.16*(1-smoothstep(.7,2.1,t));
                        if(alpha>.001) return float4(rim,saturate(alpha));
                    }
                    return float4(.15,.18,.11,stroke*.52);
                }

                float2 p=(local+float2(0,.43))/.22;
                float r=length(p);
                if(_Resources>.5 && i.survey.y>.5 && r<1 && pixel<.046)
                    return float4(r>.85 ? float3(1,.91,.65) : badge(p,i.survey.y),1);
                return 0;
            }
            ENDCG
        }
    }
}




