# The two repositories

Since the split Gor asked for on 23 Dec 2026:

| Repository | Visible to | Holds |
| --- | --- | --- |
| `Gor903/Echolocation-game` (this one) | Gor only | the code, all levels, tests, docs, signed builds |
| `Gor903/Echolocation` | everyone | a copy of `cloud/levels`, the privacy page, store pictures, and this repository as the `game` submodule |

The public one keeps the old name because installed games, Play Console and
the store listing use `gor903.github.io/Echolocation/` and
`raw.githubusercontent.com/Gor903/Echolocation/main/cloud/levels/`.
Never rename it, make it private or turn its Pages off.

**Edit everything here.** The public copies are overwritten by `publish`.

## Workflows

| What | Where | How |
| --- | --- | --- |
| Tests | public, `tests.yml` | by hand, with `ref` = branch or commit of this repository |
| Store and level pictures | public, `store-shots.yml` | by hand, with `ref` and `category`; the pictures are public |
| Publishing levels, privacy page, store art | public, `publish.yml` | by hand, after a merge to main that changes them; also moves the submodule |
| Signed `.aab`, check apk, diag apks | here, `android*.yml` | by hand; uses the private repository's free minutes (about 2,000 a month) |

Nothing starts on a push. Start a test run with:

```sh
gh api -X POST repos/Gor903/Echolocation/actions/workflows/tests.yml/dispatches \
  -f ref=main -f 'inputs[ref]=<branch or commit>'
```

- Tests run in the public repository because its minutes are free; a busy
  day uses about 440 minutes, and a month here includes about 2,000.
- Its logs are public. Don't print source code, ids or player data from
  tests or `tools/ci_unity.sh`.
- It reads the code with a read-only deploy key (`CODE_DEPLOY_KEY`, titled
  "Public CI reads the code" here). Signing and AdMob secrets exist only here.
- The one-Unity-licence queue works inside one repository only. Don't start
  an Android build here while a test or picture run is going there.
- Private build files share 500 MB of storage, so bundles are kept 3 days.
