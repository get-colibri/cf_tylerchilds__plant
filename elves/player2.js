const p2 = MVCES('player2', { x: 600, y: 300, w: 48, h: 48, speed: 200, near: false })

Audio.load('a', 'sounds/a.mp3')
Audio.load('b', 'sounds/b.mp3')

p2.v((s) => {
  const p1 = model('player1')
  const dx = s.x - (p1.x || 0)
  const dy = s.y - (p1.y || 0)
  const dist = Math.sqrt(dx*dx + dy*dy)
  const near = dist < 120

  return [
    {
      type: 'rect', id: 'player2',
      x: s.x, y: s.y, w: s.w, h: s.h,
      r: 0.9, g: 0.2, b: 0.2, a: 1
    },
    near ? {
      type: 'rect', id: 'player2-indicator',
      x: s.x + 14, y: s.y - 16, w: 20, h: 8,
      r: 1, g: 1, b: 0, a: 1
    } : null
  ]
})

p2.e('update', (dt) => {
  let { x, y, speed, near } = p2.m()

  if (Input.isKeyDown('Up'))    y -= speed * dt
  if (Input.isKeyDown('Down'))  y += speed * dt
  if (Input.isKeyDown('Left'))  x -= speed * dt
  if (Input.isKeyDown('Right')) x += speed * dt

  const p1 = model('player1')
  const dx = x - (p1.x || 0)
  const dy = y - (p1.y || 0)
  const dist = Math.sqrt(dx*dx + dy*dy)
  const nowNear = dist < 120

  if (nowNear && !near) Audio.play('b')
  if (!nowNear && near) Audio.play('a')

  p2.c({ x, y, near: nowNear })
})
