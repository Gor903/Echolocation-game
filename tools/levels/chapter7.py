"""Levels 61-70 (chapter 7: hunters that guess). Run: python3 chapter7.py cloud/levels
It goes 2.5 m past the last wave, the way the last two lead: point it wrong, then walk in silence."""
from plans import *

write("61-point-it-wrong", "Point it wrong", "It goes where your last two waves lead. Lead it the wrong way",
  "Level 61, teach: a ring with two ways round. Two waves toward one side, then\nwalk the other side in silence.",
  U(ngon(4.6, 6, 0).difference(ngon(2.3, 6, 0)), box(-6.6, -.8, -3.8, .8), box(3.8, -.8, 6.6, .8)), (-6.0, 0), (6.0, 0), stars=(3, 6),
  hunters=[guess(3.3, 0, 1.3)])

f = U(box(-6.4, 1.0, 6.4, 2.4), box(-6.4, -2.4, 6.4, -1.0), *[box(x - .7, -1.2, x + .7, 1.2) for x in (-5.7, -1.7, 2.3)])
write("62-change-sides", "Change sides", "It runs ahead of you. Turn off before you get there",
  "Level 62, teach: two long halls with ways between them. The hunter waits ahead\nin the hall you seem to take, so change halls.",
  f, (-5.7, 0), (5.8, -1.7), stars=(3, 6), hunters=[guess(3.9, -1.7, 1.3)])

f = U(box(-2.8, -2.8, 2.8, 2.8), box(-6.4, -1, -2.7, 1), box(2.7, -1, 6.4, 1), box(-1, 2.7, 1, 4.4), box(-.65, -5, .65, -2.7)).difference(box(-.9, -.9, .9, .9))
write("63-same-spot", "Same spot", "Two waves from one place tell it nothing. Then it just comes to you",
  "Level 63, teach: the hunter stands by the only way out. Two waves from the same\nspot bring it to that spot, like a hunter that listens.",
  f, (-5.6, 0), (0, -4.4), stars=(3, 6), hunters=[guess(0, -2.2, 1.3)])

f = box(-7.2, -3.2, 7.2, 3.2)
for x, g in ((-3.8, (2.1, -1.0)), (0, (1.0, -2.2)), (3.8, (2.2, -1.4))): f = split(f, x=x, gaps=g, w=1.4)
write("64-zigzag", "Zigzag", "Two ways through every wall. It guesses one, you take the other",
  "Level 64, warn: four rooms with two doorways in every wall between them.",
  rough(f, 64, keep=[(x, y) for x in (-3.8, 0, 3.8) for y in (2.2, 1, -1.2, -2.2)]), (-6.4, 0), (6.5, -2.3),
  [ob("box", -5.0, -2.3, .5, .5, 20), ob("chair", -1.9, 2.6, turn=30), ob("table", 1.9, -0.6, .8, .4, 10), ob("box", 5.6, 1.2, .5, .5, 15)],
  stars=(4, 8), hunters=[guess(2.6, 1.6, 1.4)])

f = ngon(6.2, 12, 15).difference(U(*[turned(*P(3.2, a), a, 1.5, 2.2) for a in (60, 180, 300)]))
write("65-round-the-pillars", "Round the pillars", "Three blocks, many ways. Make it believe in one of them",
  "Level 65, warn: a round hall with three blocks. The hunter starts in the\nmiddle, and every way to the exit goes near it.",
  rough(f, 65), P(5.2, 172), P(5.2, 5), [post(*P(5.3, 100), .3), post(*P(5.3, 262), .3), post(1.2, 0, .3), ob("chair", *P(5.3, 140), turn=20), ob("box", *P(5.4, 320), .5, .5, 25)],
  stars=(4, 8), hunters=[guess(-0.4, 0, 1.4)])

