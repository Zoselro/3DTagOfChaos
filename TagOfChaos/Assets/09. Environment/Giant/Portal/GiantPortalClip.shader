// §113 거대 괴물이 세운 마법진을 지나가는 동안: Standard와 같은 값(색·알베도·노멀·금속 맵)에 자르는 면 하나.
// _PortalPlane = (법선 xyz, w) — dot(세계 위치, 법선) + w < 0 인 픽셀(마법진 뒤)은 그리지 않는다. 그림자도 같이 잘린다(addshadow).
Shader "TagOfChaos/GiantPortalClip"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1
        _MetallicGlossMap ("Metallic", 2D) = "white" {}
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Glossiness ("Smoothness", Range(0, 1)) = 0.5
        _GlossMapScale ("Smoothness Scale", Range(0, 1)) = 1
        _PortalPlane ("Portal plane", Vector) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma multi_compile_local __ _NORMALMAP
        #pragma multi_compile_local __ _METALLICGLOSSMAP
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        fixed4 _Color;
        half _BumpScale, _Metallic, _Glossiness, _GlossMapScale;
        float4 _PortalPlane;
        struct Input { float2 uv_MainTex; float3 worldPos; };
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            clip(dot(IN.worldPos, _PortalPlane.xyz) + _PortalPlane.w);
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            #ifdef _NORMALMAP
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            #endif
            #ifdef _METALLICGLOSSMAP
            fixed4 m = tex2D(_MetallicGlossMap, IN.uv_MainTex);
            o.Metallic = m.r;
            o.Smoothness = m.a * _GlossMapScale;
            #else
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            #endif
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
