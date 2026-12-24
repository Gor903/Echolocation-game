"""Levels 51-60 (chapter 6: hunters that listen). Run: python3 chapter6.py cloud/levels
Every room with a listener has a way round, so there is always a way out behind it."""
from plans import *

# ---- 51-53 teach: clean rooms, one thing about listeners each. ----
write("51-call-and-go", "Call and go", "It walks to where you last sent a wave. Don't be there",
  "Level 51, teach: one listener and a block to walk round. It comes one way, you\ngo the other.",
  U(box(-5.4, -3.3, 5.2, 3.3).difference(box(-3.2, -1.3, 3.0, 1.3)), box(5.1, -0.9, 6.9, 0.9)), (-4.4, -0.4), (6.0, 0), stars=(3, 6),
  hunters=[ear(4.1, 2.2, 1.2)])

f = U(box(-6.4, -0.55, 6.4, 0.55), box(-3.8, -2.0, -2.4, 0.4), box(0.9, -0.4, 2.3, 2.0), box(5.3, -3.2, 6.4, 0.4))
write("52-let-it-pass", "Let it pass", "Call it, step aside, and let it walk by",
  "Level 52, teach: a corridor too narrow to share. Send a wave at the end, hide in\na pocket, and leave behind the listener's back.",
  f, (-5.7, 0), (5.85, -2.5), stars=(3, 6), hunters=[ear(4.3, 0, 1.2)])

f = U(box(-6.4, -3, -0.1, 3), box(0.1, -3, 6.4, 3), gate(0, 1.9)).difference(U(wall([(3.0, 3.1), (3.0, -0.6)])))
write("53-walls-have-ears", "Walls have ears", "A wall won't hide a wave. Choose where you send the last one",
  "Level 53, teach: the listener waits behind the shut door, and hears through the\nwall. The last wave before the door has to be far from it.",
  f, (-5.4, -2.0), (5.3, 2.1), stars=(3, 6), keys=[key("pink", -1.2, -2.2)], doors=[door(0, 1.9, key="pink")], hunters=[ear(1.5, 1.8, 1.3)])

# ---- 54-55 warn. ----
f = U(box(-5.8, -3.5, 5.8, 3.5).difference(U(box(-3.7, -1.5, -0.8, 1.5), box(0.8, -1.5, 3.7, 1.5))), box(5.7, 1.9, 7.4, 3.5), box(-0.9, -4.9, 0.9, -3.4))
write("54-both-sides", "Both sides", "Two of them, and both hear you. Leave before they meet",
  "Level 54, warn: two blocks and a listener on each side. Both walk to the same\nplace, so the street between the blocks is free for a moment.",
  rough(f, 54, keep=[(5.8, 1.9), (-.9, -3.5), (.9, -3.5)]), (0, -4.1), (6.6, 2.7), [ob("box", -5.3, 3.0, .5, .5, 20), ob("chair", 5.3, -3.0, turn=30)],
  stars=(4, 7), hunters=[ear(-4.75, 0.3, 1.3), ear(4.75, -0.3, 1.3)])

f = box(-7.2, -3.4, 7.2, 3.4)
for x in (-2.5, 2.5): f = f.difference(box(x - .1, -3.5, x + .1, 3.5)).union(U(gate(x, 2.3, w=1.4), gate(x, -2.3, w=1.4)))
f = f.difference(U(wall([(-7.3, 0), (-4.6, 0)]), wall([(0, -1.0), (0, 1.0)], 1.8), wall([(4.6, 0.2), (7.3, 0.2)])))
write("55-two-doorways", "Two doorways", "It takes the short way. Take the other one",
  "Level 55, warn: three rooms with two doorways between them. The listener starts\nin the middle and takes the shorter way to every wave.",
  rough(f, 55, keep=[(x, y) for x in (-2.5, 2.5) for y in (2.3, -2.3)] + [(-4.6, 0), (4.6, .2)]), (-6.4, -2.4), (6.4, 2.4),
  [ob("box", -4.9, 1.7, .5, .5, 20), ob("chair", -6.3, 2.6, turn=30), ob("table", 3.9, 2.8, .8, .4, 5), ob("box", 6.5, -2.5, .5, .5, 15), ob("shelf", -4.0, -3.0, .9, .3, 5)],
  stars=(4, 8), hunters=[ear(1.7, 0, 1.4)])

