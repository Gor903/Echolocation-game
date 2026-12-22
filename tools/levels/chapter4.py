"""Levels 31-40 (chapter 4: walls that move). Run: python3 chapter4.py <Levels folder>
Movers need 5 cm of air all along their way, so walls beside them stay smooth (keep) and nothing is warped."""
from plans import *

plate = lambda i, x, y, s=0, size=0.8: {"id": i, "at": [x, y], "size": size, **({"seconds": s} if s else {})}
key = lambda i, x, y: {"id": i, "at": [x, y]}
post = lambda x, y, r=.35: {"kind": "pillar", "circle": r, "at": [x, y]}
def row(x0, x1, y, step=0.9): return [(x0 + step * i, y) for i in range(int((x1 - x0) / step) + 1)] + [(x1, y)]
def col(x, y0, y1, step=0.9): return [(y, x) for x, y in row(y0, y1, x, step)]

# ---- 31-33 teach: clean rooms, one kind of moving wall each. ----
f = box(-5.2, -2.2, 5.2, 2.2).difference(box(-0.1, -2.3, 0.1, 2.3)).union(gate(0, 0))
write("31-dripping-tap", "Sliding door", "This wall moves. Listen, wait, then walk through",
  "Level 31, teach: a wall slides across the only doorway and back. It is heard\nand seen when nothing stands in between.",
  f, (-4.4, -1.2), (4.3, 1.3), stars=(3, 6), movers=[slide(0.35, 0, .3, 1.5, (0.35, -1.35), speed=.9, wait=1.4)])

write("32-follow-the-drips", "Pushy walls", "A grey wall only pushes. Let it pass, or walk round it",
  "Level 32, teach: two walls slide across a corridor. They push, but never hurt.",
  U(box(-5.6, -1.6, 4.4, 1.6), box(2.2, -1.6, 4.4, 4.6)), (-4.9, 0), (3.3, 3.8), stars=(3, 6),
  movers=[slide(-2.2, -0.65, .4, 1.8, (-2.2, 0.65), speed=.8, wait=.8), slide(0.8, 0.65, .4, 1.8, (0.8, -0.65), speed=.8, wait=.8)])

write("33-clock-door", "Red on the move", "Red that moves buzzes. Wait, then pass behind it",
  "Level 33, teach: two red blocks slide across the way. These do kill.",
  box(-5.6, -1.8, 5.6, 1.8), (-4.8, 0), (4.8, 0), stars=(4, 7), red=True,
  movers=[slide(-1.2, -1.05, .8, 1.3, (-1.2, 1.05), speed=.8, wait=.8, red=True), slide(2.0, 1.05, .8, 1.3, (2.0, -1.05), speed=1.0, wait=.6, red=True)])

# ---- 34-35 warn. ----
f = box(-7.2, -2.7, 7.2, 2.7)
ds = [(-3.6, 1.3, -1), (0, -1.3, 1), (3.6, 1.3, -1)]
for x, y, _ in ds: f = f.difference(box(x - .1, -2.8, x + .1, 2.8)).union(gate(x, y))
write("34-ticking-danger", "Three shutters", "Each door has its own beat",
  "Level 34, warn: three doorways in a row, high, low, high, each with a wall\nsliding over it, each faster than the last, and a red wall behind the last.",
  rough(f, 34, keep=[p for x, y, _ in ds for p in col(x, -2.7, 2.7)] + [(7.2, 1.3)] + [(x + .5, y) for x, _, _ in ds for y in (-2.7, 2.7)]), (-6.4, -1.7), (6.3, -1.8),
  [ob("box", -5.0, 0.4, .5, .5, 20), ob("table", -1.6, 1.7, .8, .5, 15), ob("chair", -2.2, -1.6, turn=30), ob("box", 1.9, 0.6, .5, .5, 40), ob("chair", 2.4, -1.7, turn=10), ob("shelf", 5.4, 0.0, .9, .3, 20)],
  stars=(6, 9), red=True, red_walls=[box(7.0, 0.5, 7.6, 2.2)],
  movers=[slide(x + .35, y, .3, 1.5, (x + .35, y + 1.5 * s), speed=v, wait=1.0) for (x, y, s), v in zip(ds, (.8, 1.0, 1.2))])

