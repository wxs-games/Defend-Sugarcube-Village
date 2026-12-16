Shader "Douyin/Mortar Feedback"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("External Alpha Enabled", Float) = 0
        [PerRendererData] _MortarWork ("Charge, reload, time, held", Vector) = (0,0,0,0)
        [PerRendererData] _MortarBarrelRecoil ("Barrel recoil", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment FeedbackFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            #include "FrontierField.cginc"
            float4 _MortarWork;
            float4 _MortarBarrelRecoil;
            fixed4 FeedbackFrag(v2f input) : SV_Target
            {
                // Move only the upper barrel region toward its mounting point.
                // The smooth transition keeps the lower armored base stationary.
                float upperBarrel = smoothstep(0.48, 0.68, input.texcoord.y);
                if (_MortarBarrelRecoil.w > .5)
                {
                    // Follow the aimed tube, keeping both side fairings stationary.
                    float2 q = input.texcoord - float2(.5,.55);
                    float slope = _MortarBarrelRecoil.z;
                    float dist = abs(q.x - slope*q.y);
                    float axial = (q.y + slope*q.x) / (1+slope*slope);
                    upperBarrel = smoothstep(.004,.127,axial) * (1-smoothstep(.105,.147,dist));
                }
                float2 recoilUv = input.texcoord + _MortarBarrelRecoil.xy * upperBarrel;
                fixed4 c = SampleSpriteTexture(saturate(recoilUv));
                c.rgb = FieldMetal(c.rgb,input.texcoord);
                c *= input.color;
                float held = saturate(_MortarWork.w);
                float charge = _MortarWork.x;
                float reload = step(0.001, _MortarWork.y) * held;
                float pulse = 0.5 + 0.5 * sin(_MortarWork.z * 12.0);
                float scan = exp(-pow((input.texcoord.y - frac(_MortarWork.z * 1.8)) * 14.0, 2.0));
                float warmMask = saturate((c.r - c.b) * 5.0);
                c.rgb += float3(0.12, 0.65, 0.9) * reload * (0.12 + 0.55 * scan + 0.1 * pulse);
                float ready = step(0.999, charge);
                float flash = saturate(_MortarWork.w - 1.0);
                c.rgb += float3(1.0, 0.48, 0.08) * charge * (0.10 + warmMask * (0.40 + 0.35 * pulse));
                c.rgb += float3(1.0, 0.85, 0.45) * (flash * 0.65 + ready * 0.13 * pulse);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
