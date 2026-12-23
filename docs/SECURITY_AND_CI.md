# راهنمای امنیت و GitHub Actions

## قواعد امنیتی

- فایل لایسنس یونیتی (`*.ulf`)، فایل `.alf`، keystore (`.keystore`, `.jks`) و رمزها را **هرگز** در مخزن نگذارید.
- همه این‌ها در `.gitignore` هستند، اما مهم‌ترین کار این است که فایل را هم نسازید یا جایی خارج از مخزن نگه دارید.
- فقط از **GitHub Secrets** استفاده کنید. گردش کار مقادیر را در زمان ساخت از Secret می‌خواند و در فایل نمی‌نویسد.
- `BuildScript.ApplySigningFromEnvironment` امضای release را از متغیرهای محیطی می‌خواند:
  `ANDROID_KEYSTORE_PATH`، `ANDROID_KEYSTORE_PASS`، `ANDROID_KEYALIAS_NAME`، `ANDROID_KEYALIAS_PASS`.
- اگر این متغیرها خالی باشند، پروژه با امضای debug ساخته می‌شود؛ این APK برای انتشار در Google Play مناسب نیست.

## چرخه ساخت

1. GitHub Action فایل keystore را از Secret `ANDROID_KEYSTORE_BASE64` در پوشه موقت runner می‌سازد.
2. GameCI با لایسنس یونیتی (از Secret) پروژه را فعال و باز می‌کند.
3. متد `BuildScript.BuildApk` یا `BuildScript.BuildAab` صحنه را تنظیم و بیلد اندروید را می‌سازد.
4. فایل APK یا AAB در Artifacts آپلود می‌شود.

## نکته‌های عملی

- برای لایسنس Pro از `UNITY_SERIAL` به همراه `UNITY_EMAIL` و `UNITY_PASSWORD` استفاده کنید.
- تگ `v*` باعث ساخت خودکار می‌شود؛ برای ساخت دستی از `workflow_dispatch` استفاده کنید.
- اگر نسخه یونیتی را عوض کردید، هم `ProjectSettings/ProjectVersion.txt` و هم مقدار `unity_version` در Action را به‌روز کنید.
- قبل از انتشار، `bundleVersion` و `bundleVersionCode` را در `ProjectSetup.ApplyPlayerSettings` بالا ببرید.
