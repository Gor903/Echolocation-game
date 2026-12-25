# Levels: world files

Every level is one JSON file in `Assets/Resources/Levels/`. The order they are
played in is `Assets/Resources/Levels/levels.json`. To add a level, write a new
file there and add its name (without `.json`) to that list. Nothing else
changes: no scene edits, no code.

The reader is `Core/JsonLite.cs` + `Core/LevelData.cs` (`LevelParser`). It
accepts `//` and `/* */` comments and trailing commas, and its errors name the
file, line and field. `Tests/EditMode/LevelFileTests.cs` checks every shipped
file: it parses, it is listed in `levels.json`, everything is inside the room,
and the player (radius 0.3 m) can walk from the spawn onto the exit
(`Core/LevelCheck.cs`).

## Format (version 1)

Units are metres. +x is right, +y is up. A wave travels 7.5 m
(`waveSpeed` 5 x `lifeSeconds` 1.5 in `Tuning.asset`), so a wall further than
that from where the player sends a wave never lights.

```jsonc
{
  "format": 1,                 // optional; files newer than the game are refused
  "name": "Around the corner", // shown at the start and on the level button
  "hint": "Move, then listen again",  // optional, shown under the name

  // Room outline, one corner per entry, in order around the room
  // (either direction). Each entry also sets the wall from that corner
  // to the next one:
  //   [x, y]            echoing wall (cyan), reflectivity 1
  //   [x, y, 0.4]       echoing wall with reflectivity 0.4 (dimmer, quieter)
  //   [x, y, "silent"]  silent wall: red, never echoes, shows only when a
  //                     wave is sent within ~1.2 m of it
  "room": [[-4, -1.5], [3, -1.5], [3, 5], [0.5, 5], [0.5, 1.5], [-4, 1.5]],

  "spawn": [-3, 0],

  // Win point: a warm square on the floor. Dark until a wave reaches it
  // with a clear line AND its echo gets back to the player (in sight,
  // within the wave's reach); then it lights, chimes, holds and fades
  // like a wall. Its own wave, sent with each twinkle, lights it too when
  // it touches the player directly (no chime). Its light beats like a heart (Core.HeartBeat); only the
  // light pulses, not the size. From the start it gives a soft twinkle
  // every 2.5 s (louder when near, panned, muffled behind walls), and
  // with each twinkle a small warm light shows beside the player on the
  // exit's side for a moment (dimmer when the exit is behind walls).
  // Walking onto it finishes the level. "exit": [x, y] also works (size 0.8).
  "exit": { "at": [1.75, 4], "size": 0.8 },

  // Optional. Solid things inside the room.
  "objects": [
    // kind: wall, box, table, pillar, chair, shelf. Each kind has its own
    // colour, echo pitch and reflectivity; "wall" lights cyan like the room.
    // "at" is the centre; "size" [width, height] is optional except for walls.
    { "kind": "table", "at": [-1.5, 1.5] },
    { "kind": "wall", "at": [3.0, 1.6], "size": [2.8, 0.2] },
    // "type": "silent" (red) or a reflectivity 0..1 overrides the kind's own.
    { "kind": "box", "at": [0, -1.5], "type": "silent" },
    // Any shape: list its corners instead of "at"/"size".
    { "kind": "wall", "points": [[1, 1], [2, 1], [1.5, 2]] }
  ],

  // Optional. Keys: walk over one to pick it up (a small key on the
  // floor, shown by a wave like the exit). Its "id" opens doors with the
  // same "key".
  "keys": [{ "id": "pink", "at": [-2.5, 2.3] }],

  // Optional. Pressure plates (squares). Stepping on one opens every
  // door with that "plate". "seconds": 0 or left out = stays open for
  // good; "seconds": 6 = shuts 6 s after you step off (never on you),
  // with the seconds left shown on screen.
  "plates": [{ "id": "p1", "at": [-3.8, -2.2], "size": 0.8, "seconds": 0 }],

  // Optional. Doors, each in the colour of the key or plate that opens it.
  // The game picks the colours (Core/LockColors.cs): the first plate is
  // green, the first key pink, the next one blue. Three openers a level at
  // most, or a colour is used twice. A door is a block ("at" + "size", or "points") that stops
  // the player and the wave until it opens. Needs "key" or "plate".
  // Let it sink ~2 cm into the walls either side so no sound leaks past.
  // A key door opens when you walk up to it holding the key.
  // A clock door opens on its own: "every": 8, "open": 3, "offset": 4
  // = open from 4 s to 7 s, 12 s to 15 s, ... It ticks 3 times before
  // it opens and rings a bell as it opens. Never shuts on the player.
  // Each door needs exactly one of "key", "plate" or "every".
  "doors": [{ "at": [1, 0], "size": [0.16, 1.84], "key": "pink" }],

  // Optional. Sound sources: something that sounds on a beat (every
  // "every" seconds, min 2, default 3; the first one "offset" seconds in).
  // Each sound sends out a wave from where it is: it lights walls (as
  // seen by the player), the exit, keys and plates, and shows red walls
  // within ~1.2 m - for free, it doesn't count as a wave. The sound is
  // heard, and its small light flashes, when the wave reaches the player;
  // the light only if the player can see the source and it is in reach.
  // "sound": "drip" (default, blue), "bell" (gold), "tick" (white) or
  // "hum" (violet).
  "sources": [{ "at": [4.2, 2.4], "sound": "drip", "every": 3, "offset": 1 }],

  // Optional, default false. Danger: touching any red (silent) wall or
  // object kills, and the level starts over.
  "redKills": true,

  // Optional. Waves allowed for 3 stars and for 2 stars; more is 1 star.
  // Default { "three": 3, "two": 6 }.
  "stars": { "three": 2, "two": 4 }
}
```

