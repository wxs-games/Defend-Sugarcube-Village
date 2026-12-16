Shader "Douyin/ContactInk"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct V { float4 vertex : POSITION; float3 uv : TEXCOORD0; half4 color : COLOR; };
            struct F { float4 vertex : SV_POSITION; float3 uv : TEXCOORD0; half4 color : COLOR; };
            F vert(V v)
            {
                F o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(F i) : SV_Target
            {
                float2 p = i.uv.xy;
                float id = i.uv.z;
                float2 q = abs(p);
                float2 aa = max(fwidth(p), .001);
                float d;
                half3 c = i.color.rgb;
                half a = i.color.a;
                if (id > 6.5)
                {
                    // Crossed ink diamonds around a warm paper-white impact.
                    float2 diag = abs(float2(p.x+p.y,p.y-p.x))*.707;
                    float axial = min(q.x+q.y*3.5,q.y*1.18+q.x*3.8);
                    float crossCut = min(diag.x*1.56+diag.y*4.1,diag.y*1.9+diag.x*4.6);
                    d = 1-min(axial,crossCut);
                    c = lerp(c,half3(1,.957,.748),smoothstep(.115,.19,d));
                }
                else if (id < .5)
                {
                    // A brush stroke with a tapered tail and a narrow hot spine.
                    d = 1 - max((.51-p.x)*.68,(p.x-.51)*2.16) - q.y*1.18;
                    c = lerp(c, half3(1,.98,.89), .73 * smoothstep(.22,.58,d));
                }
                else if (id < 1.5)
                {
                    // Unequal facets, one bevel catches the light.
                    float edge = p.y + .21*p.x;
                    d = min(.78-abs(edge-.08)*1.18-.4*q.x, .89-q.x-.71*abs(p.y-.09));
                    c *= edge < -.06 ? .54 : 1;
                    c = lerp(c,half3(.95,.97,1),.59*smoothstep(.34,.43,edge));
                    c *= .34 + .66*smoothstep(0,.12,d);
                }
                else if (id < 2.5)
                {
                    // Open pressure arc. Both tips go to zero width.
                    float spine = p.y - .64 + 1.36*p.x*p.x;
                    d = .28*(1-q.x*q.x)-abs(spine);
                    aa.y += aa.x*q.x*2.7;
                    c = lerp(c,half3(.93,.98,1),.53*smoothstep(-.02,.12,spine));
                }
                else if (id < 3.5)
                {
                    float r = dot(p,p);
                    a *= saturate(1-r)*saturate(1-r);
                    c *= .58+.42*saturate(1-3*r);
                    return half4(c*a,a);
                }
                else if (id < 4.5)
                {
                    float2 v = p + float2(.14*p.y,-.1*p.x);
                    float2 a1 = v - float2(.31,.08);
                    float2 a2 = v + float2(.25,.09);
                    float2 a3 = v + float2(.04,-.26);
                    d = max(max(.26-dot(a1,a1),.32-dot(a2,a2)),.18-dot(a3,a3));
                    c *= .68+.32*smoothstep(-.11,.04,v.y-.32*v.x);
                    a *= smoothstep(-.12,.21,d) * .85;
                    d += .10;
                }
                else if (id < 5.5)
                {
                    // Split, swept tip. The second, shorter edge follows the main stroke.
                    float y = p.y+.46*p.x*p.x;
                    float w = saturate(1-abs(p.x+.44)*.72);
                    d = min(min(.86-q.x, .54*w-abs(y)),p.x+.99-abs(y)*.8);
                    d = max(d,min(.58-abs(p.x+.24), .17*w-abs(y-.43+.15*p.x)));
                    c = lerp(c,half3(1,.97,.88), smoothstep(.09,.24,d)*.91);
                    aa.y += aa.x*q.x;
                }
                else
                {
                    // One tapered arc segment with a bright thread inside a coloured sheath.
                    float width = .17-.05*p.x;
                    float y = q.y;
                    float soft = saturate(1-y);
                    float filament = saturate(.5+(width-y)/max(.012,aa.y));
                    float cap = saturate(.5+(.97-q.x)/aa.x);
                    float shell = saturate(.5+(.34-y)/max(.012,aa.y));
                    a *= cap;
                    return half4((c*(.43*shell+.53*soft*soft)+half3(.81,.91,1)*filament)*a,
                        (.18*soft+.58*shell+.22*filament)*a);
                }
                a *= saturate(.5+d/max(.03,aa.y+.43*aa.x));
                return half4(c*a,a);
            }
            ENDCG
        }
    }
}
