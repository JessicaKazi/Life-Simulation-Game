using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LifeGame.World;

public sealed class NeighborhoodWorld
{
    public const int Width = 2400;
    public const int Height = 1800;

    public sealed class Location
    {
        public string Name { get; }
        public string Description { get; }
        public Rectangle Bounds { get; }
        public Color WallColor { get; }

        public Location(string name, string description, Rectangle bounds, Color wallColor)
        {
            Name = name;
            Description = description;
            Bounds = bounds;
            WallColor = wallColor;
        }
    }

    private readonly List<Location> _locations = new()
    {
        new("Willow Creek Market", "Buy groceries and everyday supplies.", new Rectangle(360, 250, 250, 170), new Color(194, 151, 94)),
        new("The Little Mug Cafe", "Grab a meal, relax and meet neighbours.", new Rectangle(760, 245, 230, 175), new Color(176, 112, 102)),
        new("Community Clinic", "A place to look after your health.", new Rectangle(1190, 245, 250, 180), new Color(205, 205, 190)),
        new("Willow Creek School", "Learn new skills and meet classmates.", new Rectangle(1660, 250, 330, 210), new Color(190, 164, 110)),
        new("Town Hall", "Community events and local notices.", new Rectangle(360, 1050, 260, 190), new Color(170, 177, 154)),
        new("Corner Bookshop", "Browse books and find a little inspiration.", new Rectangle(790, 1050, 230, 180), new Color(155, 133, 181)),
        new("Willow Creek Park", "Take a walk and enjoy the outdoors.", new Rectangle(1300, 1030, 440, 320), new Color(105, 155, 105)),
        new("Your Starter Home", "Home sweet home. Rest and decorate here.", new Rectangle(1880, 1030, 300, 230), new Color(177, 126, 104))
    };

    public IReadOnlyList<Location> Locations => _locations;

    public bool Collides(Rectangle bounds)
    {
        foreach (var location in _locations)
            if (location.Name != "Willow Creek Park" && location.Bounds.Intersects(bounds))
                return true;

        // Tree trunks and street furniture are solid.
        foreach (var tree in TreeTrunks())
            if (tree.Intersects(bounds))
                return true;

        return false;
    }

    public Location? FindNearby(Rectangle playerBounds, float range = 74f)
    {
        Location? closest = null;
        var best = range * range;
        var playerCenter = new Vector2(playerBounds.Center.X, playerBounds.Center.Y);

        foreach (var location in _locations)
        {
            var nearestX = MathHelper.Clamp(playerCenter.X, location.Bounds.Left, location.Bounds.Right);
            var nearestY = MathHelper.Clamp(playerCenter.Y, location.Bounds.Top, location.Bounds.Bottom);
            var nearest = new Vector2(nearestX, nearestY);
            var distance = Vector2.DistanceSquared(playerCenter, nearest);
            if (distance < best)
            {
                best = distance;
                closest = location;
            }
        }

        return closest;
    }

    public void Draw(SpriteBatch spriteBatch, Texture2D pixel, SpriteFont font, Vector2 camera)
    {
        // Grass base and a subtle tile pattern.
        Fill(spriteBatch, pixel, new Rectangle(0, 0, Width, Height), new Color(104, 151, 102), camera);
        for (int x = 0; x < Width; x += 64)
            Fill(spriteBatch, pixel, new Rectangle(x, 0, 1, Height), new Color(255, 255, 255, 13), camera);
        for (int y = 0; y < Height; y += 64)
            Fill(spriteBatch, pixel, new Rectangle(0, y, Width, 1), new Color(40, 60, 40, 20), camera);

        // Main roads and pavements.
        Fill(spriteBatch, pixel, new Rectangle(0, 650, Width, 190), new Color(82, 88, 91), camera);
        Fill(spriteBatch, pixel, new Rectangle(0, 625, Width, 24), new Color(190, 184, 158), camera);
        Fill(spriteBatch, pixel, new Rectangle(0, 840, Width, 24), new Color(190, 184, 158), camera);
        Fill(spriteBatch, pixel, new Rectangle(1080, 0, 190, Height), new Color(82, 88, 91), camera);
        Fill(spriteBatch, pixel, new Rectangle(1055, 0, 24, Height), new Color(190, 184, 158), camera);
        Fill(spriteBatch, pixel, new Rectangle(1271, 0, 24, Height), new Color(190, 184, 158), camera);

        // Road markings.
        for (int x = 20; x < Width; x += 100)
            Fill(spriteBatch, pixel, new Rectangle(x, 741, 54, 5), new Color(235, 222, 165), camera);
        for (int y = 20; y < Height; y += 100)
            Fill(spriteBatch, pixel, new Rectangle(1172, y, 5, 54), new Color(235, 222, 165), camera);

        // Small park pond and paths.
        Fill(spriteBatch, pixel, new Rectangle(1390, 1110, 180, 110), new Color(67, 145, 174), camera);
        Fill(spriteBatch, pixel, new Rectangle(1320, 1240, 390, 12), new Color(205, 190, 145), camera);
        Fill(spriteBatch, pixel, new Rectangle(1510, 1060, 12, 260), new Color(205, 190, 145), camera);

        DrawTrees(spriteBatch, pixel, camera);

        foreach (var location in _locations)
        {
            if (location.Name == "Willow Creek Park")
            {
                DrawSign(spriteBatch, pixel, font, location, camera);
                continue;
            }

            var r = Move(location.Bounds, camera);
            Fill(spriteBatch, pixel, new Rectangle(r.X + 8, r.Y + 12, r.Width, r.Height), new Color(42, 54, 43, 90), Vector2.Zero);
            Fill(spriteBatch, pixel, r, location.WallColor, Vector2.Zero);
            Fill(spriteBatch, pixel, new Rectangle(r.X, r.Y, r.Width, 22), Darken(location.WallColor, .72f), Vector2.Zero);
            Fill(spriteBatch, pixel, new Rectangle(r.X + 16, r.Y + 48, 48, 50), new Color(105, 175, 194), Vector2.Zero);
            Fill(spriteBatch, pixel, new Rectangle(r.Right - 64, r.Y + 48, 48, 50), new Color(105, 175, 194), Vector2.Zero);
            Fill(spriteBatch, pixel, new Rectangle(r.Center.X - 18, r.Bottom - 66, 36, 66), new Color(92, 65, 48), Vector2.Zero);
            Fill(spriteBatch, pixel, new Rectangle(r.X - 10, r.Y - 16, r.Width + 20, 18), Darken(location.WallColor, .55f), Vector2.Zero);
            spriteBatch.DrawString(font, location.Name, new Vector2(r.X, r.Bottom + 12), Color.White);
        }

        // Street lamps.
        for (int x = 160; x < Width; x += 320)
        {
            DrawLamp(spriteBatch, pixel, new Vector2(x, 610), camera);
            DrawLamp(spriteBatch, pixel, new Vector2(x, 870), camera);
        }
    }