## Shapes (format 2)

Rooms don't have to be square (Gor, 20 Dec). Any list of corners works
(triangles, hexagons, odd outlines), and format 2 adds round and regular
shapes. A file that uses `circle`, `sides`, `arc` or `waveLimit` must start
with `"format": 2`, so older games skip it and say "Update the game"; a
downloaded pack with such a level needs `"format": 2` too.

```jsonc
// The whole room as one shape ("type" sets every wall's type):
"room": { "circle": 6, "at": [0, 0] },
"room": { "sides": 6, "radius": 5, "at": [0, 0], "turn": 90, "type": 0.5 },
//   sides 3..24; "turn" (degrees, default 90) points the first corner,
//   so 90 puts a triangle's tip at the top; 22.5 gives an octagon flat
//   sides at the top, bottom and sides.

// Curves inside a list of corners: an arc of wall, degrees from +x,
// counter-clockwise when "to" > "from". Arcs that meet join up.
"room": [
  { "arc": [0, 0], "radius": 7, "from": -90, "to": 90 },
  { "arc": [0, 0], "radius": 7, "from": 90, "to": 270, "type": "silent" }
],
"room": [[0, -3], { "arc": [0, 0], "radius": 3, "from": -90, "to": 90 }, [0, 3]],

// Objects and doors: a round one, a regular one, or a curved wall
// ("width" default 0.2, turning less than 360 degrees).
{ "kind": "pillar", "circle": 0.4, "at": [3, 0] },
{ "kind": "box", "sides": 3, "radius": 0.5, "at": [1, 1] },
{ "kind": "wall", "arc": [0, 0], "radius": 4.3, "from": 110, "to": 430 },
// A door that fills the gap in that curved wall (1 degree into each end):
{ "arc": [0, 0], "radius": 4.3, "width": 0.16, "from": 69, "to": 111, "plate": "p" }
```

Round things must look perfectly round (Gor, 17 Dec), so a circle is traced
with enough short walls that none strays more than 5 mm from the true circle
(`Core/Shapes.cs`), about half a pixel at the game's zoom. The old 16-sided
pillar looked faceted; don't hand-write round shapes as a few corners.

## Boss levels (format 2)

Every tenth level (10, 20, 30, 40, and 50, 60... in downloaded packs) is a
boss (Gor, 20 Dec): a harder map in an odd shape that uses everything from
its pack, and a wave limit:

```jsonc
"waveLimit": 14,   // waves in all; stars.two must fit inside it
"hint": "14 waves, no more. ..."   // tests want the number, and no "boss"
```

