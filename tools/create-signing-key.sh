#!/usr/bin/env bash
# Creates the key that signs the APKs built by GitHub Actions. Run it once, on a machine you trust.
set -euo pipefail
umask 077

out="$(git rev-parse --show-toplevel)/signing-key"
if [ -e "$out" ]; then
  echo "$out already exists. Apps signed with a different key can not be updated, so it is not overwritten." >&2
  exit 1
fi

password="$(openssl rand -hex 32)"
mkdir "$out"
KEY_PASSWORD="$password" keytool -genkeypair \
  -keystore "$out/signing.p12" -storetype PKCS12 -storepass:env KEY_PASSWORD \
  -alias apk-signing -keyalg RSA -keysize 4096 -validity 10000 \
  -dname "CN=BrickController2 Build"

base64 < "$out/signing.p12" | tr -d '\n' > "$out/APK_SIGNING_KEYSTORE_BASE64.txt"
printf '%s' "$password" > "$out/APK_SIGNING_KEYSTORE_PASSWORD.txt"

cat <<MESSAGE

Created in $out (ignored by git, never commit it):
  APK_SIGNING_KEYSTORE_BASE64.txt
  APK_SIGNING_KEYSTORE_PASSWORD.txt

On GitHub, open Settings > Environments > "apk-signing" (create it if it does not exist), then:
  1. Deployment branches and tags > Selected branches and tags > add "temp/android-apk-build".
  2. Add an environment secret for each file, with the file name (without .txt) as the secret name.
  3. Store both files in a password manager and delete the signing-key folder.
     Without a copy of the key, installed apps can not be updated any more.
MESSAGE
