
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using LifeGame.Core;
using GameScreen = global::LifeGame.Core.Screen;

namespace LifeGame.UI;

public class MainMenuScreen : Screen
{
    private enum MenuPage
    {
        Main,
        Settings,
        Credits
    }
    private readonly Mp4Background? _background;
    private readonly string? _backgroundError;
    private readonly Texture2D _logo;
    private readonly Texture2D[] _buttons;
    private readonly Texture2D _backButton;

    private readonly string[] _buttonNames =
    {
        "New Game",
        "Continue",
        "Load Game",
        "Settings",
        "Credits",
        "Exit"
    };

    private MenuPage _page = MenuPage.Main;

    private int _selected;
    private bool _hasSaves;

    private KeyboardState _previousKeyboard;
    private MouseState _previousMouse;
    private bool _firstFrame = true;

    private string _message = "";
    private float _messageTimer;

    public MainMenuScreen(
    GameState state,
    SpriteFont font,
    Texture2D[] buttons,
    Texture2D backButton,
    Mp4Background? background,
    Texture2D logo,
    string? backgroundError = null
) : base(state, font)
{
    if (buttons == null || buttons.Length != 6)
        throw new ArgumentException(
            "The main menu requires six button textures."
        );

    _buttons = buttons;
    _backButton = backButton;
    _background = background;
    _logo = logo;
    _backgroundError = backgroundError;

    RefreshSaves();
}

    private void RefreshSaves()
    {
        _hasSaves = SaveSystem.ListSlots().Count > 0;

        if (_selected == 1 && !_hasSaves)
            _selected = 0;
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _background?.Update();

        if (_messageTimer > 0)
        {
            _messageTimer -= dt;

            if (_messageTimer <= 0)
                _message = "";
        }

        KeyboardState keyboard = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();

        if (_firstFrame)
        {
            _previousKeyboard = keyboard;
            _previousMouse = mouse;
            _firstFrame = false;
            return;
        }

        if (_page != MenuPage.Main)
        {
            UpdateSubPage(keyboard, mouse);
        }
        else
        {
            UpdateMainMenu(keyboard, mouse);
        }

        _previousKeyboard = keyboard;
        _previousMouse = mouse;
    }

    private void UpdateMainMenu(
        KeyboardState keyboard,
        MouseState mouse
    )
    {
        if (Pressed(keyboard, Keys.Down))
            _selected = (_selected + 1) % 6;

        if (Pressed(keyboard, Keys.Up))
            _selected = (_selected - 1 + 6) % 6;

        if (Pressed(keyboard, Keys.Right))
            _selected = (_selected + 3) % 6;

        if (Pressed(keyboard, Keys.Left))
            _selected = (_selected - 3 + 6) % 6;

        Rectangle[] bounds = GetButtonBounds();

        for (int i = 0; i < bounds.Length; i++)
        {
            if (bounds[i].Contains(mouse.Position))
                _selected = i;
        }

        if (Pressed(mouse))
            ActivateButton(_selected);

        if (Pressed(keyboard, Keys.Enter) ||
            Pressed(keyboard, Keys.Space))
        {
            ActivateButton(_selected);
        }
    }

    private void UpdateSubPage(
        KeyboardState keyboard,
        MouseState mouse
    )
    {
        Rectangle backBounds = GetBackBounds();

        if (backBounds.Contains(mouse.Position) &&
            Pressed(mouse))
        {
            _page = MenuPage.Main;
            _message = "";
        }

        if (Pressed(keyboard, Keys.Escape))
        {
            _page = MenuPage.Main;
            _message = "";
        }
    }

    private void ActivateButton(int index)
    {
        switch (index)
        {
            case 0:
                State.ResetToNewGame();
                break;

            case 1:
                ContinueGame();
                break;

            case 2:
                State.CurrentScreen = GameScreen.LoadGame;
                break;

            case 3:
                _page = MenuPage.Settings;
                break;

            case 4:
                _page = MenuPage.Credits;
                break;

            case 5:
                Environment.Exit(0);
                break;
        }
    }

    private void ContinueGame()
    {
        List<string> slots = SaveSystem.ListSlots();

        if (slots.Count == 0)
        {
            ShowMessage("No saved games available.");
            return;
        }

        // Try the newest save first. If it is damaged,
        // try the next available save.
        foreach (string slot in slots)
        {
            LoadResult result = SaveSystem.Load(slot, State);

            if (result == LoadResult.Success)
                return;
        }

        ShowMessage("No valid saved games could be loaded.");
    }

    private void ShowMessage(string message)
    {
        _message = message;
        _messageTimer = 3f;
    }

