using Jint;
using Jint.Native;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;

namespace PlanT
{
    /// <summary>
    /// Exposes C# host capabilities to the JS kernel as globals.
    /// JS API surface:
    ///   Draw.sprite(id, x, y, w, h, r, g, b, a)
    ///   Draw.rect(id, x, y, w, h, r, g, b, a)
    ///   Draw.text(id, x, y, content, r, g, b, a)
    ///   Input.isKeyDown(keyName)
    ///   Input.mouseX, Input.mouseY
    ///   Audio.play(eventPath)   -- stubbed
    ///   Audio.stop(eventPath)   -- stubbed
    ///   Console.log(...)
    /// </summary>
    public class JsBridge
    {
        private readonly SceneRenderer _renderer;

        public JsBridge(SceneRenderer renderer)
        {
            _renderer = renderer;
        }

        public void Register(Engine js, FmodBridge fmod)
        {
            RegisterDraw(js);
            RegisterInput(js);
            RegisterAudio(js, fmod);
            RegisterConsole(js);
        }

        private void RegisterDraw(Engine js)
        {
            js.SetValue("__draw_sprite", new Action<string, double, double, double, double, double, double, double, double>(
                (id, x, y, w, h, r, g, b, a) =>
                    _renderer.QueueSprite(id, (float)x, (float)y, (float)w, (float)h,
                        new Color((float)r, (float)g, (float)b, (float)a))
            ));

            js.SetValue("__draw_rect", new Action<string, double, double, double, double, double, double, double, double>(
                (id, x, y, w, h, r, g, b, a) =>
                    _renderer.QueueRect(id, (float)x, (float)y, (float)w, (float)h,
                        new Color((float)r, (float)g, (float)b, (float)a))
            ));

            js.SetValue("__draw_text", new Action<string, double, double, string, double, double, double, double>(
                (id, x, y, content, r, g, b, a) =>
                    _renderer.QueueText(id, (float)x, (float)y, content,
                        new Color((float)r, (float)g, (float)b, (float)a))
            ));
        }

        private void RegisterInput(Engine js)
        {
            js.SetValue("__input_is_key_down", new Func<string, bool>(keyName =>
            {
                if (Enum.TryParse<Keys>(keyName, true, out var key))
                    return Keyboard.GetState().IsKeyDown(key);
                return false;
            }));

            js.SetValue("__input_mouse_x", new Func<int>(() => Mouse.GetState().X));
            js.SetValue("__input_mouse_y", new Func<int>(() => Mouse.GetState().Y));
            js.SetValue("__input_mouse_left", new Func<bool>(() =>
                Mouse.GetState().LeftButton == ButtonState.Pressed));
        }

        private void RegisterAudio(Engine js, FmodBridge fmod)
        {
            js.SetValue("__audio_load",   new Action<string, string>((name, path) => fmod.Load(name, path)));
            js.SetValue("__audio_play",   new Action<string>(name => fmod.Play(name)));
            js.SetValue("__audio_stop",   new Action<string>(name => fmod.Stop(name)));
            js.SetValue("__audio_volume", new Action<string, double>((name, vol) => fmod.SetVolume(name, (float)vol)));
        }

        private void RegisterConsole(Engine js)
        {
            js.SetValue("__console_log", new Action<string>(msg =>
                Console.WriteLine($"[JS] {msg}")));
        }
    }
}
