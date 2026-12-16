Shader "Hidden/Douyin/CrawlerTurn"
{
    Properties {
        [PerRendererData] _MainTex ("Card", 2D) = "white" {}
        _Layers ("Crawler layers", 2D) = "black" {}
        _Pivot ("Baked hull animation", 2D) = "black" {}
        _Pose ("Hull tile", Vector) = (0,0,0,0)
        _Tile ("Turret origin", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "FrontierField.cginc"
            sampler2D _Layers, _Pivot;
            float4 _Pose, _Tile;
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            V vert(appdata_full v) {
                V o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.texcoord.xy; o.tint=v.color; return o;
            }
            half4 layer(float2 px) { return tex2D(_Layers,float2(px.x,1024-px.y)/1024); }
            half4 frag(V i):SV_Target {
                float2 p=float2(i.uv.x,1-i.uv.y)*256;
                float2 tileUV = _Pose.xy + clamp(p,1,255)/256;
                half4 hull = tex2D(_Pivot,float2(tileUV.x/8,1-tileUV.y/4));
                float2 local=p-float2(32,0);
                half4 top=layer(_Tile.xy+clamp(local,float2(1,1),float2(191,147)));
                top.a *= step(local.y,147);
                half4 c=half4(lerp(hull.rgb*hull.a,top.rgb,top.a),top.a+hull.a*(1-top.a));
                c.rgb = FieldMetal(c.rgb/max(c.a,.001),i.uv)*c.a;
                return half4(c.rgb*i.tint.rgb*i.tint.a,c.a*i.tint.a);
            }
            ENDCG
        }
    }
}
