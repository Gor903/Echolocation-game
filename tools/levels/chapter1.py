"""Levels 1-10 (chapter 1). Floor plans are drawn with shapely: floor = union of
ways and rooms minus walls; holes in the floor become wall objects, so walls that
join never leave a crack. Run: python3 chapter1.py <Levels folder>"""
import json, math, random, sys
from shapely.geometry import LineString, Polygon, box, Point
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

OUT = sys.argv[1]
def way(pts, w=1.4): return LineString(pts).buffer(w / 2, cap_style="square", join_style="mitre")
def wall(pts, w=0.2): return LineString(pts).buffer(w / 2, cap_style="flat", join_style="mitre")
def U(*a): return unary_union(a)
def ngon(r, n=8, turn=22.5): return Polygon([(r * math.cos(math.radians(turn + 360 * i / n)), r * math.sin(math.radians(turn + 360 * i / n))) for i in range(n)])

def rings(f): return [f.exterior] + list(f.interiors)

def rough(floor, seed, every=1.9, deep=0.4, keep=()):
    """Uneven walls: small niches cut into the rock, and small bumps out of it."""
    rnd = random.Random(seed)
    out = floor
    for ring in rings(orient(floor)):
        c = list(ring.coords)
        for (ax, ay), (bx, by) in zip(c, c[1:]):
            L = math.hypot(bx - ax, by - ay)
            if L < 1.5: continue
            ux, uy = (bx - ax) / L, (by - ay) / L
            ox, oy = uy, -ux                      # away from the floor
            n = max(1, int(L / every))
            for i in range(n):
                if rnd.random() < 0.2: continue
                w = rnd.uniform(0.45, 0.95)
                t = (i + rnd.uniform(0.3, 0.7)) * L / n
                if t < w / 2 + 0.25 or t > L - w / 2 - 0.25: continue
                niche = rnd.random() < 0.62
                d = rnd.uniform(0.2, deep) if niche else -rnd.uniform(0.14, 0.26)
                a, b, s = t - w / 2, t + w / 2, rnd.uniform(0.0, 0.18)
                q = lambda u, v: (ax + ux * u + ox * v, ay + uy * u + oy * v)
                far = LineString([q(a + s, d), q(b - s, d)])
                if any(far.distance(Point(k)) < 0.75 for k in keep): continue
                if niche:
                    if far.distance(floor) < d - 0.03: continue
                    out = out.union(Polygon([q(a, -0.01), q(b, -0.01), q(b - s, d), q(a + s, d)]))
                else:
                    # A bump must leave at least 0.8 m to walk past it.
                    if not floor.buffer(0.02).contains(Polygon([q(a, -0.02), q(b, -0.02), q(b, d - 0.8), q(a, d - 0.8)])): continue
                    out = out.difference(Polygon([q(a, 0.01), q(b, 0.01), q(b - s, d), q(a + s, d)]))
    return out

def warp(floor, amp, ph=0.0):
    """Slightly crooked walls; both faces of a wall lean the same way."""
    f = lambda x, y: (x + amp * math.sin(0.9 * y + ph) + amp * .5 * math.sin(1.7 * x + ph), y + amp * math.sin(0.8 * x + 1 + ph))
    return Polygon([f(*p) for p in floor.exterior.coords], [[f(*p) for p in r.coords] for r in floor.interiors])

def tidy(ring):
    c = [(round(x, 2), round(y, 2)) for x, y in ring.coords[:-1]]
    out = []
    for i, p in enumerate(c):
        a, b = c[i - 1], c[(i + 1) % len(c)]
        if p == a: continue
        if abs((p[0] - a[0]) * (b[1] - p[1]) - (p[1] - a[1]) * (b[0] - p[0])) < 1e-3: continue
        out.append(list(p))
    return out

def js(v): return json.dumps(v, separators=(", ", ": "))

