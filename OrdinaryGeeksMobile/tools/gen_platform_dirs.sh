#!/usr/bin/env bash
# One-shot helper: regenerate android/ios/etc platform folders inside each app
# that's missing them. The source Flutter apps in this repo were committed
# without platform folders.
set -euo pipefail

cd "$(dirname "$0")/.."

for app in apps/atelier/client_app apps/atelier/vendor_app apps/priceproof apps/transformative-flutter apps/wardrobe apps/canvasvoices; do
  if [ -d "$app" ] && [ -f "$app/pubspec.yaml" ] && [ ! -d "$app/android" ]; then
    echo "Generating platform folders in $app"
    (cd "$app" && flutter create . --platforms=android,ios --no-overwrite)
  fi
done
