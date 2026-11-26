// §113 세운 "혼합된 괴물 마법진". _MainTex RGB = 그림(검은 배경 = 0, 미리 곱한 색), A = 어두운 구체가 뒤를 가리는 정도.
// _OrderTex = 그려지는 순서(0 눈 → 0.15 가시 → 0.4 금 → 0.65 구체 → 0.85). _Draw가 순서를 넘은 곳만 보이고, 막 그려지는 끝은 더 밝다.
Shader "TagOfChaos/MixedPortal"
{
    Properties
    {
        _MainTex ("Color (A = orb)", 2D) = "black" {}
        _OrderTex ("Draw order", 2D) = "white" {}
        _Draw ("Draw", Range(0, 1)) = 1
        _Alpha ("Alpha", Range(0, 1)) = 1
        _Glow ("Glow", Float) = 1.25
        _EdgeBoost ("Edge boost", Float) = 1.6
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _OrderTex;
            float _Draw, _Alpha, _Glow, _EdgeBoost;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float ord = tex2D(_OrderTex, i.uv).r;
                float vis = saturate((_Draw - ord) / 0.02);
                float edge = saturate(1 - abs(_Draw - ord) / 0.03) * step(_Draw, 0.999);
                float3 rgb = c.rgb * _Glow * (1 + _EdgeBoost * edge) * vis * _Alpha;
                return float4(rgb, c.a * vis * _Alpha);
            }
            ENDCG
        }
    }
}
