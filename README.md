# MEDIEVAL LIFE — Ekspansi Survival, Perang, Aliansi, Faksi & Quest

Proyek Unity (C#) dengan arsitektur **dedicated server-authoritative** (maksimal **10 pemain konkuren** per sesi), lapisan jaringan agnostik (**Netcode for GameObjects / Mirror**), target perangkat keras minimum **Android RAM 4 GB**, serta **Bahasa Indonesia** sebagai bahasa utama.

## Status Pengembangan

| Fase | Ruang Lingkup | Status |
| --- | --- | --- |
| **Phase A** | Sistem Pertemanan, Party (terpisah dari Aliansi), Pembuatan Aliansi, Keanggotaan, Role & Permission, Chat, Persistensi, dan Test Suite | **Selesai & Terverifikasi** |
| **Phase B** | Quest Engine (ScriptableObject / data-driven), UI Quest, NPC & Quest Giver, Dialog bercabang, Hadiah Quest | **Selesai & Terverifikasi** |
| **Phase C** | Faksi & Kerajaan, Reputasi, Diplomasi, Manajemen Wilayah & Permukiman | **Selesai & Terverifikasi** |
| **Phase D** | Ekspansi Pertarungan Abad Pertengahan, Perang Terorganisasi, Objektif Perang, Pertahanan Permukiman, Deklarasi Perang | **Selesai & Terverifikasi** |
| **Phase E** | Perdagangan P2P & Merchant, Ekonomi Aliansi, Gudang Bersama, Objektif Kooperatif & Fitur Sosial lanjutan | **Selesai & Terverifikasi** |

## Struktur Direktori

- `Assets/MedievalLife/Core/` — Logika murni C# (`noEngineReferences: true`), server-authoritative, mudah diuji di luar maupun di dalam Unity.
  - `Localization/` — Sistem lokalisasi ringan (`Id` sebagai default utama, `En` opsional).
  - `Networking/` — Abstraksi `INetworkTransport`, `NetworkEnvelope`, konfigurasi sesi (maks. 10 pemain), dan `LoopbackNetworkTransport`.
  - `Persistence/` — Penyimpanan atomik lintas restart server (`IStateStore`, `JsonFileStateStore`, `InMemoryStateStore`).
  - `Social/Friends/` — Sistem pertemanan, permintaan, blokir, privasi, status online.
  - `Social/Parties/` — Party sementara yang **terpisah tegas** dari Aliansi.
  - `Social/Chat/` — Chat Party, Aliansi, Proximity (pondasi), dan Sistem dengan rate limiting & ring buffer.
  - `Alliances/` — Aliansi persisten dengan 5 role terkonfigurasi (`Pemimpin`, `Perwira`, `Veteran`, `Anggota`, `Rekrut`), permission bitflags, undangan, pengumuman, transfer kepemimpinan, dan pembubaran.
  - `Extensions/PhaseContracts.cs` — Kontrak antarmuka untuk integrasi Phase B–E tanpa mengubah kode Phase A.
- `Assets/MedievalLife/Unity/` — MonoBehaviour, ScriptableObject konfigurasi, preset grafis (6 pilar grafis wajib), adapter NGO/Mirror, dan UI controller fungsional.
- `Assets/MedievalLife/Editor/` — Menu editor Unity untuk membuat preset ScriptableObject bawaan.
- `Assets/MedievalLife/Tests/EditMode/` — Test NUnit untuk Unity Test Runner.
- `Tests/MedievalLife.Core.Tests/` — Proyek uji mandiri .NET untuk memvalidasi Phase A secara langsung.

## 6 Pilar Grafis Wajib (Low / Medium / High / Custom)

Konfigurasi pada `GraphicsQualityConfigSO.cs` mempertahankan keenam fitur grafis:
1. Procedural GPU Instancing
2. PBR Materials
3. Planar Reflections
4. Emissive Materials + Bloom
5. Volumetric Lighting
6. Color Grading

Setiap preset (`Low`, `Medium`, `High`, `Custom`) menyesuaikan resolusi, kepadatan, dan jumlah pass agar tetap stabil di **Android RAM 4 GB**.

## Prioritas Bahasa Indonesia

- Seluruh teks pemain (UI, pesan error server, notifikasi, pengumuman, nama role bawaan, dan dokumentasi desain) menggunakan **Bahasa Indonesia** sebagai default (`LanguageCode.Id`).
- Kode sumber, nama kelas, enum, dan identifier tetap menggunakan bahasa Inggris agar standar rekayasa tetap konsisten.
- Setiap respons server mengembalikan `MessageKey` terstruktur (bukan string mentah) sehingga klien dapat menampilkan pesan sesuai bahasa pilihan pemain.

## Membuka di Unity

1. Buka folder `C:\Users\ThinkPad\.gemini\antigravity\scratch\MedievalLife` melalui **Unity Hub** (disarankan Unity 2022.3 LTS atau Unity 6 dengan URP).
2. Pasang paket pilihan jaringan Anda (**Netcode for GameObjects** atau **Mirror**), lalu implementasikan subclass `NgoMirrorAdapterBase`.
3. Gunakan menu **Medieval Life > Buat Preset Default** untuk menghasilkan aset konfigurasi role, sesi, dan grafis.
4. Set folder ini sebagai active workspace di Antigravity agar pengembangan Phase B–E berjalan mulus.
