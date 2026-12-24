# The two repositories

Since the split Gor asked for on 23 Dec 2026:

| Repository | Visible to | Holds |
| --- | --- | --- |
| `Gor903/Echolocation-game` (this one) | Gor only | the code, all levels, tests, docs, signed builds |
| `Gor903/Echolocation` | everyone | the levels that `cloud/levels/packs.json` lists, the privacy page, store pictures, and this repository as the `game` submodule |

The public one keeps the old name because installed games, Play Console and
the store listing use `gor903.github.io/Echolocation/` and
`raw.githubusercontent.com/Gor903/Echolocation/main/cloud/levels/`.
Never rename it, make it private or turn its Pages off.

**Edit everything here.** The public copies are overwritten by `publish`.
The public repository has no secrets and cannot read this one.

## Workflows

All of them run here, on this repository's free minutes (Gor, 23 Dec: no
code CI in the public repository). GitHub gives about 2,000 a month and
stops CI until the next month when they are used up.

| Workflow | Starts | About |
| --- | --- | --- |
| `tests.yml` | by hand | 12 min for everything |
| `store-shots.yml` | by hand | 7 min |
| `android.yml`, `android-check.yml`, `android-diag.yml` | by hand | 14 min |
| `level-packs.yml` (upload date, upload pack) | by hand | 1 min |
| `publish.yml` | a merge to main that changes levels, the privacy page or store art | 1 min |

To stay inside the free minutes:

- One full test run per change, just before it is merged. Nothing starts on
  a push. Put small fixes together in one run.
- While working, check the code in the cloud without Unity first, then run
  only the tests you need: input `filter`, for example `CloudLevelFileTests`,
  or `platforms`.
- After a failed run, re-run only the failed tests with `filter`.
- Take pictures once, when the screen is finished.

```sh
gh api -X POST repos/Gor903/Echolocation-game/actions/workflows/tests.yml/dispatches \
  -f ref=<branch> -f 'inputs[filter]=<tests, or leave this out>'
```

All Unity jobs share one licence queue, and GitHub keeps only one waiting
run: starting another cancels the one that waits. Build and result files
share 500 MB of storage, so they are kept 3 days. The signed release bundle
is not one of them: `android.yml` puts it in a pre-release, `build-<version>-<run>`.
