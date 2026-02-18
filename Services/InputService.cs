using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace CastleBuilder.Services;

public class InputService
{
    private KeyboardState _currentKeyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _currentMouse;
    private MouseState _previousMouse;

    public Vector2 MoveAxis { get; private set; }
    public bool InteractPressed => IsKeyPressed(Keys.E);
    public bool ToggleInventoryPressed => IsKeyPressed(Keys.I);
    public bool ToggleWorldMapPressed => IsKeyPressed(Keys.M);
    public bool ToggleBuildModePressed => IsKeyPressed(Keys.B);
    public bool GatherPressed => IsKeyPressed(Keys.G);
    public bool CancelPressed => IsKeyPressed(Keys.Escape);
    public bool QuickSavePressed => IsKeyPressed(Keys.F5);
    public bool QuickLoadPressed => IsKeyPressed(Keys.F9);
    public bool LeftClickPressed => _currentMouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
    public bool RightClickPressed => _currentMouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;
    public bool IsMiddleMouseDown => _currentMouse.MiddleButton == ButtonState.Pressed;
    public int ScrollDelta => _currentMouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;

    public KeyboardState Keyboard => _currentKeyboard;
    public MouseState Mouse => _currentMouse;
    public MouseState PreviousMouse => _previousMouse;

    public void Update()
    {
        _previousKeyboard = _currentKeyboard;
        _previousMouse = _currentMouse;
        _currentKeyboard = Microsoft.Xna.Framework.Input.Keyboard.GetState();
        _currentMouse = Microsoft.Xna.Framework.Input.Mouse.GetState();

        Vector2 axis = Vector2.Zero;
        if (_currentKeyboard.IsKeyDown(Keys.W)) axis.Y -= 1;
        if (_currentKeyboard.IsKeyDown(Keys.S)) axis.Y += 1;
        if (_currentKeyboard.IsKeyDown(Keys.A)) axis.X -= 1;
        if (_currentKeyboard.IsKeyDown(Keys.D)) axis.X += 1;
        if (axis != Vector2.Zero) axis.Normalize();
        MoveAxis = axis;
    }

    public bool IsKeyPressed(Keys key) =>
        _currentKeyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);
}
