Shader "Hidden/Douyin/BayLens"
{
 Properties { _MainTex ("Scene",2D)="white"{} }
 SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 half4 frag(v2f_img i):SV_Target
 {
     half4 s=tex2D(_MainTex,i.uv);
     float2 a=(i.uv-.5)*float2(1,1.4);
     float2 b=float2(.010,.005);
     half3 blur=0;
     [unroll] for(int k=0;k<10;k++){
         float angle=k*2.4;
         half4 tap=tex2D(_MainTex,i.uv+float2(cos(angle),sin(angle))*b*(.48+.105*k));
         blur+=tap.rgb*.1;
     }
     half3 c=lerp(s.rgb,blur,s.a*.89);
     c+=max(blur-.41,0)*.28;
     c*=1-.47*smoothstep(.12,.65,dot(a,a));
     return half4(c,1);
 }
 ENDCG
 }
 }
}
