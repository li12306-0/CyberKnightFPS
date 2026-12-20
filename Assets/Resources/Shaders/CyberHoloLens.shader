Shader "CyberKnight/HoloLens"
{
    Properties
    {
        _GlassColor ("Glass Tint", Color) = (0.06, 0.32, 0.45, 0.22)
        [HDR] _ReticleColor ("Reticle HDR Color", Color) = (0.2, 2.4, 2.8, 1.0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            fixed4 _GlassColor;
            half4 _ReticleColor;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * 2.0;
                float r = length(p);

                // 精密全息环形分划板 + 中心微米级红/青瞄准点 + 四向刻度短线
                float ring = smoothstep(0.045, 0.012, abs(r - 0.44));
                float gapMask = step(0.10, abs(p.x)) + step(0.10, abs(p.y));
                ring *= saturate(gapMask);

                float dotCenter = smoothstep(0.075, 0.025, r);
                float ticks = (smoothstep(0.03, 0.008, abs(p.y)) * step(0.50, abs(p.x)) * step(abs(p.x), 0.72))
                            + (smoothstep(0.03, 0.008, abs(p.x)) * step(0.50, abs(p.y)) * step(abs(p.y), 0.72));

                float reticle = saturate(ring * 0.85 + dotCenter + ticks * 0.75);
                // 镜片边缘微弱镀膜反光
                float edgeRim = smoothstep(0.65, 0.98, max(abs(p.x), abs(p.y))) * 0.30;

                half3 col = lerp(_GlassColor.rgb, _ReticleColor.rgb, reticle);
                half alpha = saturate(_GlassColor.a + edgeRim + reticle * 0.92);
                return half4(col, alpha);
            }
            ENDCG
        }
    }
}
