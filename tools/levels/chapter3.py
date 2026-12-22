"""Levels 21-30 (chapter 3: red walls). Run: python3 chapter3.py <Levels folder>"""
from plans import *

plate = lambda i, x, y, s=0, size=0.8: {"id": i, "at": [x, y], "size": size, **({"seconds": s} if s else {})}
key = lambda i, x, y: {"id": i, "at": [x, y]}

# ---- 21-23 teach: clean rooms, one thing about red each. ----
write("21-red-walls", "Red walls", "Where a wall gives no echo, it may be red. Red kills",
  "Level 21, teach: the wall straight ahead, at the bend, is red. It gives no\necho, so the outline has a hole there; a wave sent close by shows it.",
  U(way([(-5, -1.6), (3.4, -1.6)], 2.2), way([(3.4, -1.6), (3.4, 4)], 2.2)), (-5, -1.6), (3.4, 4), stars=(3, 6), red=True,
  red_walls=[box(4.2, -2.75, 4.8, 0.9)])

write("22-hotel", "Red block", "Red blocks hide in the open. Send a wave up close",
  "Level 22, teach: a red block stands right between the start and the exit.\nWalk round it, not through it.",
  box(-5.2, -2.6, 5.2, 2.6), (-4.4, 0), (4.4, 0), [red(0.2, 0, 1.0, 2.2)], stars=(3, 6), red=True)

f = box(-6.4, -1.9, 6.4, 1.9).difference(U(box(-2.6, -2, -1.8, 0.1), box(1.8, -0.1, 2.6, 2)))
write("23-deadly-red", "Tight squeeze", "Red on one side, wall on the other. Stay by the wall that answers",
  "Level 23, teach: twice the way narrows to 1.8 m, with a red wall across from\nthe corner. Keep to the side that echoes.",
  f, (-5.6, -1), (5.6, 1), stars=(3, 6), red=True, red_walls=[box(-3.6, 1.7, -0.8, 2.1), box(0.8, -2.1, 3.6, -1.7)])

# ---- 24-25 warn. ----
write("24-slalom", "Slalom", "Red from both sides. Weave",
  "Level 24, warn: four red blocks stick out from the top and the bottom in\nturn, among the junk.",
  rough(box(-7.2, -2.5, 7.2, 2.5), 24, keep=[(-6.4, 0), (-4.3, 2.4), (-1.4, -2.4), (1.5, 2.4), (4.4, -2.4)]), (-6.4, 0), (6.4, -1.5),
  [red(-4.3, 1.0, .7, 2.6), red(-1.4, -1.0, .7, 2.6), red(1.5, 1.0, .7, 2.6), red(4.4, -1.0, .7, 2.6),
   ob("box", -5.5, -1.7, .5, .5, 20), ob("chair", -2.7, 1.9, turn=30), ob("table", 0.1, -1.7, .8, .5, 15), ob("box", 2.9, -1.9, .5, .5, 40), ob("chair", 5.6, 1.6, turn=10)],
  stars=(6, 12), red=True)

post = lambda x, y, r=.35, red=False: {"kind": "pillar", "circle": r, "at": [x, y], **({"type": "silent"} if red else {})}
write("25-red-pillars", "Red pillars", "Not every pillar answers",
  "Level 25, warn: a ten-sided hall of round pillars. The grey ones echo; the red\nones only show up close, and one stands where you would cut the corner.",
  rough(ngon(6.4, 10, 0), 25, keep=[(-5, 0)]).difference(U(wall([(3.2, 1.6), (3.2, -1.6), (4.6, -1.6)]))), (-5.2, 0), (4.4, 0),
  [post(-3.2, 0), post(-3.0, 2.4), post(-3.2, -2.5, red=True), post(-1.2, 1.2, red=True), post(-1.0, -1.2), post(-0.8, 3.9), post(-0.6, -3.8),
   post(1.0, 0.1, red=True), post(1.2, 2.6), post(1.3, -2.6), post(3.2, 3.1, red=True), post(3.3, -3.2)],
  stars=(4, 7), red=True, fmt=2)

# ---- 26-29 very hard. ----
A, PH = 0.08, 1
f = box(-7.2, -4.2, 7.2, 4.2)
cols = [(-4.6, [2.8, -0.2, -3.0], 1), (-1.6, [3.0, 0.4, -2.6], 0), (1.4, [2.6, -0.4, -3.1], 2), (4.4, [3.0, 0.2, -2.8], 1)]
panels = []
for x, holes, safe in cols:
    f = f.difference(box(x - .1, -4.3, x + .1, 4.3))
    for i, y in enumerate(holes):
        if i == safe: f = U(f, gate(x, y))
        else: panels.append(box(x - .4, y - .6, x + .4, y + .6))
