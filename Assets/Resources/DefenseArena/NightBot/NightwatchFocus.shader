Shader "Defense/NightwatchFocus" {
Properties {
    [PerRendererData] _MainTex ("Sprite",2D)="white" {}
    _Ring ("Reticle",Float)=0
}
SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 float _Ring;
 float4 _Focus; // fill, held time, target/weak spot, ready pulse
 float4 _Beam;  // length, margin, visibility, marker distance
 struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 Vary vert(appdata_base v) {
    Vary o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
 }
 float stroke(float x,float w,float aa) {return 1.-smoothstep(w-aa,w+aa,abs(x));}
 half4 frag(Vary i):SV_Target {
    float f=_Focus.x, t=_Focus.y, locked=_Focus.z, flash=_Focus.w;
    float ready=step(1.,f);
    float3 aqua=float3(.22,.94,1.);
    float3 snow=float3(.94,1.,1.);
    float3 amber=float3(1.,.78,.25);
    float3 ink=float3(.04,.09,.20);
    float breath=.5+.5*cos(t*5.4);
    float3 accent=lerp(aqua,amber,ready);
    float3 rgb;
    float a;
    if (_Ring<.5) {
        float x=abs(i.uv.x-.5)*1.12;
        float y=i.uv.y*_Beam.x;
        float aa=max(.0025,.65*fwidth(i.uv.x)*1.12);
        float dash=1.-smoothstep(.06,.25,abs(frac(y*1.15-t*1.9)-.5));
        float core=stroke(x,.007+.002*f,aa);
        float halo=exp2(-x*x*680.);
        float spark=dash*stroke(x,.014,aa);
        float taper=smoothstep(.04,.4,y);
        float edge=stroke(x-_Beam.y,.004,aa)*smoothstep(.1,.37,abs(frac(y*2.4)-.5));
        float gap=smoothstep(.07,.20,abs(y-_Beam.w));
        a=(core*(.68+.2*f)+halo*(.15+.18*f)+spark*.54)*gap;
        a+=edge*(.21-.12*f)*taper*(1.-ready);
        rgb=lerp(float3(.39,.39,1.),aqua,saturate(.34+.48*f+core*.26));
        rgb=lerp(rgb,snow,saturate(core*(.28+.53*f)+spark*.9));
        // A pair of vanes closes at the origin even when the pointer leaves the arena.
        float progress=smoothstep(0.,1.,f);
        float inset=lerp(.155,.047,progress);
        float dy=y-lerp(.32,.17,progress);
        float vane=stroke(x-inset-abs(dy)*.64,.010,aa)*(1.-smoothstep(.064,.086,abs(dy)));
        float shine=exp2(-abs(dy)*39.-x*9.)*(flash+.24*ready);
        float bloom=exp2(-dot(float2(x,dy),float2(x,dy))*72.)*(.25+.38*f);
        rgb=lerp(rgb,lerp(aqua,snow,ready),saturate(vane+shine));
        a=max(a,vane)+shine+bloom;
        if (ready>.5) {
            float wave=flash*exp2(-pow(abs(y-11.*(1.-flash)),2.)*1.45);
            float ray=stroke(x,.014+.003*breath+.009*wave,aa);
            float hot=stroke(x,.0045,aa);
            float aura=exp2(-x*x*(240.-100.*wave));
            float crest=exp2(-x*x*95.)*wave;
            a=((ray*.94+(.25+.15*breath)*aura)+crest+spark*.23)*gap;
            a=max(a,vane)+shine+.58*bloom;
            rgb=lerp(float3(1.,.44,.035),float3(1.,.76,.16),ray);
            rgb=lerp(rgb,float3(1.,.97,.69),saturate(hot*.80+shine+vane+wave*.59));
        }
        a*=_Beam.z*smoothstep(0.,.09,y);
    } else {
        float2 p=i.uv*2.-1.;
        float r=length(p);
        float aa=max(.006,fwidth(r)*.67);
        float2 q=abs(p);
        float angle=abs(atan2(q.x,p.y+.00001))/3.14159265;
        float rad=.625-.155*smoothstep(0.,1.,f);
        float quadrant=min(q.x,q.y);
        float track=stroke(r-rad,.045,aa)*smoothstep(.035,.085,quadrant);
        float fill=1.-smoothstep(f-.012,f+.012,angle);
        float arc=track*max(ready,fill);
        float tri=abs(max(q.x,q.y)-rad-.20-min(q.x,q.y)*.76);
        float claw=stroke(tri,.037,aa)*(1.-smoothstep(.095,.145,quadrant));
        float dotCore=stroke(q.x+q.y,.087,aa);
        float outline=stroke(r-rad,.088,aa)*smoothstep(.02,.06,quadrant);
        float edge=stroke(tri,.083,aa)*(1.-smoothstep(.115,.17,quadrant));
        float pulse=stroke(r-.53-.36*(1.-flash),.026,aa)*flash;
        float glow=exp2(-95.*(r-rad)*(r-rad))*.23*ready;
        a=max(max(.76*max(outline,edge),dotCore),max(claw,arc))+pulse+glow;
        rgb=lerp(ink,accent,saturate(arc+claw+pulse+glow));
        rgb=lerp(rgb,snow,saturate(dotCore+arc*.25+flash*.3));
        // Four separate corner brackets show target contact independently of charge.
        float corner=.77-.12*ready;
        float frame=max(q.x,q.y);
        float segment=smoothstep(corner-.29,corner-.24,quadrant);
        float key=stroke(frame-corner,.037,aa)*segment*locked;
        float border=stroke(frame-corner,.074,aa)*segment*locked;
        rgb=lerp(rgb,ink,border);
        rgb=lerp(rgb,snow,key);
        a=max(a,border);

    }
    #ifndef UNITY_COLORSPACE_GAMMA
    rgb=GammaToLinearSpace(rgb);
    #endif
    return half4(rgb,saturate(a));
 }
 ENDCG
 }
}
}
