# Multi-Targeted NuGet Package — Local Demo

One NuGet package. One version. Two target frameworks. **Different code executes
depending on which .NET version consumes it.**

Everything runs on your machine — the package is "released" to a folder-based feed,
not nuget.org.

```bash
./demo.sh
```

That single command runs the whole loop: test both TFMs → pack → inspect the
`.nupkg` → install into two console apps → run both → prove the compile-time
boundary is real.

### The three docs

| Doc | What it's for |
|---|---|
| **README.md** (you are here) | Quick technical reference for this repo |
| **[HOW-IT-WORKS.md](HOW-IT-WORKS.md)** | Plain-language tour of **every file here** — what it does, why it exists, who decides what. **Start here if you're new.** |
| **[NUGET-GUIDE.md](NUGET-GUIDE.md)** | **NuGet and TFMs in general.** TFM grammar and the full framework table, preprocessor symbols, `.nupkg` anatomy, how NuGet picks a DLL, every pack setting, dependencies, versioning, symbols/SourceLink, publishing to nuget.org, an error catalog, and a from-absolute-zero worked example. |

---

## The mechanism, in one picture

```
MultiTargetDemo.Library.1.0.0.nupkg
├── lib/
│   ├── net8.0/                          ← ConsoleApp.Net8 gets this one
│   │   └── MultiTargetDemo.Library.dll     (no FastProcessor inside)
│   └── net10.0/                         ← ConsoleApp.Net10 gets this one
│       └── MultiTargetDemo.Library.dll     (FastProcessor included)
└── MultiTargetDemo.Library.nuspec
```

NuGet compares each `lib/` folder name against the consuming project's
`<TargetFramework>` and references the best match. That is the entire trick. Every
technique below is just a way of making those two DLLs differ.

The one line in the library that starts it all:

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```

Plural. MSBuild builds the project once per value.

---

## Three techniques, three files

### 1. Same API, different implementation — inline `#if`

**[src/MultiTargetDemo.Library/Greeter.cs](src/MultiTargetDemo.Library/Greeter.cs)**

```csharp
public static string Describe(string name)
{
#if NET10_0_OR_GREATER
    return $"[net10.0] Hello, {name}! ...";
#elif NET8_0
    return $"[net8.0]  Hello, {name}! ...";
#else
#error Unsupported target framework.
#endif
}
```

The signature is identical on both TFMs, so consuming code compiles unchanged
against either. Only runtime behavior differs.

The `#else #error` arm matters: add a TFM to `<TargetFrameworks>` and forget this
method, and the build fails loudly instead of silently picking a wrong branch.

Use this when the divergence is a few lines. Past that, it turns into noise.

**Which symbols are defined?** The SDK generates them from the TFM automatically:
`NET8_0`, `NET8_0_OR_GREATER`, `NET10_0`, `NET10_0_OR_GREATER`, `NET`,
`NETCOREAPP`. Prefer `_OR_GREATER` for "this and everything newer" — plain `NET8_0`
means *exactly* net8.0 and will silently stop matching when you add net12.0.

### 2. Same API, different implementation — separate files

**Contract:** [Platform/PlatformInfo.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.cs)
**Implementations:** [PlatformInfo.net8.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.net8.cs) · [PlatformInfo.net10.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.net10.cs)

No `#if` anywhere. The `.csproj` decides which file compiles:

```xml
<ItemGroup>
  <Compile Remove="Platform/PlatformInfo.net8.cs" />
  <Compile Remove="Platform/PlatformInfo.net10.cs" />
</ItemGroup>

<ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
  <Compile Include="Platform/PlatformInfo.net8.cs" />
</ItemGroup>

<ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
  <Compile Include="Platform/PlatformInfo.net10.cs" />
</ItemGroup>
```

The `Remove` first is necessary: the SDK globs `**/*.cs` by default, so without it
both files would compile into both targets and collide.

The contract file declares the method `partial`:

```csharp
public static partial class PlatformInfo
{
    /// <summary>XML docs live here, once.</summary>
    public static partial PlatformReport Report();
}
```

That's the safety net — **add a TFM and forget to write its implementation file,
and you get a compile error**, not a silent fallback. Worth the extra file.

### 3. API that exists only on the newer framework

**[src/MultiTargetDemo.Library/FastProcessor.cs](src/MultiTargetDemo.Library/FastProcessor.cs)** — the whole file is wrapped in `#if NET10_0_OR_GREATER`.

```csharp
private readonly Lock _gate = new();   // System.Threading.Lock — .NET 9+
```

This gate is **not artificial**. `System.Threading.Lock` did not exist before
.NET 9, so this code genuinely cannot compile for net8.0. That's the real reason
multi-targeted packages grow uneven API surfaces: the newer framework offers
primitives the older one lacks, and rather than deny them to everyone, you ship
them to the targets that can use them.

A net8.0 consumer touching `FastProcessor` gets:

```
error CS0246: The type or namespace name 'FastProcessor' could not be found
```

`demo.sh` step 7 uncomments those lines and shows you the real error, then puts the
file back.

---

## What the two consumers prove

Both apps reference **the same package at the same version**. The only difference
between them is one line of `.csproj`:

