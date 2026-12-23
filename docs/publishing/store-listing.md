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
Echolocation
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

## Release notes — en-US, 1.0 (12)

The console presents this field already wrapped in `<en-US>` tags. Paste
the text between them and leave the tags alone; they are how the console
assigns notes to a language, not part of what players read.

Rewrite this block for each release — it describes one release, not the
app.

### Release notes

```
All 40 levels are new: doors and keys, red walls, walls that move, and something that walks in the dark. Timed doors show a countdown. Levels 1-20 are free with no ads; after that, one ad you choose to watch opens each next ten levels for good. Headphones recommended.
```

No version number in the text. The console shows it beside the notes
already, and a number repeated by hand is a number that goes stale.

## Screenshots

1920×1080 landscape (16:9, at least 1080 px, the size Play wants for
games to be eligible for its larger showcase formats). Uploaded in this order:

| File | What is on the frame |
| --- | --- |
| `03_pillar_hall.png` | Level 7: a wave among square pillars, the hall half remembered |
| `05_the_key.png` | Level 17: the key, the locked door and the room around them |
| `06_deadly_red.png` | Level 24: red blocks show up only beside the wave |
| `07_night_watch.png` | Level 40: the middle room of The night watch |
| `04_furniture.png` | Level 5: furniture lit by two waves |
| `08_crossing.png` | Level 30: the hall of The crossing |
| `09_level_complete.png` | Level complete, with stars, over the blurred room |
| `02_level_select.png` | The 40-level picker with stars |

`01_start_screen.png` is captured too but not uploaded: store
screenshots of a title screen sell nothing.

Captured from the real game by `Assets/Tests/PlayMode/ScreenshotCapture.cs`
(category `StoreShots`), which `tools/ci_unity.sh shots` runs in GitHub
Actions under Xvfb with software OpenGL. The `store screenshots` workflow
(public repository, run by hand, `docs/REPOSITORIES.md`) publishes the PNGs
as a pre-release asset named `shots-<commit>`. Levels, positions and
timings are at the top of `ScreenshotCapture.Gameplay`: edit there, not
in the images. The touch controls are not drawn in editor captures.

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
**Echolocation** in every locale, which is intended, not a bug.