f = split(split(box(-7.2, -4.2, 7.2, 4.2), x=-2.6, gaps=(3.0, -3.0), w=1.4), x=3.4, gaps=(3.0,), w=1.2)
f = f.difference(U(wall([(-1.0, 1.4), (-1.0, -1.4), (1.8, -1.4), (1.8, 1.4), (0.9, 1.4)]), wall([(-7.3, 0), (-4.4, 0)]), wall([(4.9, 0.6), (4.9, -4.3)])))
write("66-in-the-pen", "In the pen", "One way in, one way out, and it knows where you are going",
  "Level 66, very hard: the key lies in a pen with one opening. Going in is easy;\nthe hunter waits where your waves lead, which may be the way out.",
  rough(f, 66, keep=[(-2.6, 3), (-2.6, -3), (3.4, 3), (-1, 1.4), (.4, 1.4), (-1, 0), (1.8, 0), (.4, -1.4), (1.8, 1.4), (-4.4, 0), (4.9, .6)]), (-6.4, -3.2), (6.2, -3.2),
  [ob("box", -5.4, 1.2, .5, .5, 20), ob("table", -4.6, 3.5, .8, .4, 5), ob("chair", -3.6, -1.2, turn=30), ob("box", 4.2, -3.4, .4, .4, 15), ob("chair", 6.4, 2.6, turn=10)],
  stars=(7, 12), keys=[key("pink", 0.9, -0.6)], doors=[door(3.4, 3.0, key="pink")], hunters=[guess(2.6, -2.4, 1.5)])

f = box(-7.4, -4.4, 7.4, 4.4).difference(U(box(-5.6, -2.8, -3.2, .2), box(-5.6, 1.7, -1.2, 2.9), box(-1.6, -2.8, .6, .2), box(.4, 1.7, 2.6, 2.9), box(2.2, -1.2, 5.6, .2), box(4.2, 1.7, 5.7, 4.5), box(2.2, -4.5, 3.4, -2.7)))
write("67-two-minds", "Two minds", "One comes to your wave. The other one goes past it",
  "Level 67, very hard: a small town with a hunter that listens and one that\nguesses. One wave moves both of them.",
  rough(f, 67, every=2.2), (-6.6, -3.6), (6.6, 3.6), [ob("box", -6.9, 3.8, .4, .4, 20), ob("chair", -2.4, -3.9, .3, .3, 10), ob("box", 6.9, -3.9, .4, .4, 25), ob("chair", 3.4, 4.0, .3, .3, 30)],
  stars=(5, 10), hunters=[ear(1.4, 0.9, 1.3), guess(6.5, -2.0, 1.4)])

f = U(box(-7.2, -4.0, -3.4, 4.0), box(-3.2, -4.0, 3.4, 4.0), box(3.6, -4.0, 7.2, 4.0), gate(-3.3, 3.0, w=1.4), gate(-3.3, -3.0, w=1.4), gate(3.5, -3.0))
f = f.difference(U(box(-1.7, -1.9, 1.8, -.7), box(-1.7, .7, .3, 1.9), wall([(-5.4, -4.1), (-5.4, 1.6)]), wall([(5.4, 1.0), (7.3, 1.0)]), wall([(3.6, -1.2), (5.8, -1.2)])))
write("68-hurry", "Hurry", "Fourteen seconds, a walker, and one that knows where you run",
  "Level 68, very hard: a timed plate, a hunter on its round and one that guesses.\nTwo waves toward the plate send it the wrong way.",
  rough(f, 68, keep=[(-3.3, 3), (-3.3, -3), (3.5, -3), (-5.4, 1.6), (5.4, 1), (5.8, -1.2)]), (-4.4, -3.3), (6.5, 3.2),
  [ob("box", -6.6, 3.4, .5, .5, 20), ob("chair", -4.2, 1.0, turn=30), ob("chair", 2.8, 3.5, .35, .35, 10), ob("box", 6.6, -3.3, .5, .5, 15)],
  stars=(7, 13), plates=[plate("t", -6.4, -3.2, 14)], doors=[door(3.5, -3.0, plate="t")],
  hunters=[guess(2.7, -0.2, 1.4), patrol((-2.5, 3.0), (2.4, 3.0), (2.4, 0), (-2.5, 0), speed=1.4)])

