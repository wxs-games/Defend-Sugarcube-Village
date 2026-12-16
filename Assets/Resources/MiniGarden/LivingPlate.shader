Shader "MiniGarden/LivingPlate"
{
 Properties {
  [PerRendererData] _MainTex ("Chapter", 2D)="white"{}
  _FieldMask ("Wind and wear",2D)="black"{}
  _Taper ("Garden depth", Float)=0
  _WindTime ("Wind", Float)=0
  _Ruin ("Unrepaired", Range(0,1))=1
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off ZWrite Off Lighting Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   sampler2D _MainTex, _FieldMask;
   float _WindTime,_Ruin,_Taper;
   Out vert(appdata_base v){
     Out o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;return o;
   }
   float hash(float2 p){
     float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
   }
   float patch(float2 p){
     float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
       lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);
   }
   half4 frag(Out i):SV_Target {
     float2 q=i.uv;
     float farWeight=saturate((q.y-.28)/.72);
     float a=_Taper*farWeight;
     float dx=q.x-.5;
     float u=abs(dx);
     q.x=.5+sign(dx)*(u<=.4*(1-a)?u/(1-a):.5-(.5-u)/(1+4*a));
     half2 mask=tex2D(_FieldMask,q).rg;
     float t=_WindTime;
     float phase=2.55*t+q.y*36+q.x*9;
     float gust=.72+.26*sin(t*1.27+q.y*9);
     float2 bend=float2(sin(phase)+.26*sin(phase*2.1+q.x*31),cos(phase*.87+q.x*28));
     q=clamp(q+mask.r*gust*bend*float2(.010,.0039),.001,.999);
     half3 c=tex2D(_MainTex,q).rgb;
     #ifndef UNITY_COLORSPACE_GAMMA
       c=LinearToGammaSpace(c);
     #endif
     float2 p=q*float2(1,2);
     float sun=saturate(.42+.45*sin(dot(p,float2(4,8))+t*.48)+.20*cos(p.x*13-t*.71));
     float wear=_Ruin;
     half grey=dot(c,half3(.30,.59,.11));
     c=lerp(c,grey*half3(1.03,1.00,.96),wear*.20);
     c*=lerp(half3(1,1,1),half3(.76,.84,.93),wear*(.52+.48*sun));
     if(mask.g+mask.r>.008 && wear>0){
        float n=patch(p*30)+.38*patch(p*116);
        float stain=smoothstep(.68,1.02,n+mask.g*.44-(1-wear)*.76)*mask.g;
        half3 bruise=lerp(half3(.39,.17,.10),half3(.23,.12,.095),smoothstep(.76,1.17,n));
        c=lerp(c,bruise*(grey+.46),stain*.88);
        float dry=mask.r*smoothstep(.42,.97,n)*wear*saturate((c.g-c.b)*5);
        c=lerp(c,grey*half3(1.24,.82,.43),dry);
     }
     // Warm sunlight in the distance, dappled contact shade at the margins.
     float edge=smoothstep(.27,.5,abs(q.x-.5));
     c*=1-_Taper*edge*(.28+.33*sun);
     c=lerp(c,half3(1,.927,.74),a*(.62+.48*farWeight));
     #ifndef UNITY_COLORSPACE_GAMMA
       c=GammaToLinearSpace(c);
     #endif
     return half4(c,1);
   }
   ENDCG
  }
 }
}