def write(fid, name, hint, note, floor, spawn, exit, objects=(), soft=None, stars=(3, 6), limit=None, plates=(), doors=()):
    assert floor.geom_type == "Polygon", f"{fid}: the floor is in {len(floor.geoms)} pieces"
    room = tidy(floor.exterior)
    if soft: room = [p + ([soft(i)] if soft(i) else []) for i, p in enumerate(room)]
    objs = [{"kind": "wall", "points": tidy(r), **({"type": soft(j)} if soft and soft(j) else {})} for j, r in enumerate(floor.interiors)]
    objs += list(objects)
    odd = limit is not None
    L = ["// " + l for l in note.strip().split("\n")] + ["{", f'  "format": {2 if odd else 1},', f'  "name": {js(name)},', f'  "hint": {js(hint)},']
    if limit: L.append(f'  "waveLimit": {limit},')
    L += ["", '  "room": [']
    for i in range(0, len(room), 6): L.append("    " + ", ".join(js(p) for p in room[i:i + 6]) + ("," if i + 6 < len(room) else ""))
    L += ["  ],", "", f'  "spawn": {js(list(spawn))},', f'  "exit": {{ "at": {js(list(exit))}, "size": 0.8 }},', ""]
    def block(k, items): 
        L.append(f'  "{k}": ['); L.extend("    " + js(o) + ("," if i < len(items) - 1 else "") for i, o in enumerate(items)); L.extend(["  ],", ""])
    if objs: block("objects", objs)
    if plates: block("plates", plates)
    if doors: block("doors", doors)
    L += [f'  "stars": {{ "three": {stars[0]}, "two": {stars[1]} }}', "}"]
    open(f"{OUT}/{fid}.json", "w").write("\n".join(L) + "\n")

def ob(kind, x, y, w=None, h=None, turn=0):
    d = {"table": (1, .6), "pillar": (.7, .7), "chair": (.4, .4), "shelf": (1.2, .3), "box": (.6, .6)}[kind]
    w, h = w or d[0], h or d[1]
    if not turn: return {"kind": kind, "at": [x, y], "size": [w, h]}
    a = math.radians(turn); c, s = math.cos(a), math.sin(a)
    return {"kind": kind, "points": [[round(x + px * c - py * s, 2), round(y + px * s + py * c, 2)] for px, py in ((-w/2, -h/2), (w/2, -h/2), (w/2, h/2), (-w/2, h/2))]}

# ---- 1-3 teach. Level 1 stays as it was (one room, one wave). ----
write("02-long-hall", "Long hall", "A wave only travels so far. Walk on, then send another",
  "Level 2, teach: a wave only travels about 7.5 m. The hall bends a little, and\nthe exit at its far end stays dark until you walk closer and send another.",
  Polygon([(-7, -2.6), (-0.4, -0.4), (6.5, -2.6), (6.5, 0.4), (-0.4, 2.6), (-7, 0.4)]),
  (-6, -0.9), (5.6, -1), stars=(2, 4))

write("03-around-the-corner", "Around the corner", "Walls hide what is behind them. One way is a dead end",
  "Level 3, teach: walls hide things, and not every way leads on. The left arm\nis a short dead end; the exit is round the right-hand corner.",
  U(way([(0, -4), (0, 1)], 2), way([(-3, 1), (4.4, 1)], 2), way([(4.4, 1), (4.4, 4.6)], 2)),
  (0, -3.8), (4.4, 4.4), stars=(3, 5))

# ---- 4-5 warn: the first dirty rooms, the first real mistakes. ----
f = U(way([(-5.2, -3.2), (-5.2, 0.2), (2.6, 0.2), (2.6, 2.7)], 1.7), way([(-1.4, 0.2), (-1.4, -3.2), (5.4, -3.2), (5.4, 2.6)], 1.7),
      way([(-3.6, 0.2), (-3.6, 2.6), (-0.6, 2.6)], 1.6))
