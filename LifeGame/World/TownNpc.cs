using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LifeGame.World;

public sealed class TownNpc
{
    private readonly Vector2[] _route;
    private int _routeIndex;
    private float _animationClock;

    public string Name { get; }
    public string Role { get; }
    public Vector2 Position { get; private set; }
    public Color OutfitColor { get; }
    public Vector2 Facing { get; private set; } = new(0, 1);

    public TownNpc(string name, string role, Vector2 start, Color outfitColor, Vector2[] route, int startIndex = 0)
    {
        Name = name;
        Role = role;
        Position = start;
        OutfitColor = outfitColor;
        _route = route;
        _routeIndex = startIndex % route.Length;
    }

    public void Update(float deltaSeconds)
    {
        if (_route.Length == 0 || deltaSeconds <= 0f) return;

        var target = _route[_routeIndex];
        var difference = target - Position;
        var distance = difference.Length();

        if (distance < 5f)
        {
            _routeIndex = (_routeIndex + 1) % _route.Length;
            return;
        }

        Facing = difference / distance;
        var step = MathHelper.Min(distance, 48f * deltaSeconds);
        Position += Facing * step;
        _animationClock += deltaSeconds * 8f;
    }

    public bool IsNear(Vector2 position, float range = 70f) =>
        Vector2.DistanceSquared(Position + new Vector2(10, 20), position) <= range * range;

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Vector2 camera, bool showName)
    {
        var x = (int)(Position.X - camera.X);
        var y = (int)(Position.Y - camera.Y);
        var bob = (int)(System.Math.Sin(_animationClock) * 1.2f);

        spriteBatch.Draw(pixel, new Rectangle(x + 2, y + 25, 18, 5), new Color(35, 43, 38, 100));
        spriteBatch.Draw(pixel, new Rectangle(x + 5, y + 9 + bob, 12, 14), OutfitColor);
        spriteBatch.Draw(pixel, new Rectangle(x + 6, y + bob, 10, 10), new Color(220, 171, 132));
        spriteBatch.Draw(pixel, new Rectangle(x + 4, y + 21, 7, 7), new Color(54, 51, 69));
        spriteBatch.Draw(pixel, new Rectangle(x + 12, y + 21, 7, 7), new Color(54, 51, 69));

        var eye = new Vector2(x + 11, y + 5 + bob) + Facing * 3f;
        spriteBatch.Draw(pixel, new Rectangle((int)eye.X, (int)eye.Y, 3, 3), Color.White);

        if (showName)
        {
            var label = $"{Name} · {Role}";
            var size = font.MeasureString(label);
            spriteBatch.DrawString(font, label, new Vector2(x + 11 - size.X / 2f, y - 22), Color.White);
        }
    }

    public static List<TownNpc> CreateDefaults()
    {
        var westRoad = new[]
        {
            new Vector2(120, 690), new Vector2(900, 690),
            new Vector2(900, 800), new Vector2(120, 800)
        };
        var eastRoad = new[]
        {
            new Vector2(1450, 690), new Vector2(2250, 690),
            new Vector2(2250, 800), new Vector2(1450, 800)
        };
        var centralRoad = new[]
        {
            new Vector2(1120, 120), new Vector2(1120, 570),
            new Vector2(1230, 570), new Vector2(1230, 1180),
            new Vector2(1120, 1180), new Vector2(1120, 1600)
        };
        var parkPath = new[]
        {
            new Vector2(1340, 1050), new Vector2(1720, 1050),
            new Vector2(1720, 1320), new Vector2(1340, 1320)
        };

        return new List<TownNpc>
        {
            new("Maya", "Artist", new Vector2(160, 690), new Color(191, 110, 154), westRoad),
            new("Theo", "Student", new Vector2(560, 800), new Color(75, 142, 185), westRoad, 2),
            new("Amara", "Teacher", new Vector2(1120, 180), new Color(182, 132, 76), centralRoad),
            new("Noah", "Chef", new Vector2(1550, 690), new Color(81, 151, 111), eastRoad),
            new("Zuri", "Nurse", new Vector2(1230, 1080), new Color(117, 128, 190), centralRoad, 3),
            new("Luca", "Gardener", new Vector2(1370, 1050), new Color(193, 158, 77), parkPath),
            new("Aisha", "Barista", new Vector2(1800, 800), new Color(171, 103, 82), eastRoad, 2),
            new("Ethan", "Mechanic", new Vector2(760, 690), new Color(100, 110, 124), westRoad, 1)
        };
    }
}
