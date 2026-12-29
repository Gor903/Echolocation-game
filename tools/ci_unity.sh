#!/usr/bin/env bash
# GitHub Actions only, inside the unityci/editor container: activate the licence, run one job, hand the licence back.
#
#   tools/ci_unity.sh tests      EditMode then PlayMode, categories in CI_EXCLUDE left out
#                               CI_PLATFORMS="PlayMode" runs one half; CI_FILTER="Name1;Name2" (or a regex) only those tests
#   tools/ci_unity.sh release    signed .aab through EchoLocation.EditorTools.ReleaseTool.CIBuildRelease
#   tools/ci_unity.sh apk        one debug-signed APK, to check the Android build (ads, store) compiles and links
#   tools/ci_unity.sh ios        Xcode project into .artifacts/builds/ios (ios.yml signs it on a Mac runner)
#   tools/ci_unity.sh shots      store screenshots (PlayMode StoreShots) under Xvfb, into .artifacts/store-art/screenshots
#
# Every trap this script steps around cost a CI round on Hypnotic Rings; see unity/_shared/CI.md.
set -uo pipefail

PROJECT_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
LOG_DIR="$PROJECT_ROOT/.logs"
RESULTS_DIR="$PROJECT_ROOT/.artifacts/tests"
UNITY_BIN="/opt/unity/Editor/Unity"
CI_EXCLUDE="${CI_EXCLUDE:-!Endurance;!Device;!StoreShots;!LevelShots}"
mkdir -p "$LOG_DIR" "$RESULTS_DIR"
# ArtifactPaths would otherwise write under the container's home, outside the workspace
export ECHOLOCATION_ARTIFACTS="$PROJECT_ROOT/.artifacts"

say()  { printf '  %s\n' "$*"; }
fail() { printf '  FAIL  %s\n' "$*" >&2; }

job="${1:-}"
case "$job" in
  tests|release|diag|apk|shots|ios) ;;
  *) echo "usage: $0 tests | release | diag | apk | shots | ios" >&2; exit 2 ;;
esac

command -v python3 >/dev/null 2>&1 || { apt-get update -qq >/dev/null && apt-get install -y -qq python3 >/dev/null; }

