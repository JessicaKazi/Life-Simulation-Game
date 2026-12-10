using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using LifeGame.Core;
using LifeGame.UI;
using GameScreen = global::LifeGame.Core.Screen;

namespace LifeGame;

public class LifeGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private SpriteFont _font = null!;
    private readonly GameState _state = new();
    private global::LifeGame.UI.Screen _screen = null!;
    private Texture2D[] _menuButtons = null!;
    private Texture2D _backButton = null!;
    private Mp4Background? _menuBackground;
    private string? _menuBackgroundError;
    private Texture2D _menuLogo = null!;

    public LifeGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _font = Content.Load<SpriteFont>("DefaultFont");

        MonoGameGlobal.GraphicsDevice = GraphicsDevice;

        _menuButtons = new[]
        {
            Content.Load<Texture2D>("UI/MainMenu/new_game_button_home_menu"),
            Content.Load<Texture2D>("UI/MainMenu/continue_button_home_menu"),
            Content.Load<Texture2D>("UI/MainMenu/load_game_button_home_menu"),
            Content.Load<Texture2D>("UI/MainMenu/settings_icon_home_menu"),
            Content.Load<Texture2D>("UI/MainMenu/credit_button_home_menu"),
            Content.Load<Texture2D>("UI/MainMenu/exit_button_home_menu"),
        };

        _backButton = Content.Load<Texture2D>("UI/MainMenu/back_button_ui");
        string mp4Path = System.IO.Path.Combine(
            AppContext.BaseDirectory,
            "Content",
            "UI",
            "MainMenu",
            "background_screen_main_menu.mp4"
        );

        try
        {
            _menuBackground = Mp4Background.Create(GraphicsDevice, mp4Path);
        }
        catch (InvalidOperationException exception)
        {
            _menuBackgroundError = exception.Message;
        }

        _menuLogo = Content.Load<Texture2D>("UI/MainMenu/game_logo");

        _screen = new MainMenuScreen(_state, _font, _menuButtons, _backButton, _menuBackground, _menuLogo, _menuBackgroundError);
    }

    protected override void Update(GameTime gameTime)
    {
        _screen.Update(gameTime);

        var desired = _state.CurrentScreen;
        var needsSwitch =
            (desired == GameScreen.MainMenu          && _screen is not MainMenuScreen) ||
            (desired == GameScreen.CharacterCreation && _screen is not CharacterCreationScreen) ||
            (desired == GameScreen.LoadGame          && _screen is not LoadGameScreen) ||
            (desired == GameScreen.InGame            && _screen is not InGameHudScreen) ||
            (desired == GameScreen.JobBoard          && _screen is not JobBoardScreen) ||
            (desired == GameScreen.HomeBoard         && _screen is not HomeBoardScreen);

        if (needsSwitch)
        {
            _screen = desired switch
            {
                GameScreen.MainMenu => new MainMenuScreen(_state, _font, _menuButtons, _backButton, _menuBackground, _menuLogo, _menuBackgroundError),
                GameScreen.CharacterCreation => new CharacterCreationScreen(_state, _font),
                GameScreen.LoadGame          => new LoadGameScreen(_state, _font),
                GameScreen.InGame            => new InGameHudScreen(_state, _font),
                GameScreen.JobBoard          => new JobBoardScreen(_state, _font),
                GameScreen.HomeBoard         => new HomeBoardScreen(_state, _font),
                _                        => _screen
            };
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _screen.Draw(_spriteBatch, GraphicsDevice);
        _spriteBatch.End();

        base.Draw(gameTime);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _menuBackground?.Dispose();
            _spriteBatch?.Dispose();
        }

        base.Dispose(disposing);
    }
}