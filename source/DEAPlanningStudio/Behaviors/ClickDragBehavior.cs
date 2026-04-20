using System;
using Evergine.Common.Input;
using Evergine.Common.Input.Mouse;
using Evergine.Framework;
using Evergine.Framework.Graphics;
using Evergine.Framework.Physics3D;
using Evergine.Framework.Services;
using Evergine.Mathematics;

namespace DEAPlanningStudio
{
    public class ClickDragBehavior : Behavior
    {
        // Both of these are on your camera entity, so binding is safe
        [BindComponent]
        private Camera3D camera = null!;

        [BindComponent]
        private Transform3D cameraTransform = null!;

        private GraphicsPresenter graphicsPresenter;
        private Transform3D selectedTransform;
        private bool isDragging;
        private Vector2 lastMousePos;

        protected override void Start()
        {
            base.Start();

            // Get GraphicsPresenter once; it is registered by the Evergine template
            var app = Application.Current;
            this.graphicsPresenter = app.Container.Resolve<GraphicsPresenter>();
        }

        protected override void Update(TimeSpan gameTime)
        {
            var display = this.graphicsPresenter.FocusedDisplay;
            var mouse = display?.MouseDispatcher;
            if (mouse == null || !mouse.IsMouseOver)
                return;

            var mousePos = new Vector2(mouse.Position.X, mouse.Position.Y);
            var leftState = mouse.ReadButtonState(MouseButtons.Left);

            if (leftState == ButtonState.Pressing)
            {
                this.lastMousePos = mousePos;
                TryPick(mousePos);
            }
            else if (leftState == ButtonState.Pressed && this.isDragging)
            {
                Drag(mousePos);
            }
            else if (leftState == ButtonState.Released && this.isDragging)
            {
                this.isDragging = false;
                this.selectedTransform = null;
            }
        }

        private void TryPick(Vector2 mousePos)
        {
            // Build ray from camera
            this.camera.CalculateRay(ref mousePos, out Ray ray);

            var from = ray.Position;
            var to = ray.Position + ray.Direction * 10_000f;

            // Use PhysicManager3D via Managers (no BindService)
            HitResult3D hit = this.Managers.PhysicManager3D.RayCast(ref from, ref to);
            if (!hit.Succeeded || hit.Collider == null)
                return;

            var colliderComp = hit.Collider.ColliderComponent;
            var owner = colliderComp?.Owner;

            this.selectedTransform = owner?.FindComponent<Transform3D>();
            this.isDragging = this.selectedTransform != null;
        }

        private void Drag(Vector2 mousePos)
        {
            if (this.selectedTransform == null)
                return;

            var delta = mousePos - this.lastMousePos;
            this.lastMousePos = mousePos;

            var right = this.cameraTransform.WorldTransform.Right;
            var up = this.cameraTransform.WorldTransform.Up;

            var camPos = this.cameraTransform.Position;
            var objPos = this.selectedTransform.Position;
            var distance = (objPos - camPos).Length();

            // Tune this factor for how fast objects move under the mouse
            float pixelsToWorld = distance * 0.01f;

            var move =
                (right * delta.X + up * -delta.Y) * pixelsToWorld;

            this.selectedTransform.Position += move;
        }
    }
}

