// Star field drawn by StarField.cs with Graphics.RenderPrimitives: one instance per star,
// 6 vertices each, expanded into a screen-aligned quad of fixed pixel size.
// Brightness is shown by both size and intensity, compressed so −1.5 mag and the limit both read well.
// The atmosphere dims and reddens points near the horizon and makes stars twinkle. The extinction maths
// repeats SkyVisibility.cs (C#), which decides what can be targeted: change both together.
// Very bright points output HDR values (> 1) so the camera's Bloom gives them glare.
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

        [Header(Glare for the brightest. Needs Bloom)]
        _HdrFromMag ("HDR from magnitude", Float) = 0
        _HdrPerMag ("HDR gain per magnitude brighter", Range(0, 1)) = 0.5

        [Header(Atmosphere)]
        _Reddening ("Reddening near the horizon", Range(0, 0.5)) = 0.12
        _TwinkleZenith ("Twinkle overhead", Range(0, 1)) = 0.12
        _TwinkleLow ("Twinkle low in the sky (about 10 deg)", Range(0, 1)) = 0.45
        _TwinkleSpeed ("Twinkle speed", Float) = 9
        _TwinkleColour ("Colour twinkle of bright low stars", Range(0, 1)) = 0.35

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
            float3 _ObserverUp;
            float _HorizonDip, _Extinction, _TwinkleScale;

            float _SizeAtLimit, _SizeGamma, _MaxSize, _MinSize;
            float _BrightAtLimit, _BrightPerMag, _HaloStrength;
            float _HdrFromMag, _HdrPerMag;
            float _Reddening, _TwinkleZenith, _TwinkleLow, _TwinkleSpeed, _TwinkleColour;
            float4 _UnlitColor;
            float _UnlitBrightness;
            float _FlashDuration, _RingRadius;
            float4 _RingColor;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 px : TEXCOORD0;      // pixel offset from the star centre
                float3 color : TEXCOORD1;   // already multiplied by brightness
                float3 sizeRing : TEXCOORD2; // x: star size px, y: 1 if targeted, z: quad half size px
            };

            static const float2 Corners[6] =
            {
                float2(-1, -1), float2(1, -1), float2(1, 1),
                float2(-1, -1), float2(1, 1), float2(-1, 1)
            };

            // Kasten & Young (1989); same as SkyVisibility.AirMass.
            float AirMass(float apparentAltitudeDeg)
            {
                float h = max(apparentAltitudeDeg, 0);
                return 1 / (sin(radians(h)) + 0.50572 * pow(h + 6.07995, -1.6364));
            }

            float3 Hash3(float n)
            {
                return frac(sin(float3(n * 12.9898, n * 78.233, n * 37.719)) * 43758.5453);
            }

            v2f vert(uint vertexID : SV_VertexID, uint instanceID : SV_InstanceID)
            {
                Star s = _Stars[instanceID];
                float2 st = _StarState[instanceID];
                bool lit = st.x > 0.5;
                bool targeted = (int)instanceID == _Highlight;

                float3 dirWS = mul((float3x3)_SkyRotation, s.dir);
                float4 clip = TransformWorldToHClip(_WorldSpaceCameraPos + dirWS * _Distance);

                // Atmosphere: same maths as SkyVisibility.ApparentMagnitude.
                float altitude = degrees(asin(clamp(dot(dirWS, _ObserverUp), -1, 1))) + _HorizonDip;
                float airMass = AirMass(altitude);
                float mag = s.mag + _Extinction * max(0, airMass - 1);

                float dm = _Limit - mag; // > 0: brighter than the equipment limit (drives size/brightness)
                // Fades out before the visible limit and is gone at it (not drawn past it),
                // so whatever is on screen can be targeted.
                float fade = saturate((_VisibleLimit - mag) / _FadeRange);
                float size = clamp(_SizeAtLimit * pow(10, 0.4 * dm * _SizeGamma), _MinSize, _MaxSize);
                float bright = saturate(_BrightAtLimit + dm * _BrightPerMag) * fade;
                float hdr = pow(10, 0.4 * max(0, _HdrFromMag - mag) * _HdrPerMag); // glare for the brightest
                bright *= hdr;

                float flash = lit ? saturate(1 - (_SkyTime - st.y) / _FlashDuration) : 0;
                size *= 1 + flash * 1.5;
                bright = (lit ? bright : bright * _UnlitBrightness) + flash;
                float3 col = (lit ? s.color : _UnlitColor.rgb) * bright;

                // Reddening: blue light is scattered more on the long path near the horizon.
                float extraAir = min(airMass, 15) - 1;
                col *= pow(10, -0.4 * _Reddening * extraAir * float3(-0.6, 0, 1.2));

                // Twinkle (scintillation): stronger the more air the light crosses. Display only:
                // it never changes what can be targeted.
                float twinkle = _TwinkleScale * lerp(_TwinkleZenith, _TwinkleLow, saturate(extraAir / 5));
                float3 phase = Hash3(instanceID + 1) * 6.2832;
                float t = _SkyTime * _TwinkleSpeed;
                float wave = 0.5 * sin(t + phase.x) + 0.3 * sin(t * 1.73 + phase.y) + 0.2 * sin(t * 2.91 + phase.z);
                col *= max(0, 1 + twinkle * wave);
                // Bright stars low in the sky flash colours (prisms in the air split their light).
                float colourTwinkle = _TwinkleColour * twinkle * saturate((1.5 - mag) / 2);
                col *= 1 + colourTwinkle * sin(t * 2.3 + phase * 3 + float3(0, 2.1, 4.2));

                // Brighter-than-1 points keep a visible halo further out: grow the quad so it never shows its edge.
                float quadHalf = max(size * 3 * sqrt(hdr), targeted ? _RingRadius + 2 : 0);
                float2 corner = Corners[vertexID];
                clip.xy += corner * quadHalf * 2 / _ScreenParams.xy * clip.w;

                v2f o;
                o.pos = clip;
                o.px = corner * quadHalf;
                o.color = col;
                o.sizeRing = float3(size, targeted ? 1 : 0, quadHalf);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float d = length(i.px);
                float size = i.sizeRing.x;
                float core = exp(-2.5 * (d * d) / (size * size));
                float halo = exp(-1.5 * d / size) * _HaloStrength;
                float window = smoothstep(1, 0.7, d / i.sizeRing.z); // reaches 0 before the quad's edge
                float3 c = i.color * (core + halo) * window;

                float ring = i.sizeRing.y * saturate(1 - abs(d - _RingRadius) / 1.2);
                c += _RingColor.rgb * ring * 0.8;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
