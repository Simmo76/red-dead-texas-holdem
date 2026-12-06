# Cinematic Poker — iOS wrapper

A [Capacitor](https://capacitorjs.com) shell that bundles the **Blazor
WebAssembly web version** (`Web/CinematicPoker.Web`) into a native iOS app.
No Unity involved: the exact game you can play in the browser runs fullscreen
and offline in a WKWebView, locked to landscape, with all models, audio and
the WASM engine packaged inside the app.

The native project (`ios/`) is committed; the staged web bundle (`www/`) and
`node_modules/` are generated and git-ignored.

## Prerequisites (on a Mac)

- Xcode (current version) with iOS SDK — the only step that truly needs macOS
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`dotnet`)
- Node 20+ (`node`, `npm`)
- No CocoaPods needed — Capacitor 8 uses Swift Package Manager

## Build and run on your iPhone

```bash
cd Mobile/ios-wrapper
npm install
npm run ios        # publishes the Blazor app, stages www/, syncs, opens Xcode
```

Then in Xcode:

1. Select the **App** target → *Signing & Capabilities* → choose your
   **Team** and leave *Automatically manage signing* on.
   - A **free Apple ID** works for playing on your own phone (add it in
     Xcode → Settings → Accounts). Free provisioning expires after 7 days —
     just hit Run again to re-install. The paid Developer Program
     ($99/yr) is only needed for TestFlight / App Store distribution.
2. Plug in the iPhone, pick it as the run destination, press **Run**.
3. First run on a device: the phone will ask you to trust the developer
   certificate (Settings → General → VPN & Device Management).

## Testing on two phones before submitting

**Your own phone** needs nothing beyond the steps above — a free Apple ID
and a cable.

**Someone else's phone** (a remote friend) needs **TestFlight**, which
requires the paid Apple Developer Program ($99/yr). A free Apple ID cannot
distribute remotely — it only installs onto devices physically plugged into
your Mac, and those installs expire after 7 days. Ad hoc `.ipa` distribution
also requires the paid program and is more hassle than TestFlight. Since the
program is required for the App Store submission anyway, enrol as soon as
testing with others begins — enrolment is the long-lead item.

Once enrolled:

