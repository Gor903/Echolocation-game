"""Drawing kit for the levels. Floor plans are drawn with shapely: floor = union
of ways and rooms minus walls; holes in the floor become wall objects, so walls
that join never leave a crack. Used by chapter1.py, chapter2.py..."""
import json, math, random, sys
from shapely.geometry import LineString, Polygon, box, Point
from shapely.geometry.polygon import orient
from shapely.ops import unary_union

OUT = sys.argv[1]   # the Levels folder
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

def bend(x, y, amp, ph=0.0):
    return (x + amp * math.sin(0.9 * y + ph) + amp * .5 * math.sin(1.7 * x + ph), y + amp * math.sin(0.8 * x + 1 + ph))

def warp(floor, amp, ph=0.0):
    """Slightly crooked walls; both faces of a wall lean the same way."""
    f = lambda x, y: bend(x, y, amp, ph)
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

def redden(room, zones):
    """The room's walls inside any of the zones (boxes, polygons) turn red."""
    out = []
    for p, q in zip(room, room[1:] + room[:1]):
        seg = LineString([p, q])
        cuts = {0.0, 1.0}
        for z in zones:
            for g in getattr(seg.intersection(z), "geoms", [seg.intersection(z)]):
                if g.length > 0.05: cuts |= {seg.project(Point(c), normalized=True) for c in g.coords}
        cuts = sorted(cuts)
        cuts = [c for i, c in enumerate(cuts) if i == 0 or c == 1.0 or (c - cuts[i - 1]) * seg.length > 0.05 and (1 - c) * seg.length > 0.05]
        for a, b in zip(cuts, cuts[1:]):
            at, mid = seg.interpolate(a, normalized=True), seg.interpolate((a + b) / 2, normalized=True)
            red = any(z.contains(mid) for z in zones)
            out.append([round(at.x, 2), round(at.y, 2)] + (["silent"] if red else []))
    return out

def js(v): return json.dumps(v, separators=(", ", ": "))

def write(fid, name, hint, note, floor, spawn, exit, objects=(), soft=None, stars=(3, 6), limit=None, plates=(), doors=(), keys=(), red=False, red_walls=(), movers=(), hunters=(), zones=(), fmt=1):
    assert floor.geom_type == "Polygon", f"{fid}: the floor is in {len(floor.geoms)} pieces"
    room = tidy(floor.exterior)
    if red_walls: room = redden(room, red_walls)
    if soft: room = [p + ([soft(i)] if soft(i) else []) for i, p in enumerate(room)]
    objs = [{"kind": "wall", "points": tidy(r), **({"type": soft(j)} if soft and soft(j) else {})} for j, r in enumerate(floor.interiors)]
    objs += list(objects)
    fmt = max(fmt, 5 if zones else 4 if any(h["kind"] == "predictor" for h in hunters) else 3 if movers or hunters else 2 if limit else 1)
    L = ["// " + l for l in note.strip().split("\n")] + ["{", f'  "format": {fmt},', f'  "name": {js(name)},', f'  "hint": {js(hint)},']
    if limit: L.append(f'  "waveLimit": {limit},')
    if red: L.append('  "redKills": true,')
    L += ["", '  "room": [']
    for i in range(0, len(room), 6): L.append("    " + ", ".join(js(p) for p in room[i:i + 6]) + ("," if i + 6 < len(room) else ""))
    L += ["  ],", "", f'  "spawn": {js(list(spawn))},', f'  "exit": {{ "at": {js(list(exit))}, "size": 0.8 }},', ""]
    def block(k, items): 
        L.append(f'  "{k}": ['); L.extend("    " + js(o) + ("," if i < len(items) - 1 else "") for i, o in enumerate(items)); L.extend(["  ],", ""])
    if objs: block("objects", objs)
    if keys: block("keys", keys)
    if plates: block("plates", plates)
    if doors: block("doors", doors)
    if movers: block("movers", movers)
    if hunters: block("hunters", hunters)
    if zones: block("zones", zones)
    L += [f'  "stars": {{ "three": {stars[0]}, "two": {stars[1]} }}', "}"]
    open(f"{OUT}/{fid}.json", "w").write("\n".join(L) + "\n")

