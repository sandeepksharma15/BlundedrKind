#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 4 ]]; then
    echo "Usage: bash Build-BerserkAndroid.sh <source.tar.gz> <network> <linux-ndk-root> <output-dir>" >&2
    exit 2
fi

archive=$(realpath "$1")
network=$(realpath "$2")
ndk_bin=$(realpath "$3")/toolchains/llvm/prebuilt/linux-x86_64/bin
output=$(realpath -m "$4")
workspace=$(mktemp -d)
trap 'rm -rf -- "$workspace"' EXIT

tar -xzf "$archive" --strip-components=1 -C "$workspace"
cd "$workspace/src"
network_name=berserk-9b84c340af7e.nn
cp "$network" "$network_name"
sha256sum -c <<< "9b84c340af7e45f6e07f0046235ccb327f4ae0840c8ee2c4b97b99121e5c5084  $network_name"

for abi in x86_64 arm64-v8a; do
    flags=()
    case "$abi" in
        x86_64) target=x86_64-linux-android29; flags=(-mpopcnt) ;;
        arm64-v8a) target=aarch64-linux-android29 ;;
    esac
    mkdir -p "$output/$abi"
    binary="$output/$abi/libberserk.so"
    "$ndk_bin/$target-clang" -std=gnu11 -O3 -DNDEBUG -DVERSION='"14"' "-DEVALFILE=\"$network_name\"" \
        "${flags[@]}" ./*.c nn/accumulator.c nn/evaluate.c pyrrhic/tbprobe.c -pthread -lm \
        -static -Wl,-z,max-page-size=16384 -o "$binary"
    "$ndk_bin/llvm-strip" "$binary"
    "$ndk_bin/llvm-readelf" -lW "$binary" | awk '/LOAD/ { print; if ($NF != "0x4000") exit 1 }'
    sha256sum "$binary"
done
