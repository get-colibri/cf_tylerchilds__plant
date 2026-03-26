using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Jint;
using System;
using System.IO;

namespace PlanT
{
    public class PlanTGame : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private Engine _js;
        private SceneRenderer _renderer;
        private JsBridge _bridge;
        private FileSystemWatcher _watcher;
        private bool _reloadPending = false;
        private readonly string _scriptsPath;
        private FmodBridge _fmod;

        public PlanTGame()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
            _scriptsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "elves");
        }

        protected override void Initialize()
        {
            _graphics.PreferredBackBufferWidth = 1280;
            _graphics.PreferredBackBufferHeight = 720;
            _graphics.ApplyChanges();

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _renderer = new SceneRenderer(GraphicsDevice, _spriteBatch, Content);
            _bridge = new JsBridge(_renderer);

            _fmod = new FmodBridge();
            _fmod.Init();

            BootJS();
            WatchScripts();
        }

        private void BootJS()
        {
            try
            {
                _js = new Engine(opts => opts
                    .LimitRecursion(64)
                );

                _bridge.Register(_js, _fmod);

                var scripts = new[] { "kernel.js", "player1.js", "player2.js", "main.js" };
                foreach (var file in scripts)
                {
                    var code = File.ReadAllText(Path.Combine(_scriptsPath, file));
                    _js.Execute(code);
                }

                Console.WriteLine("[PlanT] JS booted.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PlanT] JS boot error: {ex.Message}");
            }
        }

        private void ReloadJS()
        {
            Console.WriteLine("[PlanT] Hot-reloading scripts...");
            _renderer.PreserveState();
            BootJS();
        }

        private void WatchScripts()
        {
            _watcher = new FileSystemWatcher(_scriptsPath, "*.js")
            {
                NotifyFilter = NotifyFilters.LastWrite,
                EnableRaisingEvents = true,
                IncludeSubdirectories = false
            };

            _watcher.Changed += (_, _) => _reloadPending = true;
        }

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed ||
                Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            if (_reloadPending)
            {
                _reloadPending = false;
                ReloadJS();
            }

            try
            {
                var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
                _js.Invoke("__plant_update", dt);
                _fmod.Update();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PlanT] update error: {ex.Message}");
            }

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            try
            {
                _js.Invoke("__plant_draw");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PlanT] draw error: {ex.Message}");
            }

            _renderer.Flush(_spriteBatch);

            base.Draw(gameTime);
        }

        protected override void UnloadContent()
        {
            _watcher?.Dispose();
            base.UnloadContent();
            _fmod.Dispose();
        }
    }
}
