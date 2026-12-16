Shader "Hidden/Douyin/RoomDusk"
{
    Properties { _MainTex ("Room", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment RoomFragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _AtlasRect, _PartRect;
            float4 _RoomLight; // warehouse, die top, stroke, reserved

            float dieShadow(float2 p)
            {
                float below = smoothstep(_RoomLight.y+24,_RoomLight.y+38,p.y);
                float under = 1-smoothstep(38,92,abs(p.x-270));
                return below*under*(.18+.66*_RoomLight.z);
            }

            // Lamp positions and falloff use the same 540 x 298 space as the room art.
            float3 lamp(float2 p, float3 n, float2 source, float radius)
            {
                float3 ray = float3(source-p,58);
                float diffuse = saturate(dot(n,normalize(ray)));
                float cone = 1-smoothstep(12,radius,abs(ray.x));
                float attenuation = 1/(1+dot(ray.xy,ray.xy)/48000);
                return float3(.90,.71,.48)*cone*attenuation*(.26+.74*diffuse);
            }

            float3 shadePart(float3 c,float2 uv)
            {
                float2 q=(uv-_AtlasRect.xy)/_AtlasRect.zw;
                q.y=1-q.y;
                float2 p=_PartRect.xy+q*_PartRect.zw;
                bool rack=_RoomLight.x>.5;
                bool die=!rack && _PartRect.z>100;
                float y=dot(c,float3(.25,.62,.13));
                // Replace painted glints with matte material tones. Keep the ink contours.
                float3 base=c*(1-.27*smoothstep(.48,.95,y));
                float ink=smoothstep(.09,.22,y);
                if (!rack && !die)
                {
                    float3 metal=uv.x<.5 ? float3(.91,.36,.09) : float3(.49,.59,.75);
                    if (uv.x>.5 && c.g-c.r>.24) metal=float3(.17,.62,.71);
                    // Preserve recessed holes and bevels without retaining the bright painted rim.
                    float recess=smoothstep(.16,.38,y);
                    float bevel=.84+.16*smoothstep(.35,.68,y);
                    base=lerp(c*.88,metal*bevel,recess);
                    if(uv.x>.5 && c.g-c.r>.24) base=metal;
                }
                else if (rack)
                {
                    float3 enamel=uv.x>.5 ? float3(.20,.36,.66) : float3(.58,.285,.145);
                    float chroma=max(c.r,max(c.g,c.b))-min(c.r,min(c.g,c.b));
                    if(uv.x>.5 && c.g-c.r>.32) enamel=float3(.16,.63,.75);
                    if(uv.x<.5 && y>.5) enamel=float3(.83,.65,.42);
                    base=lerp(base,enamel,.70*ink*smoothstep(.10,.32,chroma));
                }
                float top=1-smoothstep(.16,.23,q.y);
                float edge=smoothstep(.36,.47,abs(q.x-.5));
                float3 n=normalize(float3((q.x-.5)*2*edge,-1.45*top+.6*smoothstep(.83,.94,q.y),1));
                float3 light=float3(.60,.66,.81);
                if(rack)
                {
                    float3 key=lamp(p,n,float2(74,29),128)+lamp(p,n,float2(270,29),128)+lamp(p,n,float2(466,29),128);
                    light+=key*(.80+.40*top);
                }
                else
                {
                    float3 key=lamp(p,n,float2(138,149),155)+lamp(p,n,float2(402,149),155);
                    light+=key*(die?1.16:.89)*(1-dieShadow(p));
                    if(!die)
                    {
                        light*=1-.27*dieShadow(p);
                        // Diffuse skylight on upward-facing facets, occluded by the moving die.
                        light+=float3(.23,.24,.26)*top*(1-dieShadow(p));
                        light*=1-.29*smoothstep(.75,.87,q.y);
                    }
                }
                return base*light;
            }

            fixed4 RoomFragment(v2f_img i) : SV_Target
            {
                float4 texel = tex2D(_MainTex,i.uv);
                float3 c = texel.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                if (_PartRect.z>0) return fixed4(shadePart(c,i.uv),texel.a);
                float y = dot(c,float3(.25,.62,.13));
                // Preserve the hue of the painted surfaces. Roll off only bright light.
                float highlight = smoothstep(.54,.98,y);
                float3 tone = c * (1.0 - .155 * highlight);
                // Floor reflections occupy the bottom strip of each half of the atlas.
                float row = frac(i.uv.y*2);
                float floorMask = 1.0 - smoothstep(.055,.105,row);
                float reflection = floorMask * smoothstep(.20,.65,y);
                tone = lerp(tone, float3(.82,.89,1.06)*y*.76, reflection*.66);
                // Cool the diffuse amber spill without neutralizing orange enamel.
                float amber = smoothstep(.06,.28,c.r-c.b);
                float spill = amber * (1.0-smoothstep(.32,.68,c.r-c.b));
                tone = lerp(tone, float3(.90,.95,1.07)*y*.90, spill*.36);
                // IMGUI writes display-space colors on the editor backbuffer.
                if (_RoomLight.x<.5)
                {
                    float2 p=float2(i.uv.x*540,(.499-i.uv.y)*597.2);
                    tone*=1-.46*dieShadow(p)*(1-smoothstep(237,248,p.y));
                }
                return fixed4(tone,1);
            }
            ENDCG
        }
    }
}
