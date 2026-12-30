#!/bin/bash
# Signs the Play Store bundle with the owner's upload key. Creates the key the first time.
# Passwords are asked by keytool and jarsigner themselves; this script never sees or stores them.
set -euo pipefail
cd "$(dirname "$0")/../.."
J="${JAVA_BIN:-/Applications/Unity/Hub/Editor/6000.3.31f1/PlaybackEngines/AndroidPlayer/OpenJDK/bin}"
KEY="${CR_KEY:-$HOME/CoralRushKeys/coralrush-upload.jks}"; IN="${CR_IN:-Builds/CoralRush.aab}"; OUT="${CR_OUT:-Builds/CoralRush-PlayStore.aab}"
[ -f "$IN" ] || { echo "Nahi mili: $IN. Pehle Unity se AAB banayein."; exit 1; }
if [ ! -f "$KEY" ]; then
  echo "Nayi signing key ban rahi hai. Kam se kam 6 harf ka password sochein aur likh kar mehfooz rakhein."
  echo "(Likhte waqt password screen par nazar nahi aata, yeh theek hai.)"
  mkdir -p "$(dirname "$KEY")"; chmod 700 "$(dirname "$KEY")"
  "$J/keytool" -genkeypair -keystore "$KEY" -alias upload -keyalg RSA -keysize 2048 -validity 10000 -dname "CN=Coral Rush"
  chmod 600 "$KEY"
fi
TMP="$OUT.tmp"; trap 'rm -f "$TMP"' EXIT; cp "$IN" "$TMP"
zip -q -d "$TMP" 'META-INF/*.SF' 'META-INF/*.RSA' 'META-INF/*.DSA' 'META-INF/*.EC' 'META-INF/MANIFEST.MF' >/dev/null 2>&1 || true
echo "Ab AAB sign ho rahi hai. Wohi password likhein:"
"$J/jarsigner" -sigalg SHA256withRSA -digestalg SHA-256 -keystore "$KEY" "$TMP" upload >/dev/null || { echo "Sign nahi hui. Password dobara dekhein aur script phir chalayein."; exit 1; }
"$J/jarsigner" -verify "$TMP" | grep -q "jar verified" || { echo "Signature check fail."; exit 1; }
if "$J/keytool" -printcert -jarfile "$TMP" | grep -qi "Android Debug"; then echo "Abhi bhi debug key hai, ruk gaya."; exit 1; fi
mv "$TMP" "$OUT"; echo; echo "TAYYAR: $PWD/$OUT"; echo "KEY: $KEY  (is file aur password ka backup rakhein)"
