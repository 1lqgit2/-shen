Shader "Skybox/LightShoal"
{
    Properties
    {
        _TopColor ("Zenith Color", Color) = (0.26, 0.58, 0.71, 1)
        _MidColor ("Mid Sky Color", Color) = (0.52, 0.80, 0.85, 1)
        _HorizonColor ("Horizon Color", Color) = (0.88, 0.96, 0.95, 1)
        _GlowColor ("Glow Color", Color) = (1.0, 0.88, 0.64, 1)
        _SunDir ("Sun Direction", Vector) = (0.25, 0.22, 1.0, 0)
        _SunPower ("Sun Sharpness", Float) = 26
        _SunIntensity ("Sun Intensity", Float) = 1.05
        _HorizonPower ("Horizon Power", Float) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            float4 _TopColor, _MidColor, _HorizonColor, _GlowColor, _SunDir;
            float _SunPower, _SunIntensity, _HorizonPower;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float t = saturate(d.y * 0.5 + 0.5);
                float3 col = lerp(_HorizonColor.rgb, _MidColor.rgb, saturate(pow(saturate(t * 2.0), _HorizonPower)));
                col = lerp(col, _TopColor.rgb, saturate(pow(saturate((t - 0.5) * 2.0), 1.2)));

                float hz = pow(1.0 - abs(d.y), 6.0);
                col += _GlowColor.rgb * hz * 0.35;

                float3 sd = normalize(_SunDir.xyz);
                float s = saturate(dot(d, sd));
                col += _GlowColor.rgb * pow(s, _SunPower) * _SunIntensity;
                col += _GlowColor.rgb * pow(s, 3.0) * 0.18;

                col *= lerp(0.82, 1.0, saturate(t * 1.6));
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