The wave counter shows `WAVES 03 / 14` (red for the last two), the title and
HUD are red, and the level select tile is red. Players never see the word
"boss" (Gor, 22 Dec); it is only our name for these levels. Pressing
with no waves left loses the level: SIGNAL LOST / OUT OF WAVES, TRY AGAIN.
`LevelFileTests` checks that exactly every tenth level has a `waveLimit`, and
that every pack has at least two rooms that are not square-cornered, bosses
included.

To wall off part of a room with a doorway, put the dividing wall in the room
outline itself (see `12-hidden-plate.json`) rather than as wall objects, so there
are no cracks for the wave to slip through. The level tests check that every
door is needed: the exit can't be reached or seen from the spawn with all
doors shut.

How it works in the game: door edges are the last segments; an open door's
edges are parked far outside the room (`RoomSegments.ParkedAt`), so segment
ids never change (`RoomBuilder.SetDoorOpen`).

## Things that move (format 3)

Sliding walls and hunters (Gor, 22 Dec). A file with `movers` or `hunters`
must start with `"format": 3`. Neither leaves a trail. A wave lights a sliding
wall or red block for only 0.7 s, and that light rides on it, so it never
shows an old place (Gor, 22 Dec). Each one also scrapes (red: buzzes) once a
second, which lights its own outline where the player can see it, and
nothing else. The sound and that light fade out 6 m from the wall's edge, or
1.8 m from a red block's (1.5 x a red wall's 1.2 m), and neither passes
through anything: with a wall or an object in between, the player gets
nothing (Gor, 22 Dec).
A sliding wall of kind `wall` is grayer than a wall that stays put. A hunter's glow
stays where the hunter was when the wave was sent, and fades like a wall's.

```jsonc
// Blocks that slide between stops: "at", then each point of "path", and
// back the same way ("loop": true = from the last stop straight to the
// first). "kind", "type" and shape as for objects ("size", "circle" or
// "sides"; no "points" or "arc"). "speed" m/s (default 1, at most 2),
// "wait" seconds at each stop (default 0). A soft thud sounds at each stop.
// It pushes the player; one pinned against a wall makes it turn back.
// "type": "silent" = red, deadly with "redKills". Any wave that reaches a
// moving red block shows it, unlike a red wall (only within ~1.2 m).
"movers": [
  { "kind": "wall", "at": [2.5, -0.85], "size": [0.4, 2.2], "path": [[2.5, 0.85]], "speed": 0.8, "wait": 0.8 }
],

// Hunters: a red 0.25 m circle unless a shape is given. Touching one always
// loses the level (IT CAUGHT YOU).
"hunters": [
  // Walks its path; a footstep every "every" seconds (default 0.8).
  { "kind": "patrol", "at": [3, 2], "path": [[-3, 2], [-3, -2], [3, -2]], "loop": true, "speed": 1.3 },
  // Waits, breathing every 3 s. Growls when a wave of the player's reaches
  // it, walks (round walls and shut doors) to where that wave was sent
  // from, and waits there. The newest wave wins, so it can be lured.
  { "kind": "noise", "at": [4, 2.4], "speed": 1.5 },
  // Needs "format": 4. Listens like "noise", but goes "lead" metres (default
  // 2.5) past the last wave, the way the last two waves lead, sliding along
  // walls as the player would. After one wave, or two from the same spot, it
  // goes to the wave itself. A triangle, so it can be told from the others.
  { "kind": "predictor", "at": [3.4, 0], "speed": 1.5, "lead": 2.5 },
  // Needs "format": 6; for levels from 81 on (Gor, 24 Dec). See below.
  { "kind": "sleeper", "at": [0, 0], "hears": 2.5, "wakes": 3, "speed": 2.6 }
]
```

`LevelCheck` refuses a mover or patrol whose way crosses a wall or object, a
mover that blocks the exit at every stop, and a hunter within 1 m of the
spawn. Level 30 has the first sliding wall, 31-40 are about them, and 40 has the
first hunter. The moving test levels are in
`Assets/Editor/Resources/Levels` (never in a build), opened from the Unity
menu EchoLocation > Moving test levels.

## Dead zones (format 5)

