Shader "Defense/NightwatchInk" {
Properties { [PerRendererData] _MainTex ("Sprite",2D)="white" {} _Rig ("Rig",2D)="black" {} }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 Cull Off ZWrite Off
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _Rig;
  struct Vary {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
  Vary vert(appdata_base v) {
      Vary o;
      o.pos=UnityObjectToClipPos(v.vertex);
      o.uv=v.texcoord.xy;
      return o;
  }
  half4 frag(Vary v):SV_Target {
      float2 u=v.uv;
      float2 d=float2(.005,0);
      half4 raw=tex2D(_Rig,u);
      half peak=max(max(tex2D(_Rig,u+d).a,tex2D(_Rig,u-d).a),
                    max(tex2D(_Rig,u+d.yx).a,tex2D(_Rig,u-d.yx).a));
      half a=smoothstep(.03,.16,max(raw.a,peak));
      half edge=smoothstep(.031,.053,peak-raw.a);
      half3 c=lerp(raw.rgb,half3(.067,.061,.146),edge);
      #ifndef UNITY_COLORSPACE_GAMMA
        c=GammaToLinearSpace(c);
      #endif
      return half4(c,a);
  }
  ENDCG
 }
}
}