write("35-two-clocks", "Round and across", "Grey pushes. Red kills. Tell them apart by ear",
  "Level 35, warn: a twelve-sided hall of pillars. Two red blocks and a grey wall\nslide across it.",
  rough(ngon(6.2, 12, 15), 35, keep=[(-5, 0), (5, 0)]), (-5.0, 0), (5.0, 0.2),
  [post(-3.6, 1.7), post(-3.5, -2.0), post(-0.7, 0.2), post(-0.8, 3.8), post(-0.6, -3.9), post(1.8, -1.2), post(1.8, 2.2), post(4.2, 2.2), post(4.1, -2.0)],
  stars=(4, 7), red=True, movers=[slide(-2.1, -2.6, .7, 1.4, (-2.1, 2.6), speed=1.1, wait=.6, red=True), slide(0.6, 1.6, .4, 2.6, (0.6, -1.6), speed=.9, wait=.8), slide(3.0, 2.4, .7, 1.4, (3.0, -2.4), speed=1.3, wait=.5, red=True)])

# ---- 36-39 very hard. ----
f = box(-7.2, -4.2, 7.2, 4.2)
cs = [(-3.6, 2.6, -1.6, 1.0), (0, 1.4, -2.8, 1.2), (3.6, 2.9, -1.2, 1.4)]
for x, *_ in cs: f = f.difference(box(x - .1, -4.3, x + .1, 4.3))
for x, a, b, _ in cs: f = f.union(gate(x, a)).union(gate(x, b))
f = f.difference(U(wall([(-1.8, 4.3), (-1.8, 0.2)]), wall([(1.8, -4.3), (1.8, 0.4)]), wall([(5.5, 4.3), (5.5, 0.6)]), wall([(-7.3, 0.6), (-5.2, 0.6)])))
write("36-dark-hall", "One or the other", "Two doorways, one sliding wall. One is always open",
  "Level 36, very hard: three walls with two doorways each, and a wall that slides\nfrom one doorway to the other. The rooms between are split, so the doorway\nyou see open may be the wrong one, and red waits behind the easy ones.",
  rough(f, 36, keep=[p for x, *_ in cs for p in col(x, -4.2, 4.2)] + [(x + .5, y) for x, *_ in cs for y in (-4.2, 4.2)] + [(2.6, 4.2), (7.2, -1.2), (7.2, -2)]), (-6.4, 3.4), (6.4, 3.2),
  [ob("box", -5.4, -1.0, .5, .5, 20), ob("chair", -4.6, -3.2, turn=30), ob("table", -0.8, 3.4, .8, .5, 70), ob("box", -1.6, -1.6, .5, .5, 15), ob("chair", 2.7, -3.4, turn=40), ob("box", 2.3, 2.4, .5, .5, 25), ob("shelf", 5.8, -2.8, turn=60)],
  stars=(6, 11), red=True, red_walls=[box(1.6, 3.9, 3.3, 4.5), box(6.9, -2.4, 7.5, -0.4), box(-1.6, -4.5, -0.3, -3.9)],
  movers=[slide(x + .35, a, .3, 1.5, (x + .35, b), speed=v, wait=1.2) for x, a, b, v in cs])

