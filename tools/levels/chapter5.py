"""Levels 41-50 (chapter 5: hunters). Run: python3 chapter5.py cloud/levels
A hunter's whole round must be clear of walls and objects; a way narrower than 1.2 m can't be shared with one."""
from plans import *

plate = lambda i, x, y, s=0, size=0.8: {"id": i, "at": [x, y], "size": size, **({"seconds": s} if s else {})}
key = lambda i, x, y: {"id": i, "at": [x, y]}
post = lambda x, y, r=.35: {"kind": "pillar", "circle": r, "at": [x, y]}
def row(x0, x1, y, step=0.9): return [(x0 + step * i, y) for i in range(int((x1 - x0) / step) + 1)] + [(x1, y)]
def col(x, y0, y1, step=0.9): return [(y, x) for x, y in row(y0, y1, x, step)]

# ---- 41-43 teach: clean rooms, one thing about hunters each. ----
write("41-footsteps", "Footsteps", "It never turns round. Hear the steps and stay behind",
  "Level 41, teach: a hunter walks round a block, always the same way. Wait in the niche\nuntil it has passed, then follow.",
  U(box(-5.2, -3.5, 5.2, 3.5).difference(box(-3.2, -1.6, 3.2, 1.6)), box(-6.9, -3.5, -5.1, -1.7)), (-6.3, -2.6), (4.2, 2.6), stars=(3, 6),
  hunters=[patrol((-4.2, 1.2), (-4.2, 2.55), (4.2, 2.55), (4.2, -2.55), (-4.2, -2.55), speed=1.2)])

f = U(box(-5.8, -0.55, 5.8, 0.55), box(-5.8, -1.8, -4.2, 0.55), box(-2.6, 0.4, -1.2, 1.9), box(0.6, -1.9, 2.0, -0.4), box(4.4, -0.55, 5.8, 3.4))
write("42-side-pockets", "Side pockets", "Too narrow for two. Step aside and let it pass",
  "Level 42, teach: a hunter walks up and down a corridor too narrow to share.\nThe pockets in its sides are safe.",
  f, (-5.2, -0.1), (5.1, 2.7), stars=(4, 7), hunters=[patrol((4.2, 0), (-3.4, 0), speed=1.2, loop=False)])

write("43-two-of-them", "Two of them", "Two walkers, two rhythms. Cross behind each one",
  "Level 43, teach: two hunters walk up and down across the room, at different\nspeeds.",
  box(-5.8, -2.5, 5.8, 2.5), (-5.0, 0), (5.0, 0), stars=(4, 7),
  hunters=[patrol((-1.8, 2.0), (-1.8, -2.0), speed=1.1, loop=False), patrol((1.9, -2.0), (1.9, 2.0), speed=1.5, every=0.55, loop=False)])

# ---- 44-45 warn. ----
ring = [(2.0 * math.cos(math.radians(a)), 2.0 * math.sin(math.radians(a))) for a in range(35, 326, 29)]
octa = [(round(3.7 * math.cos(math.radians(a)), 2), round(3.7 * math.sin(math.radians(a)), 2)) for a in range(30, 390, 45)]
write("44-the-guard", "The guard", "It walks round what you want. Find the way in",
  "Level 44, warn: the exit is inside a broken ring in the middle of a round\nhall, open on the far side. A hunter walks round the ring.",
  rough(ngon(6.0, 12, 15), 44, keep=[(-5.3, 0)]).difference(wall(ring)), (-5.2, 0), (0, 0),
  [post(-2.7, 4.5, .3), post(2.8, 4.4, .3), post(5.1, 0.6, .3), post(2.6, -4.6, .3), post(-2.9, -4.4, .3)],
  stars=(4, 8), hunters=[patrol(*octa, speed=1.5)])

f = box(-7.2, -2.7, 7.2, 2.7)
for x, y in ((-2.4, 1.4), (2.4, -1.4)): f = f.difference(box(x - .1, -2.8, x + .1, 2.8)).union(gate(x, y, w=1.4))
f = f.difference(wall([(4.9, 2.8), (4.9, 0.2)]))
write("45-night-shift", "Night shift", "It uses the same doorways as you do",
  "Level 45, warn: three rooms in a row, and one hunter that walks through all\nof them and back.",
  rough(f, 45, keep=[(-2.4, 1.4), (2.4, -1.4), (4.9, 0.2)]), (-6.4, -1.9), (6.3, 1.9),
  [ob("box", -4.9, -0.8, .5, .5, 20), ob("table", -6.2, 2.2, .8, .4, 5), ob("chair", -1.6, -1.6, turn=30), ob("box", 0.5, 1.9, .5, .5, 15), ob("shelf", 3.3, 1.6, .9, .3, 70), ob("chair", 6.6, -2.1, turn=10)],
  stars=(5, 9), hunters=[patrol((6.0, -1.2), (3.2, -1.4), (1.6, -1.4), (-1.6, 1.4), (-3.2, 1.4), (-5.6, 1.2), speed=1.3, loop=False)])

