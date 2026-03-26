using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace PlanT
{
    public enum DrawCommandType { Sprite, Rect, Text }

    public record DrawCommand(
        DrawCommandType Type,
        string Id,
        float X, float Y,
        float W, float H,
        Color Color,
        string Content = ""   // for text
    );

    /// <summary>
    /// Holds the current frame's draw queue.
    /// JS populates it via JsBridge during __plant_draw.
    /// Flush() issues all MonoGame calls.
    /// PreserveState() snapshots state across hot-reloads.
    /// </summary>
    public class SceneRenderer
    {
        private readonly GraphicsDevice _gd;
        private readonly ContentManager _content;
        private Texture2D _pixel;
        private SpriteFont _font;

        // Current frame queue — JS writes, Flush reads
        private readonly List<DrawCommand> _queue = new();

        // Last frame snapshot for diffing (future optimisation)
        private readonly Dictionary<string, DrawCommand> _lastFrame = new();

        // Preserved state across hot-reloads
        private readonly Dictionary<string, object> _preserved = new();

        public SceneRenderer(GraphicsDevice gd, SpriteBatch _, ContentManager content)
        {
            _gd = gd;
            _content = content;

            // 1x1 white pixel — foundation for all rect/sprite tinting
            _pixel = new Texture2D(gd, 1, 1);
            _pixel.SetData(new[] { Color.White });

            // Try to load a default font — optional, won't crash if absent
            try { _font = content.Load<SpriteFont>("DefaultFont"); }
            catch { _font = null; }
        }

        // --- Queue API (called from JsBridge) ---

        public void QueueSprite(string id, float x, float y, float w, float h, Color color)
        {
            // TODO: swap _pixel for a real texture lookup by id
            _queue.Add(new DrawCommand(DrawCommandType.Sprite, id, x, y, w, h, color));
        }

        public void QueueRect(string id, float x, float y, float w, float h, Color color)
        {
            _queue.Add(new DrawCommand(DrawCommandType.Rect, id, x, y, w, h, color));
        }

        public void QueueText(string id, float x, float y, string content, Color color)
        {
            _queue.Add(new DrawCommand(DrawCommandType.Text, id, x, y, 0, 0, color, content));
        }

        // --- Flush (called from Game.Draw) ---

        public void Flush(SpriteBatch sb)
        {
            if (_queue.Count == 0) return;

            sb.Begin(samplerState: SamplerState.PointClamp);

            foreach (var cmd in _queue)
            {
                switch (cmd.Type)
                {
                    case DrawCommandType.Sprite:
                    case DrawCommandType.Rect:
                        sb.Draw(_pixel,
                            new Rectangle((int)cmd.X, (int)cmd.Y, (int)cmd.W, (int)cmd.H),
                            cmd.Color);
                        break;

                    case DrawCommandType.Text:
                        if (_font != null)
                            sb.DrawString(_font, cmd.Content,
                                new Vector2(cmd.X, cmd.Y), cmd.Color);
                        else
                            Console.WriteLine($"[PlanT] No font loaded, skipping text: {cmd.Content}");
                        break;
                }

                // Update last frame snapshot
                _lastFrame[cmd.Id] = cmd;
            }

            sb.End();
            _queue.Clear();
        }

        // --- Hot-reload support ---

        public void PreserveState()
        {
            // Snapshot anything that should survive a script reload
            // JS state lives in Jint — this is for C#-side resources
            _queue.Clear();
        }
    }
}
