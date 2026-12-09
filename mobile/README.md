**Quick setup (Windows):** run `setup_android.bat` once, then `flutter run` or `build_apk.bat`. See ../START-HERE.md.

# Maskhur member app (Flutter)

**Not compiled or tested:** the build environment could not download the Flutter SDK. Expect to fix any
issues `flutter analyze` reports on first run.

## Run
```bash
cd mobile
flutter create . --org com.maskhur --project-name maskhur --platforms=android,ios   # adds platform folders
# `flutter create` may add test/widget_test.dart for its sample app: delete that file
flutter pub get
flutter analyze && flutter test
flutter run --dart-define=DEMO=true                      # sample data, no backend
flutter run --dart-define=API_URL=https://your-api/api/v1
```
## Platform setup
- Android: add `<uses-permission android:name="android.permission.INTERNET"/>` to `android/app/src/main/AndroidManifest.xml`.
- If `flutter_secure_storage` asks for a higher `minSdk`, raise it in `android/app/build.gradle`.
- The default API address (`https://10.0.2.2:7001`) uses the local ASP.NET dev certificate, which an emulator
  does not trust. Point `API_URL` at a server with a trusted certificate.

## Not included yet
Push notifications (needs your Firebase project), biometric unlock, offer filters, opening hours.

## Release APK with a changeable server address
Build once: `flutter build apk --release`  (file: `build/app/outputs/flutter-apk/app-release.apk`).
On the login screen tap the server icon (top left) and enter the address, for example `192.168.8.107:5001`
or `https://api.yourdomain.com`. It is saved on the phone, so a new IP needs no new APK.
Plain `http://` needs `android:usesCleartextTraffic="true"` on the `<application>` tag in `AndroidManifest.xml`
(fine for testing on your Wi-Fi; use https in production). Also add the INTERNET permission (see above).
