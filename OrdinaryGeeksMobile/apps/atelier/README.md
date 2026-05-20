# Atelier — Flutter (Client + Vendor)

Two Flutter apps and a shared library that talk to the .NET API.

```
atelier_flutter/
├── client_app/
├── vendor_app/
└── shared/lib/        Source-of-truth shared code, copied into each app's lib/
```

Shared library files (synced into both apps' `lib/`):

- `api_models.dart` — DTOs (now incl. `Review`, `VendorRatingSummary`, `CalendarFeed`, `bufferMinutes`, `slotMinutesOverride`)
- `api_client.dart` — HTTP client with automatic JWT refresh + review + calendar endpoints
- `token_store.dart` — flutter_secure_storage-backed session storage (prefs on web)
- `auth_screen.dart` — login + register
- `push_notifications.dart` — firebase_messaging integration with background handler
- `theme.dart` · `widgets.dart`

## Running

Same as before — see the section in the previous README revisions. New in this iteration:

- **All five SQL scripts** must run in order; the new one is `005_reviews_and_buffer.sql`.
- The client app now reads/writes reviews and offers a "Subscribe in your calendar app" CTA on the Bookings tab.

## Demo accounts (password `atelier`)

| App        | Email                     | Notes                             |
| ---------- | ------------------------- | --------------------------------- |
| Client     | demo.client@atelier.test  | One past booking — write the review on it! |
| Vendor     | atticus@atelier.test      | Open vendor                       |
| Vendor     | maison.lune@atelier.test  | Private + 15-min buffer + 90-min slot override on Full Color |
| Vendor     | shoreline@atelier.test    | Private + split lunch break       |
| Vendor     | petals@atelier.test       | Open                              |

## What's new in this iteration

### Reviews

- **Client side, vendor page.** A new "Reviews" section under the services list shows the most recent 5 reviews for the vendor, with star rows and an italic body quote.
- **Client side, Bookings tab.** Past confirmed bookings now have a **Write a review** (or **Edit review**) button. Tapping opens a full-screen composer with interactive stars and an optional body.
- **Vendor aggregate rating.** Every create/update/delete recomputes the vendor's average and count in the same transaction.
- **One review per booking** is enforced by a unique constraint, so you can't accidentally double-rate the same appointment.

### Vendor buffer + per-service slot length

- **`Vendor.bufferMinutes`** appears in the Schedule screen header ("Times in America/New_York · 15-min buffer between bookings") so vendors see what's active.
- **`Service.slotMinutesOverride`** lets a 180-min service start every 90 minutes instead of every 30, so it doesn't shred the rest of the day.
- Both are honored everywhere bookings are validated — `AvailabilityService`, `BookingsController.Create`, and `BookingsController.Decide` all use the same buffer-aware overlap check.

### ICS calendar feed

- **`POST /api/calendar/feed`** returns a signed URL like
  `https://api.atelier/api/calendar/client/<userId>.ics?token=<hmac>`.
- **Bookings screen** has a "Subscribe in your calendar app" outline button at the top that surfaces the URL in a bottom sheet with a Copy action. Paste it into Apple Calendar → "Add Calendar Subscription", Google Calendar → "From URL", or any other ICS-compatible client.
- The vendor app could expose the same feed via `/api/calendar/vendor/<userId>.ics`; the wiring is identical and is a one-screen add.

## End-to-end demo

1. **API up.** All five SQL scripts applied.
2. **Client app, sign in** as `demo.client@atelier.test`.
   - Bookings tab → "Past" → write a 5-star review on the seeded Atticus booking.
   - Back to Discover → tap Atticus → the new rating is reflected in the vendor card and the "Reviews" section now shows your text.
3. **Try Maison Lune.** Pick "Full Color + Cut" (180 min, 90-min slot override) and notice the availability grid has fewer start times than a 30-min slot would show.
4. **Add a booking at Maison Lune at 10:00.** Open the slot picker again — 10:00 is gone, but so are 09:45 and the next 30-min increments inside the 15-min buffer window.
5. **Bookings tab → "Subscribe in your calendar app"** → copy the feed URL → paste into your calendar of choice. Confirm-then-cancel flows propagate to your calendar within a few minutes.

## Architecture highlights (incremental)

- The reviews UI lives in `client_app/lib/widgets_reviews.dart` (`StarsRow`, `VendorReviewsSection`) and `client_app/lib/screens/compose_review.dart`. The vendor app doesn't ship a review composer — vendors don't write reviews — but does benefit from the recomputed aggregate rating on their public page.
- The calendar feed URL is sent over an authenticated `POST`, but the feed itself is served under a token-signed, no-auth path so any third-party calendar can pull it without an OAuth dance. The token's HMAC uses `Jwt:SigningKey` — rotating that key revokes all outstanding feeds.
- `Service.slotMinutesOverride` is consulted inside `AvailabilityService` per rule, not globally, so a vendor can keep 30-min slots for cuts and 90-min slots for color simultaneously.