write("04-zigzag", "Wrong turn", "The light shows where, not how. Some ways just stop",
  "Level 4, warn: the way that points at the exit stops right beside it. The real\nway leaves the hall downwards, away from the light. Two dead ends.",
  warp(rough(f, 4, keep=[(-5.2, -3.2)]), 0.1), (-5.2, -3), (5.4, 2.5),
  [ob("box", 0.7, 0.6, .5, .5, 12), ob("chair", -2.4, 3.0, turn=30), ob("box", 2.0, -3.7, .5, .5, -10)], stars=(5, 7))

f = box(-5.6, -4, 5.6, 4)
f = f.difference(U(wall([(-1.7, -4.1), (-1.7, -1.1), (1.5, -1.1), (1.5, -2.7)]), wall([(1.9, 4.1), (1.9, 1.3), (0.5, 1.3)]), wall([(5.7, -0.5), (3.5, -0.5)]),
      wall([(-5.7, 0.9), (-3.7, 0.9)])))
write("05-furniture", "Storage room", "Things cast shadows. Look behind them",
  "Level 5, warn: a room full of junk. The exit is close to the start, just behind\na wall, but its nook opens on the far side.",
  warp(rough(f, 5, keep=[(-3.8, -3)]), 0.08, 1), (-4.4, -3), (-0.7, -2.9),
  [ob("table", -3.4, -0.6, turn=20), ob("box", -2.4, 0.9, turn=-15), ob("shelf", -0.7, 2.4, turn=75), ob("chair", -4.4, 2.6, turn=10),
   ob("pillar", 0.6, 0.1), ob("box", 2.6, 0.2, .8, .8, 25), ob("table", 4.1, 1.7, turn=-35), ob("shelf", 2.9, -1.9, turn=60),
   ob("box", 4.4, -2.2, turn=40), ob("chair", 2.6, -3.3, turn=20), ob("box", 0.6, -3.5, .4, .4, 8)], stars=(4, 6))

# ---- 6-9 very hard. ----
f = ngon(6.8, 6, 0)
f = f.difference(U(wall([(-7, 0), (1.3, 0), (1.3, -2.2)]), wall([(-0.9, -6), (-0.9, -1.7)]), wall([(7, 0), (3.1, 0), (3.1, -3.4)]),
      wall([(6.2, 1.9), (-2.9, 1.9)]), wall([(1.0, 6), (1.0, 3.5), (2.6, 3.5)]), wall([(-1.2, 1.9), (-1.2, 4.3)]), wall([(-3.0, 0), (-3.0, 0.75)]), wall([(1.1, -4.3), (3.1, -4.3)])))
write("06-soft-walls", "Soft walls", "These walls only whisper. Go close",
  "Level 6, very hard: a six-sided maze whose walls echo weakly (0.3-0.45), so they\nglow dim. The band under the exit points straight at it and is a dead end.",
  rough(f, 6, keep=[(-3.4, -3.6)]), (-3.2, -4.2), (3.2, 2.7),
  [ob("table", -3.2, -1.4, turn=15), ob("chair", -4.4, 1.2, turn=20), ob("box", 5.0, 1.0, .5, .5, 10), ob("box", 1.2, -5.2, .5, .5, 30), ob("chair", -2.2, 3.4, turn=40), ob("box", -0.2, 1.0, .4, .4)],
  soft=lambda i: [0.3, 0.45, 0.35][i % 3], stars=(7, 9))

f = box(-7, -4.6, 7, 4.6)
def shell(x, y, turn, s=1.0):
    """A square nook with a screen in front of its mouth."""
    p = [(1.0, 1.0), (-1.0, 1.0), (-1.0, -1.0), (1.0, -1.0), (1.0, 0.1)]
    a = math.radians(turn); r = lambda q: (x + s * (q[0] * math.cos(a) - q[1] * math.sin(a)), y + s * (q[0] * math.sin(a) + q[1] * math.cos(a)))
    return wall([r(q) for q in p])