| | ConsoleApp.Net8 | ConsoleApp.Net10 |
|---|---|---|
| `<TargetFramework>` | `net8.0` | `net10.0` |
| DLL resolved | `lib/net8.0/` | `lib/net10.0/` |
| `Greeter.Describe` | `[net8.0] ... NET8_0 branch` | `[net10.0] ... NET10_0_OR_GREATER branch` |
| `PlatformInfo.Report` | from `PlatformInfo.net8.cs` | from `PlatformInfo.net10.cs` |
| `FastProcessor` | **CS0246** | works |

Each app prints `typeof(Greeter).Assembly` and its `TargetFrameworkAttribute` at
startup, so you see which physical DLL was resolved rather than taking it on faith.

> The samples deliberately use **`PackageReference`, not `ProjectReference`**. A
> ProjectReference bypasses NuGet's asset selection entirely — it would prove
> nothing. The tests use a ProjectReference, because that's the right tool there.

---

## Releasing locally

`nuget.config` registers the folder as a source, and the library's `.csproj` sets
`PackageOutputPath` to point at it. So packing *is* publishing:

```bash
dotnet pack src/MultiTargetDemo.Library -c Release    # lands in ./local-feed
dotnet add samples/ConsoleApp.Net8 package MultiTargetDemo.Library --version 1.0.0
```

### The trap that costs everyone an hour

**NuGet caches extracted packages by ID + version.** Re-pack `1.0.0` after editing
the library and the consumer keeps using the *old* DLL — silently, no warning, no
error. You'll swear your code changes aren't taking effect.

Three ways out, in order of preference:

1. **Bump the version every pack.** What real releases do. `-p:Version=1.0.1`.
2. **Delete the cache entry.** What `demo.sh` does:
   `rm -rf .nuget-packages/multitargetdemo.library`
3. `dotnet nuget locals all --clear` — the sledgehammer; nukes every package on the
   machine and forces a full re-download.

This repo redirects the cache to `./.nuget-packages` via `nuget.config`, so option
2 is cheap and your global cache stays clean.

---

## Layout

```
├── MultiTargetDemo.slnx         XML solution format — the .NET 10 SDK's default
├── global.json                  SDK pin (10.0.302)
├── nuget.config                 local feed + redirected package cache
├── local-feed/                  where `dotnet pack` drops the .nupkg  ← the "release"
├── .nuget-packages/             where consumers EXTRACT it — hidden; `ls -a` to see
├── Directory.Build.props        shared settings: nullable, analyzers, warnings-as-errors
├── Directory.Packages.props     central package version management
├── demo.sh                      the whole loop, end to end
├── src/MultiTargetDemo.Library/     net8.0;net10.0 — the package
├── tests/…Tests/                    net8.0;net10.0 — suite runs once per TFM
└── samples/
    ├── ConsoleApp.Net8/         net8.0,  PackageReference
    └── ConsoleApp.Net10/        net10.0, PackageReference
```

Tests multi-target too, so `dotnet test` runs everything twice. The net10.0 run has
**6 tests**, the net8.0 run has **3** — the extra three cover `FastProcessor`, and
are themselves `#if`-gated. That asymmetry in the test count is the API difference
made visible.

---

## Production-grade settings worth stealing

Set once in `Directory.Build.props` / the library `.csproj`, applied everywhere:

| Setting | Why |
|---|---|
| `TreatWarningsAsErrors` | warnings rot; this stops it on day one |
| `Nullable` | null-state analysis across both TFMs |
| `EnableNETAnalyzers` + `AnalysisMode=Recommended` | catches API-design mistakes pre-publish |
| `GenerateDocumentationFile` | ships `.xml` per TFM → IntelliSense for consumers |
| `DebugType=embedded` + `EmbedAllSources` | consumers get real source on F12, not decompiled IL |
| `Deterministic` | same source → byte-identical assembly |
| `PackageReadmeFile` | README renders on the package page |
| `ManagePackageVersionsCentrally` | one file to audit and bump versions |

The symbol setting is deliberately **not** the usual `IncludeSymbols` +
`SymbolPackageFormat=snupkg`. That pair puts the pdb in a separate `.snupkg`, which
only nuget.org serves — a folder feed never hands it to `restore`, so consumers get a
pdb-less dll and F12 lands in decompiled IL. `DebugType=embedded` folds the pdb into
the dll and `EmbedAllSources` folds the `.cs` text into the pdb, so both ride along
inside `lib/<tfm>/` with no symbol server involved.

`tests/.editorconfig` scopes a CA1707 suppression to the test tree only, so
`Method_Scenario_Expectation` test names are allowed while the **library** is still
held to the naming rule. Suppress narrowly, never at the root.

---

## Adding a third target framework

The design makes this a checklist rather than a hunt:

1. Add it to `<TargetFrameworks>` in the library `.csproj`.
2. Add a `<Compile Include>` condition + a new `PlatformInfo.netX.cs`
   → *otherwise: compile error, because `Report()` is `partial`.*
3. Add a branch to `Greeter.Describe`
   → *otherwise: compile error, from the `#else #error`.*
4. Decide whether `FastProcessor`'s `#if` should cover it.
5. Add the TFM to the test project and run.

Steps 2 and 3 fail loudly if skipped. That's deliberate — the alternative is a
build that silently ships wrong code to the new target.
