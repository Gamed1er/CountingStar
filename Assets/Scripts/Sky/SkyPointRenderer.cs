using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace CountingStar.Sky
{
    /// <summary>
    /// Draws points of light on the celestial sphere (stars, planets) in one instanced draw call with
    /// StarField.shader. Holds each point's direction, magnitude and colour, and its "lit" state, on the GPU.
    /// Points are drawn around the camera, so there is no parallax and the planet hides those below the horizon.
    /// </summary>
    public sealed class SkyPointRenderer : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Point
        {
            public Vector3 Direction;
            public float Magnitude;
            public Vector3 Color;
            public float Padding;
        }

        static readonly int StarsId = Shader.PropertyToID("_Stars");
        static readonly int StateId = Shader.PropertyToID("_StarState");
        static readonly int SkyRotationId = Shader.PropertyToID("_SkyRotation");
        static readonly int LimitId = Shader.PropertyToID("_Limit");
        static readonly int VisibleLimitId = Shader.PropertyToID("_VisibleLimit");
        static readonly int FadeRangeId = Shader.PropertyToID("_FadeRange");
        static readonly int DistanceId = Shader.PropertyToID("_Distance");
        static readonly int SkyTimeId = Shader.PropertyToID("_SkyTime");
        static readonly int HighlightId = Shader.PropertyToID("_Highlight");
        static readonly int ObserverUpId = Shader.PropertyToID("_ObserverUp");
        static readonly int HorizonDipId = Shader.PropertyToID("_HorizonDip");
        static readonly int ExtinctionId = Shader.PropertyToID("_Extinction");
        static readonly int TwinkleScaleId = Shader.PropertyToID("_TwinkleScale");

        readonly Point[] points;
        readonly Vector2[] state; // x: lit (0/1), y: time it was lit (for the flash)
        readonly GraphicsBuffer pointBuffer;
        readonly GraphicsBuffer stateBuffer;
        readonly MaterialPropertyBlock props = new();
        bool pointsChanged;

        /// <summary>Index of the point to draw a target ring around, or −1.</summary>
        public int Highlight { get; set; } = -1;

        /// <summary>Multiplies the material's twinkle (scintillation). Stars 1; planets barely twinkle in reality.</summary>
        public float TwinkleScale { get; set; } = 1f;

        public SkyPointRenderer(int count)
        {
            points = new Point[count];
            state = new Vector2[count];
            pointBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, Marshal.SizeOf<Point>());
            stateBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, sizeof(float) * 2);
            stateBuffer.SetData(state);
            props.SetBuffer(StarsId, pointBuffer);
            props.SetBuffer(StateId, stateBuffer);
        }

        public void Dispose()
        {
            pointBuffer.Release();
            stateBuffer.Release();
        }

        /// <param name="direction">Unit vector in the sky frame (see <see cref="SkyOrientation"/>).</param>
        public void SetPoint(int index, Vector3 direction, float magnitude, Color color)
        {
            points[index] = new Point
            {
                Direction = direction,
                Magnitude = magnitude,
                Color = new Vector3(color.r, color.g, color.b),
            };
            pointsChanged = true;
        }

        public bool IsLit(int index) => state[index].x > 0.5f;

        /// <param name="flash">Play the light-up flash (false when restoring from a save).</param>
        public void SetLit(int index, bool lit, bool flash)
        {
            state[index] = new Vector2(lit ? 1f : 0f, flash ? Time.time : -1000f);
            stateBuffer.SetData(state, index, index, 1);
        }

        public void ClearLit()
        {
            Array.Clear(state, 0, state.Length);
            stateBuffer.SetData(state);
        }

        /// <summary>Draws the first <paramref name="count"/> points.</summary>
        /// <param name="visibility">Limits and atmosphere; points it hides are not drawn.</param>
        public void Draw(Material material, int count, in SkyVisibility visibility, float distance)
        {
            if (count == 0) return;
            if (pointsChanged)
            {
                pointBuffer.SetData(points);
                pointsChanged = false;
            }

            props.SetMatrix(SkyRotationId, Matrix4x4.Rotate(SkyOrientation.Rotation));
            props.SetFloat(LimitId, visibility.EquipmentLimit);
            props.SetFloat(VisibleLimitId, visibility.VisibleLimit);
            props.SetFloat(FadeRangeId, visibility.FadeRange);
            props.SetVector(ObserverUpId, visibility.ObserverUp);
            props.SetFloat(HorizonDipId, visibility.HorizonDip);
            props.SetFloat(ExtinctionId, visibility.Extinction);
            props.SetFloat(TwinkleScaleId, TwinkleScale);
            props.SetFloat(DistanceId, distance);
            props.SetFloat(SkyTimeId, Time.time);
            props.SetInteger(HighlightId, Highlight);

            var rp = new RenderParams(material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),
                matProps = props,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderPrimitives(rp, MeshTopology.Triangles, 6, count);
        }
    }
}
