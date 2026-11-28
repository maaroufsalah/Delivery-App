#!/usr/bin/env bash
# Instantané d'ARGENT de la recette, pour prouver qu'un réglage (profil de fonctionnalités…) ne change aucun montant :
#   PSQL="docker exec -i wimo-delivery-dotnet-postgres-1 psql -U wimo -d wimo_dotnet" API=https://api-new.wimodelivery.ma/api \
#   ADMIN_EMAIL=… ADMIN_PASSWORD=… bash scripts/money-snapshot.sh avant.txt
# puis, après le réglage, le même appel vers apres.txt, et `diff avant.txt apres.txt` (vide = zéro écart).
# Deux volets : les montants STOCKÉS (SQL : par client, par livreur, totaux des documents) et les montants CALCULÉS
# par l'API (facturables de chaque client, solde de chaque livreur, tableaux de bord financiers). Lecture seule.
# Aucune donnée personnelle dans la sortie : identifiants internes et montants seulement.
set -euo pipefail
OUT="${1:?fichier de sortie}"
: "${PSQL:?PSQL manquant}" "${API:?API manquante}" "${ADMIN_EMAIL:?}" "${ADMIN_PASSWORD:?}"
PG() { $PSQL -X -A -t -q -v ON_ERROR_STOP=1; }
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

{
  echo "## Montants stockés"
  PG <<'SQL'
select 'client-colis|' || p."clientId" || '|' || count(*) || ';' || sum(p."codAmount") || ';' || sum(p."deliveryFee") || ';' || coalesce(sum(p."failureFee"), 0)
  || ';' || sum(case when p."statusId" = 4 then p."codAmount" else 0 end)
from parcels p where p."deletedAt" is null group by p."clientId" order by 1;
select 'client-factures|' || i."clientId" || '|' || i.status || '|' || count(*) || ';' || sum(i."totalCod") || ';' || sum(i."totalDeliveryFee") || ';'
  || sum(i."totalFailureFee") || ';' || sum(i."totalVat") || ';' || sum(i."totalDue")
from invoices i group by i."clientId", i.status order by 1;
select 'client-reglements|' || p."clientId" || '|' || count(*) || ';' || sum(p.amount) || ';' || count(p."cancelledAt")
from payments p group by p."clientId" order by 1;
select 'livreur-caisses|' || r."courierId" || '|' || r.status || '|' || count(*) || ';' || coalesce(sum(r.amount), 0) || ';' || coalesce(sum(r."expectedCod"), 0) || ';'
  || coalesce(sum(r."expectedCommission"), 0) || ';' || coalesce(sum(r."expectedNet"), 0) || ';' || coalesce(sum(r.variance), 0)
from cash_remittances r group by r."courierId", r.status order by 1;
select 'livreur-lignes-caisse|' || r."courierId" || '|' || count(*) || ';' || sum(l.amount) || ';' || sum(l.commission)
from cash_remittance_parcels l join cash_remittances r on r.id = l."remittanceId" group by r."courierId" order by 1;
select 'livreur-commissions-colis|' || p."courierCommissionCourierId" || '|' || count(*) || ';' || sum(p."courierCommission")
from parcels p where p."courierCommission" is not null group by p."courierCommissionCourierId" order by 1;
select 'livreur-releves|' || s."courierId" || '|' || s.status || '|' || count(*) || ';' || sum(s."totalDue") || ';' || sum(s."commissionsTotal")
from courier_statements s group by s."courierId", s.status order by 1;
select 'total-ov|' || count(*) || ';' || coalesce(sum("totalCollected"), 0) || ';' || coalesce(sum("totalFees"), 0) || ';' || coalesce(sum("totalDue"), 0) from transfer_orders;
select 'total-bv|' || status || '|' || count(*) || ';' || sum(amount) from cod_payouts group by status order by 1;
select 'total-cheques|' || status || '|' || count(*) || ';' || sum(amount) from cheques group by status order by 1;
select 'total-petite-caisse|' || kind || '|' || status || '|' || count(*) || ';' || sum(amount) from petty_cash_movements group by kind, status order by 1;
SQL

  echo "## Montants calculés par l'API"
  TOKEN="$(curl -sf -H 'x-client: mobile' -H 'content-type: application/json' \
    --data "$(python3 -c 'import json,sys; print(json.dumps({"identifier": sys.argv[1], "password": sys.argv[2]}))' "$ADMIN_EMAIL" "$ADMIN_PASSWORD")" \
    "$API/auth/login" | python3 -c 'import json,sys; print(json.load(sys.stdin)["accessToken"])')"
  get() {
    curl -sf -H 'x-client: mobile' -H "authorization: Bearer $TOKEN" "$API$1" | python3 -c 'import json,sys; print(json.dumps(json.load(sys.stdin), sort_keys=True, ensure_ascii=True))'
  }
  for path in /finance/dashboard /finance/overview "/dashboard/finance?period=all" "/dashboard?period=all"; do
    echo "api|$path|$(get "$path" || echo ERREUR)"
  done
  PG <<<'select id from clients order by id' >"$TMP/clients"
  while read -r id; do [ -n "$id" ] && echo "api-facturables|$id|$(get "/invoices/billable?clientId=$id" || echo ERREUR)"; done <"$TMP/clients"
  PG <<<'select id from couriers order by id' >"$TMP/couriers"
  while read -r id; do [ -n "$id" ] && echo "api-solde-livreur|$id|$(get "/couriers/$id/balance" || echo ERREUR)"; done <"$TMP/couriers"
} >"$OUT"
echo "$(grep -c . "$OUT") lignes, $(grep -c ERREUR "$OUT" || true) erreur(s) → $OUT"