serial="${UNITY_SERIAL:-}"
if [ -z "$serial" ] && [ -n "${UNITY_LICENSE:-}" ]; then
  serial=$(python3 -c '
import base64, os, re, sys
m = re.search(r"<DeveloperData Value=\"([^\"]+)\"", os.environ["UNITY_LICENSE"])
if not m:
    sys.exit("UNITY_LICENSE has no DeveloperData; it is not a .ulf file")
print(base64.b64decode(m.group(1)).decode("latin-1")[4:])
') || exit 1
fi
[ -n "$serial" ] && echo "::add-mask::$serial"
for v in UNITY_EMAIL UNITY_PASSWORD; do [ -n "${!v:-}" ] || { fail "secret $v is not set"; exit 1; }; done
[ -n "$serial" ] || { fail "neither UNITY_LICENSE nor UNITY_SERIAL is set"; exit 1; }

blank=$(mktemp -d); mkdir -p "$blank/Assets"
licence() {
  "$UNITY_BIN" -batchmode -nographics -quit -logFile "$LOG_DIR/licence.log" -projectPath "$blank" \
    -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" "$@"
}
activated=0
for attempt in 1 2 3 4 5; do
  if licence -serial "$serial"; then activated=1; break; fi
  say "activation attempt $attempt failed; retrying in $((attempt * 15))s"
  sleep $((attempt * 15))
done
if [ "$activated" -ne 1 ]; then
  fail "Unity licence activation failed"
  grep -E "\[Error\]|fatal error|Aborting" "$LOG_DIR/licence.log" 2>/dev/null | tail -20
  exit 1
fi
say "licence activated"
trap 'licence -returnlicense >/dev/null 2>&1 && say "licence returned"' EXIT

unity() {
  local name="$1"; shift
  "$UNITY_BIN" -batchmode -nographics -projectPath "$PROJECT_ROOT" -logFile "$LOG_DIR/$name.log" "$@"
}

summarise() {
  python3 - "$1" "$2" <<'PY'
import sys, os, xml.etree.ElementTree as ET
platform, path = sys.argv[1], sys.argv[2]
if not os.path.exists(path):
    print(f"  {platform}: no results file; the run never reached the test runner"); sys.exit(1)
root = ET.parse(path).getroot()
total, passed, failed, skipped = (int(root.get(k, 0)) for k in ("total", "passed", "failed", "skipped"))
print(f"  {platform}: {passed}/{total} passed, {failed} failed, {skipped} skipped")
for case in root.iter("test-case"):
    if case.get("result") == "Failed":
        msg = (case.findtext("failure/message") or "").strip().splitlines()
        print(f"    FAILED {case.get('fullname')}: {' / '.join(line.strip() for line in msg[:3])}")
sys.exit(1 if failed or total == 0 else 0)
PY
}

tests() {
  local status=0 platform lower filter=()
  [ -n "$CI_EXCLUDE" ] && filter=(-testCategory "$CI_EXCLUDE")
  say "excluded categories: ${CI_EXCLUDE:-none}"
  [ -n "${CI_FILTER:-}" ] && { filter+=(-testFilter "$CI_FILTER"); say "only: $CI_FILTER"; }
  for platform in ${CI_PLATFORMS:-EditMode PlayMode}; do
    lower=$(echo "$platform" | tr '[:upper:]' '[:lower:]')
    rm -f "$RESULTS_DIR/$lower.xml"
    unity "tests-$lower" -runTests -testPlatform "$platform" "${filter[@]}" -testResults "$RESULTS_DIR/$lower.xml"
    summarise "$platform" "$RESULTS_DIR/$lower.xml" || status=1
    # A crash leaves no results file: show where the editor log stopped.
    if [ ! -f "$RESULTS_DIR/$lower.xml" ]; then
      echo "  --- last lines of the $platform editor log ---"
      grep -E "^\[test\]" "$LOG_DIR/tests-$lower.log" 2>/dev/null | tail -6 | sed 's/^/  | /' || true
      grep -vE "^\s*$" "$LOG_DIR/tests-$lower.log" 2>/dev/null | tail -120 | sed 's/^/  | /' || true
    fi
    # Per-scene numbers the leak/perf tests log (LevelChangeLeakTests).
    grep -h "^\[perf\]" "$LOG_DIR/tests-$lower.log" 2>/dev/null | head -400 || true
  done
  return "$status"
}

# Writes play-services-ads and UMP into mainTemplate.gradle; a build without them still succeeds and ships no ads.
resolve_android() {
  unity resolve-android -buildTarget Android -executeMethod EchoLocation.EditorTools.AndroidAdsDependencies.CIResolve || {
    fail "Android dependency resolution failed"
    grep -E "RESOLVE|\[GoogleMobileAds\]|Exception" "$LOG_DIR/resolve-android.log" | tail -20
    return 1
  }
  say "Android dependencies resolved"
}

release() {
  if grep -q '"com.unity.pipeline"' "$PROJECT_ROOT/Packages/manifest.json"; then
    python3 - "$PROJECT_ROOT/Packages/manifest.json" <<'PY'
import json, sys
path = sys.argv[1]
with open(path) as f:
    manifest = json.load(f)
manifest["dependencies"].pop("com.unity.pipeline", None)
with open(path, "w") as f:
    json.dump(manifest, f, indent=2)
    f.write("\n")
PY
    grep -q '"com.unity.pipeline"' "$PROJECT_ROOT/Packages/manifest.json" \
      && { fail "the live-editor bridge is still in the manifest"; return 1; }
    say "live-editor bridge (com.unity.pipeline) removed for this build"
  fi

  local ks=/tmp/ci-signing/upload.keystore
  mkdir -p /tmp/ci-signing
  cp "$ECHOLOCATION_KEYSTORE" "$ks" && chmod 600 "$ks" || { fail "could not copy the upload key"; return 1; }
  export ECHOLOCATION_KEYSTORE="$ks"

  resolve_android || return 1
  # -buildTarget Android compiles GMA's #if UNITY_ANDROID editor steps; without it the bundle ships without ads.
  unity build-release -buildTarget Android -executeMethod EchoLocation.EditorTools.ReleaseTool.CIBuildRelease
  local build_status=$?
  grep -E "Echolocation release|BUNDLE CHECK|release preflight" "$LOG_DIR/build-release.log" | tail -20
  local aab
  aab=$(ls "$ECHOLOCATION_ARTIFACTS"/Build/Echolocation-*.aab 2>/dev/null | grep -v -e UNSIGNED -e FAILED-CHECK | head -1)
  if [ "$build_status" -ne 0 ] || [ -z "$aab" ]; then
    fail "no valid signed bundle produced (unity exit $build_status)"
    grep -E "error CS|Exception|preflight|BUILD|Build FAILED|Unable to sign" "$LOG_DIR/build-release.log" | tail -40
    return 1
  fi
  say "built $(basename "$aab"), $(stat -c %s "$aab") bytes"
}

diag() {
  python3 - "$PROJECT_ROOT/Packages/manifest.json" <<'PY'
import json, sys
path = sys.argv[1]
with open(path) as f:
    manifest = json.load(f)
manifest["dependencies"].pop("com.unity.pipeline", None)
with open(path, "w") as f:
    json.dump(manifest, f, indent=2)
    f.write("\n")
PY
  unity build-diag -executeMethod EchoLocation.EditorTools.DiagBuild.CIBuildDiagApks
  local n
  n=$(ls "$ECHOLOCATION_ARTIFACTS"/Build/Echolocation-diag-*.apk 2>/dev/null | wc -l)
  if [ "$n" -ne 2 ]; then
    fail "diag apks missing ($n of 2)"
    grep -E "error CS|Exception|DiagBuild|Build FAILED" "$LOG_DIR/build-diag.log" | tail -40
    return 1
  fi
  ls -l "$ECHOLOCATION_ARTIFACTS"/Build/Echolocation-diag-*.apk
}

apk() {
  python3 - "$PROJECT_ROOT/Packages/manifest.json" <<'PY'
import json, sys
path = sys.argv[1]
with open(path) as f:
    manifest = json.load(f)
manifest["dependencies"].pop("com.unity.pipeline", None)
with open(path, "w") as f:
    json.dump(manifest, f, indent=2)
    f.write("\n")
PY
  resolve_android || return 1
  unity build-apk -buildTarget Android -executeMethod EchoLocation.EditorTools.DiagBuild.CIBuildCheckApk
  if ! ls "$ECHOLOCATION_ARTIFACTS"/Build/Echolocation-check.apk >/dev/null 2>&1; then
    fail "check apk missing"
    grep -E "error CS|Exception|DiagBuild|Build FAILED|FAILURE|What went wrong" -A3 "$LOG_DIR/build-apk.log" | tail -60
    return 1
  fi
  ls -l "$ECHOLOCATION_ARTIFACTS"/Build/Echolocation-check.apk
}

ios() {
  # The live-editor bridge must not ship.
  python3 - "$PROJECT_ROOT/Packages/manifest.json" <<'PY'
import json, sys
path = sys.argv[1]
with open(path) as f:
    manifest = json.load(f)
manifest["dependencies"].pop("com.unity.pipeline", None)
with open(path, "w") as f:
    json.dump(manifest, f, indent=2)
    f.write("\n")
PY
  unity build-ios -buildTarget iOS -quit -executeMethod EchoLocation.EditorTools.BuildIOS.CIExport
  local status=$?
  if [ "$status" -ne 0 ] || [ ! -d "$PROJECT_ROOT/.artifacts/builds/ios/Unity-iPhone.xcodeproj" ]; then
    fail "no Xcode project (unity exit $status)"
    grep -E "error CS|Exception|preflight|Build FAILED|Echolocation iOS" -A4 "$LOG_DIR/build-ios.log" | tail -40
    return 1
  fi
  say "Xcode project exported"
}

shots() {
  # Camera.Render needs a real graphics device: a virtual X display and Mesa's software GL, not -nographics.
  if ! command -v xvfb-run >/dev/null 2>&1; then
    apt-get update -qq >/dev/null && apt-get install -y -qq xvfb xauth libgl1-mesa-dri libglu1-mesa >/dev/null
  fi
  # SHOTS_CATEGORY=LevelShots: pictures of levels to check by eye (LevelShots.cs),
  # kept apart from the store screenshots.
  local category="${SHOTS_CATEGORY:-StoreShots}"
  local out="$ECHOLOCATION_ARTIFACTS/store-art/screenshots"
  [ "$category" != "StoreShots" ] && out="$ECHOLOCATION_ARTIFACTS/store-art/level-shots"
  rm -rf "$out"; mkdir -p "$out"
  rm -f "$RESULTS_DIR/shots.xml"
  xvfb-run -a -s "-screen 0 1920x1080x24" "$UNITY_BIN" -batchmode -projectPath "$PROJECT_ROOT" \
    -logFile "$LOG_DIR/shots.log" -force-glcore -runTests -testPlatform PlayMode -testCategory "$category" \
    -testResults "$RESULTS_DIR/shots.xml"
  local status=0
  summarise PlayMode-shots "$RESULTS_DIR/shots.xml" || status=1
  grep -E "GfxDevice|OpenGL|Renderer:|Version:  " "$LOG_DIR/shots.log" | head -8
  if [ "$status" -ne 0 ] || [ -z "$(ls "$out" 2>/dev/null)" ]; then
    grep -vE "^\s*$" "$LOG_DIR/shots.log" | tail -80 | sed 's/^/  | /'
    status=1
  fi
  ls -l "$out"
  return "$status"
}

"$job"
