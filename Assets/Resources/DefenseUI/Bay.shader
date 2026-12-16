Shader "Hidden/Douyin/Bay" {
SubShader { Pass {
Cull Off ZWrite On
CGPROGRAM
#pragma target 3.0
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float _Power,_UnitZ,_Faceted;
struct v {float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR;};
struct o {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 p:TEXCOORD1;half4 c:COLOR;};
o vert(v i){
 o a; a.pos=UnityObjectToClipPos(i.vertex);
 a.n=UnityObjectToWorldNormal(i.normal);
 a.p=mul(unity_ObjectToWorld,i.vertex).xyz;
 a.c=i.color;return a;
}
float hash(float2 p){float3 p3=frac(p.xyx*.1031);p3+=dot(p3,p3.yzx+33.33);return frac((p3.x+p3.y)*p3.z);}
half4 frag(o i):SV_Target{
 float3 n=normalize(i.n),p=i.p,v=normalize(_WorldSpaceCameraPos.xyz-p);
 if(_Faceted>.5 && dot(v,n)<0)n=-n;
 float3 r=reflect(-v,n);
 float3 local=p-float3(0,0,_UnitZ);
 float d=length(float2(local.x,local.z*.87));
 float key=saturate(dot(n,normalize(float3(-.64,.92,-.37))));
 float rim=pow(1-saturate(abs(dot(n,v))),3);
 float3 base=i.c.rgb;
 
 float3 c=base*(float3(.33,.42,.59)+float3(.82,.68,.52)*key);
 float3 env=float3(.32,.57,.85)*saturate(r.x*.65+.32)+float3(1,.68,.42)*saturate(-r.x);
 float strip=pow(saturate(r.y*.96+.04),14)+.78*pow(saturate(dot(r,normalize(float3(.9,.32,.22)))),36);
 c+=env*(.22*strip+.08*rim)+float3(.35,.64,.92)*rim*saturate(n.x+.1)*.46;
 c+=float3(1,.81,.59)*pow(saturate(dot(r,normalize(float3(-.55,.73,-.46)))),32)*.62;
 c+=float3(.13,.25,.41)*pow(saturate(dot(n,normalize(float3(.6,.15,.78)))),4);
 c*=.94+.06*cos(p.z*2.7);
 float3 lights=base*lerp(.21,1.26,_Power);
 float nearUnit=1-smoothstep(1.83,2.65,d);
 if(p.y<.09){
    float foot=length(float2(max(0,abs(local.x)-1.26),max(0,abs(local.z)-1.12)));
    c*=.29+.71*smoothstep(.05,.87,foot);
    c+=float3(.09,.18,.32)*exp(-4*abs(abs(p.x)-2.9));
    c+=float3(.44,.21,.045)*exp(-5*abs(abs(p.x)-1.24))*exp(-1.2*abs(local.z+2.25))*_Power;
    c+=float3(.14,.21,.29)*pow(saturate(1-abs(p.x+.3)*.32),3)*(1-nearUnit);
 }
 float height=smoothstep(.1,1.5,p.y);
 c*=lerp(.62,1,height);
 c*=lerp(.33,1,_Power);
 c=lerp(lights,c,i.c.a);
 float room=saturate(abs(p.x)-2.8+max(p.y-3.9,0));
 c*=1-.56*room;
 c+=float3(.05,.125,.21)*smoothstep(1.3,5.,p.z)*saturate(1.-abs(p.x)*.25);
 c+=float3(.15,.24,.36)*smoothstep(.32,.84,n.y)*smoothstep(.25,1.9,p.y)*nearUnit*max(0.,p.x*.54);
 c+=float3(.23,.095,.03)*smoothstep(.78,1.,-n.x)*nearUnit*height;
 c=lerp(c,float3(.082,.126,.203),.55*smoothstep(1.,7.9,p.z));
 if(_Faceted>.5 && p.y>1.95 && local.z< -2.66 && base.r<.14) c=base*.31;
 c+=.018*(hash(i.pos.xy)-.5);
 #ifndef UNITY_COLORSPACE_GAMMA
 c=GammaToLinearSpace(c);
 #endif
 return half4(c,smoothstep(2.3,4.8,d));
}
ENDCG
} } }