A stretch of floor, usually a whole room, that strikes (Gor, 24 Dec). A file
with `zones` must start with `"format": 5`. The moment the player steps in, a
low hum starts, the zone's edge glows weak red, and three beats follow, each
louder and sooner than the one before. Then red fills all of it for half a
second and kills whoever is inside (TOO SLOW). There is nowhere to hide:
corners and the back of furniture are in the zone too, so the player has to
know the way out before going in. A warning that has started always ends in a
strike, even when the player has stepped back out.

```jsonc
"zones": [
  // Shape as for doors: "at" + "size", "points", "circle", "sides".
  // Draw it from wall face to wall face, and leave the doorways out: they
  // are where the player stands to listen.
  // "warn": seconds from stepping in to the strike (default 2.1, at least 1).
  // "rest": seconds after a strike before stepping in starts it again
  // (default 1).
  { "at": [-2.35, 0], "size": [2.9, 7], "warn": 2.1, "rest": 1 }
]
```

The player walks 2.2 m/s, so 2.1 s is 4.6 m at the very best. `LevelCheck`
refuses a level where the quickest way through a zone leaves less than 0.4 s
to spare, and a spawn inside a zone. Test level: EchoLocation > Moving test
levels > 6 Dead zones.

## Sleepers and decoy bells (format 6)

For levels from 81 on; 1-80 use neither (Gor, 24 Dec), which a test checks. A
file with either must start with `"format": 6`.

A **sleeper** is a hunter (a red square) that lies still and snores every 3 s.
It hears only waves sent within `hears` metres of it (default 2.5, from 1 to
6), through walls too. Each one makes it stir, and it never forgets one. The
`wakes`-th (default 3, at most 5) wakes it: it roars, gets up for 0.7 s, then
runs after the player wherever they go, faster than the player (default 2.6
m/s, at most 3; the player walks 2.2). It never sleeps again. While it snores
or stirs in plain sight of the player, a dashed ring shows how far it hears and
the marks under it how many waves it has heard. They stay for 1 s, then fade
over another. Touching it kills, asleep too.

```jsonc
// Decoy bells. The player touches one (0.45 m, like a key) and it counts down
// "seconds" (default 3, from 1 to 9), then rings. It can be used again after
// stepping away. Dark until a wave reaches it, and the ring lights no walls.
"bells": [{ "at": [0, 2.6], "seconds": 3 }]
```

Who reacts to a ring (Gor, 24 Dec): a listener goes to the bell, however far.
A predictor does too, and forgets the way it thought the player was going. A
patrol hears nothing. A sleeper with the bell inside its ring wakes at once.
Test levels: EchoLocation > Moving test levels > 7 Sleeper and 8 Decoy bell.

## Shipped levels

Forty levels in four packs of ten (Gor, 18 Dec). Files keep their old
names when a level is redesigned (stars are saved by file name), so
`10-four-rooms` is now The web. Each file's top comment
says what it teaches. `LevelFileTests.FortyLevels_InFourPacks` keeps the
packs honest (no red before 20, no moving walls before 30, and so on).

Every chapter of ten is getting the same shape (Gor, 22 Dec): 1-3 teach,
4-5 warn, 6-9 are very hard, and 10 is the hardest and shows the next
chapter's new thing. Levels 1-80 follow it:
`LevelFileTests.Chapter_GetsHarder_AndThreeStarsArePossibleButTight` works
out the fewest waves each needs (`LevelWaves`) and holds the star limits
close to it. They were drawn with `tools/levels/chapter1.py` to
`chapter8.py` (Python + shapely; the drawing kit is `plans.py`), which
cut uneven walls and join them without cracks; change a level there and
run it again, or edit the JSON by hand and leave the script behind.

Behind a timed door there must be another way on (the exit, or a key to the
next door): it can shut behind the player.

