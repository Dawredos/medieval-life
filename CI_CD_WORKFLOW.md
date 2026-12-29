# CI_CD_WORKFLOW — Alur CI/CD MEDIEVAL LIFE (Unity Build Automation)

**Layanan CI/CD utama:** Unity Build Automation (UBA) melalui Unity DevOps.  
**Tidak menggunakan GitHub Actions** sebagai pengganti build Unity.

---

## Diagram Alur

```text
Developer Push / PR
   │
   ├── Branch `develop` ──► Auto-trigger UBA `android-dev-apk`
   │                           ├── Pre-Export: PreExportAndroidDevelopment()
   │                           ├── Compile: Unity 2022.3.40f1 + IL2CPP + ARM64 + ASTC
   │                           ├── Post-Export: PostExportValidateBuild()
   │                           └── Artifact: Signed Debug/Dev APK (siap unduh di Unity Dashboard)
   │
   ├── Branch `main` / Tag `v*` ──► Manual Trigger UBA `android-release-apk` / `android-release-aab`
   │                                   ├── Pre-Export: PreExportAndroidRelease() / PreExportAndroidReleaseAab()
   │                                   ├── Signing: Keystore dari UBA Credentials (BUKAN di repo)
   │                                   ├── Post-Export: PostExportValidateBuild()
   │                                   └── Artifact: Signed Release APK / AAB (tidak ditimpa)
   │
   └── Manual Trigger ──► UBA `linux-dedicated-server`
                              ├── Pre-Export: PreExportLinuxDedicatedServer()
                              ├── Compile: StandaloneLinux64 Server Subtarget (IL2CPP)
                              ├── Post-Export: PostExportValidateBuild()
                              └── Artifact: Paket Binary Dedicated Server Linux (perlu hosting terpisah)
```

---

## Strategi Branch

| Branch / Tag | Fungsi | Trigger Build | Signing |
| --- | --- | --- | --- |
| `develop` | Integrasi harian fitur & perbaikan | Otomatis setiap push (`android-dev-apk`) | Auto Debug Key (Dev saja) |
| `main` | Kode stabil siap rilis | Manual setelah review | **Release Keystore (UBA)** |
| `v*` (contoh `v0.1.0`) | Penanda versi rilis resmi | Manual dari tag yang disetujui | **Release Keystore (UBA)** |

---

## Aturan Proteksi Build

1. **Auto-cancel outdated builds:** Aktif pada `android-dev-apk` dan `linux-dedicated-server` sehingga push beruntun membatalkan antrean lama secara otomatis.
2. **Release artifact protection:** Build `android-release-apk` dan `android-release-aab` diset **manual (auto-build OFF)** dengan penomoran versi/build unik agar artifact rilis sukses tidak tertimpa.
3. **Skip build tanpa perubahan source:** UBA secara bawaan hanya memicu build saat commit baru masuk ke branch target.
4. **Pencatatan metadata aman:** Setiap build mencatat nama target, versi (`bundleVersion`), `bundleVersionCode`, branch, commit SHA, waktu build UTC, dan hasil validasi ukuran artifact — **tanpa** mencetak password, keystore, atau token.

---

## Keamanan Credential & Secret

- **Dilarang keras** menyimpan file `.keystore`, `.jks`, `.env`, password, atau API token di repository GitHub maupun source code C#.
- Release signing hanya dikonfigurasi melalui **Credential Management di Unity Cloud Dashboard**.
- `CloudBuildEntryPoint.ApplyAndroidSettings(true)` memaksa `useCustomKeystore = true` pada build Release dan memberi peringatan jika keystore belum diinjeksi oleh UBA.

---

## Integrasi Dedicated Server & Hosting

Build `linux-dedicated-server` **hanya menghasilkan binary server**. Build sukses **tidak berarti server sudah online atau memiliki hosting**.

Kebutuhan saat akan di-deploy ke VPS / Unity Multiplay Hosting / Cloud:
- **OS:** Linux 64-bit (Ubuntu 22.04 LTS disarankan)
- **RAM minimum:** 2 GB (cukup untuk batas **10 pemain konkuren** per sesi)
- **Mode eksekusi:** `./MedievalLifeServer.x86_64 -batchmode -nographics`
- **Port jaringan:** UDP `7777` (default NGO/Mirror — sesuaikan dengan konfigurasi transport)
- **Penyimpanan persisten:** Pastikan direktori `persistentDataPath` dapat ditulis (volume permanen) untuk 3 file atomik:
  - `medieval_life_phase_a.json`
  - `medieval_life_phase_b.json`
  - `medieval_life_world_cde.json`
