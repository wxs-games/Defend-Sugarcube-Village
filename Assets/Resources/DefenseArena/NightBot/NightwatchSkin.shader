Shader "Defense/NightwatchSkin" {
SubShader {
 Pass {
  Cull Off ZWrite On ZTest LEqual
  CGPROGRAM
// Upgrade NOTE: excluded shader from OpenGL ES 2.0 because it uses non-square matrices
#pragma exclude_renderers gles
  #pragma vertex vert
  #pragma fragment frag
  #pragma target 3.0
  #include "UnityCG.cginc"
  float4 _Joints[60];
  struct Input { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
  struct Vary { float4 pos:SV_POSITION; float4 paint:COLOR; };
  Vary vert(Input v) {
      int j = (int)round(v.c.a*255.0)*3;
      float3x4 m = float3x4(_Joints[j], _Joints[j+1], _Joints[j+2]);
      float3 p = mul(m, v.p);
      float3 n = mul(m, float4(v.n,0));
      float l = dot(n,normalize(float3(-.52,-.48,.78)));
      float depth = .5 + (.8*p.y-.6*p.z)/510;
      Vary o;
      o.pos = float4(p.x/210, (.6*p.y+.8*p.z-82)/210, depth, 1);
      #if UNITY_UV_STARTS_AT_TOP
        o.pos.y = -o.pos.y;
      #endif
      #if defined(UNITY_REVERSED_Z)
        o.pos.z = 1-depth;
      #else
        o.pos.z = lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
      #endif
      o.paint = float4(v.c.rgb * (.63+.16*smoothstep(-.41,-.25,l)+.18*smoothstep(.14,.30,l)+.13*smoothstep(.68,.84,l)),1-depth);
      return o;
  }
  float4 frag(Vary v):SV_Target { return v.paint; }
  ENDCG
 }
}
}
