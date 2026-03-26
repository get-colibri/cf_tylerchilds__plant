using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PlanT
{
    /// <summary>
    /// FMOD Core API — minimal P/Invoke wrapper.
    /// Exposes: init, load sound, play, stop, set volume, shutdown.
    /// JS API surface (registered in JsBridge):
    ///   Audio.load(name, path)
    ///   Audio.play(name)
    ///   Audio.stop(name)
    ///   Audio.volume(name, 0.0-1.0)
    /// </summary>
    public class FmodBridge : IDisposable
    {
        // ── P/Invoke ────────────────────────────────────────────────────────
        const string LIB = "fmod";

        [DllImport(LIB)] static extern int FMOD_System_Create(out IntPtr system, uint version);
        [DllImport(LIB)] static extern int FMOD_System_Init(IntPtr system, int maxChannels, uint flags, IntPtr extraDriverData);
        [DllImport(LIB)] static extern int FMOD_System_Update(IntPtr system);
        [DllImport(LIB)] static extern int FMOD_System_Release(IntPtr system);

        [DllImport(LIB)] static extern int FMOD_System_CreateSound(IntPtr system, string name, uint mode, IntPtr exinfo, out IntPtr sound);
        [DllImport(LIB)] static extern int FMOD_Sound_Release(IntPtr sound);

        [DllImport(LIB)] static extern int FMOD_System_PlaySound(IntPtr system, IntPtr sound, IntPtr channelGroup, bool paused, out IntPtr channel);
        [DllImport(LIB)] static extern int FMOD_Channel_Stop(IntPtr channel);
        [DllImport(LIB)] static extern int FMOD_Channel_SetVolume(IntPtr channel, float volume);
        [DllImport(LIB)] static extern int FMOD_Channel_IsPlaying(IntPtr channel, out bool isPlaying);

        const uint FMOD_VERSION   = 0x00020312;
        const uint FMOD_DEFAULT   = 0x00000000;
        const uint FMOD_INIT_NORMAL = 0x00000000;

        // ── State ───────────────────────────────────────────────────────────
        private IntPtr _system;
        private readonly Dictionary<string, IntPtr> _sounds   = new();
        private readonly Dictionary<string, IntPtr> _channels = new();
        private bool _ready = false;

        // ── Init ────────────────────────────────────────────────────────────
        public bool Init()
        {
            try
            {
                int result = FMOD_System_Create(out _system, FMOD_VERSION);
                if (result != 0) { LogError("System_Create", result); return false; }

                result = FMOD_System_Init(_system, 32, FMOD_INIT_NORMAL, IntPtr.Zero);
                if (result != 0) { LogError("System_Init", result); return false; }

                _ready = true;
                Console.WriteLine("[FMOD] Initialized.");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FMOD] Init exception: {ex.Message}");
                return false;
            }
        }

        // ── Update (call every frame) ────────────────────────────────────────
        public void Update()
        {
            if (_ready) FMOD_System_Update(_system);
        }

        // ── JS-facing API ───────────────────────────────────────────────────

        public void Load(string name, string path)
        {
            if (!_ready) return;
            if (_sounds.ContainsKey(name)) return; // already loaded

            int result = FMOD_System_CreateSound(_system, path, FMOD_DEFAULT, IntPtr.Zero, out IntPtr sound);
            if (result != 0) { LogError($"CreateSound({path})", result); return; }

            _sounds[name] = sound;
            Console.WriteLine($"[FMOD] Loaded: {name} ← {path}");
        }

        public void Play(string name)
        {
            if (!_ready || !_sounds.TryGetValue(name, out var sound)) return;

            int result = FMOD_System_PlaySound(_system, sound, IntPtr.Zero, false, out IntPtr channel);
            if (result != 0) { LogError($"PlaySound({name})", result); return; }

            _channels[name] = channel;
        }

        public void Stop(string name)
        {
            if (!_ready || !_channels.TryGetValue(name, out var channel)) return;
            FMOD_Channel_Stop(channel);
            _channels.Remove(name);
        }

        public void SetVolume(string name, float volume)
        {
            if (!_ready || !_channels.TryGetValue(name, out var channel)) return;
            FMOD_Channel_SetVolume(channel, Math.Clamp(volume, 0f, 1f));
        }

        // ── Shutdown ────────────────────────────────────────────────────────
        public void Dispose()
        {
            if (!_ready) return;

            foreach (var s in _sounds.Values)   FMOD_Sound_Release(s);
            foreach (var c in _channels.Values) FMOD_Channel_Stop(c);

            FMOD_System_Release(_system);
            _ready = false;
            Console.WriteLine("[FMOD] Shutdown.");
        }

        private static void LogError(string call, int code) =>
            Console.WriteLine($"[FMOD] {call} failed with code: 0x{code:X8}");
    }
}
