"""Levels 11-20 (chapter 2: doors, plates and keys). Run: python3 chapter2.py <Levels folder>"""
from plans import *

plate = lambda i, x, y, s=0, size=0.8: {"id": i, "at": [x, y], "size": size, **({"seconds": s} if s else {})}
key = lambda i, x, y: {"id": i, "at": [x, y]}

# ---- 11-13 teach: one new thing each, in clean rooms. ----
write("11-pressure-plate", "Pressure plate", "Teal plates open doors. Step on one",
  "Level 11, teach: the door from level 10, explained. It stands right ahead, and\nthe plate that opens it (for good) is in the side arm.",
  U(way([(0, -4), (0, 0)], 2.4), way([(-4.6, -1), (0, -1)], 2), gate(0, 1.4, 90), way([(0, -0.5), (0, 0.2)], 2), box(-2.8, 1.5, 2.8, 4.6)),
  (0, -4.2), (1.9, 3.7), stars=(3, 5), plates=[plate("p1", -4.6, -1)], doors=[door(0, 1.4, 90, plate="p1")])

write("12-hidden-plate", "The key", "This door wants a key. Find it, then walk to the door",
  "Level 12, teach: a key door. The door is in sight; the key lies round a corner.\nHolding it, just walk up to the door.",
  U(box(-5.4, -1.4, 0.6, 2.8), way([(-2, -1.4), (-2, -3.6), (1.2, -3.6)], 1.8), gate(0.7, 0.7), box(0.8, -1.4, 5.4, 2.8)),
  (-4.6, 0.7), (4.4, -0.5), stars=(3, 5), keys=[key("pink", 1.5, -3.6)], doors=[door(0.7, 0.7, key="pink")])

write("13-two-plates", "Hurry", "This plate holds the door for a moment. Run",
  "Level 13, teach: a timed plate. It opens the door for 7 seconds; the run from\nthe plate, round one corner, takes about 4.",
  U(way([(-4.4, -3), (-4.4, 1)], 2), way([(-4.4, 1), (3, 1)], 2), gate(4.1, 1), box(4.2, -2.6, 7, 2)),
  (-0.6, 1), (5.7, -1.7), stars=(4, 6), plates=[plate("timer", -4.4, -3, 7)], doors=[door(4.1, 1, plate="timer")])

# ---- 14-15 warn. ----
A, PH = 0.08, 0.5
f = U(box(-6.4, -3.8, -0.8, 3.8), gate(-0.7, 2.4), gate(-0.7, -2.4), way([(0.1, 2.4), (5.3, 2.4), (5.3, 1.2)], 1.6), way([(0.1, -2.4), (5.3, -2.4), (5.3, -1.2)], 1.6))
f = f.difference(U(wall([(-6.5, 1.6), (-4.2, 1.6)]), wall([(-4.6, -3.9), (-4.6, -1.8)]), wall([(-2.5, 0.9), (-2.5, -0.9)])))
write("14-hurry", "Two doors", "Two plates, two doors. One is a lie",
  "Level 14, warn: each plate opens the door on the other side. The upper way\nstops right above the exit; only the lower one gets there.",
  warp(rough(f, 14, keep=[(-0.7, 2.4), (-0.7, -2.4), (-3.4, 0)]), A, PH), (-3.4, 0), (5.3, -1.1),
  [ob("table", -4.9, 0.2, turn=25), ob("box", -2.0, 2.9, turn=15), ob("chair", -3.2, -2.9, turn=30), ob("box", 2.6, 2.7, .5, .5, 20), ob("box", 2.4, -2.8, .5, .5, -15), ob("chair", -1.6, 0.2, turn=10)],
  stars=(5, 7), plates=[plate("up", -5.6, 2.9), plate("down", -5.6, -3.0)],
  doors=[door(-0.7, 2.4, amp=A, ph=PH, plate="down"), door(-0.7, -2.4, amp=A, ph=PH, plate="up")])

A, PH = 0.08, 2
f = box(-6.2, -4, 6.2, 4)
f = f.difference(U(wall([(-0.5, -4.1), (-0.5, 4.1)]), wall([(-0.5, -0.4), (6.3, -0.4)]), wall([(-6.3, -1.4), (-3.4, -1.4)]), wall([(-3.4, 4.1), (-3.4, 1.4)]),
      wall([(3.2, -0.4), (3.2, 2.4)]), wall([(2.6, -4.1), (2.6, -2.2)])))
