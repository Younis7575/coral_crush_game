# Coral Rush: Play Store launch guide (Roman Urdu)

Store rules checked: December 2026. Play Console mein jo likha ho, wohi final hai.

## 1. Apni signing key banayein (sirf aap)
Yeh key aur password kisi ko na dein, GitHub par na dalein, aur do jagah backup rakhein.

```bash
mkdir -p ~/CoralRushKeys && /Applications/Unity/Hub/Editor/6000.3.31f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool -genkeypair -v -keystore ~/CoralRushKeys/coralrush-upload.jks -alias upload -keyalg RSA -keysize 2048 -validity 10000
```

## 2. Release file banayein
1. Unity mein project kholein: **Project Settings > Player > Publishing Settings**.
2. **Custom Keystore** on karein, apni `.jks` file chunein, password khud likhein, alias `upload`.
3. Package name `com.coralrush.runner` abhi final karein. Publish ke baad kabhi nahi badalta.
4. Menu **Coral Rush > Build Play Store Bundle (AAB)**. File: `Builds/CoralRush.aab`.

Menu **Build Game Scene** version number wapas code wala kar deta hai. Har naye upload se pehle `GameSceneBuilder.cs` mein `bundleVersion` aur `bundleVersionCode` barhayein (abhi 3.0.0 / 4).

## 3. Play Console
1. Developer account banayein aur identity verify karein.
2. **Create app**: Game, Free, English.
3. `privacy-policy.html` mein `[DATE]` aur `[PUBLIC CONTACT EMAIL]` bharein, kisi public website par rakhein (GitHub Pages chalega), link Console mein dein.
4. `console-answers.md` se App content ke forms bharein.
5. `listing-en.md` ka text aur `graphics/` ki images lagayein:
   - `icon-512.png`, `feature-1024x500.png`, `phone-1.png` se `phone-8.png`

## 4. Testing
1. Pehle **Internal testing** par AAB dalein aur apne phone par Play se install karein.
2. Personal account 13 November 2023 ke baad bana ho to **Closed testing** zaroori hai: kam se kam 12 testers, lagatar 14 din opted in. 15 se 20 log rakhein, kyun ke ek bhi kam hua to ginti ruk sakti hai.
3. Testers se poochein: 3 run ke baad dobara khelna chaha? Kahan maray aur kya wajah samajh aayi? Kya mushkil ya boring laga?
4. Unka feedback likh kar rakhein. Production access maangte waqt Google poochta hai.
5. **Pre-launch report** mein crash na ho.

## 5. Production
Pehle 10 se 20 % rollout, do teen din **Android vitals** (crash aur ANR) dekhein, phir 100 %.

## Zaroori checks
- [ ] Naam "Coral Rush": meri sadi web search mein is naam ki game nahi mili, lekin yeh trademark search nahi hai. Play Store aur trademark database khud dekhein.
- [ ] Default hero aap ke naam aur look par hai. Public hone par raazi hon to hi rakhein.
- [ ] Credits mein aap ka naam likha hai, theek hai?

## Sources
- [Testing requirement](https://support.google.com/googleplay/android-developer/answer/14151465)
- [Target API level](https://support.google.com/googleplay/android-developer/answer/11926878) (nayi apps: API 36, game ka target 36 hai)
- [Store graphics](https://support.google.com/googleplay/android-developer/answer/9866151)
