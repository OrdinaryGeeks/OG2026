#!/usr/bin/env bash
# Bootstrap the Flutter client app from a fresh checkout.
# Run once after unzipping; it scaffolds the platform folders (android/, ios/, etc.)
# without overwriting the lib/ and pubspec.yaml we ship.
set -euo pipefail

cd "$(dirname "$0")"

if [ ! -d "android" ] || [ ! -d "ios" ]; then
  echo "→ Scaffolding platform folders..."
  # Stash our lib/ and pubspec.yaml so 'flutter create' can't clobber them
  mv lib lib.bak
  mv pubspec.yaml pubspec.yaml.bak

  flutter create --project-name atelier_client --org com.atelier .

  # Restore our source
  rm -rf lib
  mv lib.bak lib
  mv pubspec.yaml.bak pubspec.yaml
fi

echo "→ Fetching dependencies..."
flutter pub get

echo
echo "✓ Ready. Run with:"
echo "    flutter run --dart-define=ATELIER_API=http://10.0.2.2:5050"
echo "  (use http://localhost:5050 on iOS simulator / desktop)"
