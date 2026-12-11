// 맵 하늘(Request1202Plan.md 11장 "하늘"): 텍스처 없이 수식으로 그리는 Built-in Skybox.
// 위·지평선·아래 3색 그러데이션 + 천천히 흐르는 구름(값 노이즈 fbm 4겹) + 해·달 원판 + 빛 번짐 + 햇빛 줄기 + 지옥 소용돌이.
// _Hell(0~1)이 커질수록 하늘 꼭대기에서 빨간 소용돌이가 퍼져 하늘 전체를 덮는다(HOB 지옥 — SkyMoodLayer가 움직인다).
// _Brightness는 게임 밝기 설정 배율(SceneBrightness), _Exposure는 맵별 노출. 두 값을 최종 색에 곱한다.
// 맵별 값은 SkyProfiles.asset(SkyProfile)에 있고 SkyProfileApplier가 머티리얼에 써 넣는다 — 머티리얼을 손으로 고치지 않는다.
Shader "TagOfChaos/Sky"
{
    Properties
    {
        [Header(Gradient)]
        _TopColor ("Top", Color) = (0.10, 0.08, 0.20, 1)
        _HorizonColor ("Horizon", Color) = (0.30, 0.22, 0.38, 1)
        _BottomColor ("Bottom", Color) = (0.06, 0.05, 0.09, 1)
        _TopPower ("Top falloff", Range(0.2, 4)) = 0.8
        _BottomPower ("Bottom falloff", Range(0.2, 4)) = 0.6

        [Header(Clouds)]
        _CloudColorA ("Cloud lit", Color) = (0.42, 0.36, 0.52, 1)
        _CloudColorB ("Cloud shade", Color) = (0.14, 0.11, 0.20, 1)
        _CloudCover ("Cloud cover", Range(0, 1)) = 0.55
        _CloudScale ("Cloud scale (bigger = smaller clumps)", Float) = 1.5
        _CloudSoftness ("Cloud edge softness", Range(0.01, 0.4)) = 0.08
        _CloudAlpha ("Cloud opacity", Range(0, 1)) = 0.9
        _CloudSpeed ("Cloud speed", Float) = 0.004
        _CloudDir ("Cloud direction (xz)", Vector) = (1, 0, 0.3, 0)

        [Header(Sun or Moon)]
        _SunOn ("Disc on", Range(0, 1)) = 0
        _SunDir ("Disc direction", Vector) = (0.4, 0.35, 0.8, 0)
        _SunColor ("Disc color", Color) = (1, 0.97, 0.88, 1)
        _SunSize ("Disc size (rad)", Range(0.005, 0.2)) = 0.04
        _SunHalo ("Disc halo", Range(0, 2)) = 0.4
        _SunDetail ("Disc surface detail", Range(0, 1)) = 0

        [Header(Glow)]
        _GlowDir ("Glow direction", Vector) = (0, 0.1, 1, 0)
        _GlowColor ("Glow color", Color) = (0.6, 0.3, 0.9, 1)
        _GlowStrength ("Glow strength", Range(0, 3)) = 0
        _GlowPower ("Glow tightness", Range(1, 64)) = 6

        [Header(Sun rays)]
        _RayStrength ("Ray strength", Range(0, 2)) = 0

        [Header(Hell)]
        _Hell ("Hell", Range(0, 1)) = 0
        _HellColorA ("Hell bright", Color) = (1, 0.25, 0.12, 1)
        _HellColorB ("Hell dark", Color) = (0.35, 0.02, 0.04, 1)
        _HellSpin ("Hell spin (rad/s)", Float) = 0.0524
        _HellTwist ("Hell twist", Float) = 4

        [Header(Output)]
        _Exposure ("Exposure", Float) = 1
        _Brightness ("Brightness", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _TopColor, _HorizonColor, _BottomColor;
            half _TopPower, _BottomPower;
            half4 _CloudColorA, _CloudColorB;
            half _CloudCover, _CloudSoftness, _CloudAlpha;
            float _CloudScale, _CloudSpeed;
            float4 _CloudDir;
            half _SunOn, _SunSize, _SunHalo, _SunDetail;
            float4 _SunDir;
            half4 _SunColor;
            float4 _GlowDir;
            half4 _GlowColor;
            half _GlowStrength, _GlowPower;
            half _RayStrength;
            half _Hell;
            half4 _HellColorA, _HellColorB;
            float _HellSpin, _HellTwist;
            half _Exposure, _Brightness;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // 4 octaves, rotated each step to hide the grid
            float fbm(float2 p)
            {
                const float2x2 m = float2x2(1.6, 1.2, -1.2, 1.6);
                float s = 0.0;
                float a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    s += a * vnoise(p);
                    p = mul(m, p);
                    a *= 0.5;
                }
                return s;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float y = dir.y;
                float t = _Time.y;

                // gradient
                half up = pow(saturate(y), _TopPower);
                half down = pow(saturate(-y), _BottomPower);
                half3 col = y >= 0 ? lerp(_HorizonColor.rgb, _TopColor.rgb, up) : lerp(_HorizonColor.rgb, _BottomColor.rgb, down);

                // glow (wide bloom of light toward one direction)
                float3 glowDir = normalize(_GlowDir.xyz + float3(0, 1e-4, 0));
                col += _GlowColor.rgb * _GlowStrength * pow(saturate(dot(dir, glowDir)), _GlowPower);

                // sun or moon
                float3 sunDir = normalize(_SunDir.xyz + float3(0, 1e-4, 0));
                float sd = dot(dir, sunDir);
                float edge = cos(_SunSize);
                half disc = smoothstep(edge, edge + (1.0 - edge) * 0.25, sd);
                float2 discUv = (dir - sunDir * sd).xz / max(_SunSize, 1e-3);
                disc *= 1.0 - _SunDetail * 0.35 * smoothstep(0.45, 0.75, vnoise(discUv * 3.0 + 7.1));
                // halo falls to 1/e about 3 disc radii from the centre (was ~10 radii and washed half the sky)
                half halo = pow(saturate(sd), 0.25 / max(_SunSize * _SunSize, 1e-5)) * _SunHalo;
                half sunMask = _SunOn * saturate(y * 8.0 + 0.5);

                // sun rays: angular streaks around the sun, no seam (integer harmonics)
                half rays = 0;
                if (_RayStrength > 0.001)
                {
                    float3 ax = normalize(cross(sunDir, abs(sunDir.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    float3 ay = cross(sunDir, ax);
                    float3 pr = dir - sunDir * sd;
                    float ang = atan2(dot(pr, ay), dot(pr, ax));
                    float streak = sin(ang * 7.0 + t * 0.03) * 0.5 + sin(ang * 13.0 - t * 0.02 + 1.7) * 0.3 + sin(ang * 23.0 + 0.6) * 0.2;
                    rays = saturate(streak * 1.4 + 0.2) * smoothstep(0.35, 0.98, sd) * _RayStrength;
                }

                // clouds: plane projection (clumps visible from ~10 degrees up), slow drift, faded at the horizon.
                // fbm of value noise has a narrow spread (about 0.5 +- 0.11), so cover maps to a threshold near 0.5
                // and the edge width is small; a second sample shifted toward the light shades the clumps.
                float2 cuv = dir.xz / (max(y, 0.0) + 0.2) * _CloudScale;
                float2 drift = normalize(_CloudDir.xz + float2(1e-4, 0)) * (t * _CloudSpeed);
                float n = fbm(cuv + drift) * (1.0 / 0.9375);
                float2 lightXZ = sunDir.xz * _SunOn + glowDir.xz * saturate(_GlowStrength);
                float2 toLight = normalize(lightXZ + float2(1e-4, 1e-4)) * 0.12;
                float nl = fbm(cuv + drift + toLight) * (1.0 / 0.9375);
                float thr = 0.5 + (0.5 - _CloudCover) * 0.6;
                float density = smoothstep(thr, thr + _CloudSoftness, n);
                half horizonFade = smoothstep(0.0, 0.12, y);
                half cloud = density * _CloudAlpha * horizonFade;
                half thick = smoothstep(thr, thr + 0.25, n);                      // 0 at the rim, 1 deep inside
                half lit = saturate((n - nl) * 5.0 + 0.5);                        // facing the light
                half3 cloudCol = lerp(_CloudColorB.rgb, _CloudColorA.rgb, saturate(lit * 0.65 + (1.0 - thick) * 0.55));
                cloudCol += _GlowColor.rgb * _GlowStrength * 0.35 * pow(saturate(dot(dir, glowDir)), _GlowPower * 0.5);
                cloudCol += _SunColor.rgb * halo * sunMask * 0.5;

                col += _SunColor.rgb * (halo + rays) * sunMask * (1.0 - cloud * 0.7);
                col = lerp(col, _SunColor.rgb * 1.2, disc * sunMask * (1.0 - cloud * 0.85));
                col = lerp(col, cloudCol, cloud);

                // hell: red swirl grows from the zenith and covers the sky
                if (_Hell > 0.001)
                {
                    float r = acos(clamp(y, -1.0, 1.0)) * (2.0 / UNITY_PI);   // 0 zenith, 1 horizon, 2 nadir
                    float spin = _HellTwist * (1.0 - saturate(r)) - t * _HellSpin;
                    float s, c;
                    sincos(spin, s, c);
                    float2 p = mul(float2x2(c, -s, s, c), dir.xz / max(length(dir.xz), 1e-4)) * r * 3.0;
                    float swirl = fbm(p + 11.3);
                    float arms = sin(atan2(p.y, p.x) * 3.0 + log(r + 0.05) * 5.0) * 0.5 + 0.5;
                    half3 hellCol = lerp(_HellColorB.rgb, _HellColorA.rgb, saturate(swirl * 0.9 + arms * 0.5 - 0.25));
                    hellCol += _HellColorA.rgb * 0.8 * saturate(1.0 - r * 3.0);   // bright eye
                    float reach = _Hell * 2.4;                                   // r 0..2.4 covers the whole sphere
                    half mask = (1.0 - smoothstep(reach - 0.3, reach + 0.05, r + (swirl - 0.5) * 0.25)) * saturate(_Hell * 12.0);
                    col = lerp(col, hellCol, mask);
                }

                col *= _Exposure * _Brightness;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
