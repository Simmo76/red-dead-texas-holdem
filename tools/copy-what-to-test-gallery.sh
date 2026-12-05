#!/usr/bin/env bash
# Copy the TestFlight before/after gallery into a Pages tree.
set -euo pipefail

SITE="${1:?usage: copy-what-to-test-gallery.sh <site-dir>}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
DEST="$SITE/what-to-test"

rm -rf "$DEST"
mkdir -p "$DEST"
cp -a "$ROOT/tools/appstore/what-to-test/." "$DEST/"
touch "$SITE/.nojekyll"