f = U(path((0, 4), (3, 4), (3, 2), (0, 2), (0, 4)), path((0, 2), (0, 0), (2, 0), (2, 2)), path((3, 3), (5, 3), (5, 1), (3, 1), (3, 3)), path((2, 0), (6, 0), (6, 4), (5, 4), (5, 3)), path((5, 1), (5, 0)), path((1, 2), (1, 1)), path((4, 1), (4, 1)), path((3, 4), (4, 4)))
write("69-the-burrow", "The burrow", "Two that guess, and red where the tunnels end",
  "Level 69, very hard: a burrow of rings with two hunters that guess. Dead ends\nare red.",
  rough(f, 69, every=2.2, keep=[X(1, 1), X(4, 4)] + [X(c, r) for c in range(7) for r in range(5)]), X(0, 4), X(6, 4), [ob("box", -4.4, -4.8, .3, .3, 15), ob("chair", 2.2, -4.0, .3, .3, 10)],
  stars=(6, 11), red=True, red_walls=[end(1, 1, 0, -1), end(4, 4, 1, 0)], hunters=[guess(*X(3, 1), 1.4), guess(*X(5, 0), 1.4)])

f = Polygon([(-7.6, -2.8), (-5.4, -5), (5.4, -5), (7.6, -2.8), (7.6, 2.8), (5.4, 5), (-5.4, 5), (-7.6, 2.8)])
f = f.difference(U(box(-9, -.1, 9, .1), box(-1.9, -9, -1.7, 0), box(3.3, -9, 3.5, 0), box(-2.9, 0, -2.7, 9), box(2.3, 0, 2.5, 9)))
f = U(f, gate(-6.4, 0, 90), gate(-1.8, -3.6), gate(0.9, 0, 90, 1.3), gate(2.4, 1.3), gate(5.8, 0, 90))
f = f.difference(U(box(-.3, -3.2, 1.7, -1.7), wall([(-5.0, 0), (-5.0, 2.8)]), wall([(-4.0, -5.1), (-4.0, -2.2)]), box(-1.2, 1.7, .8, 3.1), wall([(4.4, -5.1), (4.4, -2.0)]), box(3.8, 2.6, 5.0, 3.6)))
write("70-dont-stay", "Don't stay", "28 waves, no more. The last room strikes. Know the way out before you go in",
  "Level 70: the exam of chapter 7, and the first dead zone. A plate, a key, a\nhunter that guesses and one on its round. The last room warns, then kills\neverywhere in it: listen from the doorway, then run. Chapter 8 is about them.",
  rough(f, 70, every=2.4, keep=[(-6.4, 0), (-1.8, -3.6), (.9, 0), (2.4, 1.3), (5.8, 0), (-5, 2.8), (-4, -2.2), (4.4, -2)] + [(2.4, y) for y in range(6)] + [(x, 0) for x in range(-2, 8)]), (-2.8, -4.2), (5.4, -4.2),
  [ob("box", -5.8, -2.0, .5, .5, 20), ob("table", -5.6, 4.2, .8, .4, 5), ob("chair", -3.6, 0.9, turn=30), ob("chair", 6.8, -2.4, turn=15)],
  stars=(9, 16), limit=28, plates=[plate("p", -3.7, 3.9)], keys=[key("pink", 2.7, -4.3)], doors=[door(-1.8, -3.6, plate="p"), door(2.4, 1.3, key="pink")],
  hunters=[guess(2.6, -1.0, 1.4), patrol((-2.0, 1.0), (1.6, 0.9), (1.6, 3.9), (-2.0, 3.9), speed=1.3)], zones=[zone(2.52, .12, 7.6, 5, 2.4)])
