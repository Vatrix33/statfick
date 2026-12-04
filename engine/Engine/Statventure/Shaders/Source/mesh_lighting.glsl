// The lighting of cel-shaded 3D surfaces (mesh_cel.frag, mesh_cel_pixel.frag, terrain.frag, water.frag): the sun's
// soft shadow, hatching and the cel tone. Needs vWorld (world position) and vLit (mesh.vert) declared by the includer.
// How much of the sun a point sees (Docs/Renderer-3D.md, "Shadows"): the mean, over 16 directions
// spread over the sun's disc, of whether the shadow map from that direction holds anything nearer
// the light, as Blender renders a sized sun by jittering its shadow over the disc. The maps share
// the centre's view sheared by distance, so a point's place in map i is its place in the centre's
// view moved by the direction's offset times its distance. Each lookup compares the four texels
// about the point and blends them bilinearly; the point is pushed out along its normal by a texel
// and a half so a surface doesn't shadow itself.
const int SHADOW_TILES = 4;
const float SHADOW_SIZE = 1024.0;

float shadowTexel(ivec2 texel, ivec2 origin)
{
    texel = clamp(texel, ivec2(0), ivec2(SHADOW_SIZE - 1.0));
    return texelFetch(sampler2D(Textures[nonuniformEXT(pc.scene.shadowMap)], Samplers[SAMPLER_NEAREST_CLAMP]), origin + texel, 0).r;
}

float sunVisibility(vec3 world, vec3 normal)
{
    vec4 light = pc.scene.lightViewProjection * vec4(world + normal * pc.scene.shadowTexel * 1.5, 1.0);
    vec2 uv = light.xy * 0.5 + 0.5;
    float depth = light.z;
    vec4 scale = pc.scene.shadowScale;
    float distance = pc.scene.shadowFar - depth / scale.z;
    float lit = 0.0;
    for (int i = 0; i < 16; i++)
    {
        float r = sqrt((float(i) + 0.5) / 16.0);
        float a = float(i) * 2.39996323;
        vec2 at = (uv + r * vec2(cos(a), sin(a)) * scale.w * distance * scale.xy) * SHADOW_SIZE - 0.5;
        if (any(lessThan(at, vec2(-0.5))) || any(greaterThan(at, vec2(SHADOW_SIZE - 0.5))))
        {
            lit += 1.0;
            continue;
        }
        ivec2 origin = ivec2(i % SHADOW_TILES, i / SHADOW_TILES) * int(SHADOW_SIZE);
        ivec2 base = ivec2(floor(at));
        vec2 f = at - vec2(base);
        float bias = depth + 1e-5;
        vec4 open = vec4(
            shadowTexel(base, origin) > bias ? 0.0 : 1.0,
            shadowTexel(base + ivec2(1, 0), origin) > bias ? 0.0 : 1.0,
            shadowTexel(base + ivec2(0, 1), origin) > bias ? 0.0 : 1.0,
            shadowTexel(base + ivec2(1, 1), origin) > bias ? 0.0 : 1.0);
        lit += mix(mix(open.x, open.y, f.x), mix(open.z, open.w, f.x), f.y);
    }
    return lit / 16.0;
}

// How much of this pixel the nearest hatch line covers: a band of the hatch width across the
// screen, its lines a spacing apart from the model's anchor, against the pixel's square (whose
// projection across the lines is a trapezoid: the exact box filter of a straight band). The pixel's
// square about its centre, also where the shader runs at each sample (mesh_cel.frag), whose FragCoord is
// the sample's: there each sample takes the pixel's share, so the resolve keeps it.
float squareShare(float x, float a, float b)
{
    // The part of a unit square, projected on a direction with |components| a ≥ b, lying below x (from its centre).
    float reach = 0.5 * (a + b), level = 0.5 * (a - b);
    float s = abs(x);
    float inner;
    if (s >= reach)
        inner = 0.5;
    else if (b < 1e-4 || s <= level)
        inner = s / a;
    else
        inner = level / a + (reach * (s - level) - 0.5 * (s * s - level * level)) / (a * b);
    return 0.5 + sign(x) * min(inner, 0.5);
}

