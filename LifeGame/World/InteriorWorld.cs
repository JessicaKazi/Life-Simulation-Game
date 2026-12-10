using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LifeGame.World;

public sealed class InteriorWorld
{
    public const int Width = 1280;
    public const int Height = 720;

    public sealed class Furniture
    {
        public string Name { get; }
        public Rectangle Bounds { get; }
        public Color Color { get; }

        public Furniture(string name, Rectangle bounds, Color color)
        {
            Name = name;
            Bounds = bounds;
            Color = color;
        }
    }

    private readonly List<Furniture> _furniture = new();
    public string BuildingName { get; }

    public InteriorWorld(string buildingName)
    {
        BuildingName = buildingName;
        BuildFurniture(buildingName);
    }

    public bool Collides(Rectangle bounds)
    {
        // Room perimeter. The bottom-centre doorway is intentionally left open.
        if (bounds.Left < 72 || bounds.Right > Width - 72 || bounds.Top < 82)
            return true;

        if (bounds.Bottom > Height - 72)
        {
            var doorway = new Rectangle(548, Height - 88, 184, 100);
            if (!doorway.Intersects(bounds))
                return true;
        }

        foreach (var item in _furniture)
            if (item.Bounds.Intersects(bounds))
                return true;

        return false;
    }

    public string? FindNearby(Rectangle playerBounds, float range = 76f)
    {
        var doorwayCenter = new Vector2(640, 650);
        var playerCenter = new Vector2(playerBounds.Center.X, playerBounds.Center.Y);
        if (Vector2.DistanceSquared(playerCenter, doorwayCenter) <= range * range)
            return "Exit";

        string? closest = null;
        var best = range * range;
        foreach (var item in _furniture)
        {
            var x = MathHelper.Clamp(playerCenter.X, item.Bounds.Left, item.Bounds.Right);
            var y = MathHelper.Clamp(playerCenter.Y, item.Bounds.Top, item.Bounds.Bottom);
            var distance = Vector2.DistanceSquared(playerCenter, new Vector2(x, y));
            if (distance < best)
            {
                best = distance;
                closest = item.Name;
            }
        }

        return closest;
    }

    public void Draw(SpriteBatch sb, Texture2D pixel, SpriteFont font)
    {
        sb.Draw(pixel, new Rectangle(0, 0, Width, Height), new Color(48, 55, 52));
        sb.Draw(pixel, new Rectangle(72, 82, Width - 144, Height - 154), new Color(190, 166, 132));
        // Floorboard pattern.
        for (var y = 112; y < Height - 72; y += 48)
            sb.Draw(pixel, new Rectangle(74, y, Width - 148, 2), new Color(155, 132, 105));
        for (var x = 150; x < Width - 72; x += 128)
            sb.Draw(pixel, new Rectangle(x, 84, 2, Height - 160), new Color(172, 149, 120));

        // Walls and open exit.
        sb.Draw(pixel, new Rectangle(72, 72, Width - 144, 18), new Color(91, 69, 57));
        sb.Draw(pixel, new Rectangle(72, 72, 18, Height - 144), new Color(91, 69, 57));
        sb.Draw(pixel, new Rectangle(Width - 90, 72, 18, Height - 144), new Color(91, 69, 57));
        sb.Draw(pixel, new Rectangle(72, Height - 90, 476, 18), new Color(91, 69, 57));
        sb.Draw(pixel, new Rectangle(732, Height - 90, 476, 18), new Color(91, 69, 57));
        sb.Draw(pixel, new Rectangle(548, Height - 92, 184, 8), new Color(117, 79, 52));

        sb.DrawString(font, BuildingName, new Vector2(110, 108), new Color(57, 49, 42));
        sb.DrawString(font, "EXIT", new Vector2(612, 626), Color.White);

        foreach (var item in _furniture)
        {
            sb.Draw(pixel, item.Bounds, new Color(30, 30, 30, 65));
            var body = new Rectangle(item.Bounds.X, item.Bounds.Y, item.Bounds.Width, item.Bounds.Height);
            sb.Draw(pixel, body, item.Color);
            sb.Draw(pixel, new Rectangle(body.X + 5, body.Y + 5, Math.Max(8, body.Width - 10), 4), new Color(255, 255, 255, 65));
            var label = font.MeasureString(item.Name);
            sb.DrawString(font, item.Name,
                new Vector2(body.Center.X - label.X / 2f, body.Bottom + 7), new Color(48, 43, 39));
        }
    }

    private void BuildFurniture(string buildingName)
    {
        switch (buildingName)
        {
            case "Willow Creek Market":
                Add("Checkout", 520, 210, 230, 70, new Color(128, 91, 57));
                Add("Grocery shelves", 160, 210, 150, 230, new Color(174, 132, 78));
                Add("Fresh produce", 920, 210, 190, 130, new Color(112, 145, 75));
                Add("Fridge", 930, 420, 150, 100, new Color(166, 184, 188));
                break;
            case "The Little Mug Cafe":
                Add("Cafe counter", 490, 190, 300, 70, new Color(120, 75, 59));
                Add("Table", 230, 370, 130, 90, new Color(139, 91, 61));
                Add("Table", 900, 370, 130, 90, new Color(139, 91, 61));
                Add("Coffee machine", 570, 290, 120, 65, new Color(80, 88, 91));
                break;
            case "Community Clinic":
                Add("Reception desk", 470, 190, 340, 65, new Color(130, 145, 142));
                Add("Examination bed", 220, 370, 220, 95, new Color(190, 207, 205));
                Add("Medicine cabinet", 870, 330, 150, 180, new Color(208, 218, 210));
                break;
            case "Willow Creek School":
                Add("Teacher desk", 470, 180, 340, 70, new Color(139, 103, 70));
                Add("Study desk", 220, 350, 170, 80, new Color(151, 113, 76));
                Add("Study desk", 890, 350, 170, 80, new Color(151, 113, 76));
                Add("Bookshelf", 1000, 170, 120, 130, new Color(115, 82, 61));
                break;
            case "Town Hall":
                Add("Notice board", 500, 160, 280, 55, new Color(125, 91, 57));
                Add("Meeting table", 430, 340, 420, 110, new Color(142, 111, 77));
                Add("Community seats", 180, 360, 150, 75, new Color(117, 103, 88));
                break;
            case "Corner Bookshop":
                Add("Book counter", 470, 180, 340, 65, new Color(117, 78, 55));
                Add("Bookshelf", 170, 260, 150, 250, new Color(119, 78, 55));
                Add("Reading nook", 900, 350, 190, 120, new Color(133, 104, 135));
                break;
            default:
                Add("Bed", 170, 330, 250, 145, new Color(105, 126, 159));
                Add("Kitchen counter", 760, 170, 300, 75, new Color(133, 100, 74));
                Add("Fridge", 960, 300, 130, 150, new Color(174, 190, 190));
                Add("Shower", 180, 170, 150, 115, new Color(127, 171, 185));
                Add("Sofa", 540, 420, 250, 100, new Color(143, 103, 83));
                break;
        }
    }

    private void Add(string name, int x, int y, int width, int height, Color color) =>
        _furniture.Add(new Furniture(name, new Rectangle(x, y, width, height), color));
}