f = U(f, gate(-0.5, 2.2), gate(-0.5, -2.6))
write("15-pick-a-plate", "Plate, then key", "One door hides what the other one wants",
  "Level 15, warn: a plate behind a wall opens the upper door, the key is at the\nback of that room, and the lower door wants it.",
  warp(rough(f, 15, keep=[(-0.5, 2.2), (-0.5, -2.6), (-5, 3), (5, 0.5)]), A, PH), (-4.9, 3), (5.2, -3.1),
  [ob("table", -4.8, 0.6, turn=-20), ob("box", -2.1, -0.4, turn=25), ob("shelf", -2.0, 3.3, turn=10), ob("chair", -2.8, -3.0, turn=15), ob("box", 1.4, 0.6, turn=35),
   ob("table", 4.8, 2.6, turn=15), ob("box", 1.2, -1.5, .5, .5, 20), ob("chair", 4.0, -1.4, turn=30)],
  stars=(7, 10), keys=[key("pink", 5.3, 0.4)], plates=[plate("p", -5.5, -3.2)],
  doors=[door(-0.5, 2.2, amp=A, ph=PH, plate="p"), door(-0.5, -2.6, amp=A, ph=PH, key="pink")])

# ---- 16-19 very hard. ----
A, PH = 0.1, 1
f = box(-7, -4.2, 7, 4.2)
f = f.difference(U(wall([(-2.8, -4.3), (-2.8, 2.6)]), wall([(1.4, 4.3), (1.4, -2.6)]), wall([(1.4, 0.6), (7.1, 0.6)]),
      wall([(-7.1, -1.4), (-4.6, -1.4)]), wall([(-5.2, 1.4), (-2.8, 1.4)]), wall([(-2.8, -1.0), (-0.9, -1.0)]), wall([(1.4, 1.6), (-0.9, 1.6)]), wall([(3.4, -4.3), (3.4, -1.9)])))
f = U(f, gate(4.6, 0.6, 90))
write("16-long-run", "Long run", "Learn the way first. Then press, and run in the dark",
  "Level 16, very hard: the door is beside the start, its timed plate at the other\nend of the maze. Light the way once, then run it from memory.",
  warp(rough(f, 16, keep=[(4.6, 0.6), (5.9, -3.2), (-6, -3.3), (-2.8, 3.4), (1.4, -3.4)]), A, PH), (5.9, -3.2), (2.4, 3.3),
  [ob("table", -4.4, -2.9, .8, .5, 80), ob("box", -6.2, 0.6, .5, .5, 15), ob("chair", -0.4, 0.3, turn=25), ob("box", -2.0, -3.6, .5, .5, 10), ob("box", 2.2, -0.2, .5, .5, 30), ob("shelf", 5.4, 2.6, turn=-40)],
  stars=(8, 11), plates=[plate("t", -6.1, -3.4, 13)], doors=[door(4.6, 0.6, 90, amp=A, ph=PH, plate="t")])

A, PH = 0.07, 3
xs = [(-6.9, -2.4), (-2.2, 2.2), (2.4, 6.9)]
f = U(box(-6.9, -0.8, 6.9, 0.8), *[box(a, 1.0, b, 4.4) for a, b in xs], *[box(a, -4.4, b, -1.0) for a, b in xs],
      gate(-3.3, 0.9, 90), gate(-1.3, 0.9, 90), gate(6.0, 0.9, 90), gate(-5.9, -0.9, 90), gate(1.4, -0.9, 90), gate(3.3, -0.9, 90))
f = f.difference(U(wall([(-4.4, 0.9), (-4.4, 3.2)]), wall([(-0.2, 0.9), (-0.2, 3.0)]), wall([(4.9, 0.9), (4.9, 3.2)]), wall([(-4.7, -0.9), (-4.7, -3.2)]), wall([(0.2, -0.9), (0.2, -3.2)]), wall([(4.5, -0.9), (4.5, -3.2)]),
      wall([(-2.4, -0.9), (-2.4, -0.1)]), wall([(2.2, 0.9), (2.2, 0.1)])))
