# Android build and release

## Test build
Menu **Coral Rush > Build Android APK** writes `Builds/CoralRush.apk`, signed with the debug key.

```bash
adb install -r Builds/CoralRush.apk
```

## Play Store build
1. Create your own keystore: Project Settings > Player > Publishing Settings > Keystore Manager. Keep it and its passwords outside the project and make a backup. `*.keystore` and `*.jks` must never be committed.
2. Decide the final package name now (`com.coralrush.runner`). It cannot change after publishing.
3. Raise `bundleVersion` and `bundleVersionCode` for every upload. They are set in `GameSceneBuilder.cs` (now 2.0.0 / 2).
4. Menu **Coral Rush > Build Play Store Bundle (AAB)** writes `Builds/CoralRush.aab`.
5. Upload to **Internal testing** first.

## Store checklist (owner)
- [ ] Play Console account and app signing
- [ ] Name and trademark search
- [ ] Icon 512x512 (`Assets/_Game/Art/Icon/AppIcon.png`), feature graphic 1024x500, at least two screenshots
- [ ] Short and full description, category Arcade
- [ ] Contact email and a public address with the privacy policy (text below)
- [ ] Content rating questionnaire
- [ ] Target audience. If it includes children, the Families policy applies
- [ ] Current target API requirement of Google Play
- [ ] Pre-launch report without crashes

## Data safety form for this version
Data collected: none. Data shared: none. The game makes no network requests of its own.

## Privacy policy text
> Coral Rush works offline. It does not collect, send or sell personal data. It has no accounts, advertising, analytics or purchases with real money. Progress is stored in the private storage of the app on your device and may be part of your own Android backup. Removing the app removes it. The app uses the vibration permission for feedback.

Update both if you ever connect a service from `Services/OnlineServices.cs`. This text is a starting point, not legal advice.
