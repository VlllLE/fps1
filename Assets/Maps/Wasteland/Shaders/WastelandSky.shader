Shader "Wasteland/Sky"
{
    Properties
    {
        _Top ("Zenith", Color) = (0.42, 0.24, 0.14, 1)
        _Mid ("Upper haze", Color) = (0.7, 0.42, 0.22, 1)
        _Horizon ("Horizon", Color) = (0.82, 0.55, 0.32, 1)
        _Bottom ("Below horizon", Color) = (0.55, 0.36, 0.2, 1)
        _SunColor ("Sun", Color) = (1, 0.75, 0.45, 1)
        _SunSize ("Sun size", Range(0.0005, 0.02)) = 0.004
        _Bands ("Dust bands", Range(0, 1)) = 0.35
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
            #include "UnityCG.cginc"

            fixed4 _Top, _Mid, _Horizon, _Bottom, _SunColor;
            half _SunSize, _Bands;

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

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;

                float3 col;
                if (h >= 0)
                {
                    float up = saturate(h);
                    float low = pow(up, 0.45);
                    float high = pow(up, 0.9);
                    col = lerp(_Horizon.rgb, _Mid.rgb, low);
                    col = lerp(col, _Top.rgb, high);
                    float band = sin(h * 38.0 + d.x * 3.0) * sin(h * 13.0 - d.z * 2.0);
                    col *= 1.0 + band * _Bands * 0.18 * saturate(1.0 - h * 1.6);
                }
                else
                {
                    col = lerp(_Horizon.rgb, _Bottom.rgb, saturate(pow(-h, 0.5) * 2.0));
                }

                float3 sunDir = normalize(_WorldSpaceLightPos0.xyz);
                float s = saturate(dot(d, sunDir));
                float disc = smoothstep(1.0 - _SunSize, 1.0 - _SunSize * 0.55, s);
                float glow = pow(s, 14.0) * 0.45 + pow(s, 90.0) * 0.5;
                col += _SunColor.rgb * (disc * 1.6 + glow) * step(-0.05, h);

                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
