#!/usr/bin/env bash
# Build mesin UxPlay untuk djendela. Source UxPlay tidak diubah;
# djendela hanya menambahkan manifest Windows (uxplay.manifest) saat linking.
#
# Jalankan dari terminal MSYS2 UCRT64:
#   ./build-engine.sh <folder-kerja> <folder-hasil> <path-dnssd.dll>
set -euo pipefail

UXPLAY_VERSION=1.73.7
UXPLAY_SHA256=65feb8732de666a7161a9e562aa603a7f5fe0ebb890c2a30c5e1a9c85c76309f
MDNS_TAG=mDNSResponder-2881
DNSSD_H_SHA256=5d0ca50f207f6eb02e09d743f9b65d2ade65e8f81862dcd3703845b4fe87a9c1

HERE="$(cd "$(dirname "$0")" && pwd)"
[ $# -eq 3 ] || { echo "Pakai: $0 <folder-kerja> <folder-hasil> <path-dnssd.dll>" >&2; exit 2; }
[ "${MSYSTEM:-}" = UCRT64 ] || { echo "Jalankan dari terminal MSYS2 UCRT64." >&2; exit 2; }
mkdir -p "$1" "$2"
WORK="$(cd "$1" && pwd)"; OUT="$(cd "$2" && pwd)"; DNSSD_DLL="$(realpath "$3")"
[ -f "$DNSSD_DLL" ] || { echo "dnssd.dll tidak ada: $DNSSD_DLL" >&2; exit 1; }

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
(cd "$HERE" && windres uxplay.rc -O coff -o "$WORK/manifest.o")

echo "== 3. Build"
export BONJOUR_SDK_HOME="$(cygpath -m "$WORK/sdk")"
cmake -G Ninja -S "UxPlay-$UXPLAY_VERSION" -B build -DCMAKE_BUILD_TYPE=Release -DNO_MARCH_NATIVE=ON \
  -DCMAKE_EXE_LINKER_FLAGS="\"$(cygpath -m "$WORK/manifest.o")\""
cmake --build build

echo "== 4. Kumpulkan file yang dibutuhkan"
PLUGINS="app audioconvert audioresample autodetect coreelements d3d11 d3d12 level libav playback videoconvertscale videoparsersbad volume wasapi2"
STAGE="$WORK/stage"; mkdir -p "$STAGE/lib/gstreamer-1.0"
cp build/uxplay.exe "$STAGE/"; cp "$DNSSD_DLL" "$STAGE/dnssd.dll"
for p in $PLUGINS; do cp "/ucrt64/lib/gstreamer-1.0/libgst$p.dll" "$STAGE/lib/gstreamer-1.0/"; done
{ ldd build/uxplay.exe; for p in $PLUGINS; do ldd "/ucrt64/lib/gstreamer-1.0/libgst$p.dll"; done; } \
  | awk '$3 ~ /^\/ucrt64\/bin\// {print $3}' | sort -u > dlls.txt
xargs -a dlls.txt cp -t "$STAGE/"
# Catatan paket asal tiap DLL, bahan untuk THIRD_PARTY_NOTICES.md
{ xargs -a dlls.txt pacman -Qqo; for p in $PLUGINS; do pacman -Qqo "/ucrt64/lib/gstreamer-1.0/libgst$p.dll"; done; } \
  | sort -u | xargs pacman -Q > "$STAGE/packages.txt"
cp "UxPlay-$UXPLAY_VERSION/LICENSE" "$STAGE/LICENSE-UxPlay.txt"
cp -r "$STAGE/." "$OUT/"
echo "Selesai: $OUT/uxplay.exe"