write("17-the-key", "Behind closed doors", "Every door hides what the next one wants",
  "Level 17, very hard: six rooms on one corridor. Two are open and empty, one has\na plate; then a key, another key, and at last the exit, up and down the corridor.",
  warp(rough(f, 17, every=2.2, keep=[(-3.3, .9), (-1.3, .9), (6, .9), (-5.9, -.9), (1.4, -.9), (3.3, -.9), (-6.2, 0)]), A, PH), (-6.2, 0), (1.3, 1.9),
  [ob("box", -6.2, 3.4, .5, .5, 20), ob("table", -2.95, 2.4, .8, .45, 80), ob("box", 1.4, 3.8, .5, .5, 15), ob("chair", 3.4, 3.2, turn=35), ob("shelf", -3.6, -2.4, turn=70), ob("box", -5.8, -3.6, .5, .5, 10),
   ob("chair", 1.6, -2.6, turn=20), ob("table", 5.7, -2.2, turn=60), ob("box", 3.2, -3.7, .5, .5, 25)],
  stars=(11, 17), keys=[key("first", -1.3, -2.0), key("second", -5.8, 1.9)], plates=[plate("p", 3.5, 1.8, size=.7)],
  doors=[door(1.4, -0.9, 90, amp=A, ph=PH, plate="p"), door(-3.3, 0.9, 90, amp=A, ph=PH, key="first"), door(-1.3, 0.9, 90, amp=A, ph=PH, key="second")])

f = box(-7.2, -4.8, 7.2, 4.8)
def vault(x, y, deg):
    """A closed square room with one door hole, on the side facing deg."""
    a = math.radians(deg)
    return box(x - 1.25, y - 1.25, x + 1.25, y + 1.25).difference(U(box(x - 1.05, y - 1.05, x + 1.05, y + 1.05), gate(x + 1.15 * math.cos(a), y + 1.15 * math.sin(a), deg, 1.1)))
def vdoor(x, y, deg, p):
    a = math.radians(deg); return door(x + 1.15 * math.cos(a), y + 1.15 * math.sin(a), deg, 1.1, plate=p)
V = [(-2.4, 2.3, 180, "c"), (1.1, -1.7, 90, "a"), (4.6, 1.5, 0, "b")]
f = f.difference(U(*[vault(*v[:3]) for v in V], wall([(-7.3, 0.4), (-5.3, 0.4)]), wall([(-1.6, -4.9), (-1.6, -2.6)]), wall([(4.2, -4.9), (4.2, -2.4), (5.5, -2.4)]), wall([(1.2, 4.9), (1.2, 2.2)])))
pil = [(-4.9, -1.0, .8, 20), (-5.6, 2.9, .7, -15), (-3.4, -2.9, .9, 35), (-1.9, -0.8, .8, 10), (-3.4, -0.1, .6, 40), (0.2, 1.3, .8, 25), (2.5, 0.9, .7, -20), (3.0, -1.4, .7, 30), (2.6, 3.9, .8, 12), (5.6, -0.9, .8, -30)]
write("18-plate-then-key", "Three vaults", "Three plates, three vaults. The light knows which one",
  "Level 18, very hard: three locked vaults among the pillars, and a plate behind\na wall for each. Two vaults are empty. The plate for the exit is the last one\nmost people find.",
  rough(f, 18, keep=[(-6.4, -4)] + [v[:2] for v in V] + [(5.7, 1.5), (-3.6, 2.3), (1.1, -.5)]), (-6.4, -4), (4.6, 1.5),
  [ob("pillar", x, y, s, s, t) for x, y, s, t in pil], stars=(6, 14),
  plates=[plate("a", -6.3, 1.3), plate("b", 5.2, -3.8), plate("c", 2.0, 2.9)], doors=[vdoor(*v) for v in V])

