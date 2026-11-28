#!/bin/sh
# Reprise des PARTENAIRES de l'API `partner/*` de Wimo Laravel (jetons api_token / api_token_previous, slugs ; Boraq →
# Sonarpin), seule, relançable. Sur le VPS, depuis /opt/wimo-delivery :
#   sh app-dotnet/deploy/reprise-partenaires.sh [--dry-run-only]
#   1. dump Laravel frais (mysqldump --single-transaction, LECTURE SEULE) ;  2. CSV de ce dump ;
#   3. dump de la base .NET (backups/) ;  4. essai à blanc puis application (`LegacyImport --only partners`).
# Les jetons ne sortent jamais en clair : seule leur empreinte SHA-256 est écrite, et le rapport ne donne que oui/non.
set -eu
cd /opt/wimo-delivery
umask 077
R=/opt/wimo-delivery/.runtime/laravel-reprise
PG_CONTAINER=wimo-delivery-dotnet-postgres-1
ENV=app-dotnet.env
DB=$(grep '^POSTGRES_DB=' $ENV | cut -d= -f2-)
TAG=$(grep '^APP_VERSION=' $ENV | cut -d= -f2-)
TS=$(date -u +%Y%m%d_%H%M%S)
mkdir -p $R && chmod 700 $R

echo "== 1. Dump Laravel (lecture seule)"
DUMP=$R/wimo-laravel_$TS.sql.gz
docker exec wimo-wimo-db sh -c 'exec mysqldump -u root -p"$MYSQL_ROOT_PASSWORD" --single-transaction --skip-lock-tables --no-tablespaces --default-character-set=utf8mb4 wimo' | gzip > $DUMP
zcat $DUMP | tail -1 | grep -q 'Dump completed' || { echo "dump Laravel incomplet" >&2; exit 1; }

echo "== 2. CSV"
rm -rf $R/csv-partenaires && mkdir -p $R/csv-partenaires
python3 -I app-dotnet/scripts/laravel-dump-to-csv.py $DUMP $R/csv-partenaires > /dev/null
test -f $R/csv-partenaires/users.csv || { echo "users.csv absent" >&2; exit 1; }

echo "== 3. Dump de $DB"
BACKUP=backups/${DB}_avant-partenaires_$TS.dump
docker exec $PG_CONTAINER pg_dump -U wimo -d $DB -Fc > $BACKUP
docker exec -i $PG_CONTAINER pg_restore -l < $BACKUP > /dev/null
echo "   $BACKUP ($(du -h $BACKUP | cut -f1))"

run() {
  docker run --rm --network wimo-delivery-dotnet_net -v $R:/data -u "$(id -u):$(id -g)" \
    -e "ConnectionStrings__Default=Host=$PG_CONTAINER;Port=5432;Database=$DB;Username=wimo;Password=$(grep '^POSTGRES_PASSWORD=' $ENV | cut -d= -f2-)" \
    --entrypoint dotnet wimo-delivery-dotnet-api:$TAG LegacyImport.dll /data/csv-partenaires --only partners "$@" 2>&1 | grep -v 'libgssapi\|QuerySplitting' || true
}
echo "== 4. Essai à blanc"
run --dry-run --report /data/rapport-partenaires-dry-run.md
cat $R/rapport-partenaires-dry-run.md
if [ "${1:-}" = "--dry-run-only" ]; then exit 0; fi
echo "== 5. Application"
run --apply --report /data/rapport-partenaires.md
cat $R/rapport-partenaires.md
rm -f $DUMP
echo "Partenaires repris ; sauvegarde d'avant : $BACKUP"
