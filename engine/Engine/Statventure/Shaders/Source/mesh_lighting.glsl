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

// How much of the sun a point of a model that receives its own shadows sees (Docs/Renderer-3D.md, "Own shadows"; O2,
// step 6b): one sharp map from the sun's centre (its group's casters), the four texels about the point compared and
// blended bilinearly. The point is moved first as EEVEE moves it before its shadow lookup (eevee_shadow_tracing.bsl.hh,
// shadow_eval), so a shadow ends where Blender's does: out along the triangle's own normal (normal) by Blender's shadow
// texel radius at the point (ownShadowRadius: by its distance from the camera, or the view's in an orthographic one)
// times 1.16 sin θ + 0.195 (shadow_normal_offset) and sin θ − cos θ past 45° (shadow_pcf_offset's push, its filter
// radius 1), and toward the sun by the mean of that filter's cone, ⅔ min(tan θ, 1) radii; θ the angle between the
// normal and the sun. Where the map's texel is the coarser (a figure seen close), the radius is 0.6 of a texel: the
// least that keeps a flat surface from shadowing itself in the four texels about the point (it needs 0.48 at worst, at
// θ 45°, for a texel straight down its slope; a diagonal one past that weighs about a hundredth), and no more, so a
// thin lock still shadows the lock under it as Blender's finer map lets it (a texel and a quarter lost those shadows).
const float OWN_SHADOW_SIZE = 2048.0;
const float OWN_SHADOW_LEAST_RADIUS = 0.6;

float ownShadowTexel(ivec2 texel)
{
    texel = clamp(texel, ivec2(0), ivec2(OWN_SHADOW_SIZE - 1.0));
    return texelFetch(sampler2D(Textures[nonuniformEXT(pc.scene.ownShadowMap)], Samplers[SAMPLER_NEAREST_CLAMP]), texel, 0).r;
}

// The triangle's own normal (from the position's change across the pixel), on the side of the shading normal n.
vec3 faceNormal(vec3 n)
{
    vec3 g = cross(dFdx(vWorld), dFdy(vWorld));
    if (dot(g, g) == 0.0)
        return n;
    g = normalize(g);
    return dot(g, n) < 0.0 ? -g : g;
}

float ownOpen(vec3 point)
{
    vec4 light = pc.scene.ownLightViewProjection * vec4(point, 1.0);
    vec2 at = (light.xy * 0.5 + 0.5) * OWN_SHADOW_SIZE - 0.5;
    if (any(lessThan(at, vec2(-0.5))) || any(greaterThan(at, vec2(OWN_SHADOW_SIZE - 0.5))))
        return 1.0;
    ivec2 base = ivec2(floor(at));
    vec2 f = at - vec2(base);
    float bias = light.z + 1e-5;
    vec4 open = vec4(
        ownShadowTexel(base) > bias ? 0.0 : 1.0,
        ownShadowTexel(base + ivec2(1, 0)) > bias ? 0.0 : 1.0,
        ownShadowTexel(base + ivec2(0, 1)) > bias ? 0.0 : 1.0,
        ownShadowTexel(base + ivec2(1, 1)) > bias ? 0.0 : 1.0);
    return mix(mix(open.x, open.y, f.x), mix(open.z, open.w, f.x), f.y);
}

float ownVisibility(vec3 world, vec3 normal)
{
    vec3 l = pc.scene.sun.xyz;
    float cosTheta = abs(dot(normal, l));
    float sinTheta = sqrt(max(1.0 - cosTheta * cosTheta, 0.0));
    float distance = length((pc.scene.view * vec4(world, 1.0)).xyz);
    float radius = max(max(pc.scene.ownShadowRadius.x * distance, pc.scene.ownShadowRadius.y), OWN_SHADOW_LEAST_RADIUS * pc.scene.ownShadowTexel);
    float outward = (1.1618 * sinTheta + 0.195 + clamp(sinTheta - cosTheta, 0.0, 1.0)) * radius;
    float toward = 2.0 / 3.0 * min(sinTheta / max(cosTheta, 1e-6), 1.0) * radius;
    return ownOpen(world + normal * outward + l * toward);
}

// The light the hard highlight thresholds (Docs/Renderer-3D.md, "New-style models"; GM3-P15): what a white glossy surface
// of the draw's roughness reflects of the sun toward the viewer at a point of normal n, GGX's distribution (α the
// roughness squared, as Blender's) with the height-correlated Smith visibility, times N·L and the sun's irradiance (its
// strength, π · sun.w). The reference builds the same formula from shader nodes (render_scenes.py, shine_light), not
// from EEVEE's Glossy BSDF, whose light is the same lobe integrated over the sun's disc.
const float PI = 3.14159265358979;

