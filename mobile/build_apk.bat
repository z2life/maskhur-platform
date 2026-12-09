@echo off
cd /d "%~dp0"
call flutter clean
call flutter pub get
call flutter build apk --release
echo.
echo APK: %~dp0build\app\outputs\flutter-apk\app-release.apk
pause