# ---- 46-49 very hard. ----
sx, sy = (-6.55, -2.18, 2.18, 6.55), (-3.55, 0, 3.55)   # the middle of each street
f = box(-7.4, -4.4, 7.4, 4.4)
for x in (-4.365, 0, 4.365):
    for y in (-1.775, 1.775): f = f.difference(box(x - 1.335, y - .925, x + 1.335, y + .925))
f = f.difference(U(wall([(-4.4, 2.6), (-4.4, 4.5)]), wall([(4.4, -2.6), (4.4, -4.5)]), wall([(5.6, 0.9), (7.5, 0.9)])))
write("46-city-blocks", "City blocks", "Three walkers, three ways. Learn one street at a time",
  "Level 46, very hard: six blocks with streets between them and three hunters:\ntwo go round the middle blocks, one walks up and down. Some streets are shut.",
  rough(f, 46, every=2.2, keep=[(-4.4, 4.4), (4.4, -4.4), (-4.4, 2.7), (4.4, -2.7), (7.4, 0.9)]), (-6.6, -3.6), (6.6, 3.5),
  [ob("box", -7.0, 0.7, .4, .4, 20), ob("chair", -5.6, -2.98, .3, .3, 10), ob("box", 6.9, -3.9, .4, .4, 25), ob("chair", -6.9, 3.9, .3, .3, 30)],
  stars=(6, 11), hunters=[patrol((sx[1], sy[1]), (sx[2], sy[1]), (sx[2], sy[0]), (sx[1], sy[0]), speed=1.4),
    patrol((sx[2], sy[2]), (sx[2], sy[1]), (sx[1], sy[1]), (sx[1], sy[2]), speed=1.2), patrol((sx[3], sy[1]), (sx[2], sy[1]), (sx[2], sy[0]), (3.7, sy[0]), speed=1.6, every=0.55, loop=False)])

f = box(-7.2, -4.2, 7.2, 4.2).difference(U(wall([(-3, -4.3), (-3, 4.3)]), wall([(3.2, -4.3), (3.2, 4.3)]), wall([(-1.0, 1.0), (-1.0, -1.2), (1.2, -1.2), (1.2, 1.0)]),
      wall([(-7.3, 0.4), (-4.6, 0.4)]), wall([(5.2, -1.0), (7.3, -1.0)]), wall([(5.2, 1.4), (7.3, 1.4)])))
f = U(f, gate(-3, 2.8), gate(3.2, -2.6))
write("47-take-the-key", "Take the key", "The key is inside its round. Go in when its back is turned",
  "Level 47, very hard: a sliding wall in the first doorway, the key inside a\npen that a hunter walks round, and a second hunter in the last room, where\nthe pockets on the right are safe.",
  rough(f, 47, keep=col(-3, -4.2, 4.2) + [(3.2, -2.6), (-1, 1), (1.2, 1), (-1, -.4), (1.2, -.4), (.1, -1.2), (5.2, -1), (5.2, 1.4)]), (-6.4, -3.4), (6.4, 3.0),
  [ob("box", -4.6, -1.4, .5, .5, 20), ob("table", -5.8, 3.4, .8, .5, 10), ob("chair", -4.0, -3.4, turn=30), ob("chair", -6.7, 1.2, turn=15), ob("box", 6.6, 0.3, .5, .5, 25), ob("shelf", 6.5, -3.7, .9, .3, 10)],
  stars=(7, 13), keys=[key("pink", 0.1, -0.6)], doors=[door(3.2, -2.6, key="pink")],
  movers=[slide(-2.65, 2.8, .3, 1.5, (-2.65, 1.2), speed=.9, wait=1.2)],
  hunters=[patrol((-1.9, 2.2), (-1.9, -2.6), (2.1, -2.6), (2.1, 2.2), speed=1.4), patrol((4.2, 3.4), (4.2, -3.4), speed=1.5, every=0.6, loop=False)])

f = U(way([(-6, -2.8), (-6, 2.8), (1.4, 2.8), (1.4, -2.8)], 1.6), box(-3.3, 0.6, -1.9, 2.9), box(-0.4, -0.7, 1.4, 0.7), box(-5.4, -1.2, -3.9, 0.2), gate(2.3, -2.8), box(2.4, -3.8, 7.2, 3.4))
f = f.difference(U(wall([(4.6, -3.9), (4.6, 1.2)]), wall([(5.6, 0.0), (7.3, 0.0)])))
write("48-behind-its-back", "Behind its back", "The door won't wait. Know where it walks before you run",
  "Level 48, very hard: a timed plate at one end, the door at the other, and a\nhunter that walks up and down between them. Three pockets to let it pass.",
  rough(f, 48, every=2.2, keep=[(2.3, -2.8), (-6, -3.6), (4.6, 1.2), (5.6, 0)]), (-2.6, 1.1), (6.4, -2.9),
  [ob("box", 3.4, 2.6, .5, .5, 20), ob("chair", 3.7, -0.6, turn=30), ob("table", 6.3, 2.6, .8, .5, 15), ob("chair", 5.2, -3.3, .35, .35, 10)],
  stars=(8, 13), plates=[plate("t", -6, -2.9, 17)], doors=[door(2.3, -2.8, plate="t")],
  hunters=[patrol((-6, -1.4), (-6, 2.8), (1.4, 2.8), (1.4, -1.6), speed=1.5, every=0.6, loop=False)])

