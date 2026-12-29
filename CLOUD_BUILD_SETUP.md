# CLOUD_BUILD_SETUP — Panduan Pengaturan Unity Build Automation (UBA)

Dokumen ini menjelaskan cara menghubungkan repository **GitHub** **MEDIEVAL LIFE** ke **Unity Build Automation (UBA)** melalui **Unity Cloud Dashboard** tanpa perlu menginstal Unity Editor, Android SDK, NDK, atau JDK di komputer lokal.

> **Status saat ini:** Seluruh script build, struktur proyek, `.gitignore`, `.gitattributes`, dan template konfigurasi telah disiapkan di lokal. **Koneksi akun GitHub, pembuatan project di Unity Dashboard, dan konfigurasi signing credential belum dilakukan** karena membutuhkan login akun Anda.

---

## Prasyarat (Diperlukan dari Akun Anda)

1. Akun **GitHub** (gratis/berbayar) dan 1 repository baru (disarankan **private**), misal `medieval-life`.
2. Akun **Unity** yang memiliki akses **Unity Cloud Dashboard** (`https://cloud.unity.com`) dan layanan **DevOps / Build Automation**.
3. File **Android Release Keystore** (`.keystore` atau `.jks`) beserta alias & passwordnya — **HANYA** untuk build Release (jangan pernah di-commit ke GitHub!).

---

## Langkah 1 — Push Repository Lokal ke GitHub

Setelah membuat repository kosong di GitHub (tanpa README/.gitignore agar tidak konflik), jalankan perintah berikut di PowerShell dari folder proyek:

```powershell
cd "C:\Users\ThinkPad\.gemini\antigravity\scratch\MedievalLife"
git remote add origin https://github.com/<USERNAME_GITHUB>/<NAMA_REPO>.git
git push -u origin main
git push -u origin develop
```

Pastikan file sensitif (`*.keystore`, `*.jks`, `.env`, token, password) **tidak** ikut terkirim. `.gitignore` sudah disiapkan untuk memblokir seluruh file tersebut.

---

## Langkah 2 — Hubungkan GitHub ke Unity Cloud Dashboard

1. Buka [Unity Cloud Dashboard](https://cloud.unity.com/) dan login dengan akun Unity Anda.
2. Buat project baru (atau pilih project existing) bernama **`MEDIEVAL LIFE`**.
3. Di menu kiri, buka **DevOps > Build Automation**.
4. Pilih **Set up Build Automation** / **Link Source Control**.
5. Pilih provider **GitHub**, lalu lakukan **Authorize Unity Cloud Build** pada halaman otorisasi GitHub.
6. Pilih repository `<USERNAME_GITHUB>/<NAMA_REPO>` yang baru saja Anda push.

---

## Langkah 3 — Siapkan Signing Credential untuk Release (Aman)

1. Di Unity Dashboard, buka **DevOps > Build Automation > Settings > Credentials** (atau **Android Signing Credentials**).
2. Unggah file **Release Keystore** (`.keystore` / `.jks`) milik Anda **hanya di Unity Dashboard** (JANGAN disimpan di GitHub atau source code).
3. Isi:
   - **Keystore password**
   - **Key alias**
   - **Key password**
4. Beri label, misalnya: `UBA_ANDROID_RELEASE_KEYSTORE`.
5. Credential ini akan diinjeksi aman oleh UBA saat build Release berjalan dan **tidak pernah dicetak** ke log.

---

## Langkah 4 — Buat Build Target Sesuai `Config/uba-build-targets.json`

Gunakan nilai tepat berikut pada setiap target di **Build Automation > Configurations > Add new build target**:

### A. Target `android-dev-apk` (Otomatis)
- **Platform:** Android
- **Branch:** `develop`
- **Auto-build:** **Aktif (ON)**
- **Auto-cancel outdated builds:** **Aktif (ON)**
- **Unity version:** `2022.3.40f1` (sama persis dengan `ProjectSettings/ProjectVersion.txt`)
- **Build Type:** **Development Build = ON**
- **Export Format:** APK (`buildAppBundle = false`)
- **Architecture:** `ARM64`
- **Credentials:** Default / Debug auto (bukan release key)
- **Pre-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PreExportAndroidDevelopment`
- **Post-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PostExportValidateBuild`
- **Caching:** Aktif (Library cache otomatis oleh UBA)

### B. Target `android-release-apk` (Manual / Tag Versi)
- **Platform:** Android
- **Branch:** `main` (atau tag versi `v*`)
- **Auto-build:** **Nonaktif (OFF)** — dijalankan manual atau saat tag versi disetujui
- **Unity version:** `2022.3.40f1`
- **Build Type:** **Development Build = OFF**
- **Export Format:** APK (`buildAppBundle = false`)
- **Architecture:** `ARM64`
- **Credentials:** `UBA_ANDROID_RELEASE_KEYSTORE` (Wajib release key!)
- **Pre-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PreExportAndroidRelease`
- **Post-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PostExportValidateBuild`

### C. Target `android-release-aab` (Opsional untuk Google Play)
- Sama seperti `android-release-apk`, kecuali:
  - **Export Format:** AAB (`buildAppBundle = true`)
  - **Pre-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PreExportAndroidReleaseAab`

### D. Target `linux-dedicated-server` (Opsional, Terpisah)
- **Platform:** Standalone Linux 64-bit (Dedicated Server)
- **Branch:** `develop` (atau `main`)
- **Auto-build:** **Nonaktif (OFF)**
- **Unity version:** `2022.3.40f1`
- **Pre-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PreExportLinuxDedicatedServer`
- **Post-export method:** `MedievalLife.Editor.CloudBuildEntryPoint.PostExportValidateBuild`

---

## Catatan Tentang `.meta` & Scene Pertama

- `CloudBuildEntryPoint` secara otomatis membuat aset ScriptableObject starter Bahasa Indonesia dan scene `Assets/MedievalLife/Scenes/MedievalLife_Demo.unity` langsung di worker cloud jika belum ada — sehingga Anda **tidak perlu** membuka Unity Editor lokal.
- Pada build pertama di cloud, Unity akan membuat file `.meta` untuk setiap skrip/aset di dalam cache worker. Build pertama biasanya lebih lama (mengimpor URP & kompilasi IL2CPP ARM64); build berikutnya jauh lebih cepat berkat caching UBA.