    private bool Pressed(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) &&
               !_previousKeyboard.IsKeyDown(key);
    }

    private bool Pressed(MouseState mouse)
    {
        return mouse.LeftButton == ButtonState.Pressed &&
               _previousMouse.LeftButton == ButtonState.Released;
    }

    private Rectangle[] GetButtonBounds()
    {
        int screenWidth = StateViewportWidth;
        int screenHeight = StateViewportHeight;

        float scale = Math.Min(
            1.15f,
            Math.Min(
                (screenWidth - 80f) / 548f,
                (screenHeight - 240f) / 325f
            )
        );

        scale = Math.Max(0.45f, scale);

        int width = (int)(254 * scale);
        int height = (int)(95 * scale);
        int gapX = (int)(40 * scale);
        int gapY = (int)(20 * scale);

        int totalWidth = width * 2 + gapX;
        int totalHeight = height * 3 + gapY * 2;

        int startX = (screenWidth - totalWidth) / 2;
        int startY = Math.Max(
            (int)(190 * scale),
            (screenHeight - totalHeight) / 2 + (int)(35 * scale)
        );

        Rectangle[] bounds = new Rectangle[6];

        for (int i = 0; i < 6; i++)
        {
            int column = i % 2;
            int row = i / 2;

            bounds[i] = new Rectangle(
                startX + column * (width + gapX),
                startY + row * (height + gapY),
                width,
                height
            );
        }

        return bounds;
    }

    private Rectangle GetBackBounds()
    {
        float scale = Math.Min(
            1f,
            Math.Min(
                StateViewportWidth / 1280f,
                StateViewportHeight / 720f
            )
        );

        int width = (int)(168 * scale);
        int height = (int)(72 * scale);

        return new Rectangle(
            30,
            25,
            width,
            height
        );
    }

    private int StateViewportWidth =>
        MonoGameGlobal.GraphicsDevice!.Viewport.Width;

    private int StateViewportHeight =>
        MonoGameGlobal.GraphicsDevice!.Viewport.Height;

    public override void Draw(
        SpriteBatch spriteBatch,
        GraphicsDevice gd
    )
    {
        gd.Clear(new Color(24, 28, 42));

        Texture2D? videoFrame = _background?.Frame;
        if (videoFrame != null)
        {
            spriteBatch.Draw(
                videoFrame,
                gd.Viewport.Bounds,
                Color.White
            );
        }
        if ((_background?.ErrorMessage ?? _backgroundError) is string videoError)
        {
            spriteBatch.DrawString(
                Font,
                videoError,
                new Vector2(20, gd.Viewport.Height - 40),
                Color.OrangeRed
            );
        }

        if (_page == MenuPage.Main)
            DrawMainMenu(spriteBatch, gd);
        else
            DrawSubPage(spriteBatch, gd);
    }

    private void DrawMainMenu(
        SpriteBatch spriteBatch,
        GraphicsDevice gd
    )
    {
        float logoScale = Math.Min(
            0.55f,
            Math.Min(
                (gd.Viewport.Width - 80f) / _logo.Width,
                150f / _logo.Height
            )
        );

        logoScale = Math.Max(0.25f, logoScale);

        int logoWidth = (int)(_logo.Width * logoScale);
        int logoHeight = (int)(_logo.Height * logoScale);

        spriteBatch.Draw(
            _logo,
            new Rectangle(
                (gd.Viewport.Width - logoWidth) / 2,
                55,
                logoWidth,
                logoHeight
            ),
            Color.White
        );

        Rectangle[] bounds = GetButtonBounds();

        MouseState mouse = Mouse.GetState();

        for (int i = 0; i < _buttons.Length; i++)
        {
            bool hovered = bounds[i].Contains(mouse.Position);
            bool disabled = i == 1 && !_hasSaves;

            Color tint = disabled
                ? Color.Gray * 0.45f
                : hovered
                    ? Color.LightGoldenrodYellow
                    : Color.White;

            Rectangle destination = bounds[i];

            if (hovered && !disabled)
            {
                destination.Inflate(3, 3);
            }

            spriteBatch.Draw(
                _buttons[i],
                destination,
                tint
            );
        }

        if (!_hasSaves)
        {
            Vector2 position = new(
                gd.Viewport.Width / 2f - 90,
                gd.Viewport.Height - 65
            );

            spriteBatch.DrawString(
                Font,
                "No saved game found",
                position,
                Color.LightGray
            );
        }

        if (!string.IsNullOrEmpty(_message))
        {
            Vector2 size = Font.MeasureString(_message);

            spriteBatch.DrawString(
                Font,
                _message,
                new Vector2(
                    (gd.Viewport.Width - size.X) / 2f,
                    gd.Viewport.Height - 35
                ),
                Color.Orange
            );
        }
    }

    private void DrawSubPage(
        SpriteBatch spriteBatch,
        GraphicsDevice gd
    )
    {
        spriteBatch.Draw(
            _backButton,
            GetBackBounds(),
            Color.White
        );

        string heading = _page == MenuPage.Settings
            ? "SETTINGS"
            : "CREDITS";

        Vector2 headingSize = Font.MeasureString(heading);

        spriteBatch.DrawString(
            Font,
            heading,
            new Vector2(
                (gd.Viewport.Width - headingSize.X) / 2f,
                130
            ),
            Color.White
        );

        if (_page == MenuPage.Settings)
        {
            DrawCenteredText(
                spriteBatch,
                gd,
                "Settings options will be added here."
            );
        }
        else
        {
            DrawCenteredText(
                spriteBatch,
                gd,
                "LIFE.EXE\n\nCreated by Jessica Kazi Kapila\n\nThank you for playing!"
            );
        }

        DrawCenteredText(
            spriteBatch,
            gd,
            "Press ESC to return"
        );
    }

    private void DrawCenteredText(
        SpriteBatch spriteBatch,
        GraphicsDevice gd,
        string text
    )
    {
        Vector2 size = Font.MeasureString(text);

        spriteBatch.DrawString(
            Font,
            text,
            new Vector2(
                (gd.Viewport.Width - size.X) / 2f,
                gd.Viewport.Height / 2f
            ),
            Color.LightGray
        );
    }
}

