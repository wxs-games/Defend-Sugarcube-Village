Shader "Douyin/Frontier Ground"
{
    Properties
    {
        [NoScaleOffset] _DayRoad ("Sunlit highway",2D) = "white" {}
        _Daylight ("Highway active",Float) = 0
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma multi_compile_local _ FIELD_PROP
            #pragma fragment PaletteFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            #include "FrontierField.cginc"

            sampler2D _DayRoad;
            half _Daylight;
            fixed4 PaletteFragment(v2f input) : SV_Target
            {
                fixed4 color = SampleSpriteTexture(input.texcoord);
                half2 uv = input.texcoord;
                #ifdef FIELD_PROP
                color.rgb = FieldMetal(color.rgb,half2(.5,.5));
                #else
                half3 paint = FieldDisplay(color.rgb);
                half edge = smoothstep(.26,.51,abs(uv.x-.5));
                half lane = 1-smoothstep(.08,.46,abs(uv.x-.42));
                paint = lerp(paint, FieldValue(paint).xxx, .14);
                paint = paint * (.89 + .095*lane - .12*edge);
                paint += _FrontierSky.rgb * (.023+.048*lane);
                if (_Daylight > .5)
                {
                    // Road ends behind the moving wall. Keep the deck markings and lighten the metal.
                    half3 deck = FieldDisplay(color.rgb);
                    deck += half3(.18,.202,.235)*smoothstep(.06,.28,FieldValue(deck));
                    // Fit the illustrated verge to the existing lane, without narrowing spawns.
                    float x = uv.x-.5;
                    float shoulder = smoothstep(.365,.478,abs(x));
                    float roadX = .5+x*lerp(.91,1.035,shoulder);
                    color.rgb = uv.y > .296 ? tex2D(_DayRoad,float2(roadX,.105+.89*(uv.y-.296))).rgb
                                            : FieldOutput(saturate(deck));
                }
                else color.rgb = FieldOutput(FieldLight(paint,uv,.7));
                #endif
                color *= input.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
