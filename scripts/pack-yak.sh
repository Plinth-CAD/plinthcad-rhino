#!/usr/bin/env bash
# Build Release and produce one universal .yak under dist/ (mac + win).
# CI only: publication uses the CI artifact, never a workstation build.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
YAK="${YAK:-/Applications/Rhino 8.app/Contents/Resources/bin/yak}"
[[ -x "$YAK" || -f "$YAK" ]] || { echo "Yak not found at '$YAK'. Set env YAK." >&2; exit 1; }

VERSION="$(awk '/^version:/ { print $2; exit }' "$ROOT/manifest.yml")"
[[ -n "$VERSION" ]] || { echo "Could not read version from manifest.yml" >&2; exit 1; }
[[ -f "$ROOT/icon.png" ]] || { echo "Missing icon.png at repo root" >&2; exit 1; }
python3 "$ROOT/scripts/release_checks.py" source-versions >/dev/null

dotnet build "$ROOT/src/PlinthRhino/PlinthRhino.csproj" -c Release
dotnet build "$ROOT/src/PlinthRhino.Grasshopper/PlinthRhino.Grasshopper.csproj" -c Release

STAGE="$(mktemp -d)/plinth-yak"
mkdir -p "$STAGE/net8.0"
OUT="$ROOT/src/PlinthRhino/bin/Release/net8.0"
GH_OUT="$ROOT/src/PlinthRhino.Grasshopper/bin/Release/net8.0"
for f in "$OUT/PlinthRhino.rhp" "$OUT/PlinthRhino.Logic.dll" "$GH_OUT/PlinthRhino.Grasshopper.gha"; do
  [[ -f "$f" ]] || { echo "Required build output missing: $f" >&2; exit 1; }
  cp "$f" "$STAGE/net8.0/"
done
cp "$ROOT/manifest.yml" "$ROOT/icon.png" "$STAGE/"

DIST="$ROOT/dist"
mkdir -p "$DIST"
DEST="$DIST/PlinthForRhino-${VERSION}.yak"
rm -f "$DEST"

cd "$STAGE"
# Plain build gives rh8_*-any.yak (managed net8.0 plugin, no OS natives).
"$YAK" build
shopt -s nullglob
yaks=( ./*.yak )
shopt -u nullglob
[[ ${#yaks[@]} -gt 0 ]] || { echo "yak build produced no .yak" >&2; exit 1; }
cp "${yaks[0]}" "$DEST"
bash "$ROOT/scripts/verify-yak-package.sh" "$DEST"
echo "Packed Plinth for Rhino $VERSION -> $DEST"
