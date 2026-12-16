Shader "Hidden/Douyin/ValleyBreeze"
{
    Properties { _MainTex ("Valley", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Wind
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _BreezeTime;
            fixed4 Wind(v2f_img i) : SV_Target
            {
                float2 p=float2(i.uv.x,1-i.uv.y)*float2(540,810);
                float edge=min(p.x,540-p.x);
                float t=_BreezeTime;
                // Anchor the distant tree line above the terrace and the two foreground pines above the rocks.
                float skyline=215-26*smoothstep(450,535,p.x);
                float farMask=smoothstep(skyline-9,skyline,p.y)*(1-smoothstep(233,276,p.y));
                float nearMask=smoothstep(663,674,p.y)*(1-smoothstep(687,748,p.y))*(1-smoothstep(19,65,edge));
                float phase=2.05*t-.036*p.x;
                float gust=.73+.23*sin(.91*t-.013*p.x);
                float sway=gust*(sin(phase)+.24*sin(phase*1.86+.047*p.y));
                float bend=(2.4*farMask+3.5*nearMask)*smoothstep(0,5,edge);
                float2 uv=i.uv+float2(-sway,.13*abs(sway))*bend/float2(540,810);
                float3 c=tex2D(_MainTex,uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToGammaSpace(c);
                #endif
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
