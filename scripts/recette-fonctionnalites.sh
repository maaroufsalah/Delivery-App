#!/usr/bin/env bash
# Recette des FONCTIONNALITÉS sur le web déployé : pour chaque interrupteur désactivé, son entrée de menu disparaît
# et ses pages renvoient au tableau de bord (redirection serveur) ; au profil Complet, tout revient.
#   API=http://localhost:5080/api WEB=http://localhost:3000 ADMIN_EMAIL=… ADMIN_PASSWORD=… bash scripts/recette-fonctionnalites.sh
# Le profil d'origine est remis à la fin, quoi qu'il arrive. Aucune donnée métier n'est touchée.
set -uo pipefail
cd "${REPO:-$(dirname "$0")/..}"
: "${API:?}" "${WEB:?}" "${ADMIN_EMAIL:?}" "${ADMIN_PASSWORD:?}"
WAIT="${FEATURES_WAIT:-12}"
PASS=0; FAIL=0
ok() { PASS=$((PASS + 1)); echo "  PASS  $1"; }
ko() { FAIL=$((FAIL + 1)); echo "  FAIL  $1"; }
TMP="$(mktemp -d)"; trap 'restore; rm -rf "$TMP"' EXIT
creds="$(python3 -c 'import json,sys; print(json.dumps({"identifier": sys.argv[1], "password": sys.argv[2]}))' "$ADMIN_EMAIL" "$ADMIN_PASSWORD")"
TOKEN="$(curl -sf -H 'x-client: mobile' -H 'content-type: application/json' --data "$creds" "$API/auth/login" | python3 -c 'import json,sys; print(json.load(sys.stdin)["accessToken"])')" \
  || { echo "connexion admin impossible" >&2; exit 2; }
curl -s -D "$TMP/h" -o /dev/null -H 'content-type: application/json' --data "$creds" "$API/auth/login"
COOKIE="$(grep -i '^set-cookie' "$TMP/h" | sed -E 's/^[Ss]et-[Cc]ookie: ([^;]*);.*/\1/' | tr '\n' ';')"
ORIGINAL="$(curl -sf -H "authorization: Bearer $TOKEN" -H 'x-client: mobile' "$API/settings/features" \
  | python3 -c 'import json,sys; print(json.dumps({"disabled": [f["key"] for f in json.load(sys.stdin)["features"] if not f["enabled"]]}))')"
put() { curl -s -o /dev/null -w '%{http_code}' -X PUT -H "authorization: Bearer $TOKEN" -H 'x-client: mobile' -H 'content-type: application/json' --data "$1" "$API/settings/features"; }
restore() { [ -n "${ORIGINAL:-}" ] && put "$ORIGINAL" >/dev/null && echo "  profil d'origine remis"; ORIGINAL=""; }
# Les écrans de chaque fonctionnalité : la table du web (`packages/shared/src/features.ts`), lue telle quelle.
python3 - packages/shared/src/features.ts >"$TMP/routes" <<'PY'
import re, sys
src = open(sys.argv[1], encoding='utf-8').read()
block = src[src.index('FEATURE_ROUTES'):]
block = block[block.index('{') + 1:block.index('};')]
for key, routes in re.findall(r"(\w+):\s*\[([^\]]*)\]", block):
    for route in re.findall(r"'([^']+)'", routes):
        print(key, route)
PY
KEYS="$(cut -d' ' -f1 "$TMP/routes" | sort -u | tr '\n' ' ')"
web() { curl -s -o "$TMP/page" -w '%{http_code} %{redirect_url}' -H "cookie: $COOKIE" "$WEB/fr$1"; }

echo "== Toutes les fonctionnalités cachées"
all="$(python3 -c 'import json,sys; print(json.dumps({"disabled": sys.argv[1].split()}))' "$KEYS")"
[ "$(put "$all")" = "200" ] && ok "interrupteurs coupés ($KEYS)" || ko "PUT /settings/features"
sleep "$WAIT"
read -r code _ <<<"$(web /dashboard)"
[ "$code" = "200" ] && ok "tableau de bord (200)" || ko "tableau de bord : $code"
cp "$TMP/page" "$TMP/dashboard"
while read -r key route; do
  [[ "$route" == /me/* ]] && continue   # espace livreur : son propre menu, hors back-office
  if grep -q "href=\"/fr$route\"" "$TMP/dashboard"; then ko "$key : entrée de menu $route encore présente"; else ok "$key : pas d'entrée $route"; fi
  read -r code location <<<"$(web "$route")"
  if [[ "$code" =~ ^30[1278]$ && "$location" == */fr/dashboard ]]; then ok "$key : $route → tableau de bord"; else ko "$key : $route → $code $location"; fi
done <"$TMP/routes"

echo "== Profil Complet"
[ "$(put '{"profile":"complet"}')" = "200" ] && ok "profil Complet" || ko "PUT profil Complet"
sleep "$WAIT"
web /dashboard >/dev/null; cp "$TMP/page" "$TMP/dashboard"
for route in /cheques /transfer-orders /petty-cash /invoices-pro /cod-payouts; do
  grep -q "href=\"/fr$route\"" "$TMP/dashboard" && ok "entrée $route revenue" || ko "entrée $route absente au profil Complet"
  read -r code _ <<<"$(web "$route")"
  [ "$code" = "200" ] && ok "$route ouvert (200)" || ko "$route : $code"
done
echo "$PASS PASS, $FAIL FAIL"
[ "$FAIL" -eq 0 ] && echo "RECETTE FONCTIONNALITÉS PASS" || { echo "RECETTE FONCTIONNALITÉS FAIL"; exit 1; }