1. In Xcode: set the Team to the paid account, **Product → Archive**, then
   *Distribute App → App Store Connect* (create the app record first at
   [appstoreconnect.apple.com](https://appstoreconnect.apple.com) with
   bundle id `com.deadmanshand.app` if it does not exist yet).
2. In App Store Connect → **TestFlight**: once the build finishes
   processing (minutes to an hour), add your friend as an **internal
   tester** (invite his Apple ID email; no review needed, available
   immediately) — or create an external-testing public link (first build
   goes through a light beta review, usually under 24 h).
3. Your friend installs the **TestFlight app** from the App Store, opens
   the invite, and taps Install. Every new build you upload reaches him
   automatically. Builds expire after 90 days.

**Before the paid account exists**, a remote friend can already playtest
the game itself in Safari via the GitHub Pages deployment ("Add to Home
Screen" runs it fullscreen). That is the same WebKit engine and the same
game code the wrapper ships — it just doesn't exercise the native shell.

## TestFlight builds from CI (no Mac in the loop)

The [`iOS TestFlight Build`](../../.github/workflows/ios-testflight.yml)
workflow builds, signs and uploads the wrapper to TestFlight on a GitHub
macOS runner — trigger it from the repo's **Actions** tab. One-time setup:

1. **Apple Developer Program** membership active.
2. **Create the app record** in
   [App Store Connect](https://appstoreconnect.apple.com) → My Apps → ＋ →
   New App, with bundle id `com.deadmanshand.app` (register the bundle id
   at [developer.apple.com/account](https://developer.apple.com/account) →
   Identifiers if it is not offered in the dropdown).
3. **App Store Connect API key**: Users and Access → Integrations →
   App Store Connect API → ＋. Role: App Manager. Note the **Key ID** and
   **Issuer ID**, download the `.p8` file (one chance only).
4. **Apple Distribution certificate — no Mac needed**: leave the
   `DIST_CERT_*` secrets out entirely and the pipeline mints a fresh
   Apple Distribution certificate through the App Store Connect API on
   every run. Before minting it revokes previously minted distribution
   certificates (their private keys only ever existed on discarded CI
   runners, and Apple caps how many a team can hold) — this does **not**
   affect builds already uploaded to TestFlight or the App Store. If the
   certificate step fails with a permissions error, recreate the API key
   from step 3 with the **Admin** role.
   Alternatively, with a Mac: Xcode → Settings → Accounts → your team →
   Manage Certificates → ＋ → Apple Distribution, export from Keychain
   Access as a password-protected `.p12`, and set the two optional
   secrets — the pipeline then uses your certificate and never revokes
   anything.
5. Add **repository secrets** (Settings → Secrets and variables → Actions):

   | Secret | Value |
   |---|---|
   | `APPLE_TEAM_ID` | Team ID from the developer account membership page |
   | `ASC_KEY_ID` | API key ID from step 3 |
   | `ASC_ISSUER_ID` | Issuer ID from step 3 |
   | `ASC_KEY_P8_BASE64` | the `.p8` file, base64-encoded (see below) |
   | `DIST_CERT_P12_BASE64` | *(optional)* `base64 -i certificate.p12` |
   | `DIST_CERT_PASSWORD` | *(optional)* the `.p12` export password |

   Base64-encoding the `.p8` without a Mac — PowerShell on Windows:

   ```powershell
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("AuthKey_XXXX.p8")) | Set-Clipboard
   ```

   (macOS/Linux: `base64 -i AuthKey_XXXX.p8`.)

6. Run the workflow. It publishes the Blazor app, syncs the iOS project,
   fetches/creates the App Store provisioning profile automatically, builds
   a signed `.ipa` (build number = run number), and uploads it to
   TestFlight. After Apple's processing (minutes to an hour), add testers
   in App Store Connect → TestFlight and install via the TestFlight app.

**What to Test** text for each upload lives in
[`tools/appstore/what-to-test.txt`](../../tools/appstore/what-to-test.txt)
(ten newest player-facing `main` changes; manifest in
[`what-to-test-tasks.json`](../../tools/appstore/what-to-test-tasks.json)).
Update both before merge and run `node tools/what-to-test.test.mjs` —
the workflow posts the text onto the build after upload. A change to what
the player sees also needs a before screenshot and an after screenshot,
linked from that item to the gallery under `tools/appstore/what-to-test/`.
Coach-engine-only changes under `Assets/Scripts/Engine/Coaching/` also
trigger a TestFlight rebuild on `main`.

## Updating after game changes

Whenever the web game changes, re-stage and re-sync:

```bash
npm run build:www && npm run sync
```

(`npm run ios` does both and reopens Xcode.)

## What the wrapper configures

- **Landscape only** (the game's design; the web version shows a "rotate
  your phone" overlay in portrait — the native lock makes that unreachable).
- **Status bar hidden**, fullscreen, `viewport-fit=cover` safe-area handling
  comes from the web app itself.
- **`ITSAppUsesNonExemptEncryption = NO`** — removes the export-compliance
  question from every App Store Connect upload.
- Bundle id `com.deadmanshand.app`, display name **Dead Man's Hand**
  (App Store name: "Dead Man's Hand: Texas Holdem"), iOS 16.4+ deployment
  target. The game uses browser import maps for its 3D table, first supported
  by the iOS 16.4 WKWebView.
- Pre-compressed `.br`/`.gz` publish artifacts are stripped from the bundle
  (no server content-negotiation inside the app).

## Battery comparison vs the web version

The game ships a hidden battery test harness (tap the **top-left corner 5
times** to open it — the app has no URL bar). Inside the wrapper it reads
the battery natively through the **`@capacitor/device`** plugin (declared
in `package.json`; `npx cap sync ios` wires it into the Swift package, so
run `npm run ios` / `npm run sync` after pulling this change). Protocol for
a fair web-vs-app measurement:
[`docs/battery-comparison.md`](../../docs/battery-comparison.md).

## Notes

- Everything is bundled — the Rye display face is vendored in the web app's
  `wwwroot/fonts/`, so the app makes **no network requests at all**.
- The App Store listing mockup (`wwwroot/appstore-design/`, ~25 MB of
  marketing videos) is stripped from the staged bundle by `build-www.sh` —
  it is web-only and must never ship inside the binary.
- App icon uses neutral card-table artwork (two aces and chips), with no
  weapons, tobacco, alcohol or text, so the App Store metadata remains
  suitable for a 4+ audience even though the game itself is rated 18+.
  The launch screen is a solid `#0b0d12` (the game's background colour), so
  launch → boot card is a seamless dark frame.
- For the full App Store submission checklist see
  [`docs/ios-app-store-plan.md`](../../docs/ios-app-store-plan.md) — this
  wrapper is "Track B" in that plan.
