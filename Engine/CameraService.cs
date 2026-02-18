using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace CastleBuilder.Engine;

public class CameraService
{
    public Vector2 Position { get; private set; }
    public float Zoom { get; private set; } = 1f;
    public float MinZoom { get; } = 0.35f;
    public float MaxZoom { get; } = 2.8f;
    public float FollowLerp { get; set; } = 10f;

    private bool _isPanning;
    private Point _panStartMouse;
    private Vector2 _panStartCamera;

    public void JumpTo(Vector2 worldPosition)
    {
        Position = worldPosition;
    }

    public void Update(GameTime gameTime, MouseState mouse, MouseState prevMouse, Vector2 followTarget)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (mouse.MiddleButton == ButtonState.Pressed && prevMouse.MiddleButton == ButtonState.Released)
        {
            _isPanning = true;
            _panStartMouse = new Point(mouse.X, mouse.Y);
            _panStartCamera = Position;
        }
        if (mouse.MiddleButton == ButtonState.Released)
            _isPanning = false;

        if (_isPanning)
        {
            Point delta = new(mouse.X - _panStartMouse.X, mouse.Y - _panStartMouse.Y);
            Position = _panStartCamera - new Vector2(delta.X, delta.Y) / Zoom;
        }
        else
        {
            Position = Vector2.Lerp(Position, followTarget, 1f - MathF.Exp(-FollowLerp * dt));
        }

        int scrollDelta = mouse.ScrollWheelValue - prevMouse.ScrollWheelValue;
        if (scrollDelta != 0)
        {
            Zoom += scrollDelta > 0 ? 0.08f : -0.08f;
            Zoom = MathHelper.Clamp(Zoom, MinZoom, MaxZoom);
        }
    }

    public Matrix GetTransformMatrix(int virtualWidth, int virtualHeight)
    {
        return Matrix.CreateTranslation(-Position.X, -Position.Y, 0)
            * Matrix.CreateScale(Zoom)
            * Matrix.CreateTranslation(virtualWidth / 2f, virtualHeight / 2f, 0);
    }

    public Vector2 ScreenToWorld(Vector2 screenPos, int virtualWidth, int virtualHeight)
    {
        Matrix inverse = Matrix.Invert(GetTransformMatrix(virtualWidth, virtualHeight));
        return Vector2.Transform(screenPos, inverse);
    }
}
