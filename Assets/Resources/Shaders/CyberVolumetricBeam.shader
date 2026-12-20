Shader "CyberKnight/VolumetricBeam"
{
    Properties
    {
        _Color ("Beam Color", Color) = (0.20, 0.85, 1.0, 0.12)
        _EdgeFade ("Edge Softness", Range(0.5, 4.0)) = 1.85
        _TopFade ("Top Fade", Range(0.01, 0.5)) = 0.18
        _BottomFade ("Bottom Fade", Range(0.01, 0.8)) = 0.48
        _HideCaps ("Hide Cylinder Caps", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Lighting Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 worldViewDir : TEXCOORD2;
            };

            fixed4 _Color;
            half _EdgeFade;
            half _TopFade;
            half _BottomFade;
            half _HideCaps;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldViewDir = normalize(_WorldSpaceCameraPos.xyz - worldPos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 顶部柔和淡入 + 底部自然消散 + 侧面视角羽化，零纸片硬边！
                half vFadeBottom = smoothstep(0.0, _BottomFade, i.uv.y);
                half vFadeTop = smoothstep(1.0, 1.0 - _TopFade, i.uv.y);
                half3 wn = normalize(i.worldNormal);
                half fresnel = pow(abs(dot(wn, normalize(i.worldViewDir))), _EdgeFade);
                half capMask = lerp(1.0, saturate(1.0 - abs(wn.y) * 2.5), _HideCaps);
                half alpha = _Color.a * vFadeBottom * vFadeTop * fresnel * capMask;
                return fixed4(_Color.rgb, alpha);
            }
            ENDCG
        }
    }
}