| # | File | Name |
| --- | --- | --- |
| | **1-10: find the exit** (walls, furniture, soft walls; no red, no door before 10) | |
| 1 | `01-first-echo` | First echo |
| 2 | `02-long-hall` | Long hall |
| 3 | `03-around-the-corner` | Around the corner |
| 4 | `04-zigzag` | Wrong turn |
| 5 | `05-furniture` | Storage room |
| 6 | `06-soft-walls` | Soft walls (hexagon) |
| 7 | `07-pillar-hall` | Pillar hall |
| 8 | `08-two-doorways` | Twelve rooms |
| 9 | `09-serpent` | The burrow |
| 10 | `10-four-rooms` | **Boss:** The web (22 waves; the first door) |
| | **11-20: plates, keys and doors** (no red before 20) | |
| 11 | `11-pressure-plate` | Pressure plate |
| 12 | `12-hidden-plate` | The key |
| 13 | `13-two-plates` | Hurry (a timed plate) |
| 14 | `14-hurry` | Two doors |
| 15 | `15-pick-a-plate` | Plate, then key |
| 16 | `16-long-run` | Long run |
| 17 | `17-the-key` | Behind closed doors |
| 18 | `18-plate-then-key` | Three vaults |
| 19 | `19-quick-key` | One way in |
| 20 | `20-locked-hotel` | **Boss:** The wheel (24 waves; the first red wall) |
| | **21-30: red walls** (deadly in all of them) | |
| 21 | `21-red-walls` | Red walls |
| 22 | `22-hotel` | Red block |
| 23 | `23-deadly-red` | Tight squeeze |
| 24 | `24-slalom` | Slalom |
| 25 | `25-red-pillars` | Red pillars (round hall) |
| 26 | `26-red-plate` | Holes (which gap is open?) |
| 27 | `27-red-key` | Guarded (plate, then key) |
| 28 | `28-red-run` | Red run (a timed plate) |
| 29 | `29-red-serpent` | Dead ends bite |
| 30 | `30-red-hotel` | **Boss:** The crossing (24 waves; the first moving wall) |
| | **31-40: walls that move** (no sound sources or clock doors: no shipped level uses those now) | |
| 31 | `31-dripping-tap` | Sliding door |
| 32 | `32-follow-the-drips` | Pushy walls |
| 33 | `33-clock-door` | Red on the move |
| 34 | `34-ticking-danger` | Three shutters |
| 35 | `35-two-clocks` | Round and across (round hall) |
| 36 | `36-dark-hall` | One or the other |
| 37 | `37-bell-and-plate` | The press |
| 38 | `38-red-rhythm` | Catch the beat (a timed plate) |
| 39 | `39-orchestra` | The pistons |
| 40 | `40-last-echo` | **Boss:** The night watch (26 waves; the first hunter) |

41-80 are in `cloud/levels` (next section), not in the build. They are redesigned
the same way (Gor, 24 Dec).

| # | File | Name |
| --- | --- | --- |
| | **41-50: hunters** | |
| 41 | `41-footsteps` | Footsteps |
| 42 | `42-side-pockets` | Side pockets |
| 43 | `43-two-of-them` | Two of them |
| 44 | `44-the-guard` | The guard (round hall) |
| 45 | `45-night-shift` | Night shift |
| 46 | `46-city-blocks` | City blocks |
| 47 | `47-take-the-key` | Take the key |
| 48 | `48-behind-its-back` | Behind its back (a timed plate) |
| 49 | `49-long-tunnels` | Long tunnels |
| 50 | `50-it-hears-you` | **Boss:** It hears you (28 waves; the first hunter that listens) |
| | **51-60: hunters that listen** | |
| 51 | `51-call-and-go` | Call and go |
| 52 | `52-let-it-pass` | Let it pass |
| 53 | `53-walls-have-ears` | Walls have ears |
| 54 | `54-both-sides` | Both sides (two listeners) |
| 55 | `55-two-doorways` | Two doorways |
| 56 | `56-lure-it-out` | Lure it out (six-sided) |
| 57 | `57-no-time-to-hide` | No time to hide (a timed plate) |
| 58 | `58-the-office` | The office |
| 59 | `59-rings` | Rings |
| 60 | `60-it-guesses` | **Boss:** It guesses (28 waves; the first hunter that guesses) |
| | **61-70: hunters that guess** | |
| 61 | `61-point-it-wrong` | Point it wrong |
| 62 | `62-change-sides` | Change sides |
| 63 | `63-same-spot` | Same spot |
| 64 | `64-zigzag` | Zigzag |
| 65 | `65-round-the-pillars` | Round the pillars (round hall) |
| 66 | `66-in-the-pen` | In the pen |
| 67 | `67-two-minds` | Two minds (a listener too) |
| 68 | `68-hurry` | Hurry (a timed plate) |
| 69 | `69-the-burrow` | The burrow (two that guess) |
| 70 | `70-dont-stay` | **Boss:** Don't stay (28 waves; the first dead zone) |
| | **71-80: dead zones** | |
| 71 | `71-listen-then-run` | Listen, then run |
| 72 | `72-the-wrong-door` | The wrong door |
| 73 | `73-one-by-one` | One by one |
| 74 | `74-grab-it` | Grab it (the key is in one) |
| 75 | `75-the-clockface` | The clockface (round hall) |
| 76 | `76-nine-rooms` | Nine rooms |
| 77 | `77-both-at-once` | Both at once (a listener too) |
| 78 | `78-double-time` | Double time (a timed plate) |
| 79 | `79-short-cuts` | Short cuts (one that guesses) |
| 80 | `80-everything` | **Boss:** Everything (30 waves; everything) |

