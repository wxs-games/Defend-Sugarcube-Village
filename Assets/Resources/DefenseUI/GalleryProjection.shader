Shader "Hidden/Douyin/GalleryProjection"
{
    Properties { _MainTex ("Unit", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Project
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _ProjectionPhase;
            half4 Project(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _ProjectionPhase.x;
                float2 q = (uv - float2(.5,.466))*_ProjectionPhase.zw*1.16 + .5;
                float2 m = abs(q-.5);
                half4 art = tex2D(_MainTex,saturate(q));
                float mask = step(max(m.x,m.y),.5);
                float luma = dot(art.rgb,float3(.3,.58,.12));
                #ifndef UNITY_COLORSPACE_GAMMA
                luma = LinearToGammaSpace(luma);
                #endif
                float edge = saturate(3*(abs(ddx(art.a))+abs(ddy(art.a))));
                float scan = .5+.5*cos(uv.y*105-t*4);
                float sweep = saturate(1-abs(uv.y-frac(t*.67))*27);
                float visible = 1-smoothstep(_ProjectionPhase.y,_ProjectionPhase.y+.055,uv.y);
                float body = mask*visible*saturate(art.a+edge);
                float x = abs(uv.x-.5);
                float ray = abs(x-(.26+.22*uv.y));
                float beam = (1-smoothstep(.26,.52,x))*(1-uv.y);
                beam *= .43+.42*saturate(1-ray*100);
                float ring = abs(length(float2(x,(uv.y-.055)*5))-.30);
                beam += .52*saturate(1-ring*60);
                float3 c = lerp(float3(.01,.22,.42),float3(.46,1,1),saturate(luma*1.17));
                c += .42*edge+.48*sweep+.085*scan;
                return half4(lerp(float3(.05,.84,1),c,body),saturate(beam+body*(.67+.22*scan)));
            }
            ENDCG
        }
    }
}