X = lambda c, r: (round(-6.6 + 2.2 * c, 2), round(-4.4 + 2.2 * r, 2))
def path(*cells): return way([X(*c) for c in cells], 1.4)
def end(c, r, dx, dy):   # the wall that closes a tunnel
    x, y = X(c, r); x += .7 * dx; y += .7 * dy
    return box(x - (.25 if dx else .8), y - (.25 if dy else .8), x + (.25 if dx else .8), y + (.25 if dy else .8))
f = U(path((0, 0), (2, 0), (2, 1), (0, 1), (0, 2)), path((0, 2), (6, 2), (6, 4), (4, 4), (4, 2)), path((4, 4), (2, 4), (2, 3), (0, 3), (0, 4)), path((3, 2), (3, 1)), path((6, 2), (6, 0), (4, 0)), path((3, 4), (3, 3)))
write("49-long-tunnels", "Long tunnels", "Steps ahead, steps behind. And some ends are red",
  "Level 49, very hard: a burrow with a hunter in the long tunnel and another in\nthe loop at its end. The side tunnels hide you, but their ends are red.",
  rough(f, 49, every=2.2, keep=[X(3, 1), X(3, 3), X(4, 0)] + [p for v in (-.7, .7) for p in row(-7.3, 7.3, v)]), X(0, 0), X(0, 4),
  [ob("box", -3.9, -4.8, .3, .3, 15), ob("chair", 3.6, -4.0, .3, .3, 10)],
  stars=(10, 15), red=True, red_walls=[end(3, 1, 0, -1), end(3, 3, 0, -1), end(4, 0, -1, 0)],
  hunters=[patrol(X(4, 2), X(0, 2), speed=1.4, loop=False), patrol(X(6, 4), X(4, 4), X(4, 2), X(6, 2), speed=1.3)])

# ---- 50: the exam, and the first hunter that listens. ----
f = Polygon([(-7.8, -3.4), (-6.6, -4.6), (6.6, -4.6), (7.8, -3.4), (7.8, 3.4), (6.6, 4.6), (-6.6, 4.6), (-7.8, 3.4)])
f = f.difference(U(wall([(-3, -4.7), (-3, 4.7)]), wall([(1.8, -4.7), (1.8, 4.7)]), wall([(-7.9, 0.2), (-3, 0.2)]), wall([(-3, -1.2), (1.8, -1.2)]), wall([(-5.2, 0.2), (-5.2, 2.4)]), wall([(-5.0, -4.7), (-5.0, -1.8)]), wall([(-0.4, -4.7), (-0.4, -3.0)])))
f = U(f, gate(-6.6, 0.2, 90), gate(-3, 3.2), gate(1.0, -1.2, 90), gate(1.8, 3.4)).difference(U(box(-1.4, 0.9, 0.2, 2.6), box(3.9, -2.4, 5.7, 2.2)))
write("50-it-hears-you", "It hears you", "28 waves, no more. The last one stands still, and hears every wave",
  "Level 50: the exam of chapter 5, and the first hunter that listens. A plate, a\nsliding wall, a hunter on its round and a key. The last hunter comes to where\nyou last sent a wave: send one by the key, then walk to the far door in\nsilence. Chapter 6 is about hunters that listen.",
  rough(f, 50, every=2.4, keep=col(-3, -4.6, 4.6) + col(1.8, -4.6, 4.6) + row(-3, 1.8, -1.2) + [(-6.6, 0.2), (-5.2, 1), (-5.2, 2.4), (-5, -1.8), (-0.4, -3)] + col(-1.4, .9, 2.6) + col(.2, .9, 2.6) + col(3.9, -2.4, 2.2) + col(5.7, -2.4, 2.2)),
  (-3.9, -3.7), (6.8, -3.2),
  [ob("box", -6.9, -1.6, .5, .5, 20), ob("chair", -4.0, -0.5, turn=30), ob("table", -6.3, 4.0, .8, .4, 5), ob("box", -2.3, -3.9, .5, .5, 15), ob("chair", -1.2, -2.0, turn=20)],
  stars=(9, 18), limit=28, keys=[key("pink", 0.9, -4.0)], plates=[plate("p", -4.1, 0.9)],
  doors=[door(1.0, -1.2, 90, plate="p"), door(1.8, 3.4, key="pink")],
  movers=[slide(-2.65, 3.2, .3, 1.5, (-2.65, 1.6), speed=.9, wait=1.2)],
  hunters=[{"kind": "noise", "at": [4.8, -3.5], "speed": 1.4}, patrol((0.95, 0), (0.95, 3.5), (-2.1, 3.5), (-2.1, 0), speed=1.3)])
