const p1 = MVCES('player1', { x: 200, y: 300, w: 48, h: 48, speed: 200 })

p1.v((s) => [{
  type: 'rect', id: 'player1',
  x: s.x, y: s.y, w: s.w, h: s.h,
  r: 0.2, g: 0.4, b: 0.9, a: 1
}])

p1.e('update', (dt) => {
  let { x, y, speed } = p1.m()
  if (Input.isKeyDown('W')) y -= speed * dt
  if (Input.isKeyDown('S')) y += speed * dt
  if (Input.isKeyDown('A')) x -= speed * dt
  if (Input.isKeyDown('D')) x += speed * dt
  p1.c({ x, y })
})
