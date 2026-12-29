#!/usr/bin/env bash
# Checks an Apple Distribution .p12 and an App Store .mobileprovision belong together before CI spends a Mac run on them.
#
#   APPLE_TEAM_ID=… APPLE_DIST_P12_PASS=… IOS_BUNDLE_ID=… tools/ios_signing_check.sh <p12> <profile>
#
# Runs on the Ubuntu runner and on a dev machine; needs openssl and python3 only.
set -uo pipefail

EXPIRY_WARN_DAYS=30

say()  { printf '  ok    %s\n' "$*"; }
fail() { printf '  FAIL  %s\n' "$*" >&2; status=1; }
status=0

p12="${1:-}"; profile="${2:-}"
[ -f "$p12" ] && [ -f "$profile" ] || { echo "usage: $0 <p12> <profile>" >&2; exit 2; }
for v in APPLE_TEAM_ID APPLE_DIST_P12_PASS IOS_BUNDLE_ID; do
  [ -n "${!v:-}" ] || { fail "$v is not set"; exit 1; }
done
export APPLE_DIST_P12_PASS

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
umask 077

# openssl 3 refuses the legacy ciphers Keychain Access writes unless -legacy is given
if ! openssl pkcs12 -in "$p12" -nokeys -clcerts -passin env:APPLE_DIST_P12_PASS -out "$work/cert.pem" 2>/dev/null \
   && ! openssl pkcs12 -legacy -in "$p12" -nokeys -clcerts -passin env:APPLE_DIST_P12_PASS -out "$work/cert.pem" 2>/dev/null; then
  fail "the .p12 does not open with APPLE_DIST_P12_PASS"
  exit 1
fi
say "the .p12 opens"

if openssl x509 -in "$work/cert.pem" -noout -checkend 0 >/dev/null; then say "certificate not expired"; else fail "certificate has expired"; fi
subject=$(openssl x509 -in "$work/cert.pem" -noout -subject -nameopt RFC2253)
if grep -qE "(^|[ ,=])OU=$APPLE_TEAM_ID(,|$)" <<<"$subject"; then say "certificate OU is team $APPLE_TEAM_ID"; else fail "certificate OU is not team $APPLE_TEAM_ID ($subject)"; fi
if grep -q "CN=Apple Distribution:" <<<"$subject"; then say "certificate is an Apple Distribution one"; else fail "certificate is not an Apple Distribution one ($subject)"; fi
openssl x509 -in "$work/cert.pem" -outform DER -out "$work/cert.der"

if ! openssl cms -verify -noverify -inform DER -in "$profile" -out "$work/profile.plist" >/dev/null 2>&1; then
  fail "the profile is not a signed .mobileprovision"
  exit 1
fi

python3 -I - "$work/profile.plist" "$work/cert.der" "$APPLE_TEAM_ID" "$IOS_BUNDLE_ID" "$EXPIRY_WARN_DAYS" <<'PY' || status=1
import datetime, hashlib, plistlib, sys

plist_path, cert_path, team, bundle, warn_days = sys.argv[1:6]
with open(plist_path, "rb") as f:
    p = plistlib.load(f)
bad = False

def ok(msg):
    print(f"  ok    {msg}")

def fail(msg):
    global bad
    bad = True
    print(f"  FAIL  {msg}", file=sys.stderr)

if p.get("TeamIdentifier", [None])[0] == team:
    ok(f"profile team is {team}")
else:
    fail(f"profile team {p.get('TeamIdentifier')} is not {team}")

want_id = f"{team}.{bundle}"
got_id = p.get("Entitlements", {}).get("application-identifier")
if got_id == want_id:
    ok(f"profile is for bundle {bundle}")
else:
    fail(f"profile bundle {got_id} is not {want_id}")

left = p["ExpirationDate"] - datetime.datetime.now(datetime.timezone.utc).replace(tzinfo=None)
if left.total_seconds() <= 0:
    fail("profile has expired")
elif left.days < int(warn_days):
    ok(f"profile valid, but only {left.days} days left")
else:
    ok(f"profile valid for {left.days} more days")

if "ProvisionedDevices" in p or p.get("ProvisionsAllDevices"):
    fail("profile has ProvisionedDevices; it is not an App Store profile")
else:
    ok("profile has no device list")

if p.get("Entitlements", {}).get("get-task-allow") is False:
    ok("get-task-allow is false")
else:
    fail("get-task-allow is not false; it is a development profile")

with open(cert_path, "rb") as f:
    mine = hashlib.sha256(f.read()).hexdigest()
if mine in {hashlib.sha256(bytes(c)).hexdigest() for c in p.get("DeveloperCertificates", [])}:
    ok("profile lists the .p12 certificate")
else:
    fail("profile does not list the .p12 certificate")

print(f"  profile: {p.get('Name')} {p.get('UUID')}")
sys.exit(1 if bad else 0)
PY

exit "$status"
