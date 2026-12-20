# iOS build guide — GitHub Actions route (Phase 19)

> **Status 2026-12-20: unsigned build PROVEN** — GitHub Actions run 50641098058
> ("iOS build", manual dispatch) compiled the full app for iOS and uploaded
> `YbeeDP_CustomerApp_unsigned.ipa` (17 MB) as a workflow artifact. Version
> pins that turned out to be necessary (all in `.github/workflows/ios.yml` +
> `global.json`): .NET SDK **10.0.100 exact** (no roll-forward — newer servicing
> SDKs pull an iOS pack needing Xcode 27.3), workload install
> **`maui-ios --version 10.0.100`**, and **`Xcode 26.0` installed via
> setup-xcode** (the runner image's own Xcode_26.0.app is incomplete, and the
> iOS pack demands an *exact* Xcode match). Unsigned builds use
> `-p:EnableCodeSigning=false`; simulator RIDs are not in the pinned packs.
> Next: Apple Developer account + signing secrets (below) for a signed,
> installable build.

> Why not the owner's MacBook? The 2015 MacBook runs **macOS Sonoma 14** (patched),
> which tops out at Xcode 16 / iOS 18 SDK. The target phone is an **iPhone 13 Pro Max
> on iOS 27**, which that Xcode cannot deploy to, and .NET 8 went out of support in
> Nov 2026. So iOS builds run on **GitHub's macOS runners** (current Xcode, .NET 10)
> and reach the phone via **TestFlight**. The customer project has been migrated to
> .NET 10 for this (Windows + Android targets verified locally).

## What is already prepared in this repo (this folder)

- `.github/workflows/ios.yml` — builds on `macos-latest`; unsigned `.app` artifact
  when no signing secrets are set; signed `.ipa` (+ optional TestFlight upload)
  when they are. Trigger: manual `workflow_dispatch` or pushing an `ios-v*` tag.
- `.gitignore` — bin/obj/publish excluded.
- `Platforms/iOS/` — `AppDelegate.cs`, `Info.plist` (display name "Ybee & DP Repairs").
- csproj: iOS is **opt-in** (`-p:BuildIOS=true -f net10.0-ios -r ios-arm64`,
  `SupportedOSPlatformVersion 13.0`, icon from `Resources/Images/logo_tile.png`).

## One-time setup (owner)

1. **Apple Developer Program** membership ($99/year) at developer.apple.com.
   (Free Apple ID signing only lasts 7 days per install and is not used here.)
2. Create a **GitHub repository** and push this folder as its root:
   - The repo should be **public** so macOS Actions minutes are free.
     (Private repos bill macOS minutes ×10 against the plan quota.)
   - Only the *customer app* goes in this repo. The admin app stays private/local.
   - No secrets live in the code — all signing material goes in GitHub Secrets (below).
3. In the Apple Developer portal (can be done from any browser):
   - Register App ID `com.ybeedp.customerapp`.
   - Create an **iOS Distribution** certificate: generate a CSR anywhere
     (`openssl req -new -newkey rsa:2048 -keyout key.pem -out csr.pem -nodes`),
     upload CSR, download the `.cer`, then export **.p12** (cert + key, with password).
   - Create an **App Store provisioning profile** for that App ID + certificate;
     note its UUID.
4. In App Store Connect: create the app (name "Ybee & DP Repairs", bundle ID above),
   then Users and Access → Integrations → create an **App Store Connect API key**
   (role Admin or App Manager). Download the `.p8` once — it cannot be re-downloaded.
5. Add these **GitHub repo secrets** (Settings → Secrets and variables → Actions):
   - `IOS_CERT_P12_BASE64` — base64 of the .p12 (`base64 -w0 cert.p12`)
   - `IOS_CERT_PASSWORD` — the .p12 password
   - `IOS_PROVISIONING_PROFILE_BASE64` — base64 of the .mobileprovision
   - `IOS_PROVISIONING_PROFILE_UUID` — the profile UUID
   - `APPSTORE_API_KEY_ID`, `APPSTORE_API_ISSUER_ID`, `APPSTORE_API_KEY_P8_BASE64`
6. Run the workflow (Actions tab → "iOS build" → Run workflow, or push tag `ios-v1`).
   First run with secrets produces a signed `.ipa` artifact and uploads to TestFlight.
7. On the iPhone: install **TestFlight** from the App Store, open the invite link/email
   from App Store Connect, tap Install. Updates arrive via TestFlight automatically.

## Without the Apple account (compile check only)

Skip steps 3–5: the workflow still builds an **unsigned** `.ipa` artifact attached to
the run. That proves the code compiles for iOS but cannot be installed on a device.
Useful right after pushing changes.

## Troubleshooting

- **Workflow fails at workload install** — check the runner picked .NET 10
  (`actions/setup-dotnet` with `10.0.x`); `maui-ios` must match the SDK band.
- **Codesign errors** — usually keychain/profile mismatch: confirm the certificate
  is *Distribution*, the profile UUID secret matches the installed profile, and the
  App ID in the profile equals `com.ybeedp.customerapp`.
- **TestFlight upload rejected** — App Store Connect API key role/issuer mismatch,
  or a build-number collision (bump `ApplicationVersion` in the csproj per upload;
  the workflow does not auto-increment it).
- **App builds but crashes on launch** — check the workflow log's device/simulator
  notes; common first-run issues are missing `Info.plist` usage descriptions
  (only needed if using camera/mic/etc. — this app doesn’t) and SQLite init
  (already handled: `SQLitePCL.Batteries_V2.Init()` under `#if ANDROID || IOS`).
- **Local MacBook (Sonoma) route** — only useful for building an unsigned compile
  check with Xcode 16; it cannot deploy to the iOS 27 phone. Don’t spend time on it.

## Versioning

App Store/TestFlight requires a higher build number for every upload. Bump
`ApplicationVersion` in `YbeeShopManager.csproj` (and `ApplicationDisplayVersion`
for user-visible releases) before each `ios-v*` tagged build.