## Downloaded level packs (41 and on)

Levels after the shipped forty reach installed games without a store update
(Gor, 18 Dec). They live in `cloud/levels/` in this repo: `packs.json` lists
the packs in order, `release-dates.json` has the day each one comes out, one
line per pack (Gor, 25 Dec), and each level is a world file in the same format as
above. The game reads a public copy of them from the
`Gor903/Echolocation` repository (`CloudLevels.DefaultBaseUrls`). Merging
to main updates the copy (`publish.yml`, `REPOSITORIES.md`); no build is
needed.

How a player gets them:

1. MORE LEVELS is always in the level select (top right), and replaces
   NEXT LEVEL on the last level's LEVEL COMPLETE panel (Gor, 18 Dec: no need
   to reach level 40 first).
2. Tapping it downloads every pack the phone doesn't have yet. From the
   level select it opens the page of the first new level; from the complete
   panel it plays it. New levels stay locked until the ones before are
   passed, as usual.
3. The files are kept on the phone (`persistentDataPath/cloud-levels`), so
   they play offline and keep their stars. Locking works as before.

The game checks every downloaded file (parse + `LevelCheck`, without the slow
walk to the exit, which only the tests look for) and skips the
whole pack if any is broken, so a bad upload can't break the game. Packs can
only use what the installed build knows; a pack whose `"format"` is newer
than the game's shows "Update the game". A pack already on a phone is fetched
again when its `"version"` goes up, so raise it after fixing a level or
adding levels at the end. Never reorder or remove levels in a published
pack: progress is by position. `CloudLevelFileTests` checks the folder on
every push (names carry their level number: `41-...`).

### One ad opens each ten levels

Levels 1-20 are free. From there each ten levels (21-30, 31-40, 41-50...)
open for good after one rewarded ad (Gor, 22 Dec; `Core/LevelBlocks`,
`Game/LevelUnlocks`, `Game/Shop/BlockAd`):

- Once every level before is passed, the button itself plays the ad, with no
  box in between (Gor, 23 Dec): NEXT LEVEL after levels 20, 30, 40..., START,
  and in the level select the whole row, which stays under a light blur until
  the ad is watched. Each says WATCH AD TO OPEN 21-30.
- No ad could be loaded but the game's server answers: the levels open free.
  Offline: the game asks the player to connect.
- A pack's first week stays paid only. Buying it opens all of its levels with
  no ads. After that week MORE LEVELS downloads the pack free, and its levels
  open ten at a time with ads.
- The free download waits until the last level before the pack is passed (40
  for 41-80, 80 for 81-120...); buying loads any released pack, one after the
  other, at any time (Gor, 23 Dec). Loaded levels still open in order. A
  player who installs late sees every pack that is out, and gets each one free
  a week after installing the levels before it (Gor, 24 Dec).
- Progress from test versions up to 1.0 (12) opens nothing by itself: the
  first start of a newer version asks for every ad again
  (`LevelUnlocks.AskAgainOnce`). Stars and bought packs stay.

To try it in Unity: menu EchoLocation > "Skip to level 20", then START; after
level 20, NEXT LEVEL plays the editor's pretend ad. The other items: "Start as a
new player", "Level 40 passed" (then MORE LEVELS), "No internet", and Day: today, the release
days, or a week after 41-80.

