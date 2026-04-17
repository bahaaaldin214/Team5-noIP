using System;
using Evergine.Common.Input.Mouse;
using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.Services;
using Evergine.Mathematics;

namespace DEAPlanningStudio.Behaviors
{
    public class OrbitCameraBehavior : Behavior
    {
        [BindComponent]
        private Transform3D transform = null!;

        [BindService]
        private GraphicsPresenter graphicsPresenter = null!;

        // Public so you can tweak from scene
        public Vector3 Target { get; set; } = Vector3.Zero;
        public float Distance { get; set; } = 4f;
        public float MinDistance { get; set; } = 0.2f;
        public float MaxDistance { get; set; } = 100f;

        public float RotateSpeed { get; set; } = 0.005f;   // radians / pixel
        public float PanSpeed { get; set; } = 0.002f;   // world units / pixel
        public float ZoomSpeed { get; set; } = 0.1f;     // scroll scale

        private float yaw = 0f;      // radians
        private float pitch = -0.3f;   // slight down tilt

        protected override void Start()
        {
            base.Start();
            UpdateTransform();
        }

        protected override void Update(TimeSpan gameTime)
        {
            var mouse = graphicsPresenter.FocusedDisplay?.MouseDispatcher;
            if (mouse == null) return;

            var delta = mouse.PositionDelta;   // System.Drawing.Point
            var scroll = mouse.ScrollDelta;    // System.Drawing.Point

            // --- Rotate (left button) ---
            if (mouse.IsButtonDown(MouseButtons.Left))
            {
                yaw -= delta.X * RotateSpeed;
                pitch -= delta.Y * RotateSpeed;

                // clamp pitch to avoid flipping
                float limit = MathF.PI / 2f - 0.01f;
                pitch = Math.Clamp(pitch, -limit, limit);
            }

            // --- Pan (middle button) ---
            if (mouse.IsButtonDown(MouseButtons.Middle))
            {
                GetBasis(out var forward, out var right, out var up);

                Target -= right * delta.X * PanSpeed;
                Target += up * delta.Y * PanSpeed;
            }

            // --- Zoom (wheel) ---
            if (scroll.Y != 0)
            {
                Distance *= 1.0f - scroll.Y * ZoomSpeed * 0.1f;
                Distance = Math.Clamp(Distance, MinDistance, MaxDistance);
            }

            UpdateTransform();
        }

        private void GetBasis(out Vector3 forward, out Vector3 right, out Vector3 up)
        {
            float cp = MathF.Cos(pitch);
            float sp = MathF.Sin(pitch);
            float cy = MathF.Cos(yaw);
            float sy = MathF.Sin(yaw);

            // Choose convention: here Z forward-ish, tweak if needed
            forward = new Vector3(cp * sy, sp, cp * cy);
            forward = Vector3.Normalize(forward);

            right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
            up = Vector3.Normalize(Vector3.Cross(right, forward));
        }

        private void UpdateTransform()
        {
            if (transform == null) return;

            GetBasis(out var forward, out _, out _);
            var pos = Target - forward * Distance;

            transform.Position = pos;
            transform.LookAt(Target, Vector3.UnitY);
        }
    }
}

