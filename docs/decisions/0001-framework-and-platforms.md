# 0001 — Framework and platform scope

**Status** Accepted, 2026-12-07

Use stable .NET 11 SDK `11.0.100` and C# 15 with exact SDK pinning. Use Avalonia 12 for the shared presentation, and distinct Windows desktop and Android startup projects. Validate Android continuously while Windows leads UX development. Keep iOS portable through the shared modules and add its host in a later milestone. Minimum release operating-system versions require device validation.

Use `.slnx`, central NuGet package management, nullable reference types, CommunityToolkit.Mvvm and xUnit.net v3. Record proven build and startup results in the [roadmap](../Roadmap.md).
