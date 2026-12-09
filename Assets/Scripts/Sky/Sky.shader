// Skybox for a small spherical planet. "Up" differs at every point on the planet, so the
// gradient uses _SkyUp (the observer's local up) instead of world Y. All colours and
// directions are globals set by DayNightCycle.cs every frame.
Shader "CountingStar/Sky"
{
    Properties
    {
        _GradientExponent ("Horizon → zenith exponent", Range(0.1, 2)) = 0.5
        _HorizonFalloff ("Horizon glow height falloff", Float) = 5
        _GlowSpread ("Horizon glow narrowness", Float) = 4
        _HaloSharpness ("Sun halo sharpness", Float) = 300
        _HaloStrength ("Sun halo strength", Range(0, 2)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Globals from DayNightCycle
            float4 _SkyZenithColor, _SkyHorizonColor, _SkyGlowColor;
            float4 _SkyUp, _SkySunDir;
            float _SkySinDip;

            CBUFFER_START(UnityPerMaterial)
            float _GradientExponent, _HorizonFalloff, _GlowSpread, _HaloSharpness, _HaloStrength;
            CBUFFER_END

            struct appdata { float4 positionOS : POSITION; };
            struct v2f { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(i.dir);
                // 0 at the apparent horizon (dip below the horizontal), 1 at the zenith.
                float h = saturate((dot(v, _SkyUp.xyz) + _SkySinDip) / (1 + _SkySinDip));
                float3 col = lerp(_SkyHorizonColor.rgb, _SkyZenithColor.rgb, pow(h, _GradientExponent));

                float mu = dot(v, _SkySunDir.xyz);
                float band = exp(-h * _HorizonFalloff);
                float side = pow(saturate(mu * 0.5 + 0.5), _GlowSpread);
                col += _SkyGlowColor.rgb * side * band;
                col += _SkyGlowColor.rgb * pow(saturate(mu), _HaloSharpness) * _HaloStrength;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