# ---- 56-59 very hard. ----
hexa, inner = ngon(6.9, 6, 0), ngon(3.9, 6, 0)
f = hexa.difference(inner.exterior.buffer(.1, join_style="mitre"))
f = U(f, turned(0, 3.38, 0, 1.6, .5), turned(0, -3.38, 0, 1.6, .5)).difference(U(box(-1.0, -0.9, 0.2, 0.9), wall([(2.3, 3.2), (3.7, 6.2)]), wall([(2.3, -3.2), (3.7, -6.2)])))
f = U(f, turned(3.0, 4.7, -25, .5, 1.2)).intersection(hexa)
write("56-lure-it-out", "Lure it out", "The key is where it sleeps. Get it out of there first",
  "Level 56, very hard: the key and the listener share the middle room, which has\ntwo doorways. Call it to one side and go in by the other.",
  rough(f, 56, keep=[(0, 3.4), (0, -3.4), (.8, 3.4), (-.8, 3.4), (.8, -3.4), (-.8, -3.4), (2.95, 4.6), (2.3, 3.2), (3.7, 6)]), (-5.3, 0), (4.3, -3.3),
  [ob("box", -4.2, 3.2, .4, .4, 20), ob("chair", -3.9, -3.7, .35, .35, 30), ob("chair", 5.2, 2.0, .35, .35, 15)],
  stars=(6, 10), keys=[key("pink", 1.4, 0)], doors=[door(3.0, 4.7, -25, key="pink")], hunters=[ear(2.3, 0.6, 1.5)])

f = box(-7.4, -3.8, 7.4, 3.8).difference(U(wall([(-4.7, -3.9), (-4.7, 3.9)]), wall([(4.5, -3.9), (4.5, 3.9)]), box(-2.9, 0.2, -0.7, 2.0), box(0.9, 0.2, 2.8, 2.0), box(-2.9, -2.1, 0.7, -1.3), wall([(-7.5, -0.2), (-6.1, -0.2)]), wall([(2.4, -3.9), (2.4, -1.3)]), wall([(5.9, 1.2), (7.5, 1.2)])))
f = U(f, gate(-4.7, 2.8, w=1.4), gate(-4.7, -2.9, w=1.4), gate(4.5, -2.6))
write("57-no-time-to-hide", "No time to hide", "The plate is loud enough to run from. Which way will it come?",
  "Level 57, very hard: a timed plate, two doorways out of its room, and a listener\nsomewhere between the plate and the door.",
  rough(f, 57, keep=[(-4.7, 2.8), (-4.7, -2.9), (4.5, -2.6), (-6.1, -.2), (2.4, -1.3), (5.9, 1.2)]), (-5.6, 3.0), (6.6, 2.7),
  [ob("box", -1.9, -3.2, .4, .4, 20), ob("chair", 5.4, 0.2, turn=30), ob("box", 6.6, -3.0, .5, .5, 15), ob("chair", 3.8, 3.2, .35, .35, 10)],
  stars=(8, 12), plates=[plate("t", -6.5, -2.8, 11)], doors=[door(4.5, -2.6, plate="t")], hunters=[ear(3.6, 0.6, 1.5)])

f = box(-7.4, -4.3, 7.4, 4.3)
f = f.difference(U(wall([(-7.5, 1.1), (7.5, 1.1)]), wall([(-7.5, -1.1), (7.5, -1.1)]), wall([(-2.6, 1.1), (-2.6, 4.4)]), wall([(2.6, 1.1), (2.6, 4.4)]), wall([(-1.4, -1.1), (-1.4, -4.4)]), wall([(3.2, -1.1), (3.2, -4.4)])))
f = U(f, gate(-5.8, 1.1, 90, 1.3), gate(-0.2, 1.1, 90, 1.3), gate(6.2, 1.1, 90, 1.3), gate(-2.6, 3.2, w=1.3), gate(2.6, 3.2, w=1.3), gate(-3.4, -1.1, 90, 1.3), gate(1.8, -1.1, 90, 1.3), gate(5.4, -1.1, 90, 1.2), gate(-1.4, -3.2, w=1.3))
write("58-the-office", "The office", "One walks the hall. The other one listens. Mind them both",
  "Level 58, very hard: a hunter walks the hall, a listener sits in the rooms. The\nkey is upstairs on the right, the locked room downstairs.",
  rough(f, 58, keep=[(x, y) for x, y in ((-5.8, 1.1), (-.2, 1.1), (6.2, 1.1), (-2.6, 3.2), (2.6, 3.2), (-3.4, -1.1), (1.8, -1.1), (5.4, -1.1), (-1.4, -3.2))]), (-6.6, -3.5), (6.5, -3.5),
  [ob("table", -4.6, 3.0, 1, .5, 5), ob("table", 0.2, 2.6, .9, .5, 10), ob("chair", -6.8, 2.2, turn=20), ob("table", -4.2, -3.0, 1, .5, -5), ob("chair", 2.4, -3.6, turn=30), ob("shelf", 4.4, 3.95, 1.0, .3), ob("box", 4.2, -2.3, .5, .5, 20)],
  stars=(7, 11), keys=[key("pink", 4.2, 2.0)], doors=[door(5.4, -1.1, 90, key="pink")],
  hunters=[ear(1.4, 3.4, 1.4), patrol((6.7, 0), (-6.7, 0), speed=1.6, every=.6, loop=False)])

