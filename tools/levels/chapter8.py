"""Levels 71-80 (chapter 8: dead zones). Run: python3 chapter8.py cloud/levels
A room strikes a few seconds after the first step in, everywhere in it. Doorways are safe."""
from plans import *

f = split(split(box(-6.4, -2.6, 6.4, 2.6), x=-1.8, gaps=(-1.2,), w=1.4), x=1.8, gaps=(-1.2,), w=1.4)
write("71-listen-then-run", "Listen, then run", "The striped room strikes. Send a wave from the doorway, then run straight through",
  "Level 71, teach: one dead zone between two safe rooms, the way out straight\nahead.",
  f, (-5.4, 1.4), (5.4, 1.4), stars=(3, 6), zones=[zone(-1.7, -2.6, 1.7, 2.6, 2.4)])

f = split(split(box(-6.4, -2.6, 6.4, 2.6), x=-2.4, gaps=(1.6,), w=1.4), x=2.0, gaps=(-1.7, 1.7), w=1.3).difference(U(wall([(-0.4, 2.7), (-0.4, 0.2)]), wall([(2.0, 0), (3.7, 0)]), wall([(3.6, 0), (3.6, 2.7)])))
write("72-the-wrong-door", "The wrong door", "Two doorways out, and one leads nowhere. Find out before you go in",
  "Level 72, teach: a dead zone with two ways out. One is a small closed room:\nsafe, but a dead end.",
  f, (-5.6, -1.6), (5.6, -1.6), stars=(4, 7), zones=[zone(-2.3, -2.6, 1.9, 2.6, 3.0)])

f = split(split(split(box(-7.0, -2.4, 7.0, 2.4), x=-3.6, gaps=(1.2,), w=1.4), x=-0.2, gaps=(-0.7,), w=1.4), x=3.2, gaps=(1.2,), w=1.4)
write("73-one-by-one", "One by one", "Rest in the doorways. Each room starts its own count",
  "Level 73, teach: two dead zones, one after the other. The doorway between\nthem is safe.",
  f, (-5.4, 1.6), (6.1, 1.2), stars=(3, 6), zones=[zone(-3.5, -2.4, -.3, 2.4, 2.8), zone(-.1, -2.4, 3.1, 2.4, 2.8)])

f = split(split(box(-7.2, -3.4, 7.2, 3.4), x=-2.0, gaps=(2.2,), w=1.4), x=2.0, gaps=(-2.2,), w=1.4).difference(U(box(-.6, -.6, .6, .6), wall([(4.6, -3.5), (4.6, -2.9)])))
write("74-grab-it", "Grab it", "The key is inside. In, take it, and out again",
  "Level 74, warn: the key lies in a dead zone, not far from the doorway you come\nin by.",
  rough(f, 74, keep=[(-2, 2.2), (2, -2.2), (4.6, 1.2)]), (-6.4, -2.2), (6.3, -2.2),
  [ob("box", -5.2, 0.6, .5, .5, 20), ob("chair", -4.0, -2.4, turn=30), ob("table", 5.6, 2.8, .8, .4, 5), ob("box", -1.2, -2.6, .5, .5, 15)],
  stars=(5, 9), keys=[key("pink", 1.2, 2.6)], doors=[door(2.0, -2.2, w=1.4, key="pink")], zones=[zone(-1.9, -3.4, 1.9, 3.4, 3.6)])

f = ngon(6.6, 12, 15).difference(ngon(3.0, 12, 15)).difference(U(*[wall([P(2.8, a), P(6.8, a)]) for a in (45, 135, 225, 315)]))
f = U(f, *[turned(*P(r, a), a - 90, .5, 1.3).intersection(ngon(6.6, 12, 15)) for a, r in ((45, 3.9), (135, 5.4), (225, 3.9), (315, 5.4))])
def sector(a0, a1): return {"points": [list(P(r, a)) for r, a in [(2.95, a0 + 2.4), (6.75, a0 + 1.2), (7.0, (2 * a0 + a1) / 3), (7.0, (a0 + 2 * a1) / 3), (6.75, a1 - 1.2), (2.95, a1 - 2.4), (2.75, (a0 + a1) / 2)]], "warn": 3.4, "rest": 1}
write("75-the-clockface", "The clockface", "Two quarters strike. Two are safe. Both ways round lead there",
  "Level 75, warn: a ring cut in four. The quarters above and below strike;\neither one is a way to the exit.",
  rough(f, 75, keep=[P(r, a) for a in (45, 135, 225, 315) for r in (3.9, 5.4)]), P(4.8, 180), P(4.8, 0),
  [ob("box", *P(5.8, 160), .5, .5, 20), ob("chair", *P(3.9, 200), turn=30), ob("chair", *P(5.9, 80), .35, .35, 10), ob("box", *P(5.6, 285), .4, .4, 15), ob("table", *P(5.8, 20), .8, .4, 100)],
  stars=(4, 8), zones=[sector(45, 135), sector(225, 315)])