**EchoLocation > Player stories** (Gor, 25 Dec) goes through every way a player
meets the cloud, step by step: joined before or after a release, or after five
of them; payments, ads and internet that fail; and files that change or break
online. Each step sets the day, the player and a pretend cloud in `Library`, and
says what to press and what must appear. The steps are in
`Assets/Editor/Stories/StoryList.cs`, and `PlayerStoriesTests` plays them all.
A new rule about packs needs its step there.

The level select shows forty levels a page, with `<` and `>` at the sides.
Ten levels play without internet, the next ten need it (Gor, 23 Dec;
OfflinePlay): 11, 21, 31... ask for a connection the first time, then those ten
play offline too. Opened offline, the game only says so once (OfflineReminder).

Every tenth level needs 18 stars from the nine levels before it (Gor, 23 Dec;
Core/StarGate, StarPopup): 1-9 for level 10, 11-19 for level 20, in downloaded
packs too. One that was already passed stays open. To see
it in Unity: EchoLocation > "Skip to level 10 with too few stars".

## Trying it on a phone

There is no test mode in the game since 25 Dec (Gor): a phone plays by the real
rules and a release build asks for real ads. To try ads safely, use Unity (a
pretend ad) or the APK of the "android build check" workflow: it installs beside
the Play version, with its own progress, and shows Google's test ads.

## Putting a pack online

The packs are the same ones every player gets: there is no separate test list
(Gor, 24 Dec). A pack marked `"online": false` in `packs.json` stays in this
repository: Unity and the tests have it, but phones say "Coming soon"
(`tools/publish_levels.py`). Gor decides when a pack goes online; then take the
line out. 41-80 is offline since 25 Dec.

The days are in `cloud/levels/release-dates.json` and nowhere else:

```jsonc
"dates": {
  "41-80": "2026-12-25",
  "81-120": "soon"        // no day yet: "Coming soon"
}
```

Editing that file on GitHub works too: merging it to main publishes it.
`publish_levels.py` refuses a wrong date, a missing line or packs out of order.
A pack without a day goes online without its levels. The published `packs.json`
also carries each day as "release", because games up to version 14 look there;
newer ones read only `release-dates.json`.

Gor names every release day by hand (24 Dec), long before the release, so the day
and the levels go online separately. No game update is needed:

1. No day yet: phones say "Coming soon".
2. "Upload date" puts only the day online. Phones show "Coming 14 Jan" and plan
   their notifications: 14, 7, 3 and 1 days before, and on the day, at noon. A phone
   learns the day when the game is opened. It can be moved until the day comes.
3. "Upload pack", before that day, puts the levels online too. The game keeps
   them closed until then. Don't skip this: phones say "Levels 41-80 are out!" on
   the day by themselves.
4. On the day (from midnight UTC) the pack opens by itself. The next pack says
   "Coming soon" until Gor names its day.

Both are choices of the `level packs` workflow (GitHub > Actions > level packs >
Run workflow) and commands of `tools/packs.py`: the first changes the pack's line
in `release-dates.json`, the second takes `"online": false` out of `packs.json`.
A new pack needs a line in `release-dates.json` and in that workflow's list.

## Sending players a message

`cloud/levels/messages.json` holds notifications Gor writes (25 Dec), for games from
version code 17 on. They appear only as phone notifications, never inside the game.
Merging the file to main publishes it; no game update is needed.

```jsonc
{
  "text": "A new version is out. Update the game to play levels 41-80!",
  "first": "2027-01-10",
  "last": "2027-01-16",   // left out: only the first day
  "everyDays": 3,         // 10, 13 and 16 January; left out: every day
  "hour": 18,             // the player's own time; left out: 18
  "olderThan": 18         // only games with a version code under 18; left out: everyone
}
```

- A phone learns a message when the game is opened with internet, and then shows it
  by itself. So publish it well before its first day. Showings already past are skipped.
- Taking a message out, or changing it, reaches a phone the same way: when the game is opened.
- "Come back!" isn't shown on a day that has a message. The Settings switch turns off all of them.
- A player who updates but hasn't opened the game since still gets the "update" message.
- `publish_levels.py` refuses a file with a mistake; the game would ignore it and keep the old one.