def ob(kind, x, y, w=None, h=None, turn=0):
    d = {"table": (1, .6), "pillar": (.7, .7), "chair": (.4, .4), "shelf": (1.2, .3), "box": (.6, .6), "wall": (1, .2)}[kind]
    w, h = w or d[0], h or d[1]
    if not turn: return {"kind": kind, "at": [x, y], "size": [w, h]}
    a = math.radians(turn); c, s = math.cos(a), math.sin(a)
    return {"kind": kind, "points": [[round(x + px * c - py * s, 2), round(y + px * s + py * c, 2)] for px, py in ((-w/2, -h/2), (w/2, -h/2), (w/2, h/2), (-w/2, h/2))]}

def gate(x, y, deg=0, w=1.2, thick=0.4):
    """The hole a door stands in. deg 0: a door across a way that runs along x."""
    return turned(x, y, deg, thick, w)

def turned(x, y, deg, w, h):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a)
    return Polygon([(x + px * c - py * s, y + px * s + py * c) for px, py in ((-w/2, -h/2), (w/2, -h/2), (w/2, h/2), (-w/2, h/2))])

def door(x, y, deg=0, w=1.2, amp=0.0, ph=0.0, **opens):
    """A door for gate(x, y, deg, w), 2 cm into the wall at each end, bent like warp() bent the walls."""
    return {"points": [[round(v, 2) for v in bend(px, py, amp, ph)] for px, py in list(turned(x, y, deg, 0.16, w + 0.04).exterior.coords)[:-1]], **opens}

def red(x, y, w, h, turn=0, kind="wall"):
    """A red block: silent, and it kills."""
    return {**ob(kind, x, y, w, h, turn), "type": "silent"}

def bent(o, amp, ph):
    """An object given by corners, moved the way warp() moved the walls (for red panels that close a gap)."""
    return {**o, "points": [[round(v, 2) for v in bend(*p, amp, ph)] for p in o["points"]]}

def slide(x, y, w, h, *path, speed=1.0, wait=0.8, red=False):
    """A sliding wall (or, red, a block that kills) and the places it slides to."""
    return {"kind": "box" if red else "wall", **({"type": "silent"} if red else {}), "at": [x, y], "size": [w, h],
            "path": [list(p) for p in path], "speed": speed, "wait": wait}

def patrol(*path, speed=1.3, every=0.7, loop=True):
    """A hunter that walks from place to place: round and round, or (loop=False) there and back."""
    return {"kind": "patrol", "at": list(path[0]), "path": [list(p) for p in path[1:]], **({"loop": True} if loop else {}), "speed": speed, "every": every}

def plate(i, x, y, s=0, size=0.8): return {"id": i, "at": [x, y], "size": size, **({"seconds": s} if s else {})}
def key(i, x, y): return {"id": i, "at": [x, y]}
def post(x, y, r=.35): return {"kind": "pillar", "circle": r, "at": [x, y]}
def ear(x, y, v=1.4): return {"kind": "noise", "at": [x, y], "speed": v}
def guess(x, y, v=1.4): return {"kind": "predictor", "at": [x, y], "speed": v}
def zone(x0, y0, x1, y1, warn=2.1, rest=1): return {"at": [round((x0 + x1) / 2, 2), round((y0 + y1) / 2, 2)], "size": [round(x1 - x0, 2), round(y1 - y0, 2)], "warn": warn, "rest": rest}
def P(r, a): return (round(r * math.cos(math.radians(a)), 2), round(r * math.sin(math.radians(a)), 2))
def X(c, r): return (round(-6.6 + 2.2 * c, 2), round(-4.4 + 2.2 * r, 2))
def path(*cells): return way([X(*c) for c in cells], 1.4)
def end(c, r, dx, dy):
    """The wall that closes a tunnel."""
    x, y = X(c, r); x += .7 * dx; y += .7 * dy
    return box(x - (.25 if dx else .8), y - (.25 if dy else .8), x + (.25 if dx else .8), y + (.25 if dy else .8))
def split(f, x=None, y=None, gaps=(), w=1.3):
    """A straight wall across the floor at x= (or y=) with doorways at the gaps."""
    f = f.difference(box(x - .1, -9, x + .1, 9) if y is None else box(-9, y - .1, 9, y + .1))
    return U(f, *[gate(x, g, w=w) if y is None else gate(g, y, 90, w=w) for g in gaps])