f = box(-7.2, -4.4, 7.2, 4.4)
f = split(split(split(split(f, x=-2.4), x=2.4), y=-1.5), y=1.5)
f = U(f, gate(-2.4, -3.0), gate(-4.8, -1.5, 90), gate(0, -1.5, 90), gate(2.4, -2.6), gate(-2.4, 0.5), gate(2.4, 0), gate(-5.6, 1.5, 90), gate(1.2, 1.5, 90), gate(-2.4, 3.4), gate(4.8, 1.5, 90), gate(4.8, -1.5, 90))
write("76-nine-rooms", "Nine rooms", "Four of them strike. Plan your way through the others",
  "Level 76, very hard: nine rooms, four of them dead zones, and a door that\nneeds the key from the far corner.",
  rough(f, 76, every=2.2, keep=[(x, y) for x in (-2.4, 2.4) for y in (-3, 0, 3.4)] + [(-4.8, -1.5), (0, -1.5), (-5.6, 1.5), (1.2, 1.5), (4.8, 1.5), (4.8, -1.5)]), (-6.4, -3.6), (6.4, 3.6),
  [ob("box", -3.4, -3.9, .4, .4, 20), ob("chair", -6.4, 0.7, turn=30), ob("table", 0.0, 3.7, .8, .4, 5), ob("box", 6.5, -0.7, .5, .5, 15), ob("chair", -1.4, 0.8, turn=10)],
  stars=(6, 11), keys=[key("pink", 6.3, -3.6)], doors=[door(4.8, 1.5, 90, key="pink")],
  zones=[zone(-2.3, -4.4, 2.3, -1.6, 2.8), zone(-7.2, -1.4, -2.5, 1.4, 2.8), zone(2.5, -1.4, 7.2, 1.4, 2.8), zone(-2.3, 1.6, 2.3, 4.4, 2.8)])

f = split(split(box(-7.2, -3.8, 7.2, 3.8), x=-2.2, gaps=(2.6, -2.6), w=1.4), x=2.6, gaps=(2.6, -2.6), w=1.4)
f = f.difference(U(wall([(-7.3, 0), (-4.6, 0)]), box(-.5, -.7, .9, .7), box(4.0, -1.3, 5.6, 1.3), wall([(5.5, -1.2), (7.3, -1.2)])))
write("77-both-at-once", "Both at once", "It hears you, the room counts, and you can't wait inside",
  "Level 77, very hard: a listener behind a dead zone. Call it to one doorway and\nrun through to the other.",
  rough(f, 77, keep=[(-2.2, 2.6), (-2.2, -2.6), (2.6, 2.6), (2.6, -2.6), (-4.6, 0)]), (-6.4, -2.6), (6.5, -0.4),
  [ob("box", -5.0, 1.6, .5, .5, 20), ob("chair", -3.4, -0.4, turn=30), ob("box", 6.6, 3.2, .4, .4, 15), ob("chair", 3.6, -3.2, .35, .35, 10)],
  stars=(5, 10), hunters=[ear(3.3, 0.4, 1.4)], zones=[zone(-2.1, -3.8, 2.5, 3.8, 3.0)])

f = split(split(box(-7.4, -3.8, 7.4, 3.8), x=-3.4, gaps=(-2.6,)), x=3.4, gaps=(-2.6,))
f = split(f.difference(U(box(-3.4, .2, 3.4, .4))), x=0) .union(gate(0, -1.0, w=1.3)) .union(gate(-3.4, 2.4)).union(gate(3.4, 2.4)).union(box(-.2, .4, .2, 3.8))
f = f.difference(U(wall([(-7.5, .3), (-5.0, .3)]), wall([(5.0, -.6), (7.5, -.6)]), wall([(5.2, 3.9), (5.2, 1.2)])))
write("78-double-time", "Double time", "The door has a clock, the rooms have theirs. Learn the way first",
  "Level 78, very hard: a timed plate, and two dead zones on the short way to its\ndoor. The long hall is safe but patrolled.",
  rough(f, 78, keep=[(-3.4, -2.6), (3.4, -2.6), (0, -1), (-3.4, 2.4), (3.4, 2.4), (-5, .3), (5, -.6)]), (-4.4, 1.6), (6.6, 3.0),
  [ob("box", -6.6, 3.0, .5, .5, 20), ob("chair", -4.2, -0.7, turn=30), ob("chair", 6.6, 0.6, turn=10)],
  stars=(5, 10), plates=[plate("t", -6.6, -2.8, 11)], doors=[door(3.4, -2.6, plate="t"), door(3.4, 2.4, plate="t")],
  hunters=[patrol((-2.6, 2.1), (2.6, 2.1), speed=1.5, loop=False)], zones=[zone(-3.3, -3.8, -.1, .2, 2.8), zone(.1, -3.8, 3.3, .2, 2.8)])

