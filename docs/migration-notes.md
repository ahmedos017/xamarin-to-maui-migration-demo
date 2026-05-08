# Xamarin to .NET MAUI — Detailed Migration Notes

These notes are written from the trenches of migrating 6 production apps. Each section addresses something I actually broke, fixed, or learned in production.

---

## 1. Project file changes

### Xamarin.Forms (.csproj — old style)

Xamarin used the old non-SDK style with `.shared`, `.android`, `.ios` projects. Three project files, three sets of references, three places to update versions.

### .NET MAUI (.csproj — SDK style)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>net9.0-android;net9.0-ios</TargetFrameworks>
    <UseMaui>true</UseMaui>
    <SingleProject>true</SingleProject>
    <RootNamespace>MyApp</RootNamespace>
    <ApplicationId>com.mycompany.myapp</ApplicationId>
    <ApplicationVersion>1</ApplicationVersion>
    <ApplicationDisplayVersion>1.0</ApplicationDisplayVersion>
  </PropertyGroup>
</Project>
```

**One project. Multiple targets. Single source of truth.**

---

## 2. NuGet package replacements

| Old (Xamarin) | New (MAUI) |
|---------------|------------|
| `Xamarin.Forms` | (built into MAUI) |
| `Xamarin.Essentials` | `Microsoft.Maui.Essentials` (built in) |
| `Xamarin.CommunityToolkit` | `CommunityToolkit.Maui` |
| `MvvmHelpers` | `CommunityToolkit.Mvvm` |
| `Refit` (HTTP) | `Refit` (still works as-is) |
| `Newtonsoft.Json` | `System.Text.Json` (recommended) |

---

## 3. The deprecated library list (your migration kill list)

### PancakeView → Border + Shadow

```xml
<!-- Old Xamarin -->
<yummy:PancakeView CornerRadius="10" 
                   BackgroundColor="White"
                   HasShadow="True">
  <Label Text="Hello" />
</yummy:PancakeView>

<!-- New MAUI -->
<Border StrokeShape="RoundRectangle 10"
        BackgroundColor="White">
  <Border.Shadow>
    <Shadow Brush="Black" Offset="0,4" Radius="8" Opacity="0.2" />
  </Border.Shadow>
  <Label Text="Hello" />
