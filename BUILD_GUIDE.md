# BUILD_GUIDE — Panduan Menjalankan Build, Membaca Log & Mengunduh APK

Panduan singkat sehari-hari setelah konfigurasi `CLOUD_BUILD_SETUP.md` selesai.

---

## 1. Memicu Build Development Android (Otomatis)

Cukup push perubahan Anda ke branch `develop`:

```powershell
git checkout develop
git add .
git commit -m "feat: deskripsi perubahan"
git push origin develop
```

Unity Build Automation akan otomatis memulai build **`android-dev-apk`** di cloud.

---

## 2. Memicu Build Release Signed APK / AAB (Manual)

1. Pastikan branch `main` sudah berisi kode yang diuji dari `develop`.
2. Buat tag versi (opsional, disarankan):
   ```powershell
   git checkout main
   git merge develop
   git tag v0.1.0
   git push origin main --tags
   ```
3. Buka **Unity Cloud Dashboard > DevOps > Build Automation**.
4. Pilih target **`android-release-apk`** (atau **`android-release-aab`** untuk Google Play).
5. Klik **Build now**.

---

## 3. Memeriksa Log Build & Validasi

Di Unity Dashboard, klik build yang sedang berjalan atau sudah selesai lalu buka tab **Logs**:

- Pastikan muncul header aman:
  - `[MEDIEVAL LIFE UBA] Target : Android ...`
  - `[MEDIEVAL LIFE UBA] Versi  : 0.1.0 (Code: <nomor>)`
  - `[MEDIEVAL LIFE UBA] Branch : ...`
  - `[MEDIEVAL LIFE UBA] Commit : ...`
- Pastikan validasi pasca-build berhasil:
  - `[MEDIEVAL LIFE UBA] Artifact valid: ... (<ukuran> byte)`
  - `[MEDIEVAL LIFE UBA] Package ID: com.medievallife.game`
  - `[MEDIEVAL LIFE UBA] Arsitektur Android: ARM64`
- **Jika build gagal:**
  - Gulir ke baris berwarna merah / kata kunci `error CS`, `BuildFailedException`, atau `Gradle build failed`.
  - Perbaiki error di source code, commit, lalu push ulang ke `develop`.
  - Catat perubahan perbaikan dan status build terbaru di `BUILD_STATUS.md`.

---

## 4. Mengunduh & Memasang APK di HP Android

1. Buka build yang berstatus **Success** di **Unity Cloud Dashboard > DevOps > Build Automation**.
2. Klik **Download** pada artifact `.apk`.
3. Pindahkan atau unduh langsung file `.apk` ke HP Android Anda.
4. Aktifkan izin **Install unknown apps** untuk browser/file manager jika diminta.
5. Pasang dan uji aplikasi secara nyata di HP (target minimum: **Android 8.0+ / RAM 4 GB**).

---

## 5. Checklist Validasi Setiap Build

- [ ] Status build di UBA = **Success**.
- [ ] Artifact APK/AAB tersedia dan ukuran file `> 0 byte`.
- [ ] Package identifier = `com.medievallife.game`.
- [ ] Arsitektur target = `ARM64` (`IL2CPP`, `ASTC`).
- [ ] Versi & build number sesuai.
- [ ] Build Release memakai **Release Keystore** (bukan debug key).
- [ ] Jika sudah dipasang di perangkat Android fisik, catat hasil uji perangkat (jangan menandai lulus jika belum diuji di HP).

---

## 6. Menjalankan Tes Logika Core Sebelum Push (Opsional, Cepat di Lokal)

Mesin lokal tidak butuh Unity Editor untuk memverifikasi logika Phase A–E:

```powershell
$coreFiles = Get-ChildItem -Path "Assets\MedievalLife\Core" -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /out:PhaseTests.exe /r:System.Runtime.Serialization.dll /r:System.Xml.dll $coreFiles "Tests\MedievalLife.Core.Tests\Program.cs"
.\PhaseTests.exe
```

Hasil yang diharapkan: **`22 LULUS, 0 GAGAL`**.
