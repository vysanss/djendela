# Komponen pihak ketiga

Installer djendela membawa program dan pustaka buatan orang lain. Daftarnya ada di bawah, lengkap dengan versi, lisensi, dan tempat mengambil source code-nya.

- Kode djendela sendiri berlisensi GPLv3, lihat [LICENSE](LICENSE).
- Teks lisensi komponen ada di folder [licenses](licenses) dan, setelah djendela dipasang, di `licenses` dan `engine\licenses` pada folder instalasi.
- Kalau ada link source yang mati, buka [issue](https://github.com/vysanss/djendela/issues) dan source-nya akan disediakan.

## Mesin iPhone (folder `engine`)

| Komponen | Versi | Lisensi | Situs | Source |
|---|---|---|---|---|
| UxPlay | 1.73.7 | GPL-3.0-or-later | https://github.com/FDH2/UxPlay | [source](https://github.com/FDH2/UxPlay/archive/refs/tags/v1.73.7.tar.gz) |
| dns_sd.h dari mDNSResponder (hanya saat build) | 2881 | BSD-3-Clause | https://github.com/apple-oss-distributions/mDNSResponder | [source](https://github.com/apple-oss-distributions/mDNSResponder/blob/rel/mDNSResponder-2881/mDNSShared/dns_sd.h) |

Source UxPlay tidak diubah. Cara build-nya, termasuk manifest Windows yang ditambahkan, ada di [tools/engine/build-engine.sh](tools/engine/build-engine.sh). `dnssd.dll` di folder ini bukan milik Apple, tapi dibuat untuk djendela: [tools/engine/dnssd.c](tools/engine/dnssd.c).

Pustaka berikut diambil apa adanya dari [MSYS2](https://www.msys2.org) (UCRT64). Kolom lisensi disalin dari data paketnya. Link source berisi source asli beserta patch dan skrip build MSYS2.

| Komponen | Versi | Lisensi | Situs | Source |
|---|---|---|---|---|
| aom | 3.15.3-1 | BSD-2-Clause | https://aomedia.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-aom-3.15.3-1.src.tar.zst) |
| brotli | 1.2.1-2 | MIT | https://github.com/google/brotli | [source](https://repo.msys2.org/mingw/sources/mingw-w64-brotli-1.2.1-2.src.tar.zst) |
| bzip2 | 1.0.8-4 | custom | https://sourceware.org/bzip2/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-bzip2-1.0.8-4.src.tar.zst) |
| cairo | 1.18.6-2 | LGPL-2.1-or-later OR MPL-1.1 | https://cairographics.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-cairo-1.18.6-2.src.tar.zst) |
| dav1d | 1.5.5-1 | BSD-2-Clause | https://code.videolan.org/videolan/dav1d | [source](https://repo.msys2.org/mingw/sources/mingw-w64-dav1d-1.5.5-1.src.tar.zst) |
| expat | 2.11.0-1 | MIT | https://libexpat.github.io/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-expat-2.11.0-1.src.tar.zst) |
| ffmpeg | 9.1-4 | GPL-3.0-or-later | https://ffmpeg.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-ffmpeg-9.1-4.src.tar.zst) |
| fontconfig | 2.18.4-1 | custom | https://wiki.freedesktop.org/www/Software/fontconfig/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-fontconfig-2.18.4-1.src.tar.zst) |
| freetype | 2.15.0-1 | GPL-2.0-or-later OR FTL | https://www.freetype.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-freetype-2.15.0-1.src.tar.zst) |
| fribidi | 1.0.18-1 | LGPL-2.1-or-later | https://github.com/fribidi/fribidi | [source](https://repo.msys2.org/mingw/sources/mingw-w64-fribidi-1.0.18-1.src.tar.zst) |
| gdk-pixbuf2 | 2.44.8-2 | LGPL-2.1-or-later | https://gitlab.gnome.org/GNOME/gdk-pixbuf | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gdk-pixbuf2-2.44.8-2.src.tar.zst) |
| gettext-runtime | 1.0-2 | GPL-3.0-or-later AND LGPL-2.1-or-later | https://www.gnu.org/software/gettext/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gettext-1.0-2.src.tar.zst) |
| ggml | 1.3.0-1 | MIT | https://github.com/ggml-org/ggml | [source](https://repo.msys2.org/mingw/sources/mingw-w64-ggml-1.3.0-1.src.tar.zst) |
| glib2 | 2.90.3-2 | LGPL-2.1-or-later | https://gitlab.gnome.org/GNOME/glib | [source](https://repo.msys2.org/mingw/sources/mingw-w64-glib2-2.90.3-2.src.tar.zst) |
| gmp | 6.3.0-3 | LGPL-3.0-or-later AND GPL-2.0-or-later | https://gmplib.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gmp-6.3.0-3.src.tar.zst) |
| gnutls | 3.8.14-5 | GPL-3.0-or-later; LGPL-2.1-or-later | https://www.gnutls.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gnutls-3.8.14-5.src.tar.zst) |
| graphite2 | 1.3.15-1 | LGPL-2.1-or-later | https://github.com/silnrsi/graphite | [source](https://repo.msys2.org/mingw/sources/mingw-w64-graphite2-1.3.15-1.src.tar.zst) |
| gsm | 1.0.24-1 | custom | https://www.quut.com/gsm/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gsm-1.0.24-1.src.tar.zst) |
| gst-libav | 1.28.10-1 | LGPL-2.1-or-later | https://gstreamer.freedesktop.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gst-libav-1.28.10-1.src.tar.zst) |
| gst-plugins-bad | 1.28.10-2 | LGPL-2.1-or-later | https://gstreamer.freedesktop.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gst-plugins-bad-1.28.10-2.src.tar.zst) |
| gst-plugins-bad-libs | 1.28.10-2 | LGPL-2.1-or-later | https://gstreamer.freedesktop.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gst-plugins-bad-1.28.10-2.src.tar.zst) |
| gst-plugins-base | 1.28.10-1 | LGPL-2.1-or-later | https://gstreamer.freedesktop.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gst-plugins-base-1.28.10-1.src.tar.zst) |
| gst-plugins-good | 1.28.10-1 | LGPL-2.1-or-later | https://gstreamer.freedesktop.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gst-plugins-good-1.28.10-1.src.tar.zst) |
| gstreamer | 1.28.10-1 | LGPL-2.1-or-later | https://gstreamer.freedesktop.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gstreamer-1.28.10-1.src.tar.zst) |
| harfbuzz | 15.2.0-3 | MIT | https://harfbuzz.github.io/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-harfbuzz-15.2.0-3.src.tar.zst) |
| highway | 1.4.0-3 | Apache-2.0 | https://github.com/google/highway | [source](https://repo.msys2.org/mingw/sources/mingw-w64-highway-1.4.0-3.src.tar.zst) |
| jbigkit | 2.2-1 | GPL-2.0 | https://www.cl.cam.ac.uk/~mgk25/jbigkit/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-jbigkit-2.2-1.src.tar.zst) |
| lame | 4.1-1 | LGPL | https://lame.sourceforge.io/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-lame-4.1-1.src.tar.zst) |
| lcms2 | 2.20-1 | MIT AND GPL-3.0-or-later | https://www.littlecms.com/color-engine/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-lcms2-2.20-1.src.tar.zst) |
| leancrypto | 1.9.1-1 | GPL-2.0-or-later; LicenseRef-BSDvariant; LicenseRef-leancrypto | https://leancrypto.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-leancrypto-1.9.1-1.src.tar.zst) |
| lerc | 4.3.1-1 | Apache-2.0 | https://github.com/Esri/lerc | [source](https://repo.msys2.org/mingw/sources/mingw-w64-lerc-4.3.1-1.src.tar.zst) |
| libass | 0.17.5-1 | ISC | https://github.com/libass/libass | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libass-0.17.5-1.src.tar.zst) |
| libbluray | 1.5.0-1 | LGPL-2.1-or-later | https://www.videolan.org/developers/libbluray.html | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libbluray-1.5.0-1.src.tar.zst) |
| libdatrie | 0.2.14-1 | LGPL | https://linux.thai.net/projects/datrie | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libdatrie-0.2.14-1.src.tar.zst) |
| libdeflate | 1.27-1 | MIT | https://github.com/ebiggers/libdeflate | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libdeflate-1.27-1.src.tar.zst) |
| libdovi | 3.5.0-1 | MIT | https://github.com/quietvoid/dovi_tool/tree/main/dolby_vision | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libdovi-3.5.0-1.src.tar.zst) |
| libffi | 3.8.3-1 | MIT | https://sourceware.org/libffi | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libffi-3.8.3-1.src.tar.zst) |
| libgcc | 16.2.0-9 | GPL-3.0-or-later WITH GCC-exception-3.1 AND GFDL-1.3-or-later | https://gcc.gnu.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gcc-16.2.0-9.src.tar.zst) |
| libgme | 0.6.6-1 | LGPL-2.1-or-later | https://github.com/libgme/game-music-emu | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libgme-0.6.6-1.src.tar.zst) |
| libgomp | 16.2.0-9 | GPL-3.0-or-later WITH GCC-exception-3.1 AND GFDL-1.3-or-later | https://gcc.gnu.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gcc-16.2.0-9.src.tar.zst) |
| libiconv | 1.19.1-1 | LGPL-2.1-or-later; documentation:GPL-3.0-or-later | https://www.gnu.org/software/libiconv/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libiconv-1.19.1-1.src.tar.zst) |
| libidn2 | 2.3.8-5 | GPL-2.0-or-later; LGPL-3.0-or-later | https://www.gnu.org/software/libidn/#libidn2 | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libidn2-2.3.8-5.src.tar.zst) |
| libjpeg-turbo | 3.2.2-1 | custom:BSD-like | https://libjpeg-turbo.virtualgl.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libjpeg-turbo-3.2.2-1.src.tar.zst) |
| libjxl | 0.13.0-1 | BSD-3-Clause | https://jpeg.org/jpegxl/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libjxl-0.13.0-1.src.tar.zst) |
| liblc3 | 1.1.3-1 | Apache-2.0 | https://github.com/google/liblc3 | [source](https://repo.msys2.org/mingw/sources/mingw-w64-liblc3-1.1.3-1.src.tar.zst) |
| libmodplug | 0.8.9.2-1 | PublicDomain | https://modplug-xmms.sourceforge.io/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libmodplug-0.8.9.2-1.src.tar.zst) |
| libogg | 1.3.6-1 | BSD-3-Clause | https://xiph.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libogg-1.3.6-1.src.tar.zst) |
| libplacebo | 7.387.0-1 | LGPL2.1 | https://code.videolan.org/videolan/libplacebo | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libplacebo-7.387.0-1.src.tar.zst) |
| libplist | 2.9.1-1 | GPL-2.0-or-later AND LGPL-2.1-or-later | https://www.libimobiledevice.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libplist-2.9.1-1.src.tar.zst) |
| libpng | 1.6.59-2 | custom | http://www.libpng.org/pub/png/libpng.html | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libpng-1.6.59-2.src.tar.zst) |
| librsvg | 2.63.5-1 | LGPL-2.1-or-later | https://wiki.gnome.org/Projects/LibRsvg | [source](https://repo.msys2.org/mingw/sources/mingw-w64-librsvg-2.63.5-1.src.tar.zst) |
| libsoxr | 0.1.3-6 | LGPL-2.1-or-later | https://sourceforge.net/p/soxr/wiki/Home/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libsoxr-0.1.3-6.src.tar.zst) |
| libssh | 0.12.2-2 | LGPL-2.1-or-later | https://www.libssh.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libssh-0.12.2-2.src.tar.zst) |
| libstdc++ | 16.2.0-9 | GPL-3.0-or-later WITH GCC-exception-3.1 AND GFDL-1.3-or-later | https://gcc.gnu.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-gcc-16.2.0-9.src.tar.zst) |
| libtasn1 | 4.21.0-3 | GPL-3.0-or-later AND LGPL-2.1-or-later | https://www.gnu.org/software/libtasn1/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libtasn1-4.21.0-3.src.tar.zst) |
| libthai | 0.1.30-1 | LGPL-2.1-or-later | https://linux.thai.net/projects/libthai | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libthai-0.1.30-1.src.tar.zst) |
| libtheora | 1.2.0-2 | BSD-3-Clause | https://www.theora.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libtheora-1.2.0-2.src.tar.zst) |
| libtiff | 4.7.2-3 | MIT | https://libtiff.gitlab.io/libtiff/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libtiff-4.7.2-3.src.tar.zst) |
| libunibreak | 7.0-1 | Zlib | https://github.com/adah1972/libunibreak/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libunibreak-7.0-1.src.tar.zst) |
| libunistring | 1.5-1 | LGPL-3.0-or-later OR GPL-3.0-or-later | https://www.gnu.org/software/libunistring | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libunistring-1.5-1.src.tar.zst) |
| libva | 2.24.1-1 | MIT | https://intel.github.io/libva/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libva-2.24.1-1.src.tar.zst) |
| libvorbis | 1.3.7-3 | custom | https://xiph.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libvorbis-1.3.7-3.src.tar.zst) |
| libvpl | 2.17.0-1 | MIT | https://intel.github.io/libvpl | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libvpl-2.17.0-1.src.tar.zst) |
| libvpx | 1.17.0-1 | BSD-3-Clause | https://www.webmproject.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libvpx-1.17.0-1.src.tar.zst) |
| libwebp | 1.6.0-1 | BSD-3-Clause | https://developers.google.com/speed/webp/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libwebp-1.6.0-1.src.tar.zst) |
| libwinpthread | 14.0.0.r777.g38da246f8-2 | MIT AND BSD-3-Clause | https://www.mingw-w64.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-winpthreads-14.0.0.r777.g38da246f8-2.src.tar.zst) |
| libx264 | 0.165.r3222.b35605a-3 | custom | https://www.videolan.org/developers/x264.html | [source](https://repo.msys2.org/mingw/sources/mingw-w64-x264-0.165.r3222.b35605a-3.src.tar.zst) |
| libxml2 | 2.15.4-3 | MIT | https://gitlab.gnome.org/GNOME/libxml2/-/wikis/home | [source](https://repo.msys2.org/mingw/sources/mingw-w64-libxml2-2.15.4-3.src.tar.zst) |
| mpg123 | 1.34.1-1 | LGPL-2.1-or-later | https://www.mpg123.com/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-mpg123-1.34.1-1.src.tar.zst) |
| nettle | 4.0-1 | GPL-2.0-or-later; LGPL-3.0-or-later | https://www.lysator.liu.se/~nisse/nettle | [source](https://repo.msys2.org/mingw/sources/mingw-w64-nettle-4.0-1.src.tar.zst) |
| opencore-amr | 0.1.6-1 | Apache | https://opencore-amr.sourceforge.io/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-opencore-amr-0.1.6-1.src.tar.zst) |
| openjpeg2 | 2.5.4-2 | BSD-2-Clause | https://www.openjpeg.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-openjpeg2-2.5.4-2.src.tar.zst) |
| openssl | 4.1.1-3 | Apache-2.0 | https://openssl-library.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-openssl-4.1.1-3.src.tar.zst) |
| opus | 1.6.1-2 | BSD-3-Clause | https://www.opus-codec.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-opus-1.6.1-2.src.tar.zst) |
| orc | 0.4.44-1 | custom | https://gstreamer.freedesktop.org/projects/orc.html | [source](https://repo.msys2.org/mingw/sources/mingw-w64-orc-0.4.44-1.src.tar.zst) |
| p11-kit | 0.26.6-2 | BSD-3-Clause | https://p11-glue.freedesktop.org/p11-kit.html | [source](https://repo.msys2.org/mingw/sources/mingw-w64-p11-kit-0.26.6-2.src.tar.zst) |
| pango | 1.59.0-1 | LGPL-2.1 | https://www.pango.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-pango-1.59.0-1.src.tar.zst) |
| pcre2 | 10.50-2 | BSD-3-Clause | https://pcre.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-pcre2-10.50-2.src.tar.zst) |
| pixman | 0.46.4-3 | MIT | https://gitlab.freedesktop.org/pixman/pixman | [source](https://repo.msys2.org/mingw/sources/mingw-w64-pixman-0.46.4-3.src.tar.zst) |
| rav1e | 0.8.1-1 | BSD-2-Clause | https://github.com/xiph/rav1e/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-rav1e-0.8.1-1.src.tar.zst) |
| rtmpdump | 2.6-2 | GPL-2.0-or-later; LGPL-2.1-or-later | https://rtmpdump.mplayerhq.hu/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-rtmpdump-2.6-2.src.tar.zst) |
| shaderc | 2026.5-1 | Apache-2.0 | https://github.com/google/shaderc | [source](https://repo.msys2.org/mingw/sources/mingw-w64-shaderc-2026.5-1.src.tar.zst) |
| speex | 1.2.1-1 | BSD | https://speex.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-speex-1.2.1-1.src.tar.zst) |
| spirv-cross | 1~1.4.370.0-1 | Apache-2.0 | https://github.com/KhronosGroup/SPIRV-Cross/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-spirv-cross-1~1.4.370.0-1.src.tar.zst) |
| srt | 1.5.7-2 | MPL-2.0 | https://www.srtalliance.org/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-srt-1.5.7-2.src.tar.zst) |
| svt-av1 | 4.3.1-1 | BSD-3-Clause-Clear | https://github.com/AOMediaCodec/SVT-AV1 | [source](https://repo.msys2.org/mingw/sources/mingw-w64-svt-av1-4.3.1-1.src.tar.zst) |
| vid.stab | 1.1.2-1 | GPL-2.0-or-later | http://public.hronopik.de/vid.stab | [source](https://repo.msys2.org/mingw/sources/mingw-w64-vid.stab-1.1.2-1.src.tar.zst) |
| whisper.cpp | 1~1.9.6.r305.gc331e9ca3-1 | MIT | https://github.com/ggml-org/whisper.cpp | [source](https://repo.msys2.org/mingw/sources/mingw-w64-whisper.cpp-1~1.9.6.r305.gc331e9ca3-1.src.tar.zst) |
| x265 | 4.4-1 | GPL | https://www.x265.org | [source](https://repo.msys2.org/mingw/sources/mingw-w64-x265-4.4-1.src.tar.zst) |
| xvidcore | 1.3.7-5 | GPL | https://www.xvid.com/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-xvidcore-1.3.7-5.src.tar.zst) |
| xz | 5.8.5-1 | 0BSD AND LGPL-2.1-or-later AND GPL-2.0-or-later | https://tukaani.org/xz | [source](https://repo.msys2.org/mingw/sources/mingw-w64-xz-5.8.5-1.src.tar.zst) |
| zimg | 3.0.6-3 | WTFPL | https://github.com/sekrit-twc/zimg | [source](https://repo.msys2.org/mingw/sources/mingw-w64-zimg-3.0.6-3.src.tar.zst) |
| zlib | 1.4-3 | Zlib | https://www.zlib.net/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-zlib-1.4-3.src.tar.zst) |
| zstd | 1.6.0-1 | BSD-3-Clause OR GPL-2.0-or-later | https://facebook.github.io/zstd/ | [source](https://repo.msys2.org/mingw/sources/mingw-w64-zstd-1.6.0-1.src.tar.zst) |
| zvbi | 0.2.47-1 | GPL-2.0-or-later AND BSD-2-Clause AND LGPL-2.1-or-later AND MIT | http://zapping.sourceforge.net/cgi-bin/view/ZVBI/WebHome | [source](https://repo.msys2.org/mingw/sources/mingw-w64-zvbi-0.2.47-1.src.tar.zst) |

## Mesin Android (folder `scrcpy`)

Diambil apa adanya dari rilis resmi [scrcpy 5.2](https://github.com/Genymobile/scrcpy/releases/tag/v5.2). Versi pustakanya diambil dari skrip build scrcpy 5.2.

| Komponen | Versi | Lisensi | Situs | Source |
|---|---|---|---|---|
| scrcpy dan scrcpy-server | 5.2 | Apache-2.0 | https://github.com/Genymobile/scrcpy | [source](https://github.com/Genymobile/scrcpy/archive/refs/tags/v5.2.tar.gz) |
| SDL | 3.4.22 | Zlib | https://www.libsdl.org | [source](https://github.com/libsdl-org/SDL/archive/refs/tags/release-3.4.22.tar.gz) |
| FFmpeg | 9.1 | LGPL-2.1-or-later | https://ffmpeg.org | [source](https://ffmpeg.org/releases/ffmpeg-9.1.tar.xz) |
| dav1d | 1.5.5 | BSD-2-Clause | https://code.videolan.org/videolan/dav1d | [source](https://downloads.videolan.org/pub/videolan/dav1d/1.5.5/dav1d-1.5.5.tar.xz) |
| libusb | 1.0.30 | LGPL-2.1-or-later | https://libusb.info | [source](https://github.com/libusb/libusb/archive/refs/tags/v1.0.30.tar.gz) |
| adb, AdbWinApi, AdbWinUsbApi (Android SDK Platform-Tools) | 37.0.4 | Apache-2.0, ditambah lisensi di [NOTICE](licenses/android-platform-tools-NOTICE.txt) | https://developer.android.com/tools/releases/platform-tools | [source](https://android.googlesource.com/platform/packages/modules/adb/) |

## Aplikasi djendela

| Komponen | Versi | Lisensi | Situs | Source |
|---|---|---|---|---|
| .NET Runtime dan WPF (Windows Desktop Runtime) | 10.0.16 | MIT, ditambah komponen di `licenses\dotnet-ThirdPartyNotices.txt` | https://dotnet.microsoft.com | [runtime](https://github.com/dotnet/runtime/tree/v10.0.16), [WPF](https://github.com/dotnet/wpf/tree/v10.0.16) |

Installer dibuat dengan [Inno Setup](https://jrsoftware.org/isinfo.php).

## Merek dagang

djendela tidak dibuat, didukung, atau disponsori oleh Apple, Google, maupun Microsoft. iPhone dan AirPlay adalah merek dagang Apple Inc. Android adalah merek dagang Google LLC. Windows adalah merek dagang Microsoft. Nama-nama itu cuma dipakai untuk menjelaskan fungsi djendela.
