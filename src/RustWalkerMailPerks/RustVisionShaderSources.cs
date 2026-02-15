// SPDX-License-Identifier: GPL-3.0-only
namespace RustWalkerMailPerks
{


    internal static class RustVisionShaderSources
    {
        public const string Vertex = @"#version 330 core
in vec3 vertexPosition;
in vec2 vertexUv;

out vec2 texCoord;

void main()
{
    texCoord = vertexUv;
    gl_Position = vec4(vertexPosition, 1.0);
}";



        public const string Fragment = @"#version 330 core

uniform sampler2D primaryScene;
uniform float uIntensity;
uniform float uTime;

uniform sampler2D depthTex;
uniform int uHasDepth;

uniform sampler2D transparentTex;
uniform int uHasTransparent;

in vec2 texCoord;
out vec4 fragColor;

float hash12(vec2 p)
{
    vec3 p3  = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float luminance(vec3 c)
{
    return dot(c, vec3(0.299, 0.587, 0.114));
}

vec3 rustPalette(float l)
{
    vec3 dark = vec3(0.05, 0.012, 0.008);
    vec3 mid  = vec3(0.68, 0.14, 0.05);
    vec3 high = vec3(1.18, 0.56, 0.20);

    vec3 c = mix(dark, mid, smoothstep(0.00, 0.65, l));
    c = mix(c, high, smoothstep(0.65, 1.00, l));
    return c;
}

void main()
{
    vec3 src = texture(primaryScene, texCoord).rgb;

    float t = clamp(uIntensity, 0.0, 1.0);
    if (t <= 0.0001)
    {
        fragColor = vec4(src, 1.0);
        return;
    }

    float lum = luminance(src);

    float floorLum = mix(0.0, 0.09, t);
    lum = max(lum, floorLum);

    float gain = mix(1.0, 6.0, t);
    float vis = 1.0 - exp(-lum * gain);
    vis = clamp(vis, 0.0, 1.0);

    vec3 graded = rustPalette(vis);

    float y01 = smoothstep(0.35, 1.00, texCoord.y);
    float sky = y01;
    if (uHasDepth != 0)
    {
        float d = texture(depthTex, texCoord).r;
        sky = smoothstep(0.995, 1.0, d);

        if (uHasTransparent != 0)
        {
            vec3 tcol = texture(transparentTex, texCoord).rgb;
            float hasTrans = step(0.001, dot(tcol, vec3(0.333)));
            sky *= (1.0 - hasTrans);
        }
    }

    vec3 skyHorizon = vec3(1.25, 0.42, 0.12);
    vec3 skyTop     = vec3(0.18, 0.03, 0.02);
    vec3 skyCol     = mix(skyHorizon, skyTop, y01);

    float darkMask = 1.0 - smoothstep(0.12, 0.38, vis);
    graded = mix(graded, skyCol, 0.55 * sky * darkMask);

    float g = hash12(gl_FragCoord.xy + uTime * 13.1) - 0.5;
    graded += g * (0.02 * t);

    vec2 p = texCoord * 2.0 - 1.0;
    float r2 = dot(p, p);
    float vig = smoothstep(1.25, 0.30, r2);
    graded *= mix(1.0, vig, 0.25);

    vec3 outRgb = mix(src, graded, t);

    fragColor = vec4(clamp(outRgb, 0.0, 1.0), 1.0);
}";
    }
}
