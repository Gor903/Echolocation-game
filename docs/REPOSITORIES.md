# The two repositories

Since the split Gor asked for on 23 Dec 2026. This one was private until
25 Dec, when Gor made it public so that CI is free:

| Repository | Visible to | Holds |
| --- | --- | --- |
| `Gor903/Echolocation-game` (this one) | everyone | the code, all levels, tests, docs, signed builds |
| `Gor903/Echolocation` | everyone | the levels that `cloud/levels/packs.json` lists, the privacy page, store pictures, and this repository as the `game` submodule |

`Gor903/Echolocation` keeps the old name because installed games, Play Console and
the store listing use `gor903.github.io/Echolocation/` and
`raw.githubusercontent.com/Gor903/Echolocation/main/cloud/levels/`.
Never rename it, make it private or turn its Pages off.

**Edit everything here.** The copies in `Echolocation` are
overwritten by `publish`. That repository has no secrets.

Everybody can read this repository, its CI logs and its pre-releases with the
signed builds. Never commit or print a password, a key or private details.

## Workflows

All of them run here. GitHub's standard runners are free for a public
repository. If this one is made private again, it has about 2,000 free
minutes a month, and CI stops when they are used up.

| Workflow | Starts | About |
| --- | --- | --- |
| `tests.yml` | by hand | 12 min for everything |
| `store-shots.yml` | by hand | 7 min |
| `android.yml`, `android-check.yml`, `android-diag.yml` | by hand | 14 min |
| `ios.yml` (signed iOS build) | by hand | needs the Apple secrets; TestFlight upload only from main |
| `level-packs.yml` (upload date, upload pack) | by hand | 1 min |
| `publish.yml` | a merge to main that changes levels, the privacy page or store art | 1 min |

To keep the one Unity licence queue short:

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
