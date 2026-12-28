<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/logo/djendela-logo-gelap.png">
    <img src="assets/logo/djendela-logo-terang.png" alt="djendela" width="360">
  </picture>
</p>

<p align="center"><b>layar HP-mu, di PC-mu</b></p>

djendela menampilkan layar dan suara iPhone atau Android di PC Windows. Nggak perlu pasang aplikasi apa pun di HP.

<p align="center"><img src="assets/readme/tampilan.png" alt="Tampilan djendela mode terang dan gelap" width="560"></p>

## Fitur

- Layar dan suara iPhone lewat Wi-Fi (AirPlay).
- Layar dan suara Android lewat kabel USB atau Wi-Fi.
- Kontrol HP Android pakai mouse.
- Layar penuh, selalu di atas aplikasi lain, dan screenshot.
- Mode terang dan gelap.
- Nama PC yang muncul di iPhone bisa diganti.

Layar iPhone cuma bisa ditampilkan. Kontrol dari PC hanya untuk Android.

## Yang dibutuhkan

- Windows 10 (versi 1809 ke atas) atau Windows 11, 64-bit.
- iPhone: satu Wi-Fi dengan PC.
- Android: Android 5 ke atas dan kabel USB yang bisa transfer data. Suara butuh Android 11 ke atas.

## Cara pasang

