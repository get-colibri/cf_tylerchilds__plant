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
        private FmodBridge _fmod;
        private FileSystemWatcher _watcher;
        private bool _reloadPending = false;

        // Output dir — where compiled scripts live at runtime
        private readonly string _scriptsPath;
        // Source dir — where you edit scripts, watched for hot-reload
        private readonly string _scriptsSourcePath;

        private readonly string[] _scriptOrder = {
            "kernel.js", "player1.js", "player2.js", "main.js"
        };

        public PlanTGame()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;

            _scriptsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "elves");
            _scriptsSourcePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "elves");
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

            _fmod = new FmodBridge();
            _fmod.Init();

            _bridge = new JsBridge(_renderer);

            BootJS();
            WatchScripts();
        }

        private void BootJS()
        {
            try
            {
                _js = new Engine(opts => opts.LimitRecursion(64));
                _bridge.Register(_js, _fmod);

                foreach (var file in _scriptOrder)
                {
                    var path = Path.Combine(_scriptsPath, file);
                    if (!File.Exists(path))
                    {
                        Console.WriteLine($"[PlanT] Skipping missing script: {file}");
                        continue;
                    }
                    _js.Execute(File.ReadAllText(path));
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

            // Sync source → output before re-executing
            if (Directory.Exists(_scriptsSourcePath))
            {
                foreach (var f in Directory.GetFiles(_scriptsSourcePath, "*.js"))
                {
                    var dest = Path.Combine(_scriptsPath, Path.GetFileName(f));
                    File.Copy(f, dest, overwrite: true);
                }
            }

            _renderer.PreserveState();
            BootJS();
        }

        private void WatchScripts()
        {
            if (!Directory.Exists(_scriptsSourcePath))
            {
                Console.WriteLine("[PlanT] No source elves/ found, hot-reload disabled.");
                return;
            }

            _watcher = new FileSystemWatcher(_scriptsSourcePath, "*.js")
            {
                NotifyFilter = NotifyFilters.LastWrite,
                EnableRaisingEvents = true,
                IncludeSubdirectories = false
            };

            _watcher.Changed += (_, _) => _reloadPending = true;
            Console.WriteLine("[PlanT] Hot-reload watching elves/");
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

            _fmod.Update();

            try
            {
                var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
                _js.Invoke("__plant_update", dt);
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
            _fmod?.Dispose();
            base.UnloadContent();
        }
    }
}