A, PH = 0.1, 1.5
X = lambda c, r: (round(-6.6 + 2.2 * c, 2), round(-4.4 + 2.2 * r, 2))
def path(*cells): return way([X(*c) for c in cells], 1.3)
f = U(path((0,4),(2,4),(2,2),(0,2),(0,0),(3,0)), path((2,2),(4,2),(4,0),(6,0)), path((4,2),(4,4),(5,4)), path((4,2),(6,2),(6,4)), path((2,4),(3,4)), path((0,2),(0,3)), path((1,0),(1,1)), path((5,0),(5,1)))
d1, d2 = X(3, 2), X(5, 2)
write("19-quick-key", "One way in", "Once you are in, the only way out is through",
  "Level 19, very hard: a burrow. The timed plate is at the end of the tunnels and\nits door halfway back. It shuts behind you: the key is inside, and so is the\nlast door, so nobody gets stuck.",
  warp(rough(f, 19, every=2.2, keep=[d1, d2, X(0, 4), X(3, 0)]), A, PH), X(0, 4), X(6, 4),
  [ob("box", -4.4, 5.0 - 0.25, .3, .3, 15), ob("chair", -6.95, -2.2, .25, .3, 20), ob("box", 1.8, 2.2, .3, .3, 25), ob("box", 5.5, -4.75, .3, .3, 10)],
  stars=(9, 14), keys=[key("pink", *X(6, 0))], plates=[plate("t", *X(3, 0), 10.5)],
  doors=[door(*d1, w=1.3, amp=A, ph=PH, plate="t"), door(*d2, w=1.3, amp=A, ph=PH, key="pink")])

# ---- 20: the exam, and the first red wall. ----
R, C = 8.0, 3.4
ap = lambda r: r * math.cos(math.pi / 6)
P = lambda r, d: (round(r * math.cos(math.radians(d)), 2), round(r * math.sin(math.radians(d)), 2))
spoke = lambda d: wall([P(C - 0.02, d), P(R + 0.3, d)])
MID = (R + C) / 2
f = ngon(R, 6, 0).difference(U(ngon(C, 6, 0).exterior.buffer(0.1, join_style="mitre"), *[spoke(60 * i) for i in range(6)],
      wall([P(ap(C), 100), P(5.3, 97)]), wall([P(ap(R) + .1, 38), P(5.0, 34)]), wall([P(ap(R) + .1, 143), P(4.9, 146)]), wall([P(ap(C), -26), P(5.2, -28)])))
# Wedges 0-5 stand at -90, -30, 30, 90, 150, 210 degrees; the spoke between k and k+1 at -60 + 60k.
holes = {240: 6.6, 180: 4.4, 0: 6.7, -60: 4.6, 120: 6.4}
f = U(f, *[gate(*P(r, d), d + 90) for d, r in holes.items()], gate(*P(ap(C), 210), 210))
G = lambda d: (*P(holes[d], d), d + 90)
write("20-locked-hotel", "The wheel", "24 waves, no more. And something red is waiting",
  "Level 20: the exam of chapter 2, and the first red wall. Six rooms round a hub:\na plate opens the right side, the key there opens the top, and a timed plate\nthere opens the hub. In the hub a red wall stands between the door and the\nexit. It kills. A small red post beside the door shows itself first, to anyone\nwho sends a wave there. Chapter 3 is about red.",
  rough(f, 20, every=2.6, keep=[(0, -5), P(ap(C), 210), P(2.6, 210), (0, 0)] + [P(r, d) for d, r in holes.items()]), (0, -5.2), P(1.75, 30),
  [ob("table", 1.3, -6.2, turn=30), ob("box", -1.9, -6.2, .5, .5, 20), ob("shelf", *P(5.6, 205), turn=60), ob("box", *P(5.8, 160), turn=25), ob("chair", *P(4.2, 222), turn=10), ob("box", *P(6.0, -20), turn=15),
   ob("table", *P(5.2, 15), .8, .5, 70), ob("box", *P(6.0, 80), .5, .5, 10), ob("chair", *P(4.6, 70), turn=35),
   {**ob("wall", 0, 0, 0.2, 2.6, 30), "type": "silent"}, {**ob("pillar", *P(2.35, 185), .3, .3, 30), "type": "silent"}],
  stars=(13, 19), limit=24, red=True, keys=[key("pink", *P(5.9, 45))], plates=[plate("p", *P(5.9, 135)), plate("t", *P(5.0, 109), 9, .7)],
  doors=[door(*G(-60), plate="p"), door(*G(120), key="pink"), door(*P(ap(C), 210), 210, plate="t")])