float hatchLine()
{
    vec4 clip = pc.scene.viewProjection * vec4(pc.draw.anchor, 1.0);
    vec2 anchor = (clip.xy / clip.w * 0.5 + 0.5) * pc.scene.viewport;
    vec2 n = pc.scene.hatchNormal;
    float t = dot(floor(gl_FragCoord.xy) + 0.5 - anchor, n);
    float d = t - pc.scene.hatchSpacing * round(t / pc.scene.hatchSpacing);
    float a = max(abs(n.x), abs(n.y)), b = min(abs(n.x), abs(n.y));
    float w = 0.5 * pc.scene.hatchWidth;
    return squareShare(w - d, a, b) - squareShare(-w - d, a, b);
}

// Whether the band can't cross the triangle drawn (mesh_cel.frag, mesh_cel_pixel.frag, terrain.frag; Docs/Renderer-3D.md, "Cel shading, the
// band's ramp"): the normal anywhere on a triangle is its corners' normals mixed and normalized, so its light (N·L) is
// never below the least of its corners'; when every corner is past the band edge, so is every point, and every sample
// Blender takes on it is lit. Each corner says whether it is lit (mesh.vert's vLit, seen from in front and from behind),
// mixed by the normal's own weights: 1 over a triangle whose corners all are, under 1 elsewhere on any other but within
// a thousandth of the edge facing its unlit corner, where that corner weighs under a thousandth (and the light is the
// lit corners' within as much). The thousandth stands above what interpolating ones in single precision leaves.
bool litThroughout()
{
    return (gl_FrontFacing ? vLit.x : vLit.y) >= 0.999;
}

// The tone from the band's lit share (Docs/Renderer-3D.md, "Cel shading"): the sun's shadow for scenery, then
// hatching where in shadow.
vec4 celShade(vec3 n, float lit, vec4 litTone, vec4 shadowTone)
{
    if (pc.draw.receivesShadows != 0u && pc.scene.shadowMap != ~0u && lit > 0.0)
        lit *= sunVisibility(vWorld, n);
    vec4 tone = mix(shadowTone, litTone, lit);
    // Hatching where in shadow: Blender mixes each sample in shadow toward the ink on a line, so the
    // pixel takes the line's share times its shadow's (shaded at each sample, each takes the pixel's share
    // times its own shadow, and the resolve averages them).
    if (pc.draw.hatch != 0u && lit < 1.0)
        tone = mix(tone, vec4(pc.scene.ink.rgb, 1.0), pc.scene.hatchInk * hatchLine() * (1.0 - lit));
    return tone;
}

// The sun's light on a surface of normal n: the white Diffuse BSDF's, strength / π · N·L.
float celLight(vec3 n)
{
    return pc.scene.sun.w * max(dot(n, pc.scene.sun.xyz), 0.0);
}

// The cel tone of a surface shaded once per pixel (terrain.frag, water.frag, and mesh_cel_pixel.frag on a device
// without sample-rate shading; Docs/Renderer-3D.md, "Cel shading"): the band's lit share of the pixel is how far the
// light is past the edge over how much it changes across the pixel (fwidth), as Blender's filtered samples smooth it.
// litThroughout: the surface drawn is lit at every point (a triangle lit at its three corners, litThroughout), so the
// band's ramp, which reads a crossing into how fast the light changes across the pixel, has none to place there.
vec4 celTone(vec3 n, vec4 litTone, vec4 shadowTone, bool litThroughout)
{
    float diffuse = celLight(n);
    float width = fwidth(diffuse);
    float lit = width > 0.0 ? clamp((diffuse - pc.scene.band) / width + 0.5, 0.0, 1.0) : step(pc.scene.band, diffuse);
    if (litThroughout)
        lit = 1.0;
    return celShade(n, lit, litTone, shadowTone);
}

// The cel tone at one sample (mesh_cel.frag, which runs at each sample; the user's Q90): lit or not, a hard step at
// the band edge where the sample lies, as each of Blender's samples is before its filter averages them; the resolve
// averages the pixel's four. litThroughout as above (a triangle lit at its three corners is lit at every sample).
vec4 celToneAtSample(vec3 n, vec4 litTone, vec4 shadowTone, bool litThroughout)
{
    float lit = litThroughout ? 1.0 : step(pc.scene.band, celLight(n));
    return celShade(n, lit, litTone, shadowTone);
}