f = U(path((0, 0), (0, 2), (2, 2), (2, 0), (0, 0)), path((2, 1), (4, 1), (4, 3), (2, 3), (2, 1)), path((4, 3), (6, 3), (6, 1), (4, 1)), path((6, 3), (6, 4), (3, 4)), path((0, 2), (0, 4), (1, 4)), path((3, 1), (3, 0)), path((6, 1), (6, 0)), path((3, 4), (3, 3)))
tun = lambda c0, r0, c1, r1, w: zone(X(c0, r0)[0] - (.7 if c0 == c1 else -.7), X(c0, r0)[1] - (.7 if r0 == r1 else -.7), X(c1, r1)[0] + (.7 if c0 == c1 else -.7), X(c1, r1)[1] + (.7 if r0 == r1 else -.7), w)
write("79-short-cuts", "Short cuts", "The short tunnels strike. The long ones have someone in them",
  "Level 79, very hard: a burrow with a hunter that guesses. Three tunnels\nstrike, and the dead ends are red.",
  rough(f, 79, every=2.2, keep=[X(c, r) for c in range(7) for r in range(5)]), X(0, 0), X(5, 4), [ob("box", -4.4, -4.8, .3, .3, 15), ob("chair", 2.4, 2.6, .3, .3, 10)],
  stars=(6, 11), red=True, red_walls=[end(3, 0, 0, -1), end(6, 0, 0, -1), end(1, 4, 1, 0)], hunters=[guess(*X(4, 2), 1.4)],
  zones=[tun(2, 1, 4, 1, 2.6), tun(2, 3, 4, 3, 2.6), tun(4, 3, 6, 3, 2.6)])

f = Polygon([(-7.8, -3.2), (-6.0, -5), (6.0, -5), (7.8, -3.2), (7.8, 3.2), (6.0, 5), (-6.0, 5), (-7.8, 3.2)])
f = f.difference(U(box(-9, -.1, 9, .1), *[box(x - .1, a, x + .1, b) for x, a, b in ((-3.0, -9, 0), (2.2, -9, 0), (-2.2, 0, 9), (3.0, 0, 9))]))
f = U(f, gate(-3.0, -3.4), gate(2.2, -1.4), gate(5.4, 0, 90), gate(3.0, 3.2), gate(-2.2, 2.0, w=1.3))
f = f.difference(U(wall([(-5.2, 0), (-5.2, -2.6)]), box(-1.4, -3.2, .4, -1.8), box(4.2, -3.4, 5.8, -2.0), box(-.6, 1.8, 1.2, 3.2), wall([(-5.4, 5.1), (-5.4, 1.7)]), box(-4.2, 1.6, -3.4, 2.6)))
write("80-everything", "Everything", "30 waves, no more. A walker, a listener, a guesser, and two rooms that strike",
  "Level 80: the exam of chapter 8, with everything from 41 to 79: a plate, a\nlistener by the first door, a dead zone, a guesser with the key, a hunter on\nits round and a dead zone before the exit.",
  rough(f, 80, every=2.4, keep=[(-3, -3.4), (2.2, -1.4), (5.4, 0), (3, 3.2), (-2.2, 2.0), (-5.2, -2.6), (-5.4, 1.7)] + [(x, 0) for x in range(-8, 9)]), (-7.0, -1.0), (-6.6, 3.0),
  [ob("box", -6.4, -3.6, .5, .5, 20), ob("chair", 7.0, 2.6, turn=30), ob("table", 5.0, 4.4, .8, .4, 5)],
  stars=(10, 18), limit=30, plates=[plate("p", -4.1, -.9)], keys=[key("pink", 6.8, -3.0)], doors=[door(-3.0, -3.4, plate="p"), door(5.4, 0, 90, key="pink")],
  hunters=[ear(1.4, -4.2, 1.4), guess(3.2, -4.2, 1.4), patrol((-1.4, 1.0), (2.2, 1.0), (2.2, 4.1), (-1.4, 4.1), speed=1.4)], zones=[zone(3.1, .12, 7.8, 5, 2.8), zone(-7.8, .12, -2.3, 5, 3.6)])
