Shader "Hidden/MiniGarden/BramOpening"
{
    Properties { _MainTex ("Parcel", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment parcel
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _AtlasRect, _PartRect;
            fixed4 parcel(v2f_img i) : SV_Target
            {
                float2 f=(i.uv-_AtlasRect.xy)/_AtlasRect.zw;
                f.y=1-f.y;
                float2 p=_PartRect.xy+f*_PartRect.zw;
                float below=p.y+.263*p.x;
                float clearance=min(p.x+34,below+38);
                fixed4 c=tex2D(_MainTex,i.uv);
                c.a*=smoothstep(-.5,.5,clearance);
                c.rgb*=lerp(float3(.21,.16,.13),float3(1,1,1),smoothstep(-37,3,below));
                return c;
            }
            ENDCG
        }
    }
}
