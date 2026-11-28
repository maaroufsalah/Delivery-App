#!/usr/bin/env bash
# Captures du MOBILE avant / après le style Wimo, en CI (chantier « Style Wimo sur le mobile ») : Apparence > Style
# « classic » → captures `avant` (rendu d'origine), « wimo » → captures `apres`, puis retour au style d'origine.
#   API=… ADMIN_EMAIL=… ADMIN_PASSWORD=… COURIER_EMAIL=… COURIER_PASSWORD=… APP=http://localhost:8081 \
#   OUT=captures-mobile NODE_PATH=/tmp/pw/node_modules bash scripts/ci-mobile-captures.sh
set -euo pipefail
: "${API:?}" "${ADMIN_EMAIL:?}" "${ADMIN_PASSWORD:?}" "${COURIER_EMAIL:?}" "${COURIER_PASSWORD:?}"
creds="$(python3 -c 'import json,sys; print(json.dumps({"identifier": sys.argv[1], "password": sys.argv[2]}))' "$ADMIN_EMAIL" "$ADMIN_PASSWORD")"
TOKEN="$(curl -sf -H 'x-client: mobile' -H 'content-type: application/json' --data "$creds" "$API/auth/login" | python3 -c 'import json,sys; print(json.load(sys.stdin)["accessToken"])')"
style() {
  curl -sf -o /dev/null -X PUT -H "authorization: Bearer $TOKEN" -H 'x-client: mobile' -H 'content-type: application/json' \
    --data "{\"style\":\"$1\"}" "$API/settings/appearance"
}
ORIGINAL="$(curl -sf -H "authorization: Bearer $TOKEN" -H 'x-client: mobile' "$API/settings/appearance" | python3 -c 'import json,sys; print(json.load(sys.stdin)["style"])')"
trap 'style "$ORIGINAL" || true' EXIT
style classic
PHASE=avant node scripts/mobile-screenshots.cjs
style wimo
PHASE=apres node scripts/mobile-screenshots.cjs
ls -R "${OUT:-captures-mobile}" | head -20