f = U(path((0, 0), (0, 2), (2, 2), (2, 0), (0, 0)), path((2, 1), (4, 1), (4, 3), (2, 3), (2, 1)), path((4, 2), (6, 2), (6, 4), (4, 4), (4, 2)), path((4, 1), (4, 0)), path((2, 3), (2, 4), (0, 4)), path((6, 2), (6, 0)), path((0, 2), (0, 3)))
write("59-rings", "Rings", "Two that listen, and red at the ends. Walk in circles",
  "Level 59, very hard: a burrow of three rings and two listeners. The rings let you\nget behind them; the side tunnels are dead ends, and some of those are red.",
  rough(f, 59, every=2.2, keep=[X(4, 0), X(0, 4), X(6, 0), X(0, 3)] + [X(c, r) for c in (0, 2, 4, 6) for r in range(5)]), X(0, 0), X(6, 4),
  [ob("box", -3.9, -4.8, .3, .3, 15), ob("chair", 4.9, 4.0, .3, .3, 10)],
  stars=(7, 12), red=True, red_walls=[end(4, 0, 0, -1), end(0, 4, -1, 0), end(6, 0, 0, -1)],
  hunters=[ear(*X(4, 1), 1.4), ear(*X(4, 4), 1.4)])

# ---- 60: the exam, and the first hunter that guesses. ----
big = ngon(7.4, 12, 15); core = ngon(3.35, 12, 15)
f = big.difference(core.exterior.buffer(.1, join_style="mitre")).difference(U(*[wall([P(3.3, a), P(7.5, a)]) for a in (90, 210, 330)]))
f = U(f, turned(*P(5.2, 330), 60, .5, 1.2).intersection(big), turned(*P(5.2, 90), 0, .4, 1.2), turned(*P(3.24, 150), 150, .6, 1.2))
f = f.difference(U(turned(*P(5.25, 30), 30, 1.2, 2.2), ngon(.8, 8), wall([P(5.4, 270), P(7.5, 270)]), wall([P(5.0, 180), P(3.2, 180)])))
write("60-it-guesses", "It guesses", "28 waves, no more. The last one goes where it thinks you will be",
  "Level 60: the exam of chapter 6, and the first hunter that guesses. A plate, a\nlistener that guards the key, a hunter on its round, and in the middle one that\nlooks at your last two waves and walks to where a third would be. Send two that\npoint the wrong way. Chapter 7 is about hunters that guess.",
  rough(f, 60, every=2.4, keep=[P(5.2, a) for a in (330, 90, 210)] + [P(3.24, a) for a in range(0, 360, 12)] + [P(5.4, 270), P(5, 180)] + [P(4.65, 30), P(5.85, 30)]), P(5.5, 222), P(2.45, 330),
  [ob("box", *P(6.4, 235), .5, .5, 20), ob("chair", *P(4.2, 300), turn=30), ob("table", *P(6.5, 105), .8, .4, 5), ob("box", *P(6.5, 200), .5, .5, 15), ob("chair", *P(6.5, 68), .35, .35, 20)],
  stars=(9, 16), limit=28, keys=[key("pink", *P(6.35, 8))], plates=[plate("a", *P(6.2, 288)), plate("b", *P(6.2, 192))],
  doors=[door(*P(5.2, 330), 60, plate="a"), door(*P(5.2, 90), 0, key="pink"), door(*P(3.24, 150), 150, plate="b")],
  hunters=[ear(*P(4.1, 62), 1.4), patrol(P(4.4, 105), P(4.4, 135), P(4.4, 158), P(6.1, 160), P(6.1, 135), P(5.9, 113), speed=1.3), guess(0.2, 1.5, 1.4)])
