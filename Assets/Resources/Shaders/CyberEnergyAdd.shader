Shader "CyberKnight/EnergyAdd"
{
    Properties
    {
        [HDR] _TintColor ("HDR Energy Color", Color) = (1.0, 0.5, 0.1, 1.0)
        _CoreBoost ("White Core Boost", Range(0.0, 3.0)) = 1.35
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
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            half4 _TintColor;
            half _CoreBoost;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 横截面柔和等离子能量束衰减：中心白炽高能核，两侧丝滑羽化消散（彻底消灭黄色死板三角纸片！）
                half crossDist = abs(i.uv.y - 0.5) * 2.0;
                half softBeam = pow(saturate(1.0 - crossDist), 1.65);
                half whiteCore = pow(saturate(1.0 - crossDist), 5.0) * _CoreBoost;

                half3 rgb = _TintColor.rgb * i.color.rgb * softBeam + half3(1.0, 0.98, 0.95) * whiteCore * i.color.a;
                half alpha = saturate(softBeam * i.color.a * _TintColor.a);
                return half4(rgb, alpha);
            }
            ENDCG
        }
    }
}