float shineLight(vec3 n)
{
    vec3 l = pc.scene.sun.xyz;
    vec3 viewPosition = (pc.scene.view * vec4(vWorld, 1.0)).xyz;
    vec3 towardViewer = pc.scene.orthographic != 0u ? vec3(0.0, 0.0, 1.0) : -normalize(viewPosition);
    vec3 v = transpose(mat3(pc.scene.view)) * towardViewer;
    float nl = dot(n, l), nv = dot(n, v);
    if (nl <= 0.0 || nv <= 0.0)
        return 0.0;
    float a = pc.draw.shineRoughness * pc.draw.shineRoughness;
    float a2 = max(a * a, 1e-7);
    float nh = max(dot(n, normalize(l + v)), 0.0);
    float d = nh * nh * (a2 - 1.0) + 1.0;
    float distribution = a2 / (PI * d * d);
    float visibility = 0.5 / (nl * sqrt(nv * nv * (1.0 - a2) + a2) + nv * sqrt(nl * nl * (1.0 - a2) + a2));
    return PI * pc.scene.sun.w * distribution * visibility * nl;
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

// The tone from the band's lit share (Docs/Renderer-3D.md, "Cel shading"): the sun's shadow for scenery, a model's own
// shadows where it receives them ("Own shadows"), the hard highlight's share where lit (shine: the share of the pixel, or
// of the sample, past its threshold: "New-style models"; Blender's mask is the threshold's times the ramp's, which holds
// the shadows), then hatching where in shadow.
vec4 celShade(vec3 n, float lit, float shine, vec4 litTone, vec4 shadowTone)
{
    if (pc.draw.receivesShadows != 0u && pc.scene.shadowMap != ~0u && lit > 0.0)
        lit *= sunVisibility(vWorld, n);
    if ((pc.draw.flags & DRAW_OWN_SHADOWS) != 0u && pc.scene.ownShadowMap != ~0u)
    {
        // The triangle's normal here, where every invocation of the quad runs (its derivatives).
        vec3 face = faceNormal(n);
        if (lit > 0.0)
            lit *= ownVisibility(vWorld, face);
    }
    vec4 tone = mix(shadowTone, litTone, lit);
    if ((pc.draw.flags & DRAW_SHINE) != 0u)
        tone = mix(tone, vec4(pc.draw.shine.rgb, 1.0), shine * lit);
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
// light is past the edge (the draw's: its material's, or the view's) over how much it changes across the pixel (fwidth),
// as Blender's filtered samples smooth it; the highlight's share likewise past its threshold. litThroughout: the surface
// drawn is lit at every point (a triangle lit at its three corners, litThroughout), so the band's ramp, which reads a
// crossing into how fast the light changes across the pixel, has none to place there.
vec4 celTone(vec3 n, vec4 litTone, vec4 shadowTone, bool litThroughout)
{
    float diffuse = celLight(n);
    float width = fwidth(diffuse);
    float lit = width > 0.0 ? clamp((diffuse - pc.draw.band) / width + 0.5, 0.0, 1.0) : step(pc.draw.band, diffuse);
    if (litThroughout)
        lit = 1.0;
    float shine = 0.0;
    if ((pc.draw.flags & DRAW_SHINE) != 0u)
    {
        float glossy = shineLight(n);
        float spread = fwidth(glossy);
        shine = spread > 0.0 ? clamp((glossy - pc.draw.shineThreshold) / spread + 0.5, 0.0, 1.0) : step(pc.draw.shineThreshold, glossy);
    }
    return celShade(n, lit, shine, litTone, shadowTone);
}

// The cel tone at one sample (mesh_cel.frag, which runs at each sample; the user's Q90): lit or not, a hard step at
// the band edge where the sample lies, as each of Blender's samples is before its filter averages them; the resolve
// averages the pixel's four. litThroughout as above (a triangle lit at its three corners is lit at every sample). The
// highlight a hard step at its threshold likewise.
vec4 celToneAtSample(vec3 n, vec4 litTone, vec4 shadowTone, bool litThroughout)
{
    float lit = litThroughout ? 1.0 : step(pc.draw.band, celLight(n));
    float shine = (pc.draw.flags & DRAW_SHINE) != 0u ? step(pc.draw.shineThreshold, shineLight(n)) : 0.0;
    return celShade(n, lit, shine, litTone, shadowTone);
}
