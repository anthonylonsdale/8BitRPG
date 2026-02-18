using Microsoft.Xna.Framework;

namespace CastleBuilder.Engine;

public static class IsometricHelper
{
    public static int TileWidth { get; set; } = 64;
    public static int TileHeight { get; set; } = 32;

    public static Vector2 TileToScreen(int tileX, int tileY)
    {
        float screenX = (tileX - tileY) * (TileWidth / 2f);
        float screenY = (tileX + tileY) * (TileHeight / 2f);
        return new Vector2(screenX, screenY);
    }

    public static Vector2 TileToScreen(Point tile) => TileToScreen(tile.X, tile.Y);

    public static Point ScreenToTile(float screenX, float screenY)
    {
        float halfW = TileWidth / 2f;
        float halfH = TileHeight / 2f;

        float tileXf = (screenX / halfW + screenY / halfH) / 2f;
        float tileYf = (screenY / halfH - screenX / halfW) / 2f;

        int tileX = (int)System.Math.Floor(tileXf);
        int tileY = (int)System.Math.Floor(tileYf);
        return new Point(tileX, tileY);
    }

    public static Point ScreenToTile(Vector2 screenPos) => ScreenToTile(screenPos.X, screenPos.Y);
}
