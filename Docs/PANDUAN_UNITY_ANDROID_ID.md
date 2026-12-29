# Panduan Membuka di Unity, Build Android (RAM 4 GB) & Dedicated Server

Dokumen ini memandu Anda mengubah kode **MEDIEVAL LIFE (Phase A–E)** menjadi **aplikasi Android (.apk / .aab)** dan **Dedicated Server** yang siap dimainkan.

## 1. Membuka Proyek di Unity Hub

1. Pasang **Unity Hub** dan **Unity 2022.3 LTS** (disertai modul **Android Build Support**, **OpenJDK**, **SDK & NDK Tools**, serta **Linux/Windows Dedicated Server Build Support**).
2. Di Unity Hub, klik **Add > Add project from disk**, lalu pilih folder:
   `C:\Users\ThinkPad\.gemini\antigravity\scratch\MedievalLife`
3. Tunggu Unity mengimpor paket URP, UI, dan Test Framework dari `Packages/manifest.json`.
4. Klik menu di bagian atas Unity:
   **`Medieval Life > Setup Lengkap (Fase A-E + Scene Demo)`**
   Menu ini akan membuat otomatis:
   - Preset `NetworkSessionConfig`, `GraphicsQualityConfig`, `AllianceRolePreset`
   - 6 aset Quest starter Bahasa Indonesia
   - 4 aset NPC & Pohon Dialog bercabang
   - 5 aset Faksi Dunia
   - 8 aset Stat Perlengkapan Tempur & 6 aset Barang Ekonomi
   - Scene siap uji: `Assets/MedievalLife/Scenes/MedievalLife_Demo.unity`
5. Tekan tombol **Play** untuk langsung mencoba HUD sosial, aliansi, quest, faksi, tempur, dan gudang dalam Bahasa Indonesia.

## 2. Mengaktifkan Multiplayer (Pilih Salah Satu)

### Opsi A — Unity Netcode for GameObjects (Disarankan)
1. Buka **Window > Package Manager > + Add package by name...**, lalu masukkan:
   `com.unity.netcode.gameobjects`
2. Buka **Project Settings > Player > Other Settings > Scripting Define Symbols**, tambahkan:
   `MEDIEVAL_LIFE_NGO`
3. Pasang komponen `NetcodeForGameObjectsAdapter` pada `MedievalLife_System` dan arahkan ke field `_networkAdapter` pada `MedievalLifeNetworkBootstrap`.

### Opsi B — Mirror Networking
1. Impor paket **Mirror** dari Unity Asset Store.
2. Tambahkan Scripting Define Symbol: `MEDIEVAL_LIFE_MIRROR`.
3. Pasang komponen `MirrorNetworkAdapter` ke field `_networkAdapter`.

## 3. Checklist Optimasi Android RAM 4 GB & 6 Pilar Grafis

1. Di **Build Settings > Android**:
   - **Texture Compression:** `ASTC`
   - **Scripting Backend:** `IL2CPP`
   - **Target Architectures:** Centang `ARM64`
   - **Minimum API Level:** Android 8.0 (API 26) atau lebih baru
2. **6 Pilar Grafis (`GraphicsQualityConfig.asset`):**
   - `MedievalLifeGraphicsApplier` otomatis menurunkan preset dari `High` ke `Low` jika RAM perangkat ≤ 4.5 GB.
   - Hubungkan renderer URP Anda ke interface `IPlanarReflectionHook`, `IVolumetricLightingHook`, dan `IPostProcessPillarHook` pada `MedievalLifeGraphicsApplier`.
   - Aktifkan **GPU Instancing** pada seluruh material vegetasi, batu, dan bangunan abad pertengahan.

## 4. Menjalankan Pengujian Otomatis di Unity

1. Buka **Window > General > Test Runner > EditMode**.
2. Jalankan seluruh test pada `MedievalLife.Tests.EditMode`:
   - `PhaseAIntegrationTests`
   - `PhaseBIntegrationTests`
   - `PhaseCDEIntegrationTests`

## 5. Build Dedicated Server (Maks. 10 Pemain Konkuren)

1. Buka **File > Build Settings**, pilih **Dedicated Server** (Linux atau Windows).
2. Centang scene `MedievalLife_Demo.unity` (atau scene dunia produksi Anda).
3. Pastikan file penyimpanan atomik tersimpan di folder persisten server:
   - `medieval_life_phase_a.json`
   - `medieval_life_phase_b.json`
   - `medieval_life_world_cde.json`
4. Jalankan server dalam mode headless (`-batchmode -nographics`). Batas maksimal **10 pemain konkuren** otomatis diberlakukan di server.

## 6. Tahap Lanjutan Aset Produksi

Kode sistem (Phase A–E) sudah lengkap dan teruji. Untuk rilis komersial, tambahkan aset produksi:
- Model 3D karakter, NPC, senjata, perisai, zirah, bangunan permukiman & terrain open-world.
- Animasi tempur (serang, tahan perisai, menghindar) yang terhubung ke event `CombatHitOutcome` dari server.
- Audio efek pertarungan, UI, suasana desa & musik abad pertengahan.
