"""Verify the WAV assets in Windows, Android, and iOS packages."""

import argparse
import hashlib
from pathlib import Path
import wave
from zipfile import ZIP_STORED, ZipFile


CLIPS = (
    "bmove.wav", "capture.wav", "castle.wav", "check.wav",
    "draw.wav", "mate.wav", "promo.wav", "wmove.wav",
)


def read_source():
    folder = Path(__file__).resolve().parents[2] / "sounds"
    assets = {}
    for clip in CLIPS:
        path = folder / clip
        with wave.open(str(path)) as audio:
            if (audio.getnchannels(), audio.getsampwidth(), audio.getframerate(), audio.getcomptype()) != (1, 2, 22050, "NONE"):
                raise ValueError(f"{clip} must be 16-bit mono PCM at 22,050 Hz.")
            frames = audio.getnframes()
            if frames == 0 or len(audio.readframes(frames)) != frames * 2:
                raise ValueError(f"{clip} is empty or truncated.")
        assets[clip] = path.read_bytes()

    return assets


def check_folder(folder, assets, platform):
    for clip, data in assets.items():
        if (folder / "sounds" / clip).read_bytes() != data:
            raise ValueError(f"{platform} copy differs from source: {clip}")
    print(f"{platform}: all eight packaged WAV files match the source.")


def check_android(path, assets):
    with ZipFile(path) as apk:
        for clip, data in assets.items():
            entry = apk.getinfo(f"assets/sounds/{clip}")
            if entry.compress_type != ZIP_STORED:
                raise ValueError(f"Android asset must be uncompressed for OpenFd: {entry.filename}")
            if apk.read(entry) != data:
                raise ValueError(f"Android copy differs from source: {clip}")
    print("Android: all eight WAV files match the source and are stored uncompressed.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--windows", type=Path, help="Windows publish directory")
    parser.add_argument("--android", type=Path, help="Path to the Android APK")
    parser.add_argument("--ios", type=Path, help="Path to the iOS .app bundle")
    args = parser.parse_args()
    assets = read_source()
    for clip, data in assets.items():
        print(f"{hashlib.sha256(data).hexdigest()}  {clip}")
    if args.windows is not None:
        check_folder(args.windows, assets, "Windows")
    if args.android is not None:
        check_android(args.android, assets)
    if args.ios is not None:
        check_folder(args.ios, assets, "iOS")


if __name__ == "__main__":
    main()
