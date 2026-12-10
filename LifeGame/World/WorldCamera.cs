using System;
using Microsoft.Xna.Framework;

namespace LifeGame.World;

public sealed class WorldCamera
{
    public Vector2 Position { get; private set; }

    public void Follow(Vector2 target, int viewportWidth, int viewportHeight, int worldWidth, int worldHeight)
    {
        var x = target.X - viewportWidth / 2f;
        var y = target.Y - viewportHeight / 2f;

        Position = new Vector2(
            MathHelper.Clamp(x, 0f, Math.Max(0, worldWidth - viewportWidth)),
            MathHelper.Clamp(y, 0f, Math.Max(0, worldHeight - viewportHeight)));
    }
}
