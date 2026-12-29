# BUILD_STATUS — Status Pipeline & Verifikasi MEDIEVAL LIFE

> Diperbarui: `2026-12-29`  
> Aturan kejujuran status: Jangan menandai artifact APK atau pengujian perangkat sebagai "Berhasil" sebelum benar-benar selesai dan terverifikasi.

---

## 1. Ringkasan Pekerjaan

| Komponen | Status | Penanggung Jawab | Catatan |
| --- | --- | --- | --- |
| Core Logic Phase A–E (C# Server-Authoritative) | **Selesai & Lulus Tes** | Antigravity | `22 LULUS, 0 GAGAL` via `csc.exe` (`0 error`) |
| Script Integrasi Unity, UI, ScriptableObject & Editor Menu | **Siap** | Antigravity | Belum pernah dibuka di Unity Editor lokal |
| `Packages/manifest.json` & `ProjectSettings/ProjectVersion.txt` | **Siap** | Antigravity | Unity `2022.3.40f1` |
| `.gitignore` & `.gitattributes` (proteksi secret/keystore) | **Siap** | Antigravity | Memblokir `*.keystore`, `*.jks`, `.env`, token, cache |
| `CloudBuildEntryPoint.cs` (Pre/Post-Export UBA) | **Siap** | Antigravity | Auto-setup preset + scene demo di cloud worker |
| `Config/uba-build-targets.json` (referensi konfigurasi target) | **Siap** | Antigravity | 4 target: dev APK, release APK, release AAB, Linux server |
| Repository Git Lokal (`main` & `develop`) | **Siap (Commit Lokal)** | Antigravity | Belum ada remote GitHub |
| Dokumentasi (`CLOUD_BUILD_SETUP.md`, `CI_CD_WORKFLOW.md`, `BUILD_GUIDE.md`, `BUILD_STATUS.md`) | **Selesai** | Antigravity | Lengkap Bahasa Indonesia |
| Pembuatan Repository GitHub & `git push` | **Menunggu Anda** | Akun Pengguna | `gh` CLI & auth GitHub belum tersedia |
| Koneksi GitHub ke Unity Cloud Dashboard (UBA) | **Menunggu Anda** | Akun Pengguna | Memerlukan login Unity & otorisasi GitHub |
| Upload Android Release Keystore ke UBA Credentials | **Menunggu Anda** | Akun Pengguna | Hanya melalui Unity Dashboard (jangan di repo) |
| Build Cloud APK Android (`android-dev-apk` / `android-release-apk`) | **Belum Dijalankan** | Unity Build Automation | Menunggu koneksi GitHub & target UBA |
| Validasi Artifact APK & Uji di HP Android Fisik | **Belum Diuji** | Pengguna / Setelah APK terunduh | Target minimum Android 8.0+ / RAM 4 GB |
| Hosting & Deployment Linux Dedicated Server | **Belum Ada Hosting** | Pengguna / Tim Ops | Build server tidak otomatis berarti server online |

---

## 2. Spesifikasi Target Proyek

- **Unity Version:** `2022.3.40f1`
- **Application Identifier:** `com.medievallife.game`
- **Product Name:** `MEDIEVAL LIFE`
- **Platform:** Android (`ARM64`, `IL2CPP`, `ASTC`, Min API `26`, Graphics `Vulkan` + `OpenGLES3`)
- **Output:** APK (utama), AAB (tambahan Google Play), Linux 64-bit Server (opsional terpisah)
- **Versi Awal:** `0.1.0`
- **Bahasa Utama Game:** Bahasa Indonesia (`LanguageCode.Id`)

---

## 3. Riwayat Build Cloud

| Tanggal | Target | Branch / Commit | Versi | Ukuran Artifact | Status | Catatan |
| --- | --- | --- | --- | --- | --- | --- |
| — | `android-dev-apk` | `develop` | `0.1.0` | — | **Belum Dijalankan** | Menunggu koneksi GitHub & UBA oleh pemilik akun |
| — | `android-release-apk` | `main` | `0.1.0` | — | **Belum Dijalankan** | Menunggu release keystore di UBA Credentials |
| — | `linux-dedicated-server` | `develop` | `0.1.0` | — | **Belum Dijalankan** | Opsional; hosting belum disediakan |

---

## 4. Tindakan Berikutnya untuk Anda

1. Buat repository baru di GitHub (disarankan **private**).
2. Jalankan `git remote add origin ...` dan `git push -u origin main` serta `git push -u origin develop` (lihat [CLOUD_BUILD_SETUP.md](CLOUD_BUILD_SETUP.md)).
3. Login ke Unity Cloud Dashboard (`https://cloud.unity.com`), hubungkan GitHub, unggah Release Keystore di UBA Credentials, lalu buat build target sesuai `Config/uba-build-targets.json`.
4. Jalankan build pertama `android-dev-apk`; jika muncul error di log Unity Cloud, kirimkan log error tersebut ke sini agar langsung saya perbaiki sampai artifact APK berhasil dibuat!
