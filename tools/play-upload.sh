#!/usr/bin/env bash
# Uploads an Android App Bundle to Google Play and releases it with an in-app update priority.
#
# Usage (Git Bash):
#   tools/play-upload.sh <service-account.json> <app.aab> [priority=4] [track=production] [status=completed]
#
#   priority  0-5. The installed app shows a full-screen (forced) update when priority >= 4
#             (versions <= 9 use the library default 4; from version 10 every update is forced).
#   track     production | beta | alpha | internal
#   status    completed (roll out / send for review) | draft (only prepare, finish in Play Console)
#
# Needs: curl, openssl, perl (all included in Git for Windows).
# Keep the service-account key outside the repository and never commit it.
set -euo pipefail

KEY_FILE=${1:?"service-account JSON key"}
AAB=${2:?"path to .aab"}
PRIORITY=${3:-4}
TRACK=${4:-production}
STATUS=${5:-completed}
PACKAGE=cz.josefrajmon.befocusapp
API=https://androidpublisher.googleapis.com/androidpublisher/v3/applications/$PACKAGE
UPLOAD_API=https://androidpublisher.googleapis.com/upload/androidpublisher/v3/applications/$PACKAGE

[[ -f $KEY_FILE ]] || { echo "Key file not found: $KEY_FILE" >&2; exit 1; }
[[ -f $AAB ]] || { echo "Bundle not found: $AAB" >&2; exit 1; }
[[ $PRIORITY =~ ^[0-5]$ ]] || { echo "Priority must be 0-5" >&2; exit 1; }

# Reads a top-level field from a JSON document on stdin; fails with the whole response if it is missing.
json_field() {
    perl -MJSON::PP -e '
        local $/; my $raw = <STDIN>; my $d = eval { decode_json($raw) };
        my $v = $d ? $d->{$ARGV[0]} : undef;
        if (!defined $v) { print STDERR "Unexpected response:\n$raw\n"; exit 1 }
        print $v;' "$1"
}

b64url() { openssl base64 -A | tr '+/' '-_' | tr -d '='; }

# Calls the API; prints the body, fails on an HTTP error with the error body.
call() {
    local out code
    out=$(mktemp)
    code=$(curl -sS -o "$out" -w '%{http_code}' -H "Authorization: Bearer $TOKEN" "$@")
    if [[ $code != 2* ]]; then
        echo "HTTP $code from $*:" >&2; cat "$out" >&2; echo >&2; rm -f "$out"; exit 1
    fi
    cat "$out"; rm -f "$out"
}

# ---- 1. Access token (JWT signed with the service-account key) ----
WORK=$(mktemp -d)
trap 'rm -rf "$WORK"' EXIT
CLIENT_EMAIL=$(json_field client_email < "$KEY_FILE")
json_field private_key < "$KEY_FILE" > "$WORK/key.pem"

NOW=$(date +%s)
HEADER=$(printf '{"alg":"RS256","typ":"JWT"}' | b64url)
CLAIMS=$(printf '{"iss":"%s","scope":"https://www.googleapis.com/auth/androidpublisher","aud":"https://oauth2.googleapis.com/token","iat":%d,"exp":%d}' \
    "$CLIENT_EMAIL" "$NOW" $((NOW + 3600)) | b64url)
SIGNATURE=$(printf '%s.%s' "$HEADER" "$CLAIMS" | openssl dgst -sha256 -sign "$WORK/key.pem" -binary | b64url)

TOKEN=$(curl -sS https://oauth2.googleapis.com/token \
    --data-urlencode 'grant_type=urn:ietf:params:oauth:grant-type:jwt-bearer' \
    --data-urlencode "assertion=$HEADER.$CLAIMS.$SIGNATURE" | json_field access_token)
echo "Signed in as $CLIENT_EMAIL"

# ---- 2. Edit, upload, track, commit ----
EDIT=$(call -X POST -H 'Content-Type: application/json' -d '{}' "$API/edits" | json_field id)
echo "Edit $EDIT created, uploading $(basename "$AAB") ..."

VERSION_CODE=$(call -X POST -H 'Content-Type: application/octet-stream' --data-binary "@$AAB" \
    "$UPLOAD_API/edits/$EDIT/bundles?uploadType=media" | json_field versionCode)
echo "Uploaded version code $VERSION_CODE"

call -X PUT -H 'Content-Type: application/json' \
    -d "{\"track\":\"$TRACK\",\"releases\":[{\"versionCodes\":[\"$VERSION_CODE\"],\"status\":\"$STATUS\",\"inAppUpdatePriority\":$PRIORITY}]}" \
    "$API/edits/$EDIT/tracks/$TRACK" > /dev/null
echo "Track $TRACK: version $VERSION_CODE, status $STATUS, update priority $PRIORITY"

call -X POST -H 'Content-Type: application/json' -d '{}' "$API/edits/$EDIT:commit" > /dev/null
echo "Done. The release is in Play Console (it may wait for Google review)."
