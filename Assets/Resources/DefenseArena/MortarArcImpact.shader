Shader "Douyin/Mortar Arc Impact"
{
    Properties
    {
        [PerRendererData] _ArcAge ("Age, rotation and axis", Vector) = (0,0,1,0)
        [PerRendererData] _FrontColor ("Pressure front",Color) = (1,.43,.095,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _ArcAge;
            half4 _FrontColor;
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(appdata_base input)
            {
                Output o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.uv=input.vertex.xy*2;
                return o;
            }
            float hash1(float x)
            {
                x=frac(x*.1031);
                x*=x+33.33;
                return frac(x*(x+x));
            }
            half4 frag(Output i) : SV_Target
            {
                float2 p=i.uv;
                float t=_ArcAge.x;
                float aa=max(.0025,fwidth(p.x)+fwidth(p.y)*.4);
                float r=length(p);
                clip(1-r);
                float angle=atan2(p.y,p.x+.00001)*.15915494+_ArcAge.y;
                float cell=frac(angle)*39;
                float n=hash1(floor(cell));
                float m=hash1(floor(cell)+14);
                float ridge=1-abs(frac(cell)*2-1);
                float edge=(.008+.057*n)*ridge*ridge;
                float u=saturate(t*1.85);
                float reach=.12+.865*(1-(1-u)*(1-u)*(1-u));
                float brush=saturate(.26+.56*sin(angle*31.41593+.3)+.38*cos(angle*12.56637)+.19*n);
                float cut=frac(7*angle+.085*sin(angle*18.84956)-.24*t);
                float peel=cut*cut;
                float d=reach*(1-edge*(1-u)-.091*peel)-r;
                float fade=1-smoothstep(.26,.79,t);
                float taper=smoothstep(.01,.24,cut)*(1-smoothstep(.58,.99,cut));
                float w=(.008+.018*(1-u)+.018*brush)*taper;
                float rim=saturate((w-abs(d))/aa+.5)*(.21+.79*brush)*taper;
                float roll=smoothstep(-aa,.035,d)*(1-smoothstep(.041,.16+.1*m,d));
                float wake=1-smoothstep(.002,.006+aa,abs(d-.042-.135*peel));
                float flash=1-smoothstep(.025,.285,t);
                float crest=(1-smoothstep(.012,.113,abs(d)))*taper;
                // Shredded dust on the trailing edge. The centre and enemy silhouettes clear first.
                float grain=saturate((d-.02)*13)*saturate((.25-d)*6)*brush*taper;
                float streak=saturate(1-abs(d-.07)*5)*smoothstep(.77,.98,ridge)*step(.48,m);
                float core=1-smoothstep(.025,.135+.17*flash,r);
                float flashRay=1-smoothstep(.008,.024+aa,abs(p.y+.07*p.x));
                flashRay*=saturate(1-r*1.45)*flash;
                half3 tint=_FrontColor.rgb;
                half3 whiteHot=lerp(tint,half3(1,.97,.88),.73);
                float alpha=(.66*rim+.33*roll*taper+.17*grain)*fade;
                half3 ink=half3(.085,.061,.074)*alpha;
                ink+=tint*((.32*crest+.22*roll*taper+.4*grain+.62*streak)*fade+.54*core*flash);
                ink+=whiteHot*((rim+.64*wake*brush*taper)*fade+flashRay+.83*core*flash);
                float clipEdge=saturate((1-r)/aa);
                return half4(ink,saturate(alpha+.32*flash*core))*clipEdge;
            }
            ENDCG
        }
    }
}
