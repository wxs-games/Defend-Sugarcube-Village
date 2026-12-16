#ifndef FRONTIER_FIELD_INCLUDED
#define FRONTIER_FIELD_INCLUDED
// Display-referred palette. The global is zero until the chapter is selected.
float4 _FrontierSky;
half3 FieldDisplay(half3 rgb)
{
#ifndef UNITY_COLORSPACE_GAMMA
    return LinearToGammaSpace(rgb);
#else
    return rgb;
#endif
}
half3 FieldOutput(half3 rgb)
{
#ifndef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(rgb);
#else
    return rgb;
#endif
}
half FieldValue(half3 rgb) { return dot(rgb,half3(.29,.55,.16)); }
half3 FieldLight(half3 rgb, half2 uv, half weight)
{
    half value=FieldValue(rgb);
    half key=saturate(.53 + .54*(uv.y-uv.x));
    half3 sky=_FrontierSky.rgb;
    half3 ambient=lerp(half3(.10,.127,.198),sky,.34);
    half3 lit=lerp(rgb,ambient,(1-value)*.23);
    lit*=.855 + key*.185 + sky*.09;
    lit+=half3(.055,.038,.016)*key*value;
    return lerp(rgb,lit,weight*_FrontierSky.a);
}
half3 FieldMetal(half3 source, half2 uv)
{
    half3 rgb=FieldDisplay(source);
    rgb=lerp(rgb,FieldValue(rgb).xxx,.16);
    return FieldOutput(FieldLight(rgb,uv,.92));
}
#endif
