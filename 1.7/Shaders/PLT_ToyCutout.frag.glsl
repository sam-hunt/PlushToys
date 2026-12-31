#version 450

#include "PLT_ToyInk.glsl"

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec2 vUv;

layout(location = 0) out vec4 outColor;

layout(set = 2, binding = 0) uniform MaterialUniforms
{
    vec4 _Color;      // @color @default = vec4(1.0, 1.0, 1.0, 1.0)
    vec4 _MainTex_ST; // @default = vec4(0.0, 0.0, 1.0, 1.0)
    vec4 _PLT_Ink;    // @default = vec4(0.0, 0.0, 0.0, 0.0)
    vec4 _PLT_Centre; // @default = vec4(0.5, 0.5, 0.0, 0.0)
    vec4 _PLT_Turn;   // @default = vec4(1.0, 0.0, 1.0, 1.0)
} uMaterial;

layout(set = 2, binding = 1) uniform sampler2D _MainTex;

// Cutout for a plush toy: the animal's art tinted whole by the colour, with the line weight
// of PLT_ToyInk.glsl. The added rim takes the tint too, as the art's own outline does. With
// _PLT_Ink at its default the result is Cutout's but for the edge, which is blended
// (PLT_ToyCut).
void main()
{
    vec2 uv = PLT_ToyUv(vUv * uMaterial._MainTex_ST.zw + uMaterial._MainTex_ST.xy, uMaterial._PLT_Ink, uMaterial._PLT_Centre, uMaterial._PLT_Turn);
    vec4 f = PLT_ToyTap(_MainTex, uv);
    vec3 ink = PLT_ToyInk(_MainTex, uv, f, uMaterial._PLT_Ink);

    vec4 tint = uMaterial._Color * vColor;
    vec3 rgb = mix(f.rgb * ink.y, PLT_INK_COLOR, ink.x) * tint.rgb;
    float alpha = ink.z * tint.a;
    if (PLT_ToyCut(alpha))
        discard;
    outColor = vec4(rgb, alpha);
}