1. Buka halaman [Releases](https://github.com/vysanss/djendela/releases/latest), lalu unduh `djendela-(versi)-setup.exe`.
2. Buka file itu dan ikuti langkahnya.

### Kalau muncul "Windows protected your PC"

Itu peringatan SmartScreen. Muncul karena installer djendela belum punya tanda tangan digital, yang harganya lumayan mahal. Pastikan dulu file-nya diunduh dari halaman Releases di atas, lalu klik **More info** > **Run anyway**.

Mau lebih yakin? Cocokkan SHA-256 file-nya dengan isi file `.sha256` di halaman Releases. Buka PowerShell di folder unduhan, lalu jalankan:

```powershell
Get-FileHash .\djendela-*-setup.exe
```

## Cara pakai

### iPhone

1. Buka djendela, pilih **iPhone**, lalu klik **Mulai**.
2. Di iPhone, buka Control Center dan ketuk **Screen Mirroring**.
3. Pilih **djendela**.

### Android

Sekali saja di awal, nyalakan USB debugging di HP:

1. Buka Settings > About phone, ketuk **Build number** 7 kali.
2. Buka Settings > Developer options, nyalakan **USB debugging**.

Letak menunya bisa sedikit beda tiap merek. Setelah itu:

1. Buka djendela, pilih **Android**, lalu klik **Mulai**.
2. Colok HP pakai kabel USB, lalu ketuk **Allow** di HP.
3. Mau tanpa kabel? Klik tombol Wi-Fi di djendela, tunggu sampai ada tulisan "Sudah lewat Wi-Fi", baru cabut kabelnya.

> [!WARNING]
> Setelah pindah ke Wi-Fi, HP bisa diakses lewat jaringan (port 5555) sampai di-restart. HP tetap minta izin ke tiap PC baru, tapi sebaiknya pakai cara ini di Wi-Fi rumah saja. USB debugging juga sebaiknya dimatikan kalau sudah nggak dipakai.

#### Kontrol Android pakai mouse

| Mouse | Di HP |
|---|---|
| Klik kiri | Ketuk. Tahan untuk tekan lama, tahan sambil geser untuk swipe |
| Scroll | Gulir layar |
| Klik kanan | Kembali |
| Klik tengah | Beranda |

Mau nampilin layar saja? Matikan lewat tombol mouse di bawah. Mengetik pakai keyboard PC belum didukung, tapi keyboard di layar HP bisa diklik.

### Tombol pintas

| Tombol | Fungsi |
|---|---|
| F11 | Layar penuh |
| Esc | Keluar dari layar penuh |
| F12 | Screenshot, tersimpan di `Pictures\djendela` |

## Solusi masalah

**PC nggak muncul di iPhone**

1. Pastikan iPhone dan PC ada di Wi-Fi yang sama, bukan Wi-Fi tamu.
2. Matikan VPN di iPhone dan di PC.
3. Matikan Wi-Fi iPhone sebentar, lalu nyalakan lagi.
4. Cek setelan router. Matikan "AP isolation" atau "client isolation" kalau ada.

**Muncul "Diblokir Windows Firewall"**

Klik **Buka setelan Firewall** > **Change settings**, cari `uxplay.exe`, centang Private dan Public, lalu klik OK. Firewall-nya jangan dimatikan.

**Gambar iPhone muncul, tapi suaranya nggak ada**

Selama iPhone lagi menelepon, termasuk lewat WhatsApp, suaranya bisa jadi nggak dikirim ke PC. Coba lagi setelah teleponnya selesai.

**Android nggak kebaca**

1. Pastikan USB debugging masih nyala.
2. Coba kabel atau colokan USB lain. Ada kabel yang cuma bisa ngecas.
3. Tutup Android Studio kalau lagi kebuka.

**Layar Android muncul, tapi nggak bisa diklik**

Pastikan tombol mouse di bawah layar menyala. Di beberapa merek seperti Xiaomi, nyalakan juga **USB debugging (Security settings)** di Developer options, lalu restart HP.

**Film atau aplikasi tertentu tampil hitam**

Beberapa aplikasi, misalnya aplikasi streaming dan bank, memang memblokir layarnya supaya nggak bisa ditampilkan di tempat lain.

**Masih bermasalah**

Buka [issue baru](https://github.com/vysanss/djendela/issues) dan ceritakan masalahnya. Log ada di `%LOCALAPPDATA%\djendela\logs`. Baca dulu sebelum dibagikan, karena bisa berisi nama HP dan alamat jaringan lokal.

## Privasi

djendela nggak mengirim data apa pun ke internet. Setelan dan log cuma disimpan di PC, di `%LOCALAPPDATA%\djendela`. Folder itu nggak ikut terhapus saat djendela di-uninstall, jadi hapus sendiri kalau sudah nggak perlu.

## Build sendiri

Butuh [.NET 10 SDK](https://dotnet.microsoft.com/download), [MSYS2](https://www.msys2.org) (untuk mesin iPhone), dan [Inno Setup 6](https://jrsoftware.org/isinfo.php) (untuk installer).

```powershell
# 1. Mesin Android
powershell -ExecutionPolicy Bypass -File tools/engine/get-scrcpy.ps1

# 2. Mesin iPhone: jalankan tools/engine/build-engine.sh dari terminal MSYS2 UCRT64,
#    dengan folder hasil %LOCALAPPDATA%\djendela\engine

# 3. Coba langsung
dotnet run --project src/djendela

# 4. Bikin installer, hasilnya ada di folder dist
powershell -ExecutionPolicy Bypass -File tools/release/build-release.ps1
```

Paket MSYS2 untuk mesin iPhone:

```bash
pacman -S --needed mingw-w64-ucrt-x86_64-{gcc,cmake,ninja,pkgconf,openssl,libplist,gstreamer,gst-plugins-base,gst-plugins-good,gst-plugins-bad,gst-libav}
```

## Lisensi

djendela berlisensi [GPLv3](LICENSE). djendela dibangun di atas [UxPlay](https://github.com/FDH2/UxPlay), [scrcpy](https://github.com/Genymobile/scrcpy), GStreamer, FFmpeg, dan banyak komponen lain. Daftar lengkapnya ada di [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

djendela tidak berafiliasi dengan, didukung, atau disponsori oleh Apple. iPhone dan AirPlay adalah merek dagang Apple Inc. Android adalah merek dagang Google LLC.
