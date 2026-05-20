#!/usr/bin/env bash
# Bootstrap the Flutter vendor app from a fresh checkout.
# Run once after unzipping; it scaffolds the platform folders (android/, ios/, etc.)
# without overwriting the lib/ and pubspec.yaml we ship.
set -euo pipefail

cd "$(dirname "$0")"

if [ ! -d "android" ] || [ ! -d "ios" ]; then
  echo "→ Scaffolding platform folders..."
  mv lib lib.bak
  mv pubspec.yaml pubspec.yaml.bak

  flutter create --project-name atelier_vendor --org com.atelier .

  rm -rf lib
  mv lib.bak lib
  mv pubspec.yaml.bak pubspec.yaml
fi

echo "→ Fetching dependencies..."
flutter pub get

echo
echo "✓ Ready. Run with:"
echo "    flutter run --dart-define=ATELIER_API=http://10.0.2.2:5050 \\"
echo "                --dart-define=ATELIER_USER_ID=00000000-0000-0000-0000-000000002222"
