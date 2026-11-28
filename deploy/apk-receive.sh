#!/usr/bin/env bash
# RÉCEPTION DE L'APK — la seule commande permise à la clé de dépôt du workflow « Mobile APK » (commande forcée de
# `authorized_keys`, `restrict`). L'APK arrive sur l'entrée standard :
#   ssh -i <clé> deploy-wimo@<vps> "upload <versionCode> <build EAS>" < app.apk
# Il remplace `wimo-delivery.apk` (l'ancien devient `wimo-delivery-previous.apk`), `version.json` est réécrit, et
# rien d'autre n'est gardé dans le dossier. Servi par le web sous `/app/wimo-delivery.apk`.
set -euo pipefail
DIR="${APK_HOST_DIR:-/opt/wimo-delivery/downloads}"
MAX_BYTES=$((300 * 1024 * 1024))

read -r verb version build extra <<<"${SSH_ORIGINAL_COMMAND:-}"
[ "${verb:-}" = upload ] && [ -z "${extra:-}" ] || { echo "commande refusée" >&2; exit 2; }
[[ "${version:-}" =~ ^[0-9]{1,6}$ ]] || { echo "versionCode invalide" >&2; exit 2; }
[[ "${build:-}" =~ ^[A-Za-z0-9-]{1,64}$ ]] || { echo "numéro de build invalide" >&2; exit 2; }

mkdir -p "$DIR"; chmod 755 "$DIR"
incoming="$(mktemp "$DIR/.incoming.XXXXXX")"
trap 'rm -f "$incoming" "$DIR/.version.json.tmp"' EXIT
head -c "$((MAX_BYTES + 1))" >"$incoming"
size="$(stat -c %s "$incoming")"
[ "$size" -gt 1048576 ] && [ "$size" -le "$MAX_BYTES" ] || { echo "taille refusée : $size octets" >&2; exit 3; }
[ "$(head -c 2 "$incoming")" = "PK" ] || { echo "ce n'est pas un APK (archive zip attendue)" >&2; exit 3; }
sha="$(sha256sum "$incoming" | cut -d' ' -f1)"

chmod 644 "$incoming"
[ -f "$DIR/wimo-delivery.apk" ] && mv -f "$DIR/wimo-delivery.apk" "$DIR/wimo-delivery-previous.apk"
mv -f "$incoming" "$DIR/wimo-delivery.apk"
printf '{"versionCode":%s,"build":"%s","date":"%s","size":%s,"sha256":"%s"}\n' \
  "$version" "$build" "$(date -u +%Y-%m-%dT%H:%M:%S.000Z)" "$size" "$sha" >"$DIR/.version.json.tmp"
chmod 644 "$DIR/.version.json.tmp"
mv -f "$DIR/.version.json.tmp" "$DIR/version.json"
# Rien d'autre que ces trois fichiers.
find "$DIR" -maxdepth 1 -type f ! -name wimo-delivery.apk ! -name wimo-delivery-previous.apk ! -name version.json -delete
echo "APK publié : versionCode $version, build $build, $size octets, sha256 $sha"
