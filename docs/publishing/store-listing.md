# Store listing

> Template. The fenced blocks below are the **only** copy of this text.
> `check-listing.py` finds them by the `### Heading` immediately above a
> fence, so keep that shape — rename a heading and the check silently
> stops measuring that field.

Draft for the console. Every text block is copied verbatim into the
console — they stay inside fenced blocks so they can be diffed
programmatically rather than retyped.

Character counts in this document are **measured**, not estimated.
Re-run `python3 docs/publishing/check-listing.py` after any edit.

## Platform limits

| Field | Limit | Required |
| --- | --- | --- |
| App name | 30 characters | yes |
| Short description | 80 characters | yes |
| Full description | 4000 characters | yes |
| Release notes | 500 characters per language | yes |
| App icon | 512×512 PNG, no real transparency | yes |
| Feature graphic | 1024×500 PNG or JPEG | yes |
| Phone screenshots | 2–8, side 320–3840 px, ratio at most 2:1 | yes |
| Video | YouTube link | no |

Read the current limits off the console if anything here is refused —
they move.

## Files

In `~/Desktop/games/game-artifacts/EchoLocation/` (outside the repo).

- `store-art/store-icon-512.png` — 512×512, Sonar palette (`docs/publishing/art/make-store-art.py`)
- `store-art/feature-graphic-1024x500.png` — 1024×500, same script
- `store-art/screenshots/` — 1920×1080 frames from the real game, captured in
  GitHub Actions by the `store screenshots` workflow

## Default locale — en-US

### App name

```
Echolocation: Dark Maze
```

### Short description

```
Find the exit in total darkness. Send a sound wave and see what echoes back.
```

> One line: what the player does, plus the one thing that sets it apart.

### Full description

```
Stand in a room you cannot see. Somewhere in the dark is the exit.

Press to call out. A wave of sound spreads through the room, bends around corners and comes back from every wall it touches. The walls your echo reaches light up for a moment, then fade from memory. Remember the shape of the room, call again, and find your way out.

40 LEVELS
Hand-made rooms that grow from a single empty hall into corridors, pillar halls, vaults and mazes. Every ten levels teach something new, get hard, and end with a test where your waves are limited. Each level is one puzzle: find the exit with as few waves as you can.

KEYS AND PLATES
Locked doors need a key you have to find by sound. Pressure plates open doors, some only for a few seconds: learn the way first, then run it in the dark.

RED WALLS
Some walls swallow sound and never echo. You only see them when you call out right next to them, and touching red ends the run.

THINGS THAT MOVE
Walls slide across your way, and you hear them before you see them. Some only push you. Some are red. And someone walks in the dark: listen for the steps.

EARN STARS
Every level rewards a careful listener: the fewer waves you use, the more stars you earn. Replay any level to beat your best.

MORE LEVELS
New level packs are added over time and download into the game, with no app update needed. A new pack can be bought during its first week, which opens all its levels with no ads; after that it is free, with one ad for every ten levels.

MADE FOR HEADPHONES
Echoes are placed around you in stereo, so you can hear where a wall is before you see it.

No account, no sign-in, no banners and no surprise ads. Levels 1-20 are free with no ads; after that, one ad you choose to watch opens each next ten levels for good. Privacy policy linked below.
```

> Shape that has worked twice: what the game is in plain words; how it
> plays in two or three sentences of verbs, not adjectives; what it does
> *not* do — no account, no network, no ads — if true; then a CAPS
> heading per feature with a short paragraph each; then a closing
> paragraph on privacy and permissions that matches the privacy policy in
> substance. If those two disagree, one of them is a false declaration.
>
> Keep any genre keyword to **at most one** mention. Repeating a
> well-known game's name through a listing is what triggers impersonation
> takedowns, and `KEYWORD_CAPS` in `check-listing.py` counts it.

## Release notes — en-US, 1.0 (17)

The console presents this field already wrapped in `<en-US>` tags. Paste
the text between them and leave the tags alone; they are how the console
assigns notes to a language, not part of what players read.

Rewrite this block for each release — it describes one release, not the
app.

### Release notes

```
The game can now send you news about updates and new levels as phone notifications. You can turn them off in Settings.
```

No version number in the text. The console shows it beside the notes
already, and a number repeated by hand is a number that goes stale.

