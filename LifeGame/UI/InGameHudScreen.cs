#nullable enable
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LifeGame.Core;
using LifeGame.Entities;
using LifeGame.Systems;
using LifeGame.World;
using GameScreen = global::LifeGame.Core.Screen;

namespace LifeGame.UI;

public sealed class InGameHudScreen : Screen
{
#if DEBUG
    private const float AutosaveInterval = 60f;
#else
    private const float AutosaveInterval = 600f;
#endif
    private readonly CareerSystem _career;
    private readonly HomeSystem _home;
    private readonly NeighborhoodWorld _world = new();
    private readonly WorldCamera _camera = new();
    private InteriorWorld? _interior;
    private Vector2 _outsidePosition;
    private readonly List<TownNpc> _townNpcs = TownNpc.CreateDefaults();
    private readonly Texture2D _pixel;
    private Vector2 _playerPosition = new(760, 570);
    private Vector2 _facing = new(0, 1);
    private float _animationClock;
    private float _autosaveTimer;
    private float _sinceLastSave;
    private string _status = "Welcome to Willow Creek! Explore with WASD or the arrow keys.";
    private float _statusTimer = 5f;
    private Color _statusColor = Color.White;
    private KeyboardState _previousKeyboard;
    private bool _firstFrame = true;
    private const int PlayerWidth = 22;
    private const int PlayerHeight = 28;

    public InGameHudScreen(GameState state, SpriteFont font) : base(state, font)
    {
        _career = new CareerSystem(state);
        _home = new HomeSystem(state);
        _playerPosition = new Vector2(state.Player?.WorldX ?? 760f, state.Player?.WorldY ?? 570f);
        _pixel = new Texture2D(MonoGameGlobal.GraphicsDevice!, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _home.OnRentPaid += (home, amount) => ShowStatus($"Rent paid: ${amount:0} to {home.Address}", true);
        _home.OnEvicted += home => ShowStatus($"You were evicted from {home.Address}.", false);
        var viewport = MonoGameGlobal.GraphicsDevice!.Viewport;
        _camera.Follow(_playerPosition, viewport.Width, viewport.Height, NeighborhoodWorld.Width, NeighborhoodWorld.Height);
        if (State.Player is not null)
        {
            State.Player.WorldX = _playerPosition.X;
            State.Player.WorldY = _playerPosition.Y;
        }
    }

    public override void Update(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_firstFrame)
        {
            _previousKeyboard = keyboard;
            _firstFrame = false;
            return;
        }

        var previousTime = State.Time.Snapshot();
        State.Time.Update(dt);
        var gameHoursElapsed = State.Time.HoursSince(previousTime.Year, previousTime.Day, previousTime.Hour);
        if (State.Player is not null && gameHoursElapsed > 0f)
            State.Player.Needs.Tick(gameHoursElapsed);

        _career.Tick(gameHoursElapsed);
        _home.Tick();
        foreach (var npc in _townNpcs) npc.Update(dt);
        UpdateMovement(keyboard, dt);
        HandleActions(keyboard);

        _autosaveTimer += dt;
        _sinceLastSave += dt;
        if (_autosaveTimer >= AutosaveInterval)
        {
            _autosaveTimer = 0f;
            if (_sinceLastSave >= 5f && State.Player is not null)
            {
                var saved = SaveSystem.Save($"_autosave-{State.CurrentSlot}", State);
                _sinceLastSave = 0f;
                ShowStatus(saved ? "Game autosaved." : "Autosave failed. Check the console.", saved);
            }
        }

        if (_statusTimer > 0f)
        {
            _statusTimer -= dt;
            if (_statusTimer <= 0f) _status = string.Empty;
        }
        _previousKeyboard = keyboard;
    }