write("26-red-plate", "Holes", "A hole in the wall is a way through. Or it is red",
  "Level 26, very hard: four walls with three holes each. One is open, two are\nclosed by red, and from afar they look the same. The trick: through an open\nhole the walls behind it light up; red shows nothing.",
  warp(rough(f, 26, keep=[(x, y) for x, h, _ in cols for y in h] + [(-6.4, 3)]), A, PH), (-6.4, 3.2), (6.4, 3.2),
  [ob("box", -3.2, 2.0, .5, .5, 20), ob("chair", -3.0, -1.9, turn=30), ob("table", 0.0, -1.0, .8, .5, 70), ob("box", 2.9, 1.4, .5, .5, 15), ob("chair", 2.7, -3.4, turn=40), ob("box", 6.2, -1.6, .5, .5, 25)],
  stars=(7, 11), red=True, red_walls=panels)

A, PH = 0.08, 2.5
f = box(-6.8, -4.3, 6.8, 4.3).difference(U(wall([(0, -4.4), (0, 4.4)]), wall([(-6.9, 0), (6.9, 0)]), wall([(-2.6, 0), (-2.6, -2.2)]), wall([(3.4, 4.4), (3.4, 1.6)]), wall([(3.2, 0), (3.2, -2.4)]), wall([(-3.0, 4.4), (-3.0, 2.0)])))
f = U(f, gate(-5.6, 0, 90), gate(0, 1.4), gate(0, -3.2))
write("27-red-key", "Guarded", "What you need stands next to what kills you",
  "Level 27, very hard: four rooms. A plate opens the key's room and the key opens\nthe exit's room, and red guards all three.",
  warp(rough(f, 27, keep=[(-5.6, 0), (0, 1.4), (0, -3.2), (-6, 3.4), (-0.1, -1.8), (-1.4, 0), (6.8, 1.2), (5.4, 0), (6.8, -1.6)]), A, PH), (-5.8, 3.4), (5.6, -1.0),
  [bent(red(-1.5, -2.2, 0.9, 0.3, 0.0001), A, PH), bent(red(5.0, 1.5, 0.3, 1.2, 0.0001), A, PH), bent(red(4.4, -2.3, 0.3, 1.5, 0.0001), A, PH), red(-4.2, 1.2, .6, .6, 20),
   ob("table", -5.0, -2.6, turn=20), ob("box", -3.4, -3.6, .5, .5, 10), ob("chair", -1.6, 3.2, turn=25), ob("box", 1.6, 3.3, turn=30), ob("shelf", 1.6, -1.2, turn=75), ob("box", 6.1, -3.7, .5, .5, 20)],
  stars=(8, 16), red=True, keys=[key("pink", 6.1, 0.9)], plates=[plate("p", -1.2, -1.0)],
  doors=[door(0, 1.4, amp=A, ph=PH, plate="p"), door(0, -3.2, amp=A, ph=PH, key="pink")])

A, PH = 0.08, 0
f = U(way([(-6, -2.6), (-6, 2.6), (-2.2, 2.6), (-2.2, -2.6), (1.6, -2.6), (1.6, 3.4)], 1.9), way([(1.6, 0.8), (3, 0.8)], 1.6), gate(3.1, 0.8), box(3.2, -2.4, 6.8, 2.6))
f = f.difference(wall([(4.8, -2.5), (4.8, 0.2)]))
write("28-red-run", "Red run", "Learn where red is. Then press the plate and run",
  "Level 28, very hard: a timed plate at the far end of a snake, and red on the\noutside of every bend. Learn the bends first, then run them from memory.",
  warp(rough(f, 28, keep=[(3.1, 0.8), (-6, 3.5), (-6.9, 2.6), (-2.2, 3.5), (-1.2, 2.6), (-2.2, -3.5), (-3.2, -2.6), (1.6, -3.5), (2.6, -2.6), (1.6, 3.4)]), A, PH), (1.6, 3.2), (5.9, -1.7),
  [ob("chair", -6.5, 0.2, .35, .35, 20), ob("box", -1.6, 0.4, .4, .4, 10), ob("box", 4.2, 2.0, .5, .5, 25), ob("chair", 1.05, 0.2, .35, .35, 15)],
  stars=(5, 8), red=True, plates=[plate("t", -6, -2.7, 14)], doors=[door(3.1, 0.8, amp=A, ph=PH, plate="t")],
  red_walls=[box(-7.3, 1.9, -6.6, 3.9), box(-3.0, 3.2, -0.6, 3.9), box(-3.6, -3.9, -1.4, -3.2), box(2.3, -3.8, 2.9, -1.7)])