## Screenshots

1920×1080 landscape (16:9, at least 1080 px, the size Play wants for
games to be eligible for its larger showcase formats). Uploaded in this order:

| File | What is on the frame |
| --- | --- |
| `key_27_guarded.png` | Level 27: a key next to a red block |
| `opens_31_sliding_door.png` | Level 31 as it opens: its name and hint, and the moving wall |
| `key_17_closed_doors.png` | Level 17: doors in the color of their key or button |
| `red_25_pillars.png` | Level 25: red pillars among grey ones |
| `guard_40_night_watch.png` | Level 40: the guard on its round |
| `level_complete.png` | Level complete, with stars, over the blurred room |
| `levels_1_40.png` | The 40-level picker with stars |
| `more_levels_coming_soon.png` | MORE LEVELS: 41-80, coming soon |

The first release has levels 1-40, so the set shows nothing else as
playable (Gor, 25 Dec 2026). `predictor_64_zigzag.png`,
`predictor_65_pillars.png`, `opens_61_point_it_wrong.png` and
`levels_41_80.png` are captured too, for when 41-80 are out;
`key_12_the_key.png`, `opens_12_the_key.png` and `red_24_slalom.png` are spares.

Captured from the real game by `Assets/Tests/PlayMode/ScreenshotCapture.cs`,
which `tools/ci_unity.sh shots` runs in GitHub Actions under Xvfb with
software OpenGL. Run the `store screenshots` workflow by hand:

- category `StoreDrafts`: the pictures in a pre-release named
  `levelshots-<commit>`, to look at and upload from;
- category `StoreShots`: the same in `shots-<commit>`, which the next
  publish run also puts on the public site.

Levels, positions and timings are in `ScreenshotCapture`: edit there, not
in the images.

## App Store — en-US, 1.0

Entered in App Store Connect on 30 Dec 2026. Category: Games (Puzzle,
Adventure). Age rating 4+. Price free, all countries, manual release.
Support URL: <https://gor903.github.io/Echolocation/support/>. Marketing URL:
<https://gor903.github.io/Echolocation/>. Privacy URL:
<https://gor903.github.io/Echolocation/privacy/>. Content rights: no
third-party content.

### App Store subtitle

```
Find the way out by sound
```

### App Store promotional text

```
Find the exit in total darkness. Call out, watch the echo draw the walls, and remember them before they fade.
```

### App Store keywords

```
maze,puzzle,dark,sound,echo,audio,logic,escape,sonar,stealth,headphones,blind,walls,keys
```

### App Store review notes

```
No account or login is needed. Levels 1-20 are free. After level 20, each next ten levels open with one rewarded ad that the player chooses to watch. Level packs 41-80 and 81-120 are not released yet, so MORE LEVELS shows COMING SOON; their in-app purchases go on sale with a later level update downloaded by the game. RESTORE PURCHASES is at the bottom of the MORE LEVELS window (tap the level button on the main menu, then MORE LEVELS). The game is played in landscape, best with headphones.
```

The description is the Play full description above, with two sentences
shortened and no "Privacy policy linked below" line.

### App Store screenshots

Seven per set, the Play list without `more_levels_coming_soon.png`, captured
by `ScreenshotCapture.cs` with `SHOTS_SIZE` set: iPhone 2622x1206, iPhone Duo
2853x2007, iPad 13" 2752x2064. Kept in the artifacts folder under
`store-art/appstore-*`.

Google Play 7" and 10" tablet slots use the same seven at 1920x1080.

The Play foldable slot is left empty (it is optional): it demands a 10:16
portrait shot of the outer screen, and the game only runs in landscape.

## Additional locales

> Delete this section when shipping one locale. Otherwise repeat the
> four `###` blocks per locale, same headings, same fences. The icon and
> feature graphic are shared across locales; screenshots are per-locale
> when the interface carries text.

## Countries and languages

Default listing language **en-US**. The interface picks its language
from the system locale at startup and falls back to English for
anything not shipped (there is only English in v1), so releasing to all
countries is safe — a player on any locale gets a working interface
rather than missing text.

Android does not localise the launcher label. It reads
**Echolocation** (without the store subtitle) in every locale, which is
intended, not a bug.
