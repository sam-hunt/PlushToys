// Line weight for a plush toy's borrowed animal art, shared by the PLT_Toy* shaders.
//
// Every toy is drawn at about the same size, so art authored for a large animal is shrunk
// far more than art authored for a small one, and its outline and interior lines shrink with
// it until the texture filtering averages them into the fill. This puts the lost weight back:
// a dark rim around the silhouette, and interior dark lines spread a little.
//
// The amount comes per material in _PLT_Ink (ToyGraphics.cs works it out from the art's own
// outline, measured, and how large the toy draws it):
//   xy  the line width to add, in UV units along u and v (the quad is not always square)
//   z   strength, 0 = leave the art alone, 1 = full
//   w   unused
//
// _PLT_Centre.xy is the point of the texture that is drawn at the middle of the quad: the
// middle of the animal's body, which is not always the middle of its texture (ToyFit.cs).
// It is in the UV a fragment gets, whose v runs down the art from its top row
// (ToyGraphics.ShaderCentre turns the measured point over). The art moves inside the quad,
// and what moves past the quad's edge is the texture's empty margin. The default is the
// texture's own middle.
//
// _PLT_Turn levels art that is drawn leaning (a fish's picture, ToyGraphics.FishLean): the
// art is turned about that same point, inside the quad, so every draw of the material
// follows and a mirrored mesh mirrors the turn with the art.
//   xy  the cosine and sine of the lean, the sine as a fragment's v-down UV takes it
//   z   room: the quad is this many times the art's own size, so that no corner of the
//       turned art leaves it (ToyFit.Room)
//   w   the quad's width over its height, since the turn is a turn on the quad and not in
//       UV, which an oblong quad stretches
// The default is no turn on a quad of the art's own size.
//
// The edge. Cutout and its kin cut their art out at half opacity, a hard edge. That shows as
// stair-steps on a toy, whose outline is thin and drawn small, so the toy shaders leave the
// edge for the pipeline to blend, in the world and in the GUI alike, and cut only where it
// has all but faded out (PLT_ToyCut).
//
// Textures are sampled as stored (no sRGB decoding), and the engine bleeds colour into fully
// transparent texels, so a transparent texel's rgb is fill colour, never line art.

const vec3 PLT_INK_COLOR = vec3(0.0, 0.0, 0.0);

// Where the added width goes. Most of the rim sits outside the silhouette, so thin parts of
// the art (horns, tusks, legs) are not swallowed by it; the rest goes inward, over the art's
// own faded outline. ToyOutline.RimOut in the C# mirrors the outward share. Interior lines
// spread by the inward share on each side and at half strength: at full strength shading
// turns to mud on art shrunk the most.
const float PLT_RIM_OUT = 0.7;
const float PLT_RIM_IN = 0.3;
const float PLT_LINE_MIX = 0.5;

float PLT_Luma(vec3 rgb)
{
    return dot(rgb, vec3(0.2126, 0.7152, 0.0722));
}

// The quad's UV as the art's: turned about the middle and spread by the room, pulled in so
// the outer rim has room inside the quad, with the body's centre at the middle.
vec2 PLT_ToyUv(vec2 uv, vec4 ink, vec4 centre, vec4 turn)
{
    vec2 p = (uv - 0.5) * vec2(turn.w, 1.0);
    p = vec2(p.x * turn.x + p.y * turn.y, p.y * turn.x - p.x * turn.y) * turn.z;
    return p * vec2(1.0 / turn.w, 1.0) * (1.0 + 2.0 * PLT_RIM_OUT * ink.xy) + centre.xy;
}

// A texel, transparent outside the texture.
vec4 PLT_ToyTap(sampler2D tex, vec2 uv)
{
    vec4 t = texture(tex, clamp(uv, 0.0, 1.0));
    vec2 inside = step(vec2(0.0), uv) * step(uv, vec2(1.0));
    t.a *= inside.x * inside.y;
    return t;
}

// Reads three rings of eight texels around uv and returns
//   x  how much of the ink colour this fragment takes: 1 across the rim, 0 inside the body
//   y  what to multiply the body colour by, so that a dark line nearby spreads onto it
//   z  coverage: the centre's alpha, or a neighbour's where the rim reaches past the art
// Two rings reach outward (at the outer share and half of it, so a thin part between the
// outer taps is still found) and one inward, which also looks for darker art.
// centre is PLT_ToyTap at uv, untinted.
vec3 PLT_ToyInk(sampler2D tex, vec2 uv, vec4 centre, vec4 ink)
{
    float lumaCentre = PLT_Luma(centre.rgb);
    float minAlpha = centre.a;
    float maxAlpha = centre.a;
    float minLuma = lumaCentre;

    for (int i = 0; i < 8; ++i)
    {
        float angle = 0.7854 * float(i);
        vec2 outward = vec2(cos(angle), sin(angle)) * ink.xy * PLT_RIM_OUT;
        maxAlpha = max(maxAlpha, PLT_ToyTap(tex, uv + outward).a);

        angle += 0.3927;
        vec2 turned = vec2(cos(angle), sin(angle)) * ink.xy;
        maxAlpha = max(maxAlpha, PLT_ToyTap(tex, uv + turned * PLT_RIM_OUT * 0.5).a);

        vec4 t = PLT_ToyTap(tex, uv + turned * PLT_RIM_IN);
        minAlpha = min(minAlpha, t.a);
        minLuma = min(minLuma, mix(lumaCentre, PLT_Luma(t.rgb), step(0.5, t.a)));
    }

    float rim = (1.0 - smoothstep(0.25, 0.75, minAlpha)) * ink.z;
    float darken = clamp(minLuma / max(lumaCentre, 0.001), 0.0, 1.0);
    return vec3(rim, mix(1.0, darken, ink.z * PLT_LINE_MIX), mix(centre.a, maxAlpha, ink.z));
}

// The opacity under which a fragment is dropped. The toy shaders write depth, so a fragment
// left in at no opacity would still hide whatever draws after it and beneath it (a pawn's
// shadow) across the whole quad. Low enough that the edge still fades out, and near the share
// of light a shadow takes away, so the faint fringe left above the cut does not show lighter
// than the shadow round it. CutoutSkin's own cut is as low.
const float PLT_EDGE_CUT = 0.1;

// True where a fragment is to be discarded.
bool PLT_ToyCut(float alpha)
{
    return alpha < PLT_EDGE_CUT;
}
