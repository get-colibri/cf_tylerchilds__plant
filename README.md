# PlanT

A minimal game boilerplate. MonoGame renders. JavaScript drives everything else.

## Stack

- **MonoGame** (DesktopGL) — game loop, input, GPU
- **Jint** — JS engine embedded in C#
- **FMOD Core** — audio
- **kernel.js** — MVCES entity system

## MVCES

Every game entity is an elf. Elves are created with `MVCES(name, initialState)`.


```js
const player = MVCES('player', { x: 0, y: 0 })

player.m()              // model — read state
player.c({ x: 10 })    // controller — write state
player.v((s) => [...])  // view — return draw commands
player.e('update', fn)  // event — update loop
player.s({})            // skin — visual descriptor
```

Elves can read each other's state without coupling:


```js
const other = model('player2')
```

## Draw commands

Views return arrays of command objects:


```js
{ type: 'rect',   id, x, y, w, h, r, g, b, a }
{ type: 'sprite', id, x, y, w, h, r, g, b, a }
{ type: 'text',   id, x, y, content, r, g, b, a }
```

## Audio


```js
Audio.load('hit', 'sounds/hit.mp3')
Audio.play('hit')
Audio.stop('hit')
Audio.volume('hit', 0.5)
```

## Input


```js
Input.isKeyDown('W')
Input.mouseX
Input.mouseY
Input.mouseLeft
```

## Setup

**Prerequisites**


```bash
sudo pacman -S dotnet-sdk sdl2 freetype2 openal
```

**FMOD** — requires a free account at [https://www.fmod.com/download](https://www.fmod.com/download)

Download FMOD Engine SDK for Linux, then:


```bash
mkdir native
cp /path/to/fmodstudioapi/api/core/lib/x86_64/libfmod.so native/
cp /path/to/fmodstudioapi/api/core/lib/x86_64/libfmod.so.13 native/
```

**Run**


```bash
dotnet run
```

**Hot reload** — edit any file in `elves/` and save. Scripts reload automatically.

## Structure


```
elves/          # JS entity scripts
sounds/         # audio files
native/         # FMOD .so (not checked in)
Game.cs         # MonoGame host, Jint init, hot-reload watcher
JsBridge.cs     # C# ↔ JS API surface
FmodBridge.cs   # FMOD Core P/Invoke
SceneRenderer.cs # draw command queue → SpriteBatch
```

## Platforms

DesktopGL targets , macOS, and Windows from the same codebase.

## Publish


```
dotnet publish -c Release -r linux-x64 --self-contained true
./bin/Release/net10.0/linux-x64/publish/PlanT
```