A, PH = 0.1, 2
X = lambda c, r: (round(-6.6 + 2.2 * c, 2), round(-4.4 + 2.2 * r, 2))
def path(*cells): return way([X(*c) for c in cells], 1.4)
def end(c, r, dx, dy):   # the wall that closes a tunnel
    x, y = X(c, r); x += .7 * dx; y += .7 * dy
    return box(x - (.25 if dx else .9), y - (.25 if dy else .9), x + (.25 if dx else .9), y + (.25 if dy else .9))
f = U(path((3,0),(3,1),(5,1),(5,0),(6,0),(6,2),(4,2),(4,3),(6,3),(6,4),(3,4)), path((3,1),(1,1),(1,3),(2,3)), path((1,3),(0,3),(0,4),(2,4)), path((1,1),(0,1),(0,0)), path((4,2),(3,2)), path((1,2),(2,2)), path((3,0),(2,0)))
ends = [end(2,3,1,0), end(2,4,1,0), end(0,0,0,-1), end(3,2,-1,0), end(2,2,1,0)]
write("29-red-serpent", "Dead ends bite", "A tunnel with no end is not a way out",
  "Level 29, very hard: a burrow where the dead ends are red. A tunnel that shows\nno wall at its end is a trap; three of them point at the exit.",
  warp(rough(f, 29, every=2.2, keep=[X(3,0), X(2,3), X(2,4), X(0,0), X(3,2), X(2,2)]), A, PH), X(3, 0), X(3, 4),
  [ob("box", -4.75, 0.35, .3, .3, 25), ob("chair", 7.0, -2.2, .3, .3, 10), ob("box", 4.4, 0.4, .3, .3, 30)],
  stars=(10, 14), red=True, red_walls=ends)

# ---- 30: the exam, and the first moving wall. ----
f = U(box(-2.6, -7.4, 2.6, 7.4), box(-7.8, -2.6, 7.8, 2.6), ngon(5.2))
f = f.difference(U(wall([(-2.7, -4.8), (0.9, -4.8)]), wall([(-1.0, -3.4), (3.4, -3.4)]), wall([(-3.6, -4), (-3.6, 4)]), wall([(3.6, -4), (3.6, 4)]), wall([(-3.6, 3.6), (3.6, 3.6)]),
      wall([(-5.6, -2.7), (-5.6, 0.6)]), wall([(5.6, 2.7), (5.6, -0.8)])))
f = U(f, gate(-3.6, 1.2), gate(-3.6, -1.6), gate(3.6, 1.2), gate(1.4, 3.6, 90))
write("30-red-hotel", "The crossing", "24 waves, no more. And something in here moves",
  "Level 30: the exam of chapter 3, and the first moving wall. Four arms round a\nhall with a red block in its middle: a plate in the left arm opens the right\none, the key there opens the top. There a grey wall slides across the way and\nshoves the player toward a red wall, but stops 0.9 m short of it. The scraping\nis heard first. Chapter 4 is about walls that move.",
  rough(f, 30, every=2.4, keep=[(0, -6.6), (-3.6, 1.2), (-3.6, -1.6), (3.6, 1.2), (1.4, 3.6), (2.6, 5), (2.6, 6), (2.6, 4.4), (-2.6, 5), (-2.6, 6), (-2.6, 4.4), (-7.8, -1.8), (-7.8, -1), (7.8, 1), (7.8, 1.8), (2.6, -5.2), (2.6, -4.2)]),
  (-1.6, -6.5), (-1.6, 6.6),
  [red(0, 0, 1.5, 1.5, 45), bent(red(-4.5, -0.6, .3, 1.1, .0001), 0, 0), bent(red(4.6, -0.3, .3, 1.1, .0001), 0, 0), ob("box", 1.2, -6.4, .5, .5, 20), ob("chair", -0.4, -5.4, .35, .35, 15), ob("pillar", -2.0, 1.9, turn=20), ob("box", 2.0, -1.8, turn=35), ob("chair", 2.3, 1.9, turn=10),
   ob("table", -6.7, 1.6, turn=-20), ob("box", 6.8, -1.7, .5, .5, 15)],
  stars=(10, 18), limit=24, red=True, keys=[key("pink", 6.7, 1.8)], plates=[plate("p", -6.8, -1.6)],
  doors=[door(3.6, 1.2, plate="p"), door(1.4, 3.6, 90, key="pink")],
  red_walls=[box(2.4, 4.3, 2.8, 6.4), box(2.4, -5.4, 2.8, -4.0), box(-8, -0.8, -7.6, 0.6)],
  movers=[{"kind": "wall", "at": [-1.5, 5.1], "size": [2.0, 0.4], "path": [[0.7, 5.1]], "speed": 1.2, "wait": 0.8}])
