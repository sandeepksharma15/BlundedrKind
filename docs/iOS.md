# iOS build and verification

The iPhone and iPad development host opens the shared board, local profiles, analysis board, and training. Games and appearance settings are saved in the app’s Application Support directory. The iOS host includes gameplay audio using the same cues and mute setting as Windows and Android.

In **New game**, choose **Play against a local engine** and select **BlunderKind** as the opponent. It runs offline and supports standard chess, Chess960, and valid custom positions. Saved games retain the opponent and move history. BlunderKind uses a short search and provides one playing strength.

## Build for Simulator

On macOS, install the .NET SDK pinned in `global.json` and the Xcode version required by its iOS workload. Install an iOS Simulator runtime in Xcode and boot an iPhone or iPad simulator. Use `iossimulator-arm64` on Apple silicon and `iossimulator-x64` on an Intel Mac.

```sh
dotnet workload restore src/BlunderKind.iOS/BlunderKind.iOS.csproj
dotnet build src/BlunderKind.iOS/BlunderKind.iOS.csproj -p:RuntimeIdentifier=iossimulator-arm64
xcrun simctl install booted src/BlunderKind.iOS/bin/Debug/net11.0-ios/iossimulator-arm64/BlunderKind.iOS.app
xcrun simctl launch booted org.blunderkind.app
```

The iOS project is built directly so it can use Apple’s workload independently of the Windows and Android solution. A physical device build uses `ios-arm64` and requires a development signing identity and provisioning profile. The project uses iOS 15 as its development deployment target. Confirm the actual supported version and distribution identity on Apple hardware before release.

## Platform checks

- Launch on iPhone and iPad. Rotate between portrait and landscape and check that the board and controls clear the system bars.
- Start a timed local game, play a move, then background the app. Confirm the clock resumes without charging background time.
- Terminate and relaunch the app. Confirm **Continue previous game** restores the board, move history, and paused clock. Confirm profiles and appearance settings survive the restart.
- Start a game against the built-in opponent, play both colors in separate games, and resume one after relaunch. Repeat with Chess960 and a custom position. Background the app during a computer turn and verify it resumes the search when active.
- Open a lesson and an analysis study. Confirm the shared assets load and board interaction works by touch.
- Verify the eight cues and saved mute. On a physical device, check silent mode, confirm cues mix with other audio, and make a move after returning from the background. [Gameplay audio checks](GameplayAudio.md)
- Repeat local play and save/resume on a physical device.

The Linux development environment can compile the host source against the Apple and Avalonia reference assemblies. Native bundling, signing, and Simulator or device behavior require the Apple toolchain.
