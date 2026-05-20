# Wardrobe

A Flutter app for cataloging your clothing, building outfits, and planning what to wear.

---

## ⚠️ Privacy Warning

When photographing your clothing items, **do NOT expose yourself**. Photograph clothes laid flat on a surface or on a hanger — never while undressing. Images are stored locally on your device.

---

## Features

### 📱 Screens

1. **Clothing** — View your full inventory in a grid. Tap items for details, long-press to delete. Add new items via the + button.

2. **Catalogues** — Browse your wardrobe by category or tag (e.g. "club", "school", "business") using a horizontal swipe slider. Filter by:
   - Tag checkboxes
   - RGB color range (set target R/G/B values and a ± tolerance for each channel)

3. **Tags** — Manage your tags and create custom clothing types with associated body slots.

4. **Mirror** — Build an outfit visually. Two display modes:
   - **Image Mode** — Shows clothing photos arranged by body zone. Stacking items (undershirt + overshirt + coat) display side by side.
   - **Color Swatch Mode** — Shows color bands for each clothing zone. Tap a band to cycle through that item's color tags.
   - Toggle sock visibility
   - Slots: head, neck, ears, wrists, undershirt, overshirt, coat, dress (full body), pants/shorts, socks, shoes

5. **Outfit** — Calendar view of saved outfits. Tap a date to see outfit names, tap an outfit to load it in the Mirror.

### 👕 Clothing Types

Built-in categories with sub-types:
- **Shirts** (short/long sleeve): Button Down, Turtle Neck, Sweater, Dress, Casual, Undershirt, Comfortable
- **Suit Coat**
- **Coat/Jacket**: Dress, Casual, Weather, Hoodie, Windbreaker
- **Pants**: Dress, Jeans, Casual, Business, Sweat
- **Dress**: Casual, Business, Leisure
- **Skirt**: Casual, Business, Leisure
- **Shorts**: Sweat, Dress, Casual, Business, Leisure, Jeans
- **Shoes**: Boots, Dress, Casual, Basketball, Spikes, Tennis
- **Socks**: Dress, Casual, Sports
- **Stockings**: Dress, Casual, Sports
- **Headwear**: Hat, Cap, Beanie
- **Neckwear**: Tie, Scarf, Necklace
- **Watch**
- **Jewelry**: Bracelet, Earrings, Ring

You can also add **custom clothing types** with user-selected body slots in the Tags screen.

### 🎨 Color Sampling

When adding clothing, a dedicated color sampler lets you:
- Zoom in/out on the clothing photo (pinch gesture)
- Scroll/pan around the image
- Tap any pixel to sample its color
- Add multiple color tags per item

### 🗂 Body Slots

Each clothing type maps to body slots: chest, stomach, upper/lower arms, pelvis, upper/lower legs, feet, head, neck, wrists, ears. The Mirror uses these to arrange the outfit display intelligently.

---

## Setup

### Prerequisites
- Flutter SDK 3.1+ installed
- Android Studio or Xcode for device/emulator
- For camera: physical device recommended

### Run

```bash
cd wardrobe
flutter pub get
flutter run
```

### Permissions

The app uses the camera and photo gallery. On first use, you'll be prompted to grant:
- **Camera** permission
- **Photo Library** permission

### Platform Notes

- **iOS**: Add to `ios/Runner/Info.plist`:
  ```xml
  <key>NSCameraUsageDescription</key>
  <string>Wardrobe needs camera access to photograph clothing items.</string>
  <key>NSPhotoLibraryUsageDescription</key>
  <string>Wardrobe needs photo library access to select clothing images.</string>
  ```

- **Android**: Permissions are pre-configured by the `image_picker` plugin. Ensure `minSdkVersion 21` in `android/app/build.gradle`.

---

## Architecture

- **State**: Provider (ChangeNotifier)
- **Storage**: SQLite via `sqflite` (local, on-device)
- **Camera**: `image_picker`
- **Calendar**: `table_calendar`
- **IDs**: `uuid`

All data stays on your device. No server, no cloud, no accounts.
