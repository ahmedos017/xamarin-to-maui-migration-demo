# Xamarin to .NET MAUI Migration — Production Patterns

> A hands-on reference for migrating production Xamarin apps to .NET MAUI, with real code, real fixes, and the gotchas you only learn the hard way.

**Author:** Ahmed Elfatih Osama — Senior .NET MAUI Engineer (Dubai, UAE)
**Status:** Xamarin reached **end-of-life in May 2024**. If you're still running production Xamarin apps, you're running on unpatched, unsupported software.

---

## Why this repo exists

I migrated **6 production Xamarin apps to .NET MAUI** (Android & iOS) — 3 are now live on both Google Play and the App Store. This repo distills the patterns, gotchas, and fixes I wish someone had handed me on day one.

It's organised as a working .NET MAUI sample app plus a set of focused migration notes. Each section addresses a real problem I hit in production.

---

## What's inside

| Folder | What it covers |
|--------|----------------|
| `/Views` | XAML pages — login, list, detail — using MAUI Shell navigation |
| `/ViewModels` | MVVM with `CommunityToolkit.Mvvm` — replaces Xamarin's MVVM Light patterns |
| `/Services` | API client with retry + JWT auth — common banking/fintech pattern |
| `/Models` | Plain DTOs — same as Xamarin |
| `/Platforms` | Android + iOS specific code — where most migration pain lives |
| `/docs/migration-notes.md` | Full migration guide with code samples |

---

## The 7 hardest parts of Xamarin → MAUI migration

### 1. Deprecated libraries — replace these immediately

| Xamarin library | MAUI replacement |
|-----------------|------------------|
| `PancakeView` | `Border` + `Shadow` (built into MAUI) |
| `FFImageLoading` | `Image` + `CachedImage` from `MauiImage` package |
| `Mopup` (popups) | `CommunityToolkit.Maui` Popup |
| `Xamarin.Essentials` | `Microsoft.Maui.Essentials` (built in) |
| `Acr.UserDialogs` | `CommunityToolkit.Maui` Snackbar/Toast |

### 2. The image system completely changed

In Xamarin you dropped images into platform folders. In MAUI:

```xml
<!-- In your .csproj -->
<MauiImage Include="Resources\Images\*" />
<MauiImage Update="Resources\Images\dotnet_bot.svg" BaseSize="168,208" />
```

Images are auto-resized for every screen density. **No more drawable-hdpi/xxhdpi folders.**

### 3. Splash screens — also changed

Old Xamarin: separate splash logic per platform.
MAUI: single declaration in `.csproj`:

```xml
<MauiSplashScreen Include="Resources\Splash\splash.svg" Color="#1A5276" BaseSize="128,128" />
```

### 4. Native Android JNI/AAR issues

This was my hardest bug. App crashed silently on Samsung Galaxy devices, no stack trace. Root cause: native AAR library compiled for the wrong ABI.

**How to find it:**

```bash
adb logcat | grep -i "fatal\|crash"
unzip -l YourApp.aar
readelf -d native-lib.so   # Check ABI compatibility
```

**Fix:** rebuild AAR with all 4 ABIs (`arm64-v8a`, `armeabi-v7a`, `x86`, `x86_64`).

### 5. Refactoring platform-specific Xamarin patterns

```csharp
// ❌ Xamarin
Device.BeginInvokeOnMainThread(() => { /* ... */ });
var color = Color.FromHex("#1A5276");

// ✅ MAUI
MainThread.BeginInvokeOnMainThread(() => { /* ... */ });
var color = Color.FromArgb("#1A5276");
```

The compiler often won't catch these until runtime. **Search-and-replace globally before first build.**

### 6. .aab packaging and keystore signing

```bash
# Generate keystore (one time)
keytool -genkey -v -keystore release.keystore -alias myapp -keyalg RSA -keysize 2048 -validity 10000

# Build signed AAB
dotnet publish -f net9.0-android -c Release \
  /p:AndroidKeyStore=true \
  /p:AndroidSigningKeyStore=release.keystore \
  /p:AndroidSigningKeyAlias=myapp \
  /p:AndroidSigningKeyPass=YOUR_PASS \
  /p:AndroidSigningStorePass=YOUR_PASS
```

### 7. iOS certificates and provisioning

The pain points: distribution certificate must be in Keychain, provisioning profile must match bundle ID exactly, entitlements file must declare every capability your app uses (Push, Background, etc.).

**Test on a real device before submission. Always.**

---

## The migration checklist I follow

1. **Audit first** — list every Xamarin NuGet package, identify replacements
2. **Convert .csproj** — single SDK-style project file
3. **Move resources** — images, fonts, splash to MAUI structure
4. **Refactor MVVM** — switch to `CommunityToolkit.Mvvm` source generators
5. **Fix platform-specific code** — Device → MainThread, Color.FromHex → FromArgb
6. **Test on real devices** — emulators lie about native issues
7. **Build signed packages** — .aab and .ipa
8. **Submit to stores** — handle review feedback

---

## The sample app

A simple login → list → detail flow demonstrating the patterns above. Run it:

```bash
dotnet workload install maui
dotnet build -f net9.0-android
dotnet build -f net9.0-ios
```

---

## About me

I'm a Senior Software Engineer based in Dubai with **6+ years** in .NET, mobile development, and enterprise API integration.

- 6 production Xamarin → .NET MAUI migrations
- 3 apps currently live on Google Play + App Store
- 70+ enterprise API integrations across banking and fintech in UAE, Sudan, Saudi Arabia
- Worked with Emirates NBD, Bank of Khartoum, and 6+ other financial institutions

If you're stuck on a Xamarin migration or need a senior .NET engineer for production work:

- **Upwork:** [(https://www.upwork.com/freelancers/~01cd40e44459033949?mp_source=share)]
- **Fiverr:** [https://www.fiverr.com/s/kLPYPjb]
- **LinkedIn:** linkedin.com/in/ahmed-elfatih-881530287

---

## License

MIT — use this code freely. Star the repo if it helped you.
