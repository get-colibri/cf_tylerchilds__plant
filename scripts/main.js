/**
 * main.js — first PlanT elf
 * A rect that moves with arrow keys. Edit and save — hot-reload fires.
 */

const player = MVCES('player', {
  x: 100,
  y: 100,
  w: 48,
  h: 48,
  speed: 200,
})

// View — returns draw commands from current state
player.v((state) => [
  {
    type: 'rect',
    id: 'player',
    x: state.x,
    y: state.y,
    w: state.w,
    h: state.h,
    r: 0.2,
    g: 0.8,
    b: 0.4,
    a: 1,
  }
])

// Controller — update loop drives movement
player.e('update', (dt) => {
  const state = player.m()
  let { x, y, speed } = state

  if (Input.isKeyDown('Up'))    y -= speed * dt
  if (Input.isKeyDown('Down'))  y += speed * dt
  if (Input.isKeyDown('Left'))  x -= speed * dt
  if (Input.isKeyDown('Right')) x += speed * dt

  player.c({ x, y })
})

console.log('main.js loaded — player elf ready')
