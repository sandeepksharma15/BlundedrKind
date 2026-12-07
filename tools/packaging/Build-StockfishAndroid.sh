#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 3 || $# -gt 4 ]]; then
    echo "Usage: bash Build-StockfishAndroid.sh <source.tar.gz> <linux-ndk-root> <output-dir> [cached-nnue]" >&2
    exit 2
fi

source_archive=$(realpath "$1")
ndk_root=$(realpath "$2")
output=$(realpath -m "$3")
network=
if [[ $# -eq 4 ]]; then
    network=$(realpath "$4")
fi

ndk_bin="$ndk_root/toolchains/llvm/prebuilt/linux-x86_64/bin"
export PATH="$ndk_bin:$PATH"

workspace=$(mktemp -d)
trap 'rm -rf -- "$workspace"' EXIT
for abi in x86_64 arm64-v8a; do
    case "$abi" in
        x86_64) arch=x86-64 ;;
        arm64-v8a) arch=armv8 ;;
    esac

    checkout="$workspace/$abi"
    mkdir -p "$checkout" "$output/$abi"
    tar -xzf "$source_archive" --strip-components=1 -C "$checkout"
    (
        cd "$checkout/src"
        if [[ -n "$network" ]]; then
            cp "$network" .
        fi

        make net
        LDFLAGS="-static -Wl,-z,max-page-size=16384 -Wno-unused-command-line-argument" \
            make -j6 build ARCH="$arch" COMP=ndk
        llvm-strip stockfish
        cp stockfish "$output/$abi/libstockfish.so"
        llvm-readelf -lW stockfish | awk '/LOAD/ { print; if ($NF != "0x4000") exit 1 }'
        sha256sum "$output/$abi/libstockfish.so"
    )
done