f = f.difference(U(shell(4.4, 2.3, 8), shell(0.6, -0.2, 95), shell(3.9, -2.5, -84), wall([(2.8, 4.7), (2.8, 0.6)]), wall([(7.1, 0.1), (4.7, 0.1)]), wall([(0.2, -4.7), (0.3, -2.5)]), wall([(-1.9, 4.7), (-2.1, 1.9)])))
pil = [(-5.0,-2.4,.9,12),(-5.3,-0.2,.8,40),(-4.9,2.3,1.0,-8),(-3.1,-3.3,.8,25),(-3.0,-1.2,1.1,-20),(-3.0,0.8,.9,33),(-3.4,3.1,.8,5),(-1.3,-2.6,.8,-30),
       (-1.3,0.4,.8,15),(-0.9,2.6,1.1,20),(1.6,-3.0,.8,10),(1.2,2.5,1.0,-25),(6.4,3.8,.6,20),(6.1,-0.9,.8,-12),(4.0,-0.85,.45,30)]
write("07-pillar-hall", "Pillar hall", "Three hiding places. Only one is right",
  "Level 7, very hard: crooked pillars throw shadows everywhere, and three nooks\nlook the same. The exit is in the one that opens away from you.",
  rough(f, 7, keep=[(-6.2, -3.8)]), (-6.2, -3.8), (4.4, 2.3),
  [ob("pillar", x, y, s, s, t) for x, y, s, t in pil], stars=(5, 7))

f = box(-6.4, -4.5, 6.4, 4.5)
W = []
xs = [-6.5, -3.2, 0, 3.2, 6.5]; ys = [-4.6, -1.5, 1.5, 4.6]
gaps = {("h", 0, 2): -5.7, ("v", 0, 2): 3.7, ("h", 0, 1): -4.0, ("v", 0, 1): -0.8, ("v", 0, 0): -3.8, ("v", 1, 0): -2.2, ("v", 2, 0): -3.8, ("h", 3, 1): 5.7, ("h", 3, 2): 5.6, ("v", 2, 2): 3.8, ("v", 2, 1): 0.75}
for c in range(3):
    for r in range(3):
        g = gaps.get(("v", c, r)); x = xs[c + 1]
        W += [wall([(x, ys[r]), (x, ys[r + 1])])] if g is None else [wall([(x, ys[r]), (x, g - .5)]), wall([(x, g + .5), (x, ys[r + 1])])]
for r in (1, 2):
    for c in range(4):
        g = gaps.get(("h", c, r)); y = ys[r]
        W += [wall([(xs[c], y), (xs[c + 1], y)])] if g is None else [wall([(xs[c], y), (g - .5, y)]), wall([(g + .5, y), (xs[c + 1], y)])]
f = f.difference(U(*W))
write("08-two-doorways", "Twelve rooms", "The doorway nearest the light is not the one",
  "Level 8, very hard: twelve small rooms. Every doorway that leads toward the\nexit ends in a closed room; the way round goes along the bottom.",
  warp(rough(f, 8, keep=[(-5, 3)]), 0.1, 2), (-4.9, 3.2), (1.9, -0.4),
  [ob("table", -4.6, 0.2, turn=20), ob("shelf", -1.6, 2.7, turn=-30), ob("box", -1.9, -0.3, turn=15), ob("chair", -4.9, -2.7, turn=30), ob("box", -1.5, -3.0, .7, .7, -20),
   ob("table", 1.6, -3.2, turn=50), ob("box", 4.6, -2.8, turn=10), ob("shelf", 4.8, 0.1, turn=25), ob("chair", 5.2, 3.2, turn=5), ob("box", 1.7, 3.1, turn=35)], stars=(10, 17))

X = lambda c, r: (round(-6.6 + 2.2 * c, 2), round(-4.4 + 2.2 * r, 2))
def path(*cells): return way([X(*c) for c in cells], 1.3)
f = U(path((3,2),(2,2),(2,3),(1,3),(1,1),(0,1),(0,0),(5,0),(5,1),(6,1),(6,4),(5,4),(5,2),(4,2)),
      path((2,3),(4,3),(4,4),(3,4)), path((2,2),(2,1),(4,1)), path((1,3),(1,4),(0,4),(0,2)), path((6,1),(6,0)), path((2,4),(1,4)))