rows = [(-6.2, -3.1), (6.2, -3.1), (6.2, 0), (-6.2, 0), (-6.2, 3.1), (6.2, 3.1)]
press = [(0.5, -3.1, 1), (-1.5, 0, -1), (2.0, 3.1, 1)]   # x, row, the side it starts on
f = way(rows, 2.4)
write("37-bell-and-plate", "The press", "It pushes you to the red wall. Don't be there when it does",
  "Level 37, very hard: three walls press the way shut against a red wall. Run\npast while they are drawn back. Red bends in between.",
  rough(f, 37, keep=[p for x, y, _ in press for v in (-1.2, 1.2) for p in row(x - 2, x + 2, y + v)] + [(7.4, -3.1), (-7.4, 0), (-7.4, 3.1)]), (-6.2, -3.1), (6.5, 3.1),
  [ob("box", -3.6, -3.7, .5, .5, 20), ob("chair", 4.2, -2.5, turn=30), ob("table", 4.0, 0.5, .8, .5, 15), ob("chair", -4.4, -0.5, turn=10), ob("box", -3.2, 3.6, .5, .5, 35)],
  stars=(8, 12), red=True, red_walls=[box(x - 1.2, y - s * 1.2 - .15, x + 1.2, y - s * 1.2 + .15) for x, y, s in press] + [box(7.2, -4.2, 7.6, -1.6), box(-7.6, 1.4, -7.2, 3.8)],
  movers=[slide(x, y + s * .95, 2.2, .4, (x, y - s * .75), speed=v, wait=1.4) for (x, y, s), v in zip(press, (.9, 1.1, 1.3))])

f = U(way([(-6.2, -2.8), (-6.2, 2.7), (-1.6, 2.7), (-1.6, -2.6), (2.8, -2.6), (2.8, 3.6)], 2.0), gate(3.9, 1.6), box(4.0, -2.6, 7.4, 3.0))
f = f.difference(wall([(5.7, -2.7), (5.7, 0.4)]))
write("38-red-rhythm", "Catch the beat", "The door won't wait. Neither will the walls",
  "Level 38, very hard: a timed plate at the far end, and on the way back a grey\nwall, a red block and another grey wall slide across. Learn their beat, then run.",
  rough(f, 38, keep=[(3.9, 1.6)] + row(-5, -2.6, 1.7) + row(-5, -2.6, 3.7) + col(-2.6, -1.4, 1.4) + col(-.6, -1.4, 1.4) + row(-.4, 1.8, -1.6) + row(-.4, 1.8, -3.6)), (2.8, 3.2), (6.6, -1.8),
  [ob("chair", -6.8, 0.6, .35, .35, 20), ob("box", 4.9, 2.3, .5, .5, 25), ob("chair", 3.4, -0.9, .35, .35, 15)],
  stars=(8, 12), red=True, plates=[plate("t", -6.2, -3.0, 18)], doors=[door(3.9, 1.6, plate="t")],
  movers=[slide(-3.8, 2.3, .4, 1.1, (-3.8, 3.1), speed=.8, wait=.6), slide(-2.1, 0.2, .8, .7, (-1.1, 0.2), speed=.8, wait=.7, red=True), slide(0.6, -3.0, .4, 1.1, (0.6, -2.2), speed=.8, wait=.6)])

X = lambda c, r: (round(-6.6 + 2.2 * c, 2), round(-4.4 + 2.2 * r, 2))
def path(*cells): return way([X(*c) for c in cells], 1.4)
def end(c, r, dx, dy):   # the wall that closes a tunnel
    x, y = X(c, r); x += .7 * dx; y += .7 * dy
    return box(x - (.25 if dx else .8), y - (.25 if dy else .8), x + (.25 if dx else .8), y + (.25 if dy else .8))
