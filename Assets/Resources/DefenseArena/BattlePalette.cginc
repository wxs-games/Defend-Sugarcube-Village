#ifndef DOUYIN_BATTLE_PALETTE_INCLUDED
#define DOUYIN_BATTLE_PALETTE_INCLUDED
#include "FrontierField.cginc"

float4 _CreatureInk, _CreatureBone, _CreatureEye, _CreatureCrest, _CreatureMask;
float4 _PaletteDark, _PaletteMiddle, _PaletteLight;

half3 ApplyBattlePalette(half3 color, half2 uv)
{
    if (_CreatureInk.a == 0) return color;
    color = FieldDisplay(color);
    half peak = max(color.r,max(color.g,color.b));
    half value = lerp(FieldValue(color),peak,.25);
    // Infer enamel, shell and joint regions from the original painted pose, so masks
    // travel with deformed limbs and animated sprite sheets without a second atlas.
    half chroma = peak - min(color.r,min(color.g,color.b));
    half enamel = smoothstep(.70,.86,value)*smoothstep(.02,.10,color.r-color.b)*(1-_CreatureMask.x);
    half shell = smoothstep(.14,.34,chroma + value*.19);
    half3 joint = lerp(_CreatureInk.rgb,half3(.23,.265,.34),smoothstep(.06,.37,value));
    half3 shadow = lerp(joint,_PaletteDark.rgb,.22);
    half3 body = lerp(half3(.32,.36,.42),_PaletteMiddle.rgb,.59+.31*shell);
    // Shared horn plates catch the same warm key. Identity stays on the midtone.
    half3 sun = lerp(_PaletteLight.rgb,_CreatureBone.rgb,.42);
    half light = saturate(.5+.64*(uv.y-uv.x));
    half tone = value + (light-.5)*.105;
    half3 paint = lerp(shadow,body,smoothstep(.255,.365,tone));
    paint = lerp(paint,sun,smoothstep(.49,.59,tone));
    half crest = smoothstep(.665,.81,tone);
    half3 ivory = lerp(_CreatureBone.rgb,_CreatureCrest.rgb,.22);
    paint = lerp(paint,ivory,crest*.86);
    paint = lerp(paint,_CreatureBone.rgb,enamel*.83);
    paint = lerp(_CreatureInk.rgb,paint,smoothstep(.048,.17,value));
    half eye = smoothstep(.38,.65,color.r-max(color.g,color.b))*smoothstep(.60,.85,color.r);
    half gold = smoothstep(.28,.5,color.g-color.b)*smoothstep(.76,.94,color.r);
    paint = FieldLight(paint,uv,1);
    paint = lerp(paint,_CreatureEye.rgb,saturate(eye*_CreatureMask.x+gold*_CreatureMask.y));
    return FieldOutput(paint);
}
#endif