write("09-serpent", "The burrow", "So near, so far. The long way round",
  "Level 9, very hard: the exit is one wall away from the start, and the way to it\nis the longest in the chapter. Tunnels above and below it stop right beside it.",
  warp(rough(f, 9, every=2.2, keep=[X(3, 2), (-4.5, 0.3), (1, -4.4), (6.6, 2.6), (0.3, 2.2)]), 0.12, 3), X(3, 2), X(4, 2),
  [ob("box", -4.78, 0.3, .3, .3, 20), ob("box", 1.0, -4.75, .3, .3, 10), ob("chair", 6.85, 2.6, .3, .3, 30), ob("box", 0.3, 2.5, .3, .3, 12)], stars=(12, 18))

# ---- 10: the exam, and the first door. ----
R = [7.6, 5.75, 3.9, 2.05]
ap = lambda r: r * math.cos(math.pi / 8)
f = ngon(R[0])
def ringwall(r, gaps):
    w = ngon(r).exterior.buffer(0.1, join_style="mitre")
    for deg, g in gaps:
        a = math.radians(deg); c, s = math.cos(a), math.sin(a); m = ap(r)
        w = w.difference(Polygon([(c * (m + i) - s * j, s * (m + i) + c * j) for i, j in ((-.4, -g/2), (.4, -g/2), (.4, g/2), (-.4, g/2))]))
    return w
def spoke(i, deg):
    a = math.radians(deg); lo = R[i + 1]
    hi = R[i] + 0.3 if i == 0 else R[i]
    return wall([(lo * math.cos(a), lo * math.sin(a)), (hi * math.cos(a), hi * math.sin(a))])
f = f.difference(U(ringwall(R[1], [(180, 1.2), (45, 1.2)]), ringwall(R[2], [(-90, 1.2)]), ringwall(R[3], [(90, 1.0)]),
      spoke(0, -22.5), spoke(1, 112.5), spoke(1, 247.5), spoke(2, 157.5)))
P = lambda r, d: (round(r * math.cos(math.radians(d)), 2), round(r * math.sin(math.radians(d)), 2))
c0, c1, c2 = [(ap(R[i]) + ap(R[i + 1])) / 2 for i in range(3)]
def Q(i, side, along, off):
    """A spot in ring i: beside the flat wall facing `side`, `off` out from the middle of the corridor."""
    n = (c0, c1, c2)[i] + off; a = math.radians(side)
    return (round(n * math.cos(a) - along * math.sin(a), 2), round(n * math.sin(a) + along * math.cos(a), 2))
junk = [("box", Q(0, -135, 0.6, .5), .4, 60), ("box", Q(0, 135, -0.8, -.5), .4, 40), ("chair", Q(0, 90, 0.4, .5), .4, 15), ("box", Q(0, 0, 1.0, .5), .4, 0),
        ("chair", Q(1, 0, 0, .5), .35, 10), ("box", Q(1, -45, 0.5, -.45), .35, 55), ("chair", Q(1, 180, 0.9, .5), .35, 10), ("chair", Q(2, 0, 0, .5), .3, 0)]
write("10-four-rooms", "The web", "22 waves, no more. What is that at the end?",
  "Level 10: the exam of chapter 1, and the first door. Three eight-sided rings:\nround the outside, back round the middle one, then a pink door shuts the only\nway in. Nothing explains it: the teal plate that opens it is at the other end\nof the same ring. Chapter 2 is about doors.",
  rough(f, 10, every=2.6, keep=[P(c0, -90), (0, 0), (0, 2)] + [j[1] for j in junk]), P(c0, -90), (0, 0),
  [ob(k, *p, z, z, t) for k, p, z, t in junk],
  plates=[{"id": "p1", "at": list(P(c2, 180)), "size": 0.7}],
  doors=[{"at": [0, round(ap(R[3]), 2)], "size": [1.04, 0.16], "plate": "p1"}], stars=(12, 18), limit=22)
