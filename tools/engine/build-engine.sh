#!/usr/bin/env bash
# Build mesin UxPlay untuk djendela. Source UxPlay tidak diubah;
# djendela hanya menambahkan manifest Windows (uxplay.manifest) saat linking.
#
# Jalankan dari terminal MSYS2 UCRT64:
#   ./build-engine.sh <folder-kerja> <folder-hasil>
set -euo pipefail

UXPLAY_VERSION=1.73.7
UXPLAY_SHA256=65feb8732de666a7161a9e562aa603a7f5fe0ebb890c2a30c5e1a9c85c76309f
MDNS_TAG=mDNSResponder-2881
DNSSD_H_SHA256=5d0ca50f207f6eb02e09d743f9b65d2ade65e8f81862dcd3703845b4fe87a9c1

HERE="$(cd "$(dirname "$0")" && pwd)"
[ $# -eq 2 ] || { echo "Pakai: $0 <folder-kerja> <folder-hasil>" >&2; exit 2; }
[ "${MSYSTEM:-}" = UCRT64 ] || { echo "Jalankan dari terminal MSYS2 UCRT64." >&2; exit 2; }
mkdir -p "$1" "$2"
WORK="$(cd "$1" && pwd)"; OUT="$(cd "$2" && pwd)"

echo "== 1. Ambil source"
cd "$WORK"
[ -f uxplay.tar.gz ] || curl -fsSL -o uxplay.tar.gz "https://codeload.github.com/FDH2/UxPlay/tar.gz/refs/tags/v$UXPLAY_VERSION"
echo "$UXPLAY_SHA256  uxplay.tar.gz" | sha256sum -c -
mkdir -p sdk/Include sdk/Lib/x64
[ -f sdk/Include/dns_sd.h ] || curl -fsSL -o sdk/Include/dns_sd.h \
  "https://raw.githubusercontent.com/apple-oss-distributions/mDNSResponder/rel/$MDNS_TAG/mDNSShared/dns_sd.h"
echo "$DNSSD_H_SHA256  sdk/Include/dns_sd.h" | sha256sum -c -
[ -d "UxPlay-$UXPLAY_VERSION" ] || tar xzf uxplay.tar.gz

echo "== 2. Siapkan dnssd dan manifest"
cat > dnssd.def <<'DEF'
LIBRARY dnssd.dll
EXPORTS
DNSServiceRegister
DNSServiceRefDeallocate
TXTRecordCreate
TXTRecordSetValue
TXTRecordGetLength
TXTRecordGetBytesPtr
TXTRecordDeallocate
DEF
dlltool -d dnssd.def -l sdk/Lib/x64/dnssd.lib
# dnssd.dll buatan djendela: meneruskan ke mDNS bawaan Windows, jadi Bonjour tidak diperlukan.
gcc -O2 -Wall -Wextra -Werror -s -shared -static-libgcc -o dnssd.dll "$HERE/dnssd.c" -ldnsapi -lws2_32
(cd "$HERE" && windres uxplay.rc -O coff -o "$WORK/manifest.o")

echo "== 3. Build"
# Tanpa ini, path folder kerja (termasuk nama user Windows) ikut tersimpan di uxplay.exe.
PREFIX_MAP="-ffile-prefix-map=$(cygpath -m "$WORK")=. -ffile-prefix-map=$WORK=."
export CFLAGS="$PREFIX_MAP" CXXFLAGS="$PREFIX_MAP"
export BONJOUR_SDK_HOME="$(cygpath -m "$WORK/sdk")"
rm -rf build
cmake -G Ninja -S "UxPlay-$UXPLAY_VERSION" -B build -DCMAKE_BUILD_TYPE=Release -DNO_MARCH_NATIVE=ON \
  -DCMAKE_EXE_LINKER_FLAGS="\"$(cygpath -m "$WORK/manifest.o")\""
cmake --build build
if grep -qaF -e "$(cygpath -m "$WORK")" -e "$(cygpath -w "$WORK")" build/uxplay.exe; then
  echo "uxplay.exe masih menyimpan path folder kerja." >&2; exit 1
fi

echo "== 4. Kumpulkan file yang dibutuhkan"
PLUGINS="app audioconvert audioresample autodetect coreelements d3d11 d3d12 level libav playback videoconvertscale videoparsersbad volume wasapi2"
STAGE="$WORK/stage"; mkdir -p "$STAGE/lib/gstreamer-1.0"
cp build/uxplay.exe "$STAGE/"; cp dnssd.dll "$STAGE/"
for p in $PLUGINS; do cp "/ucrt64/lib/gstreamer-1.0/libgst$p.dll" "$STAGE/lib/gstreamer-1.0/"; done
{ ldd build/uxplay.exe; for p in $PLUGINS; do ldd "/ucrt64/lib/gstreamer-1.0/libgst$p.dll"; done; } \
  | awk '$3 ~ /^\/ucrt64\/bin\// {print $3}' | sort -u > dlls.txt
xargs -a dlls.txt cp -t "$STAGE/"
# Catatan paket asal tiap DLL, bahan untuk THIRD_PARTY_NOTICES.md
{ xargs -a dlls.txt pacman -Qqo; for p in $PLUGINS; do pacman -Qqo "/ucrt64/lib/gstreamer-1.0/libgst$p.dll"; done; } \
  | sort -u | xargs pacman -Q > "$STAGE/packages.txt"
cp "UxPlay-$UXPLAY_VERSION/LICENSE" "$STAGE/LICENSE-UxPlay.txt"

echo "== 5. Kumpulkan lisensi"
mkdir -p "$STAGE/licenses"
echo "| Komponen | Versi | Lisensi | Situs | Source |" > "$STAGE/packages.md"
echo "|---|---|---|---|---|" >> "$STAGE/packages.md"
while read -r pkg version; do
  desc="/var/lib/pacman/local/$pkg-$version/desc"
  field() { awk -v key="%$1%" '$0==key {on=1; next} /^$/ {on=0} on' "$desc" | paste -sd ';' | sed 's/;/; /g'; }
  short="${pkg#mingw-w64-ucrt-x86_64-}"
  source="$(field BASE)-${version/:/\~}.src.tar.zst"
  echo "| $short | $version | $(field LICENSE | sed 's/spdx://g') | $(field URL) | [source](https://repo.msys2.org/mingw/sources/$source) |" >> "$STAGE/packages.md"
  # Teks lisensi bisa ada di paket ini atau di paket induknya.
  for dir in "/ucrt64/share/licenses/$short" "/ucrt64/share/licenses/$(field BASE | sed 's/^mingw-w64-//')"; do
    [ -d "$dir" ] && { mkdir -p "$STAGE/licenses/$short"; cp -rL "$dir/." "$STAGE/licenses/$short/"; break; }
  done
done < "$STAGE/packages.txt"
cp -r "$STAGE/." "$OUT/"
echo "Selesai: $OUT/uxplay.exe"