    private static IEnumerable<Rectangle> TreeTrunks()
    {
        var positions = new[]
        {
            new Point(170,180), new Point(250,470), new Point(680,180), new Point(900,500),
            new Point(1510,170), new Point(2050,190), new Point(2220,500), new Point(180,1000),
            new Point(700,920), new Point(1120,980), new Point(1810,920), new Point(2250,1450),
            new Point(1100,1500), new Point(600,1450), new Point(300,1550), new Point(1960,1550),
            new Point(1770,1380), new Point(1280,1430), new Point(940,1370), new Point(500,520)
        };

        foreach (var p in positions)
            yield return new Rectangle(p.X + 10, p.Y + 24, 16, 22);
    }

    private void DrawTrees(SpriteBatch sb, Texture2D pixel, Vector2 camera)
    {
        var positions = new[]
        {
            new Point(170,180), new Point(250,470), new Point(680,180), new Point(900,500),
            new Point(1510,170), new Point(2050,190), new Point(2220,500), new Point(180,1000),
            new Point(700,920), new Point(1120,980), new Point(1810,920), new Point(2250,1450),
            new Point(1100,1500), new Point(600,1450), new Point(300,1550), new Point(1960,1550),
            new Point(1770,1380), new Point(1280,1430), new Point(940,1370), new Point(500,520)
        };

        foreach (var p in positions)
        {
            var x = p.X - (int)camera.X;
            var y = p.Y - (int)camera.Y;
            Fill(sb, pixel, new Rectangle(x + 13, y + 28, 10, 22), new Color(93, 69, 48), Vector2.Zero);
            Fill(sb, pixel, new Rectangle(x, y, 36, 36), new Color(53, 111, 65), Vector2.Zero);
            Fill(sb, pixel, new Rectangle(x + 7, y - 7, 26, 26), new Color(75, 137, 76), Vector2.Zero);
            Fill(sb, pixel, new Rectangle(x + 9, y + 6, 8, 8), new Color(118, 166, 89), Vector2.Zero);
        }
    }

    private void DrawSign(SpriteBatch sb, Texture2D pixel, SpriteFont font, Location location, Vector2 camera)
    {
        var r = Move(location.Bounds, camera);
        Fill(sb, pixel, r, new Color(88, 133, 82), Vector2.Zero);
        Fill(sb, pixel, new Rectangle(r.X + 20, r.Y + 20, r.Width - 40, r.Height - 40), new Color(104, 151, 102), Vector2.Zero);
        sb.DrawString(font, "WILLOW CREEK PARK", new Vector2(r.X + 42, r.Y + 42), Color.White);
    }

    private static void DrawLamp(SpriteBatch sb, Texture2D pixel, Vector2 p, Vector2 camera)
    {
        var x = (int)(p.X - camera.X);
        var y = (int)(p.Y - camera.Y);
        Fill(sb, pixel, new Rectangle(x, y, 5, 38), new Color(57, 62, 62), Vector2.Zero);
        Fill(sb, pixel, new Rectangle(x - 5, y - 7, 15, 10), new Color(239, 220, 133), Vector2.Zero);
    }

    private static Rectangle Move(Rectangle r, Vector2 camera) =>
        new((int)(r.X - camera.X), (int)(r.Y - camera.Y), r.Width, r.Height);

    private static void Fill(SpriteBatch sb, Texture2D pixel, Rectangle r, Color color, Vector2 camera)
    {
        if (camera != Vector2.Zero) r.Offset(-(int)camera.X, -(int)camera.Y);
        sb.Draw(pixel, r, color);
    }

    private static Color Darken(Color c, float amount) =>
        new((byte)(c.R * amount), (byte)(c.G * amount), (byte)(c.B * amount));
}