</Border>
```

### FFImageLoading → Image with caching

MAUI's built-in `Image` handles caching automatically. For advanced scenarios use `CommunityToolkit.Maui.Markup`.

### Mopup popups → CommunityToolkit.Maui Popup

```csharp
// Old: Mopup.Instance.PushAsync(myPopup);
// New:
this.ShowPopup(new MyPopup());
```

---

## 4. Code refactoring — the search and replace pass

Run these find/replace patterns globally before your first build:

| Find | Replace |
|------|---------|
| `Device.BeginInvokeOnMainThread` | `MainThread.BeginInvokeOnMainThread` |
| `Color.FromHex(` | `Color.FromArgb(` |
| `Device.OS == TargetPlatform.Android` | `DeviceInfo.Platform == DevicePlatform.Android` |
| `Device.RuntimePlatform` | `DeviceInfo.Platform` |
| `Application.Current.Properties` | `Preferences.Default` |
| `using Xamarin.Forms;` | `using Microsoft.Maui.Controls;` |
| `using Xamarin.Essentials;` | (remove — built in) |

---

## 5. Resources — images, fonts, splash screens

### Images

**Old:** Drop different sizes into `Resources/drawable-hdpi`, `drawable-xhdpi`, etc.

**New:** One file per image. MAUI handles density automatically:

```xml
<!-- In .csproj -->
<MauiImage Include="Resources\Images\*" />
<MauiImage Update="Resources\Images\logo.svg" BaseSize="200,200" />
```

### Fonts

```xml
<!-- In .csproj -->
<MauiFont Include="Resources\Fonts\*" />
```

```csharp
// In MauiProgram.cs
builder.ConfigureFonts(fonts =>
{
    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
    fonts.AddFont("OpenSans-SemiBold.ttf", "OpenSansSemibold");
});
```

### Splash screen

```xml
<!-- In .csproj -->
<MauiSplashScreen Include="Resources\Splash\splash.svg" 
                  Color="#1A5276" 
                  BaseSize="128,128" />
```

**One line replaces all your platform-specific splash code.**

---

## 6. Native Android JNI/AAR issues

This is the issue that took me 3 days to debug on my first migration:

**Symptom:** App crashes on launch. No exception in C# code. No stack trace. Only on certain Android devices.

**Root cause:** Native AAR library compiled for the wrong ABI architecture.

**Diagnosis:**

```bash
# 1. Get the device crash log
adb logcat *:E

# 2. Look for "FATAL EXCEPTION" or "JNI ERROR"

# 3. Check what ABIs your AAR contains
unzip -l native-lib.aar | grep -i jni

# 4. Check what ABIs the device needs
adb shell getprop ro.product.cpu.abi
```

**Fix:** Rebuild the AAR with all 4 architectures: `arm64-v8a`, `armeabi-v7a`, `x86`, `x86_64`. If you only ship `armeabi-v7a` you'll crash on modern Samsung devices that need `arm64-v8a`.

---

## 7. iOS — certificate and provisioning gotchas

### Common errors and fixes

| Error | Fix |
|-------|-----|
| "No code signing identity found" | Open Keychain Access → check distribution cert is in "login" keychain, not "System" |
| "Provisioning profile doesn't match" | Bundle ID in `Info.plist` must EXACTLY match profile |
| "Missing entitlements" | Add to `Entitlements.plist` for every capability (Push, Background, etc.) |
| "Invalid binary" on App Store | Almost always a missing icon size — check `AppIcon.appiconset` has all sizes |

### Build for App Store

```bash
dotnet publish -f net9.0-ios -c Release \
  /p:CodesignKey="iPhone Distribution: Your Name" \
  /p:CodesignProvision="MyApp_AppStore" \
  /p:RuntimeIdentifier=ios-arm64
```

---

## 8. Android — building signed AAB for Play Store

```bash
# 1. Generate keystore (do this ONCE — keep this file safe forever)
keytool -genkey -v \
  -keystore release.keystore \
  -alias myapp \
  -keyalg RSA \
  -keysize 2048 \
  -validity 10000

# 2. Build signed AAB
dotnet publish -f net9.0-android -c Release \
  /p:AndroidPackageFormat=aab \
  /p:AndroidKeyStore=true \
  /p:AndroidSigningKeyStore=release.keystore \
  /p:AndroidSigningKeyAlias=myapp \
  /p:AndroidSigningKeyPass=YOUR_PASS \
  /p:AndroidSigningStorePass=YOUR_PASS
```

**Critical:** if you lose your keystore, you can never update your Play Store app with a new version. Back it up. Twice.

---

## 9. Migration checklist (printable)

```
□ Audit all Xamarin NuGet packages
□ Convert .csproj to SDK-style
□ Update target framework to net9.0-android / net9.0-ios
□ Replace deprecated NuGets
□ Move images to Resources/Images
□ Move fonts to Resources/Fonts
□ Configure splash in .csproj
□ Search-and-replace Device.* and Color.FromHex
□ Refactor MVVM to CommunityToolkit.Mvvm
□ Test build on Android emulator
□ Test build on iOS simulator
□ Test on real Android device (multiple manufacturers!)
□ Test on real iOS device
□ Build signed .aab
□ Build signed .ipa
□ Submit to internal test track on Play Store
□ Submit to TestFlight on App Store
□ Address review feedback
□ Production release
```

---

## Need help with your migration?

I've done this 6 times. Reach out via Upwork, Fiverr, or LinkedIn.

— Ahmed Elfatih, Senior .NET MAUI Engineer, Dubai