f = U(path((0, 0), (0, 1), (1, 1), (1, 0), (2, 0), (2, 2)), path((0, 2), (6, 2)), path((4, 2), (4, 4)), path((0, 4), (6, 4)), path((1, 4), (1, 3), (3, 3)), path((4, 2), (4, 1), (6, 1), (6, 0), (3, 0)))
write("39-orchestra", "The pistons", "It fills the whole tunnel. Get out before it comes back",
  "Level 39, very hard: a burrow with two long tunnels. In each a wall as wide as\nthe tunnel runs from end to end, and both ends are red. Enter behind it,\nfollow it, and leave by the side before it turns.",
  rough(f, 39, every=2.2, keep=[p for r in (2, 4) for v in (-.7, .7) for p in row(-7.3, 7.3, X(0, r)[1] + v)] + [(-7.3, X(0, 2)[1]), (7.3, X(0, 2)[1]), (-7.3, X(0, 4)[1]), (7.3, X(0, 4)[1])]), X(0, 0), X(3, 3),
  [ob("chair", 1.6, -4.0, .3, .3, 10), ob("box", 5.0, -1.9, .3, .3, 25)],
  stars=(10, 14), red=True, red_walls=[end(0, 2, -1, 0), end(6, 2, 1, 0), end(0, 4, -1, 0), end(6, 4, 1, 0)],
  movers=[slide(-6.4, 0, .4, 1.3, (6.4, 0), speed=1.5, wait=1.0), slide(6.4, 4.4, .4, 1.3, (-6.4, 4.4), speed=1.5, wait=1.0)])

# ---- 40: the exam, and the first hunter. ----
f = Polygon([(-7.8, -3.4), (-6.6, -4.6), (6.6, -4.6), (7.8, -3.4), (7.8, 3.4), (6.6, 4.6), (-6.6, 4.6), (-7.8, 3.4)])
f = f.difference(U(wall([(-3, -4.7), (-3, 4.7)]), wall([(1.8, -4.7), (1.8, 4.7)]), wall([(-7.9, 0.2), (-3, 0.2)]), wall([(-5.4, 0.2), (-5.4, 2.6)]), wall([(-3, 0.8), (-0.6, 0.8)]), wall([(0.3, -4.7), (0.3, -2.4)]), wall([(-5.2, -4.7), (-5.2, -2.0)])))
f = U(f, gate(-3, -2.6), gate(-3, 3.2), gate(1.8, 3.4)).difference(box(3.9, -2.6, 5.7, 2.4))
write("40-last-echo", "The night watch", "26 waves, no more. Someone walks here. Hear the steps",
  "Level 40: the exam of chapter 4, and the first hunter. A sliding wall over the\nfirst doorway, a plate behind a red block that slides, a key behind a wall\nthat pushes. Then the last room: a hunter walks round and round it, always the\nsame way. Follow behind it to the exit. Chapter 5 is about hunters.",
  rough(f, 40, every=2.4, keep=col(-3, -4.6, 4.6) + col(1.8, -4.6, 4.6) + col(3.9, -2.6, 2.4) + col(5.7, -2.6, 2.4) + row(-3, 1.8, -4.6) + row(-3, -.6, .8) + row(-5.4, -3, 4.6) + row(-5.4, -3, .2) + [(-5.4, 1), (-5.4, 2)]),
  (-6.6, -3.4), (4.8, -3.7),
  [ob("box", -5.0, -1.0, .5, .5, 20), ob("table", -4.2, -4.0, .8, .5, 10), ob("chair", -6.9, -0.8, turn=30), ob("box", -7.1, 2.8, .5, .5, 15), ob("pillar", 0.6, 3.7, turn=20), ob("chair", -1.6, 1.5, turn=15), ob("box", 1.2, 0.2, .5, .5, 35)],
  stars=(10, 18), limit=26, red=True, keys=[key("pink", -6.7, 1.0)], plates=[plate("p", 1.1, -3.9)],
  doors=[door(-3, 3.2, plate="p"), door(1.8, 3.4, key="pink")],
  movers=[slide(-2.65, -2.6, .3, 1.5, (-2.65, -1.0), speed=.9, wait=1.2), slide(-0.6, -3.7, .8, 1.5, (-0.6, -0.6), speed=1.1, wait=.6, red=True), slide(-4.2, 1.2, 1.9, .4, (-4.2, 3.9), speed=.9, wait=.8)],
  hunters=[{"kind": "patrol", "at": [6.7, -1.0], "path": [[6.7, 3.4], [2.85, 3.4], [2.85, -3.6], [6.7, -3.6]], "loop": True, "speed": 1.3, "every": 0.7}])
