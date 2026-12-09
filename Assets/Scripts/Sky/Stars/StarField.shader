// Star field drawn by StarField.cs with Graphics.RenderPrimitives: one instance per star,
// 6 vertices each, expanded into a screen-aligned quad of fixed pixel size.
// Brightness is shown by both size and intensity, compressed so −1.5 mag and the limit both read well.
Shader "CountingStar/StarField"
{
    Properties
    {
        [Header(Size in pixels)]
        _SizeAtLimit ("Size at limit (px)", Float) = 2.0
        _SizeGamma ("Size growth per magnitude", Range(0, 1)) = 0.3
        _MaxSize ("Max size (px)", Float) = 8
        _MinSize ("Min size (px)", Float) = 1.2

        [Header(Intensity)]
        _BrightAtLimit ("Brightness at limit", Range(0, 1)) = 0.65
        _BrightPerMag ("Brightness gain per magnitude", Range(0, 0.5)) = 0.15
        _HaloStrength ("Halo strength", Range(0, 1)) = 0.3

        [Header(Unlit stars)]
        _UnlitColor ("Unlit colour", Color) = (0.75, 0.75, 0.75, 1)
        _UnlitBrightness ("Unlit brightness", Range(0, 1)) = 0.6

        [Header(Feedback)]
        _FlashDuration ("Light-up flash (s)", Float) = 0.8
        _RingRadius ("Target ring radius (px)", Float) = 12
        _RingColor ("Target ring colour", Color) = (0.6, 0.8, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Star
            {
                float3 dir;
                float mag;
                float3 color;
                float pad;
            };

            StructuredBuffer<Star> _Stars;
            StructuredBuffer<float2> _StarState; // x: lit, y: time lit

            float4x4 _SkyRotation;
            float _Limit, _VisibleLimit, _FadeRange, _Distance, _SkyTime;
            int _Highlight;

            float _SizeAtLimit, _SizeGamma, _MaxSize, _MinSize;
            float _BrightAtLimit, _BrightPerMag, _HaloStrength;
            float4 _UnlitColor;
            float _UnlitBrightness;
            float _FlashDuration, _RingRadius;
            float4 _RingColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 px : TEXCOORD0;      // pixel offset from the star centre
                float3 color : TEXCOORD1;   // already multiplied by brightness
                float2 sizeRing : TEXCOORD2; // x: star size px, y: 1 if targeted
            };

            static const float2 Corners[6] =
            {
                float2(-1, -1), float2(1, -1), float2(1, 1),
                float2(-1, -1), float2(1, 1), float2(-1, 1)
            };

            v2f vert(uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                Star s = _Stars[instanceID];
                float2 st = _StarState[instanceID];
                bool lit = st.x > 0.5;
                bool targeted = (int)instanceID == _Highlight;

                float3 dirWS = mul((float3x3)_SkyRotation, s.dir);
                float4 clip = TransformWorldToHClip(_WorldSpaceCameraPos + dirWS * _Distance);

                float dm = _Limit - s.mag; // > 0: brighter than the equipment limit (drives size/brightness)
                float fade = saturate(1 + (_VisibleLimit - s.mag) / _FadeRange); // sky brightness hides faint stars
                float size = clamp(_SizeAtLimit * pow(10, 0.4 * dm * _SizeGamma), _MinSize, _MaxSize);
                float bright = saturate(_BrightAtLimit + dm * _BrightPerMag) * fade;

                float flash = lit ? saturate(1 - (_SkyTime - st.y) / _FlashDuration) : 0;
                size *= 1 + flash * 1.5;
                bright = (lit ? bright : bright * _UnlitBrightness) + flash;
                float3 col = (lit ? s.color : _UnlitColor.rgb) * bright;

                float quadHalf = max(size * 3, targeted ? _RingRadius + 2 : 0);
                float2 corner = Corners[vertexID];
                clip.xy += corner * quadHalf * 2 / _ScreenParams.xy * clip.w;

                v2f o;
                o.pos = clip;
                o.px = corner * quadHalf;
                o.color = col;
                o.sizeRing = float2(size, targeted ? 1 : 0);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float d = length(i.px);
                float size = i.sizeRing.x;
                float core = exp(-2.5 * (d * d) / (size * size));
                float halo = exp(-1.5 * d / size) * _HaloStrength;
                float3 c = i.color * (core + halo);

                float ring = i.sizeRing.y * saturate(1 - abs(d - _RingRadius) / 1.2);
                c += _RingColor.rgb * ring * 0.8;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