    private void UpdateMovement(KeyboardState keyboard, float dt)
    {
        var movement = Vector2.Zero;
        if (keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.Up)) movement.Y -= 1;
        if (keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.Down)) movement.Y += 1;
        if (keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.Left)) movement.X -= 1;
        if (keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.Right)) movement.X += 1;
        if (movement == Vector2.Zero) return;

        movement.Normalize();
        if (_interior is not null)
        {
            _facing = movement;
            MoveInside(movement, keyboard, dt);
            return;
        }
        _facing = movement;
        var running = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var displacement = movement * (running ? 245f : 150f) * dt;
        var nextX = _playerPosition + new Vector2(displacement.X, 0);
        if (IsInsideWorld(nextX) && !_world.Collides(PlayerBounds(nextX))) _playerPosition = nextX;
        var nextY = _playerPosition + new Vector2(0, displacement.Y);
        if (IsInsideWorld(nextY) && !_world.Collides(PlayerBounds(nextY))) _playerPosition = nextY;

        _animationClock += dt * (running ? 13f : 8f);
        var viewport = MonoGameGlobal.GraphicsDevice!.Viewport;
        _camera.Follow(_playerPosition, viewport.Width, viewport.Height, NeighborhoodWorld.Width, NeighborhoodWorld.Height);
        if (State.Player is not null)
        {
            State.Player.WorldX = _playerPosition.X;
            State.Player.WorldY = _playerPosition.Y;
        }
    }

    private void MoveInside(Vector2 movement, KeyboardState keyboard, float dt)
    {
        var running = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        var displacement = movement * (running ? 220f : 140f) * dt;
        var nextX = _playerPosition + new Vector2(displacement.X, 0);
        if (!InteriorCollides(nextX)) _playerPosition = nextX;
        var nextY = _playerPosition + new Vector2(0, displacement.Y);
        if (!InteriorCollides(nextY)) _playerPosition = nextY;
        _animationClock += dt * (running ? 13f : 8f);
    }

    private bool InteriorCollides(Vector2 position) =>
        _interior is null || _interior.Collides(PlayerBounds(position));

    private void EnterInterior(NeighborhoodWorld.Location location)
    {
        if (location.Name == "Your Starter Home" && State.Player?.Home is null)
        {
            ShowStatus("Rent a home first. Press H to browse homes.", false);
            return;
        }

        _outsidePosition = _playerPosition;
        _interior = new InteriorWorld(location.Name);
        _playerPosition = new Vector2(629, 520);
        _facing = new Vector2(0, 1);
        ShowStatus($"You entered {location.Name}.", true);
    }

    private void ExitInterior()
    {
        if (_interior is null) return;
        var name = _interior.BuildingName;
        _interior = null;
        _playerPosition = _outsidePosition;
        var viewport = MonoGameGlobal.GraphicsDevice!.Viewport;
        _camera.Follow(_playerPosition, viewport.Width, viewport.Height, NeighborhoodWorld.Width, NeighborhoodWorld.Height);
        ShowStatus($"You left {name}.", true);
    }

    private void InteractInside(string action)
    {
        var player = State.Player;
        if (player is null) return;
        switch (action)
        {
            case "Bed":
                player.Needs.Energy = MathHelper.Clamp(player.Needs.Energy + 55f, 0f, 100f);
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 5f, 0f, 100f);
                ShowStatus("You rested and recovered energy.", true);
                break;
            case "Shower":
                player.Needs.Hygiene = MathHelper.Clamp(player.Needs.Hygiene + 55f, 0f, 100f);
                ShowStatus("You took a refreshing shower.", true);
                break;
            case "Fridge":
            case "Fresh produce":
            case "Grocery shelves":
                if (player.Money < 8m) { ShowStatus("You need $8 for groceries.", false); return; }
                player.Money -= 8m;
                player.Needs.Hunger = MathHelper.Clamp(player.Needs.Hunger + 28f, 0f, 100f);
                ShowStatus("You prepared a quick snack. Hunger improved.", true);
                break;
            case "Checkout":
                if (player.Money < 8m) { ShowStatus("You need $8 for groceries.", false); return; }
                player.Money -= 8m;
                player.Needs.Hunger = MathHelper.Clamp(player.Needs.Hunger + 28f, 0f, 100f);
                ShowStatus("You checked out your groceries.", true);
                break;
            case "Cafe counter":
                if (player.Money < 14m) { ShowStatus("You need $14 for a cafe meal.", false); return; }
                player.Money -= 14m;
                player.Needs.Hunger = MathHelper.Clamp(player.Needs.Hunger + 42f, 0f, 100f);
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 12f, 0f, 100f);
                ShowStatus("You enjoyed a warm cafe meal.", true);
                break;
            case "Examination bed":
                if (player.Money < 20m) { ShowStatus("You need $20 for a clinic visit.", false); return; }
                player.Money -= 20m;
                player.Needs.Energy = MathHelper.Clamp(player.Needs.Energy + 15f, 0f, 100f);
                ShowStatus("Your clinic check-up is complete.", true);
                break;
            case "Study desk":
            case "Teacher desk":
                player.Skills["Logic"] = Math.Min(100, player.Skills["Logic"] + 2);
                player.Skills["Programming"] = Math.Min(100, player.Skills["Programming"] + 1);
                player.Needs.Energy = MathHelper.Clamp(player.Needs.Energy - 5f, 0f, 100f);
                ShowStatus("You studied. Logic and Programming improved.", true);
                break;
            case "Notice board":
                player.Needs.Social = MathHelper.Clamp(player.Needs.Social + 18f, 0f, 100f);
                player.Skills["Charisma"] = Math.Min(100, player.Skills["Charisma"] + 1);
                ShowStatus("You joined a community activity.", true);
                break;
            case "Reading nook":
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 22f, 0f, 100f);
                player.Skills["Creativity"] = Math.Min(100, player.Skills["Creativity"] + 2);
                ShowStatus("You read a book and found inspiration.", true);
                break;
            case "Sofa":
            case "Table":
            case "Meeting table":
            case "Community seats":
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 12f, 0f, 100f);
                player.Needs.Social = MathHelper.Clamp(player.Needs.Social + 8f, 0f, 100f);
                ShowStatus("You took a little break.", true);
                break;
            default:
                player.Skills["Handiness"] = Math.Min(100, player.Skills["Handiness"] + 1);
                ShowStatus($"You interacted with the {action.ToLowerInvariant()}.", true);
                break;
        }
    }

    private static bool IsInsideWorld(Vector2 p) =>
        p.X >= 0 && p.Y >= 0 && p.X <= NeighborhoodWorld.Width - PlayerWidth &&
        p.Y <= NeighborhoodWorld.Height - PlayerHeight;

    private static Rectangle PlayerBounds(Vector2 p) =>
        new((int)p.X, (int)p.Y, PlayerWidth, PlayerHeight);

    private void HandleActions(KeyboardState keyboard)
    {
        if (Pressed(keyboard, Keys.Escape))
        {
            if (_interior is not null) ExitInterior();
            else State.CurrentScreen = GameScreen.MainMenu;
        }
        if (Pressed(keyboard, Keys.J)) State.CurrentScreen = GameScreen.JobBoard;
        if (Pressed(keyboard, Keys.H)) State.CurrentScreen = GameScreen.HomeBoard;
        if (Pressed(keyboard, Keys.Q) && State.Player?.Job is not null)
        {
            _career.Quit();
            ShowStatus("You left your job.", true);
        }
        if (Pressed(keyboard, Keys.F5))
        {
            var slot = $"manual-{DateTime.Now:yyyyMMdd-HHmmss}";
            var saved = SaveSystem.Save(slot, State);
            _sinceLastSave = 0f;
            ShowStatus(saved ? $"Saved game: {slot}" : "Save failed. Check the console.", saved);
        }
        if (Pressed(keyboard, Keys.E))
        {
            if (_interior is not null)
            {
                var action = _interior.FindNearby(PlayerBounds(_playerPosition));
                if (action == "Exit") ExitInterior();
                else if (action is not null) InteractInside(action);
                else ShowStatus("Move closer to furniture or the exit to interact.", false);
                return;
            }

            var npc = FindNearbyNpc();
            if (npc is not null)
            {
                var player = State.Player;
                var score = Math.Min(100, player!.Relationships.GetValueOrDefault(npc.Name, 0) + 2);
                player.Relationships[npc.Name] = score;
                player.Needs.Social = MathHelper.Clamp(player.Needs.Social + 8f, 0f, 100f);
                var relationship = score >= 50 ? "Friend" : score >= 15 ? "Acquaintance" : "Getting to know each other";
                ShowStatus($"You chatted with {npc.Name}. Relationship: {relationship} ({score}/100).", true);
                return;
            }

            var location = _world.FindNearby(PlayerBounds(_playerPosition));
            if (location is null)
                ShowStatus("There is no person or place nearby to interact with.", false);
            else if (location.Name != "Willow Creek Park")
                EnterInterior(location);
            else
                InteractWith(location);
        }
    }

    private TownNpc? FindNearbyNpc()
    {
        var center = new Vector2(_playerPosition.X + PlayerWidth / 2f, _playerPosition.Y + PlayerHeight / 2f);
        TownNpc? closest = null;
        var bestDistance = 72f * 72f;
        foreach (var npc in _townNpcs)
        {
            var distance = Vector2.DistanceSquared(center, npc.Position + new Vector2(10, 20));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                closest = npc;
            }
        }
        return closest;
    }

    private void InteractWith(NeighborhoodWorld.Location location)
    {
        var player = State.Player;
        if (player is null) return;

        switch (location.Name)
        {
            case "Willow Creek Market":
                if (player.Money < 8m) { ShowStatus("You need $8 to buy groceries.", false); return; }
                player.Money -= 8m;
                player.Needs.Hunger = MathHelper.Clamp(player.Needs.Hunger + 22f, 0f, 100f);
                ShowStatus("You bought a snack and some groceries. Hunger improved.", true);
                break;

            case "The Little Mug Cafe":
                if (player.Money < 14m) { ShowStatus("You need $14 for a cafe meal.", false); return; }
                player.Money -= 14m;
                player.Needs.Hunger = MathHelper.Clamp(player.Needs.Hunger + 42f, 0f, 100f);
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 12f, 0f, 100f);
                ShowStatus("A warm meal at The Little Mug Cafe. You feel better.", true);
                break;

            case "Community Clinic":
                if (player.Money < 20m) { ShowStatus("You need $20 for a clinic visit.", false); return; }
                player.Money -= 20m;
                player.Needs.Hygiene = MathHelper.Clamp(player.Needs.Hygiene + 35f, 0f, 100f);
                player.Needs.Energy = MathHelper.Clamp(player.Needs.Energy + 10f, 0f, 100f);
                ShowStatus("You had a check-up and feel refreshed.", true);
                break;

            case "Willow Creek School":
                player.Skills["Logic"] = Math.Min(100, player.Skills["Logic"] + 1);
                player.Skills["Programming"] = Math.Min(100, player.Skills["Programming"] + 1);
                player.Needs.Energy = MathHelper.Clamp(player.Needs.Energy - 5f, 0f, 100f);
                ShowStatus("You attended a study session. Logic and Programming improved.", true);
                break;

            case "Willow Creek Park":
                player.Needs.Social = MathHelper.Clamp(player.Needs.Social + 18f, 0f, 100f);
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 25f, 0f, 100f);
                ShowStatus("You enjoyed some fresh air at the park.", true);
                break;

            case "Town Hall":
                player.Needs.Social = MathHelper.Clamp(player.Needs.Social + 25f, 0f, 100f);
                player.Skills["Charisma"] = Math.Min(100, player.Skills["Charisma"] + 1);
                ShowStatus("You joined a community gathering and met new people.", true);
                break;

            case "Corner Bookshop":
                player.Needs.Fun = MathHelper.Clamp(player.Needs.Fun + 18f, 0f, 100f);
                player.Skills["Creativity"] = Math.Min(100, player.Skills["Creativity"] + 1);
                ShowStatus("You spent time reading and found creative inspiration.", true);
                break;

            case "Your Starter Home":
                if (player.Home is null)
                {
                    ShowStatus("You need to rent a home first. Press H to browse homes.", false);
                    return;
                }
                player.Needs.Energy = MathHelper.Clamp(player.Needs.Energy + 50f, 0f, 100f);
                player.Needs.Hygiene = MathHelper.Clamp(player.Needs.Hygiene + 20f, 0f, 100f);
                player.Needs.Hunger = MathHelper.Clamp(player.Needs.Hunger - 5f, 0f, 100f);
                ShowStatus("You rested at home. Energy and hygiene improved.", true);
                break;

            default:
                ShowStatus(location.Description, true);
                break;
        }
    }

    private bool Pressed(KeyboardState current, Keys key) =>
        current.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);

    private void ShowStatus(string message, bool success)
    {
        _status = message;
        _statusColor = success ? Color.White : Color.OrangeRed;
        _statusTimer = 4f;
    }

    public override void Draw(SpriteBatch spriteBatch, GraphicsDevice gd)
    {
        if (_interior is not null)
        {
            gd.Clear(new Color(48, 55, 52));
            _interior.Draw(spriteBatch, _pixel, Font);
        }
        else
        {
            gd.Clear(new Color(89, 133, 91));
            _world.Draw(spriteBatch, _pixel, Font, _camera.Position);
            var playerCenter = new Vector2(_playerPosition.X + PlayerWidth / 2f, _playerPosition.Y + PlayerHeight / 2f);
            foreach (var npc in _townNpcs)
                npc.Draw(spriteBatch, _pixel, Font, _camera.Position, npc.IsNear(playerCenter, 145f));
        }
        DrawPlayer(spriteBatch);
        DrawInterface(spriteBatch, gd);
    }

    private void DrawPlayer(SpriteBatch sb)
    {
        var offset = _interior is null ? _camera.Position : Vector2.Zero;
        var x = (int)(_playerPosition.X - offset.X);
        var y = (int)(_playerPosition.Y - offset.Y);
        var bob = (int)(Math.Sin(_animationClock) * 1.5f);
        sb.Draw(_pixel, new Rectangle(x + 2, y + 23, 20, 6), new Color(35, 43, 38, 110));
        sb.Draw(_pixel, new Rectangle(x + 5, y + 8 + bob, 12, 14), new Color(55, 104, 173));
        sb.Draw(_pixel, new Rectangle(x + 6, y + bob, 10, 10), new Color(224, 174, 133));
        sb.Draw(_pixel, new Rectangle(x + 4, y + 20, 7, 8), new Color(54, 51, 69));
        sb.Draw(_pixel, new Rectangle(x + 12, y + 20, 7, 8), new Color(54, 51, 69));
        var eye = new Vector2(x + 11, y + 5 + bob) + _facing * 3f;
        sb.Draw(_pixel, new Rectangle((int)eye.X, (int)eye.Y, 3, 3), Color.White);
    }

    private void DrawInterface(SpriteBatch sb, GraphicsDevice gd)
    {
        var player = State.Player;
        DrawPanel(sb, new Rectangle(14, 14, 390, 94), new Color(24, 34, 39, 225));
        sb.DrawString(Font, _interior is null ? "LIFE.EXE  /  WILLOW CREEK" : "LIFE.EXE  /  " + _interior.BuildingName.ToUpperInvariant(), new Vector2(28, 25), Color.White);
        sb.DrawString(Font, $"{player?.Name ?? "Player"}   •   {State.Time.Display()}", new Vector2(28, 53), Color.LightGreen);
        sb.DrawString(Font, $"Wallet: ${player?.Money ?? 0:0}", new Vector2(28, 79), Color.Wheat);

        DrawPanel(sb, new Rectangle(gd.Viewport.Width - 236, 14, 222, 190), new Color(24, 34, 39, 225));
        sb.DrawString(Font, "YOUR NEEDS", new Vector2(gd.Viewport.Width - 220, 25), Color.White);
        if (player is not null)
        {
            DrawNeed(sb, "Hunger", player.Needs.Hunger, 58, Color.Orange, gd.Viewport.Width - 220);
            DrawNeed(sb, "Energy", player.Needs.Energy, 84, Color.Cyan, gd.Viewport.Width - 220);
            DrawNeed(sb, "Hygiene", player.Needs.Hygiene, 110, Color.MediumPurple, gd.Viewport.Width - 220);
            DrawNeed(sb, "Social", player.Needs.Social, 136, Color.HotPink, gd.Viewport.Width - 220);
            DrawNeed(sb, "Fun", player.Needs.Fun, 162, Color.Yellow, gd.Viewport.Width - 220);
        }

        DrawPanel(sb, new Rectangle(14, gd.Viewport.Height - 74, gd.Viewport.Width - 28, 60), new Color(24, 34, 39, 220));
        var controls = _interior is null
            ? "WASD / Arrows: Move    Shift: Run    E: Enter / Interact    J: Jobs    H: Homes    F5: Save    Esc: Menu"
            : "WASD / Arrows: Move    Shift: Run    E: Use furniture / Exit    Esc: Leave building";
        sb.DrawString(Font, controls, new Vector2(28, gd.Viewport.Height - 62), Color.White);
        if (player is not null)
        {
            var jobText = player.Job is null ? "No job" : $"{player.Job.Career.Title} · {player.Job.Rank}";
            var homeText = player.Home is null ? "No home" : player.Home.Address;
            sb.DrawString(Font, $"{jobText}     |     {homeText}", new Vector2(28, gd.Viewport.Height - 36), Color.LightGreen);
        }

        if (!string.IsNullOrWhiteSpace(_status))
        {
            var statusWidth = Math.Min(gd.Viewport.Width - 40, Math.Max(360, (int)Font.MeasureString(_status).X + 32));
            var statusX = (gd.Viewport.Width - statusWidth) / 2;
            DrawPanel(sb, new Rectangle(statusX, 118, statusWidth, 42), new Color(24, 34, 39, 225));
            sb.DrawString(Font, _status, new Vector2(statusX + 16, 130), _statusColor);
        }

        if (_interior is not null)
        {
            var action = _interior.FindNearby(PlayerBounds(_playerPosition));
            if (action is not null)
                sb.DrawString(Font, action == "Exit" ? "E  Leave building" : "E  Use " + action,
                    new Vector2(gd.Viewport.Width / 2f - 90, gd.Viewport.Height - 112), Color.Wheat);
        }
        else
        {
            var nearbyNpc = FindNearbyNpc();
            if (nearbyNpc is not null)
                sb.DrawString(Font, $"E  Talk to {nearbyNpc.Name}", new Vector2(gd.Viewport.Width / 2f - 90, gd.Viewport.Height - 112), Color.Wheat);
            else
            {
                var nearby = _world.FindNearby(PlayerBounds(_playerPosition));
                if (nearby is not null)
                    sb.DrawString(Font, $"E  Enter {nearby.Name}", new Vector2(gd.Viewport.Width / 2f - 90, gd.Viewport.Height - 112), Color.Wheat);
            }
        }
    }

    private void DrawNeed(SpriteBatch sb, string label, float rawValue, int y, Color color, int x)
    {
        var value = MathHelper.Clamp(rawValue, 0f, 100f);
        sb.DrawString(Font, label, new Vector2(x, y), Color.LightGray);
        sb.Draw(_pixel, new Rectangle(x + 82, y + 4, 105, 10), new Color(70, 76, 78));
        sb.Draw(_pixel, new Rectangle(x + 82, y + 4, (int)(105 * value / 100f), 10), color);
    }

    private void DrawPanel(SpriteBatch sb, Rectangle bounds, Color color) =>
        sb.Draw(_pixel, bounds, color);
}