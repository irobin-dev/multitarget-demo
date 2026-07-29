# Multi-Targeted NuGet Package — Design

**Date:** 2026-07-30
**Status:** Approved

## Goal

Learn how a single NuGet package serves two .NET versions, where each version gets
different code, and how consumers resolve the right one. Everything runs locally —
no nuget.org, no CI, no cloud.

## What we are teaching

Three distinct techniques, all in one package:

| # | Technique | Where it lives | What it proves |
|---|-----------|----------------|----------------|
| 1 | Same API, different impl via `#if` | `Greeter.cs` | Consumer code identical; behavior differs |
| 2 | Same API, different impl via separate files | `Platform/PlatformInfo.*.cs` | Divergence without `#if` clutter |
| 3 | API that exists **only** on net10.0 | `FastProcessor.cs` | Hard compile-time boundary |

Technique 3 is gated on `System.Threading.Lock`, a BCL type introduced in .NET 9.
The gate is therefore real, not artificial: the net8.0 build genuinely cannot
compile that code.

## Layout

```
multitarget-demo/
├── global.json                 SDK pin (10.0.302, rollForward latestFeature)
├── nuget.config                registers ./local-feed, isolates package cache
├── Directory.Build.props       shared build settings for every project
├── Directory.Packages.props    central package version management
├── MultiTargetDemo.slnx        new XML solution format, default in the .NET 10 SDK
├── local-feed/                 the "released" .nupkg + .snupkg land here
├── src/MultiTargetDemo.Library/    net8.0;net10.0 — the package
├── tests/MultiTargetDemo.Library.Tests/  net8.0;net10.0 — runs per TFM
└── samples/
    ├── ConsoleApp.Net8/        net8.0,  PackageReference
    └── ConsoleApp.Net10/       net10.0, PackageReference
```

## Key decisions

**Consumers use PackageReference, not ProjectReference.** A ProjectReference would
exercise project-to-project linking, which resolves differently and would not
demonstrate NuGet's TFM asset selection. The samples are deliberately outside the
solution's build graph for the library.

**Tests multi-target too.** `dotnet test` runs the suite twice, once per TFM, so
per-TFM behavior is asserted rather than assumed. Assertions for the net10-only
type are themselves `#if`-gated.

**Package cache is redirected to `./.nuget-packages`** via `nuget.config`. NuGet
caches by package ID + version, so re-packing `1.0.0` after a code edit otherwise
serves a stale DLL with no warning. A local cache directory makes the reset cheap
and keeps the demo from polluting the user's global cache.

## Production-grade baseline

Deterministic builds, `TreatWarningsAsErrors`, nullable reference types, .NET
analyzers at latest, generated XML documentation, symbol packages (`.snupkg`),
packed README, and full package metadata (license expression, description, tags).

## Verification

`./demo.sh` runs the whole loop: clean → build → test both TFMs → pack → inspect
the `.nupkg` contents → restore both samples → run both → show the net8 compile
error for the net10-only API.

Success means: both apps print which implementation executed and the assembly's
`TargetFrameworkAttribute`; the `.nupkg` shows `lib/net8.0/` and `lib/net10.0/`;
the net8 app fails to compile against `FastProcessor` with a real CS0117.
