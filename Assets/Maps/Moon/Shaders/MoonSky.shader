Shader "Moon/Sky"
{
    Properties
    {
        _SunDir ("Sun direction", Vector) = (-0.72, 0.5, 0.32, 0)
        _PlanetDir ("Gas giant direction", Vector) = (0.36, 0.5, 0.78, 0)
        _RingAxis ("Ring axis", Vector) = (0, 1, 0, 0)
        _PlanetRadius ("Gas giant angular radius (unit distance)", Range(0.05, 0.5)) = 0.22
        _SunColor ("Sun", Color) = (1, 0.96, 0.9, 1)
        _SunSize ("Sun size", Range(0.0002, 0.01)) = 0.0012
        _StarBrightness ("Star brightness", Range(0, 3)) = 1.3
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _SunDir, _PlanetDir, _RingAxis;
            float _PlanetRadius, _SunSize, _StarBrightness;
            fixed4 _SunColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float h31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float h11(float x)
            {
                return frac(sin(x * 127.1) * 43758.5453);
            }

            float vnoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = h31(i);
                float n100 = h31(i + float3(1, 0, 0));
                float n010 = h31(i + float3(0, 1, 0));
                float n110 = h31(i + float3(1, 1, 0));
                float n001 = h31(i + float3(0, 0, 1));
                float n101 = h31(i + float3(1, 0, 1));
                float n011 = h31(i + float3(0, 1, 1));
                float n111 = h31(i + float3(1, 1, 1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            float fbm(float3 p)
            {
                float a = 0.5, s = 0;
                for (int k = 0; k < 4; k++)
                {
                    s += a * vnoise(p);
                    p = p * 2.03 + 11.7;
                    a *= 0.5;
                }
                return s;
            }

            float3 StarLayer(float3 d, float scale, float density, float size, float gain)
            {
                float3 p = d * scale;
                float3 cell = floor(p);
                float exists = h31(cell + 3.7);
                if (exists < density)
                    return 0;
                float3 centre = cell + 0.5 + (float3(h31(cell + 1.7), h31(cell + 5.3), h31(cell + 9.1)) - 0.5) * 0.5;
                float dist = length(p - centre);
                float mag = h31(cell + 13.9);
                float r = size * (0.6 + 0.8 * mag);
                float s = smoothstep(r, r * 0.15, dist);
                float temp = h31(cell + 21.3);
                float3 tint = lerp(float3(1.0, 0.78, 0.6), float3(0.72, 0.86, 1.0), temp);
                float twinkle = 0.55 + 0.45 * mag;
                return tint * s * twinkle * gain;
            }

            float3 PlanetColor(float3 n, float3 axis, float3 sunDir, float3 viewDir)
            {
                float lat = dot(n, axis);
                float3 q = n * 3.0;
                float warp = fbm(q * float3(1.0, 6.0, 1.0) + 4.0) * 0.8;
                float bands = sin(lat * 15.0 + warp * 5.0) * 0.5 + 0.5;
                float fine = sin(lat * 41.0 + warp * 9.0) * 0.5 + 0.5;
                float3 cream = float3(0.93, 0.82, 0.6);
                float3 orange = float3(0.82, 0.5, 0.24);
                float3 rust = float3(0.5, 0.26, 0.16);
                float3 col = lerp(rust, orange, smoothstep(0.1, 0.7, bands));
                col = lerp(col, cream, smoothstep(0.55, 0.95, fine * 0.6 + bands * 0.5));
                float storm = fbm(n * 5.0 + float3(3.0, 1.0, 7.0));
                col = lerp(col, col * float3(0.75, 0.62, 0.55), smoothstep(0.6, 0.85, storm) * 0.7);
                float pole = smoothstep(0.7, 1.0, abs(lat));
                col = lerp(col, float3(0.42, 0.3, 0.26), pole * 0.6);

                float l = dot(n, sunDir);
                float diff = smoothstep(-0.1, 0.55, l);
                float rim = pow(1.0 - saturate(dot(n, -viewDir)), 2.6);
                float3 atmosphere = float3(1.0, 0.82, 0.55) * rim * (0.12 + 0.9 * diff);
                float3 lit = col * (0.012 + diff * 1.15);
                float3 glint = float3(0.9, 0.55, 0.3) * rim * 0.05;
                return lit + atmosphere * 0.65 + glint;
            }

            float4 RingSample(float3 q, float3 c, float R, float3 sunDir)
            {
                float3 rel = q - c;
                float r = length(rel) / R;
                float inner = 1.35, outer = 2.3;
                if (r < inner || r > outer)
                    return 0;
                float u = (r - inner) / (outer - inner);
                float band = 0.5 + 0.5 * sin(r * 55.0 + sin(r * 17.0) * 2.0);
                float fine = h11(floor(r * 260.0));
                float dens = lerp(0.35, 1.0, band) * lerp(0.55, 1.0, fine);
                float gap1 = smoothstep(0.0, 0.015, abs(u - 0.5) - 0.045);
                float gap2 = smoothstep(0.0, 0.01, abs(u - 0.78) - 0.018);
                dens *= gap1 * gap2;
                dens *= smoothstep(0.0, 0.04, u) * smoothstep(1.0, 0.94, u);

                float3 so = rel;
                float b2 = dot(so, sunDir);
                float c2 = dot(so, so) - R * R;
                float disc2 = b2 * b2 - c2;
                float shadow = 1.0;
                if (b2 < 0 && disc2 > 0)
                    shadow = lerp(1.0, 0.04, smoothstep(0.0, 0.08, disc2 / (R * R)));

                float3 ringTint = lerp(float3(0.78, 0.62, 0.42), float3(0.95, 0.86, 0.68), band);
                float3 col = ringTint * (0.07 + 1.0 * shadow);
                return float4(col, dens * 0.82);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sunDir = normalize(_SunDir.xyz);
                float3 c = normalize(_PlanetDir.xyz);
                float3 axis = normalize(_RingAxis.xyz);
                float R = _PlanetRadius;
                float horizon = smoothstep(-0.06, 0.02, d.y);

                float3 col = float3(0.004, 0.005, 0.009);

                float3 stars = StarLayer(d, 70.0, 0.9, 0.3, 1.4)
                             + StarLayer(d, 130.0, 0.9, 0.26, 1.0)
                             + StarLayer(d, 230.0, 0.92, 0.25, 0.7);
                float3 mwN = normalize(float3(0.35, 0.78, -0.52));
                float mw = exp(-pow(dot(d, mwN) / 0.16, 2.0));
                float cloud = fbm(d * 7.0 + 2.0);
                float3 mwCol = lerp(float3(0.035, 0.04, 0.06), float3(0.1, 0.095, 0.11), cloud) * mw * (0.4 + 1.2 * cloud);
                float3 mwStars = StarLayer(d, 180.0, 0.78, 0.25, 0.8) * mw;
                col += (stars * _StarBrightness + mwStars * _StarBrightness) * (1.0 - 0.6 * saturate(mw)) + mwCol;

                float s = dot(d, sunDir);
                float disc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.5, s);
                col += _SunColor.rgb * (disc * 6.0 + pow(saturate(s), 220.0) * 0.5 + pow(saturate(s), 30.0) * 0.04);

                float b = dot(d, c);
                float theta = acos(clamp(b, -1.0, 1.0));
                float ang = asin(clamp(R, 0.0, 0.99));
                float pix = fwidth(theta) * 1.4 + 1e-5;
                float cover = saturate((ang - theta) / pix) * step(0.0, b);
                float disc3 = max(b * b - 1.0 + R * R, 0.0);
                float tPlanet = b - sqrt(disc3);
                float3 hit = d * tPlanet;
                float3 n = normalize(hit - c);

                float denom = dot(d, axis);
                float tRing = abs(denom) > 1e-4 ? dot(c, axis) / denom : -1.0;
                float4 ring = 0;
                if (tRing > 0.0)
                    ring = RingSample(d * tRing, c, R, sunDir);

                float3 planet = PlanetColor(n, axis, sunDir, d);
                float planetAlpha = cover;
                float ringInFront = (tRing > 0.0 && tRing < tPlanet) ? 1.0 : 0.0;
                float ringBehind = (tRing > tPlanet) ? 1.0 : 0.0;

                float ringAlpha = ring.a * (ringInFront + ringBehind * (1.0 - planetAlpha));
                col = lerp(col, planet, planetAlpha);
                col = lerp(col, ring.rgb, ringAlpha);
                col *= horizon;
                col = col / (1.0 + col * 0.15);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
