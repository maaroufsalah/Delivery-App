#!/usr/bin/env bash
# Captures avant / après le préréglage d'identité Wimo, en CI (chantier « Identité Wimo », point 5) :
# préréglage « classique » → captures `avant`, préréglage « wimo » → captures `apres`, puis retour à « classique ».
#   API=… WEB=… ADMIN_EMAIL=… ADMIN_PASSWORD=… OUT=captures NODE_PATH=/tmp/pw/node_modules bash scripts/ci-captures.sh
set -euo pipefail
: "${API:?}" "${WEB:?}" "${ADMIN_EMAIL:?}" "${ADMIN_PASSWORD:?}"
creds="$(python3 -c 'import json,sys; print(json.dumps({"identifier": sys.argv[1], "password": sys.argv[2]}))' "$ADMIN_EMAIL" "$ADMIN_PASSWORD")"
TOKEN="$(curl -sf -H 'x-client: mobile' -H 'content-type: application/json' --data "$creds" "$API/auth/login" | python3 -c 'import json,sys; print(json.load(sys.stdin)["accessToken"])')"
preset() {
  curl -sf -o /dev/null -X POST -H "authorization: Bearer $TOKEN" -H 'x-client: mobile' -H 'content-type: application/json' \
    --data "{\"preset\":\"$1\"}" "$API/settings/identity-preset"
  sleep "${FEATURES_WAIT:-12}"   # le web relit les réglages toutes les 10 s
}
trap 'preset classique || true' EXIT
preset classique
PHASE=avant node scripts/screenshots.cjs
preset wimo
PHASE=apres node scripts/screenshots.cjs
ls -R "${OUT:-captures}" | head -40