public sealed class Mp4Background : IDisposable
{
    private const int FrameWidth = 1280;
    private const int FrameHeight = 720;

    private readonly Process _process;
    private readonly Texture2D _frame;
    private readonly object _frameLock = new();
    private byte[] _decodePixels = new byte[FrameWidth * FrameHeight * 4];
    private byte[] _pendingPixels = new byte[FrameWidth * FrameHeight * 4];
    private readonly Stream _output;
    private readonly Task _decoderTask;
    private bool _frameReady;
    private bool _hasFrame;
    private volatile bool _disposed;
    private string? _errorMessage;

    public Texture2D? Frame
    {
        get
        {
            lock (_frameLock)
                return _hasFrame ? _frame : null;
        }
    }

    public string? ErrorMessage
    {
        get
        {
            lock (_frameLock)
                return _errorMessage;
        }
    }

    private Mp4Background(GraphicsDevice graphicsDevice, string mp4Path)
    {
        _frame = new Texture2D(graphicsDevice, FrameWidth, FrameHeight, false, SurfaceFormat.Color);

        ProcessStartInfo startInfo = new("ffmpeg")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.ArgumentList.Add("-nostdin");
        startInfo.ArgumentList.Add("-loglevel");
        startInfo.ArgumentList.Add("error");
        startInfo.ArgumentList.Add("-re");
        startInfo.ArgumentList.Add("-stream_loop");
        startInfo.ArgumentList.Add("-1");
        startInfo.ArgumentList.Add("-i");
        startInfo.ArgumentList.Add(mp4Path);
        startInfo.ArgumentList.Add("-vf");
        startInfo.ArgumentList.Add("scale=1280:720:force_original_aspect_ratio=increase,crop=1280:720");
        startInfo.ArgumentList.Add("-r");
        startInfo.ArgumentList.Add("24");
        startInfo.ArgumentList.Add("-an");
        startInfo.ArgumentList.Add("-sn");
        startInfo.ArgumentList.Add("-f");
        startInfo.ArgumentList.Add("rawvideo");
        startInfo.ArgumentList.Add("-pix_fmt");
        startInfo.ArgumentList.Add("rgba");
        startInfo.ArgumentList.Add("pipe:1");

        try
        {
            _process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Could not start ffmpeg.");
        }
        catch
        {
            _frame.Dispose();
            throw;
        }

        _process.ErrorDataReceived += (_, eventArgs) =>
        {
            if (!string.IsNullOrWhiteSpace(eventArgs.Data))
            {
                lock (_frameLock)
                    _errorMessage = eventArgs.Data;
            }
        };
        _process.BeginErrorReadLine();
        _output = _process.StandardOutput.BaseStream;
        _decoderTask = Task.Run(DecodeFrames);
    }

    public static Mp4Background Create(GraphicsDevice graphicsDevice, string mp4Path)
    {
        if (!File.Exists(mp4Path))
            throw new FileNotFoundException("The menu background video was not found.", mp4Path);

        try
        {
            return new Mp4Background(graphicsDevice, mp4Path);
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException(
                "Could not start FFmpeg. Install FFmpeg and ensure it is available on PATH.",
                exception
            );
        }
    }

    public void Update()
    {
        lock (_frameLock)
        {
            if (!_frameReady)
                return;

            _frame.SetData(_pendingPixels);
            _frameReady = false;
            _hasFrame = true;
        }
    }

    private void DecodeFrames()
    {
        try
        {
            while (!_disposed)
            {
                _output.ReadExactly(_decodePixels);

                lock (_frameLock)
                {
                    (_decodePixels, _pendingPixels) = (_pendingPixels, _decodePixels);
                    _frameReady = true;
                }
            }
        }
        catch (IOException exception)
        {
            lock (_frameLock)
            {
                if (!_disposed)
                {
                    _errorMessage = $"FFmpeg could not decode the menu video: {exception.Message}";
                }
            }
        }
    }

    public void Dispose()
    {
        lock (_frameLock)
        {
            if (_disposed)
                return;

            _disposed = true;
        }

        if (!_process.HasExited)
            _process.Kill(entireProcessTree: true);

        _decoderTask.Wait(TimeSpan.FromSeconds(2));
        _output.Dispose();
        _process.Dispose();
        _frame.Dispose();
    }
}
