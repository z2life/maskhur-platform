# One-time setup for the Maskhur mobile app (Windows PowerShell).
# Run from the mobile folder:   powershell -ExecutionPolicy Bypass -File .\setup_android.ps1
# It makes the android folder with YOUR Flutter version, then adds the permissions the app needs:
#   INTERNET (release builds do not have it by default), local network access, and plain http for a LAN server.
$ErrorActionPreference = 'Stop'
if (-not (Get-Command flutter -ErrorAction SilentlyContinue)) { throw 'Flutter is not on PATH. Install Flutter first.' }

if (-not (Test-Path 'android\app\src\main\AndroidManifest.xml')) {
  flutter create . --project-name maskhur --org com.maskhur --platforms android
}
$m = 'android\app\src\main\AndroidManifest.xml'
$x = Get-Content $m -Raw
$perms = @(
  'android.permission.INTERNET',
  'android.permission.ACCESS_NETWORK_STATE',
  'android.permission.ACCESS_LOCAL_NETWORK'
)
foreach ($p in $perms) {
  if ($x -notmatch [regex]::Escape($p)) {
    $x = [regex]::Replace($x, '(<manifest[^>]*>)', "`$1`r`n    <uses-permission android:name=`"$p`"/>", 1)
  }
}
if ($x -notmatch 'usesCleartextTraffic') {
  $x = [regex]::Replace($x, '<application\b', '<application android:usesCleartextTraffic="true"', 1)
}
Set-Content -Path $m -Value $x -Encoding UTF8
Write-Host 'AndroidManifest.xml updated:' -ForegroundColor Green
Select-String -Path $m -Pattern 'uses-permission|usesCleartextTraffic' | ForEach-Object { '  ' + $_.Line.Trim() }

flutter pub get
Write-Host "`nDone. Run on a phone:  flutter run`nRelease APK:       flutter build apk --release" -ForegroundColor Green
Write-Host 'APK location: build\app\outputs\flutter-apk\app-release.apk'
