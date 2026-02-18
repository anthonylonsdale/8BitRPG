using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace CastleBuilder.Engine;

public class VirtualScreen
{
    public int VirtualWidth { get; }
    public int VirtualHeight { get; }
    public RenderTarget2D RenderTarget { get; private set; } = null!;

    public VirtualScreen(int virtualWidth = 1920, int virtualHeight = 1080)
    {
        VirtualWidth = virtualWidth;
        VirtualHeight = virtualHeight;
    }

    public void Initialize(GraphicsDevice graphicsDevice)
    {
        RenderTarget = new RenderTarget2D(graphicsDevice, VirtualWidth, VirtualHeight);
    }

    public void BeginRender(GraphicsDevice graphicsDevice)
    {
        graphicsDevice.SetRenderTarget(RenderTarget);
        graphicsDevice.Clear(Color.DarkGreen);
    }

    public void EndRender(GraphicsDevice graphicsDevice, SpriteBatch spriteBatch)
    {
        graphicsDevice.SetRenderTarget(null);
        graphicsDevice.Clear(Color.Black);

        int windowW = graphicsDevice.PresentationParameters.BackBufferWidth;
        int windowH = graphicsDevice.PresentationParameters.BackBufferHeight;

        float scale = System.MathF.Min(windowW / (float)VirtualWidth, windowH / (float)VirtualHeight);
        int drawW = (int)(VirtualWidth * scale);
        int drawH = (int)(VirtualHeight * scale);
        int drawX = (windowW - drawW) / 2;
        int drawY = (windowH - drawH) / 2;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(RenderTarget, new Rectangle(drawX, drawY, drawW, drawH), Color.White);
        spriteBatch.End();
    }

    public Vector2 WindowToVirtual(Vector2 windowPos, GraphicsDevice graphicsDevice)
    {
        int windowW = graphicsDevice.PresentationParameters.BackBufferWidth;
        int windowH = graphicsDevice.PresentationParameters.BackBufferHeight;
        float scale = System.MathF.Min(windowW / (float)VirtualWidth, windowH / (float)VirtualHeight);
        int drawW = (int)(VirtualWidth * scale);
        int drawH = (int)(VirtualHeight * scale);
        int drawX = (windowW - drawW) / 2;
        int drawY = (windowH - drawH) / 2;

        float safeScale = System.MathF.Max(scale, 0.0001f);
        float vx = (windowPos.X - drawX) / safeScale;
        float vy = (windowPos.Y - drawY) / safeScale;
        return new Vector2(vx, vy);
    }
}
