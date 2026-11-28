#!/usr/bin/env bash
# Rejeu de l'API partenaires sur une pile déployée, SANS toucher à un colis réel :
#   PSQL="docker exec -i wimo-delivery-dotnet-postgres-1 psql -U wimo -d wimo_dotnet" API=https://api-new.wimodelivery.ma/api \
#   bash scripts/recette-partenaires.sh
# Un partenaire temporaire (jeton aléatoire, jamais affiché) rejoue : jeton absent / invalide / étranger à l'ancienne
# route (401), la liste des états (35 états, 38 acceptés), les états non mappés et les colis introuvables relevés dans
# laravel.log (api/tests/Delivery.ContractTests/Partners/laravel-partner-log.json). Les états appliqués sont couverts par
# les tests de contrat (colis de test). Le partenaire, son compte et son journal sont supprimés à la fin.
set -uo pipefail
cd "${REPO:-$(dirname "$0")/..}"
: "${PSQL:?PSQL manquant}" "${API:?API manquante}"
PG() { $PSQL -X -A -t -q -v ON_ERROR_STOP=1; }
LOG=api/tests/Delivery.ContractTests/Partners/laravel-partner-log.json
PASS=0; FAIL=0
ok() { PASS=$((PASS + 1)); echo "  PASS  $1"; }
ko() { FAIL=$((FAIL + 1)); echo "  FAIL  $1"; }
TOKEN="$(head -c 32 /dev/urandom | od -An -tx1 | tr -d ' \n')"
HASH="$(printf '%s' "$TOKEN" | sha256sum | cut -d' ' -f1)"
ID="recette-partenaire-$(date +%s)"
START="$(PG <<<"select now()")"
cleanup() {
  PG <<SQL >/dev/null
delete from partner_calls where "partnerId" = '$ID';
delete from partner_calls where "partnerId" is null and reason in ('token_absent', 'token_invalide') and at >= '$START';
delete from partners where id = '$ID';
delete from users where id = '$ID';
SQL
  echo "  nettoyage : partenaire, compte et journal de recette supprimés ($(PG <<<"select count(*) from partners where id = '$ID'") restant)"
}
trap cleanup EXIT
PG <<SQL >/dev/null || { echo "PSQL injoignable" >&2; exit 2; }
insert into users (id, email, "passwordHash", "firstName", "lastName", "isActive", status, "tokensValidFrom", "mustChangePassword", "isPlatformAdmin", "createdAt", "updatedAt")
values ('$ID', 'system+$ID@wimo.ma', '!', 'Système', 'Recette', false, 'ACTIVE', now(), false, false, now(), now());
insert into partners (id, slug, name, "legacySlugs", "tokenHash", "tokenPrefix", "isActive", "userId", "createdAt", "updatedAt")
values ('$ID', '$ID', 'Recette', '{}', '$HASH', '${TOKEN:0:8}', true, '$ID', now(), now());
SQL
echo "Profil en vigueur : $(PG <<<"select value from settings where key = 'features.disabled'")"

req() { # méthode, chemin, jeton ou -, corps ou - → "code corps"
  local args=(-s -o /tmp/rp.$$ -w '%{http_code}' -X "$1" -H 'accept: application/json')
  [ "$3" != "-" ] && args+=(-H "authorization: Bearer $3")
  [ "$4" != "-" ] && args+=(-H 'content-type: application/json' --data "$4")
  local code; code="$(curl "${args[@]}" "$API$2")"; echo "$code $(cat /tmp/rp.$$)"; rm -f /tmp/rp.$$
}
expect() { if [ "$2" = "$3" ]; then ok "$1"; else ko "$1 : $2, attendu $3"; fi; }

expect "jeton absent" "$(req POST /partner/colis/state - '{"code":"X","state":"livre"}')" '401 {"success":false,"error":"unauthorized"}'
expect "jeton invalide" "$(req POST /partner/colis/state "$(printf '0%.0s' {1..64})" '{"code":"X","state":"livre"}')" '401 {"success":false,"error":"unauthorized"}'
expect "jeton étranger à l'ancienne route amadex" "$(req POST /partner/amadex/colis/state "$TOKEN" '{"code":"X","state":"livre"}')" '401 {"success":false,"error":"unauthorized"}'
expect "validation" "$(req POST /partner/colis/state "$TOKEN" '{"state":"livre"}')" '422 {"success":false,"error":"validation"}'
STATES="$(req GET /partner/colis/states "$TOKEN" -)"
expect "liste des états" "$(echo "${STATES#* }" | python3 -c 'import json,sys; d=json.load(sys.stdin); print(d["success"], d["count"], d["total_accepted"], [a["state"] for a in d["aliases"]])')" "True 35 38 ['ramasse', 'annule', 'retour']"
expect "liste des états (HTTP)" "${STATES%% *}" "200"
while IFS=$'\t' read -r outcome state; do
  body="$(python3 -c 'import json,sys; print(json.dumps({"code": sys.argv[1], "state": sys.argv[2]}))' "CAS0000000000XXX" "$state")"
  got="$(req POST /partner/colis/state "$TOKEN" "$body")"
  if [ "$outcome" = "invalid_state" ]; then
    expect "état non mappé « $state »" "$(echo "${got#* }" | python3 -c 'import json,sys; d=json.load(sys.stdin); print(d.get("error"), len(d.get("accepted_states", [])))') ${got%% *}" "invalid_state 38 422"
  else
    expect "colis introuvable (« $state »)" "$got" '404 {"success":false,"error":"colis_not_found"}'
  fi
done < <(python3 -c 'import json,sys
for l in json.load(open(sys.argv[1], encoding="utf-8")):
    if l["outcome"] in ("invalid_state", "colis_not_found"): print(l["outcome"] + "\t" + l["state"])' "$LOG")
expect "journal du partenaire de recette" "$(PG <<<"select count(*) > 0 and bool_and(\"httpStatus\" in (401, 404, 422, 200)) from partner_calls where \"partnerId\" = '$ID'")" "t"
echo "$PASS PASS, $FAIL FAIL"
[ "$FAIL" -eq 0 ] && echo "RECETTE PARTENAIRES PASS" || { echo "RECETTE PARTENAIRES FAIL"; exit 1; }
