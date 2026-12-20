Shader "CyberKnight/EnemyArmor"
{
    Properties
    {
        _Color ("Base Tint", Color) = (0.85, 0.85, 0.90, 1)
        _MainTex ("Albedo (RGB)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.0
        _Metallic ("Metallic", Range(0, 1)) = 0.52
        _Glossiness ("Smoothness", Range(0, 1)) = 0.58
        [HDR] _RimColor ("Rim Highlight Color", Color) = (1.0, 0.18, 0.28, 1)
        _RimPower ("Rim Sharpness", Range(1.0, 6.0)) = 3.85
        _RimIntensity ("Rim Intensity", Range(0.0, 4.0)) = 0.95
        [HDR] _EmissionColor ("Core Emission", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
        };

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _BumpScale;
        fixed4 _Color;
        half _Metallic;
        half _Glossiness;
        half4 _RimColor;
        half _RimPower;
        half _RimIntensity;
        half4 _EmissionColor;

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            o.Albedo = tex.rgb * _Color.rgb;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1.0;

            half ndotv = saturate(dot(normalize(IN.viewDir), o.Normal));
            half rawRim = pow(1.0 - ndotv, _RimPower);
            half rim = smoothstep(0.16, 0.92, rawRim);
            o.Emission = _EmissionColor.rgb + _RimColor.rgb * (rim * _RimIntensity);
        }
        ENDCG
    }
    FallBack "Standard"
}
