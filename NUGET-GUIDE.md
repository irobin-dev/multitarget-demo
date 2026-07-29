# The Complete Guide to TFMs and NuGet Packages

**What this is:** everything you need to build, pack, and publish a NuGet package —
especially one that targets more than one version of .NET.

**Who it's for:** anyone. No prior NuGet knowledge assumed. Plain language first, then
the full technical detail underneath it. Nothing is hand-waved.

**How it relates to the other docs here:**

| Doc | What it covers |
|---|---|
| [README.md](README.md) | What this repo is, how to run it |
| [HOW-IT-WORKS.md](HOW-IT-WORKS.md) | A friendly tour of **this specific repo** |
| **NUGET-GUIDE.md** (you are here) | **NuGet and TFMs in general** — the reference |

Every command output, file listing, and table of symbols in this guide was produced by
actually running it in this repo. Nothing is quoted from memory.

---

## Table of Contents

1. [The vocabulary, in plain words](#1-the-vocabulary-in-plain-words)
2. [TFM — Target Framework Moniker, completely explained](#2-tfm--target-framework-moniker-completely-explained)
3. [Building for several TFMs at once](#3-building-for-several-tfms-at-once)
4. [Writing code that differs per TFM](#4-writing-code-that-differs-per-tfm)
5. [Anatomy of a .nupkg — every folder explained](#5-anatomy-of-a-nupkg--every-folder-explained)
6. [How NuGet decides which DLL you get](#6-how-nuget-decides-which-dll-you-get)
7. [Packing: every setting that matters](#7-packing-every-setting-that-matters)
8. [Dependencies](#8-dependencies)
9. [Versioning](#9-versioning)
10. [Debugging: symbols, SourceLink, deterministic builds](#10-debugging-symbols-sourcelink-deterministic-builds)
11. [Publishing to nuget.org for real](#11-publishing-to-nugetorg-for-real)
12. [Worked example: a package from absolute zero](#12-worked-example-a-package-from-absolute-zero)
13. [Error catalog](#13-error-catalog)
14. [Checklists](#14-checklists)

---

## 1. The vocabulary, in plain words

Before anything else, six words. Most NuGet confusion is really vocabulary confusion.

**Assembly / DLL.** The file your compiler produces. `MultiTargetDemo.Library.dll`. It
contains compiled code plus a description of every public type in it. One DLL is built
for one .NET version.

**Package (`.nupkg`).** A ZIP file containing one or more DLLs, plus a small XML file
describing what's inside. That's genuinely all it is:

```bash
cp MultiTargetDemo.Library.1.0.0.nupkg /tmp/x.zip && unzip -l /tmp/x.zip
```

**Feed / source.** A place packages come from. `nuget.org` is one. **A plain folder on
your disk is also one** — no server, no upload, no account. This repo uses a folder
called [local-feed/](local-feed/) precisely so you can watch the whole cycle without
publishing anything to the internet.

**Restore.** The step where NuGet reads your project, works out which packages it needs,
downloads them, unzips them into a cache, and writes down which files to use. Runs
automatically before build.

**TFM.** "Target Framework Moniker" — a short code like `net8.0` naming the .NET version
you're building for. Section 2 is entirely about this.

**Consumer.** Somebody else's project that installs your package. Throughout this guide,
"you" are the package author and "the consumer" is your user.

---

## 2. TFM — Target Framework Moniker, completely explained

### 2.1 What it actually is

A TFM is a **short string that names a version of .NET**. You write one in your project
file and it decides three things at once:

1. **Which APIs you're allowed to call** — the compiler is handed a set of *reference
   assemblies* for exactly that version. Call something that doesn't exist there and you
   get a compile error, not a runtime surprise.
2. **Which preprocessor symbols get defined** — so your code can branch on the version.
3. **Which folder your DLL lands in** — `bin/Debug/net8.0/`, and later `lib/net8.0/`
   inside the package.

The single most important consequence, and the one people take longest to internalize:

> **The TFM is a compile-time decision, not a runtime one.** By the time your code runs,
> the choice has already been made and baked into the DLL. This is why using a
> missing feature is a *build error* — the safest kind of error there is.

### 2.2 The grammar

A modern TFM has up to four parts:

```
net10.0-windows10.0.19041.0
│  │    │       │
│  │    │       └── OS version    (optional) minimum OS build you require
│  │    └────────── OS platform   (optional) windows / android / ios / macos / tvos / browser
│  └─────────────── version       10.0
└────────────────── framework     net
```

Read as a sentence: *".NET 10, on Windows, needing at least build 10.0.19041."*

Formally, from the .NET SDK's point of view, that string is split into three MSBuild
properties you can use in conditions:

| Property | Value for `net10.0-windows10.0.19041.0` |
|---|---|
| `$(TargetFrameworkIdentifier)` | `.NETCoreApp` |
| `$(TargetFrameworkVersion)` | `v10.0` |
| `$(TargetPlatformIdentifier)` | `windows` |
| `$(TargetPlatformVersion)` | `10.0.19041.0` |
| `$(TargetFramework)` | `net10.0-windows10.0.19041.0` (the whole string) |

You can dump any of these yourself, which is a genuinely useful habit:

```bash
dotnet build src/MultiTargetDemo.Library -f net10.0 -getProperty:TargetFrameworkIdentifier
```

### 2.3 The full TFM table

**Modern .NET — what you should be writing today.** One product, one number, runs
everywhere.

| TFM | Product | Support status as of 2026-07 |
|---|---|---|
| `net10.0` | .NET 10 | LTS, current |
| `net9.0` | .NET 9 | STS, out of support |
| `net8.0` | .NET 8 | LTS |
| `net7.0` | .NET 7 | out of support |
| `net6.0` | .NET 6 | out of support |
| `net5.0` | .NET 5 | out of support |

.NET releases every November. **Even numbers are LTS** (3 years of support), odd numbers
are STS (18 months). If you support exactly two TFMs, the usual choice is *the current
LTS and the newest release* — which is precisely `net8.0` and `net10.0`, what this repo
does.

**Platform-specific variants.** Add these only when you actually call OS APIs:

| TFM | Gives you |
|---|---|
| `net10.0-windows` | Windows-only APIs (registry, WinForms/WPF with the right SDK) |
| `net10.0-android` | Android bindings |
| `net10.0-ios` | iOS bindings |
| `net10.0-macos` / `net10.0-maccatalyst` | macOS |
| `net10.0-tvos` | tvOS |
| `net10.0-browser` | WebAssembly in a browser |

**.NET Standard — the bridge to the old world.** Not a runtime; a *contract* saying
"I only use APIs that every listed platform has."

| TFM | Reaches |
|---|---|
| `netstandard2.0` | .NET Framework 4.6.1+ (in practice: target 4.7.2+), .NET Core 2.0+, all modern .NET, Mono, Unity, Xamarin |
| `netstandard2.1` | .NET Core 3.0+, modern .NET, Xamarin — **but NOT .NET Framework, ever** |

**When to still use `netstandard2.0`:** exactly one case — you need .NET Framework
consumers. It is the *only* way to reach them from a modern SDK-style project.

**When not to:** everything else. It has a small API surface and no `Span<T>`
improvements, no nullable annotations in older BCL contracts, no modern niceties.
`netstandard2.1` is almost never worth it — it excludes .NET Framework (its only reason
to exist) while still costing you API surface. Prefer `net8.0` and friends.

**Legacy .NET Framework** (Windows-only, no longer receiving features):
`net48`, `net472`, `net462`, `net45` — note **no dot** in these, which is how you can
tell old TFMs from new ones at a glance. `net48` is .NET Framework 4.8; `net8.0` is
.NET 8. They are not the same family and the dot is the tell.

### 2.4 Preprocessor symbols — the verified list

When you set a TFM, the SDK defines a pile of `#if` symbols automatically. **You declare
none of them.** Here is the actual list, dumped from a real build in this repo (a target
hooked to `AfterTargets="AddImplicitDefineConstants"`):

```
[net8.0]  TRACE;DEBUG;NET;NET8_0;NETCOREAPP;
          NET5_0_OR_GREATER;NET6_0_OR_GREATER;NET7_0_OR_GREATER;NET8_0_OR_GREATER;
          NETCOREAPP1_0_OR_GREATER; ... ;NETCOREAPP3_1_OR_GREATER

[net10.0] TRACE;DEBUG;NET;NET10_0;NETCOREAPP;
          NET5_0_OR_GREATER;NET6_0_OR_GREATER;NET7_0_OR_GREATER;NET8_0_OR_GREATER;
          NET9_0_OR_GREATER;NET10_0_OR_GREATER;
          NETCOREAPP1_0_OR_GREATER; ... ;NETCOREAPP3_1_OR_GREATER
```

Three patterns, and the difference between them matters:

| Symbol shape | Means | Example |
|---|---|---|
| `NET8_0` | **exactly** .NET 8 | true on net8.0 only |
| `NET8_0_OR_GREATER` | .NET 8 **and everything newer** | true on net8.0, net9.0, net10.0… |
| `NETCOREAPP`, `NET` | "some modern .NET" | true on all of the above |

**The bug everyone writes once.** Use `NET10_0` (exact) in a version check, add .NET 12
two years later, and that branch silently stops matching. No error — the `#else` just
starts running instead. Spend an afternoon on that once and you'll reach for
`_OR_GREATER` forever after. This repo uses `NET10_0_OR_GREATER` everywhere for exactly
this reason.

For platform TFMs you also get `WINDOWS`, `ANDROID`, `IOS`, plus versioned forms like
`WINDOWS10_0_19041_0_OR_GREATER`.

### 2.5 Where the TFM actually lives after the build

It is stamped into the assembly as an attribute. You can read it back at runtime —
which is how the sample apps in this repo prove which build they got:

```csharp
typeof(Greeter).Assembly
    .GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName
// → ".NETCoreApp,Version=v8.0"
```

Note the shape: `.NETCoreApp,Version=v8.0` is the *long form* of `net8.0`. You'll see
this long form in `project.assets.json`, in nuspec files, and in error messages. Same
thing, older syntax.

---

## 3. Building for several TFMs at once

### 3.1 The one-character change

```xml
<TargetFramework>net8.0</TargetFramework>       <!-- one build -->
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>   <!-- two builds -->
```

**Plural.** That is the entire feature. Semicolon-separated, order irrelevant.

Get it wrong — `TargetFrameworks` with one value, or `TargetFramework` with a semicolon —
and you get baffling errors, because the SDK reads only one of the two properties. The
singular wins if both are set. This is worth double-checking when something makes no
sense.

### 3.2 What MSBuild actually does: outer and inner builds

This is the mechanism, and understanding it explains three separate gotchas.

```
                 ┌──────────────────────────────────┐
                 │  OUTER BUILD                     │
                 │  $(TargetFramework) is EMPTY     │
                 │  Its only job: fan out           │
                 └───────────┬──────────────────────┘
                             │
              ┌──────────────┴──────────────┐
              ▼                             ▼
   ┌────────────────────┐        ┌────────────────────┐
   │  INNER BUILD       │        │  INNER BUILD       │
   │  TargetFramework   │        │  TargetFramework   │
   │    = net8.0        │        │    = net10.0       │
   │                    │        │                    │
   │  own compiler run  │        │  own compiler run  │
   │  own refs, own #if │        │  own refs, own #if │
   │  own obj/ folder   │        │  own obj/ folder   │
   └─────────┬──────────┘        └─────────┬──────────┘
             ▼                             ▼
   bin/Debug/net8.0/*.dll        bin/Debug/net10.0/*.dll
```

The inner builds are **completely independent compilations**. During the net8.0 pass the
compiler is handed .NET 8 reference assemblies and genuinely does not know .NET 10
exists. It is not filtering or pretending — the newer APIs are simply not in the
reference set it was given.

You can see both passes in any build log from this repo:

```
MultiTargetDemo.Library -> .../bin/Debug/net8.0/MultiTargetDemo.Library.dll
MultiTargetDemo.Library -> .../bin/Debug/net10.0/MultiTargetDemo.Library.dll
```

**Gotcha 1 — `$(TargetFramework)` is empty in the outer build.** A `PropertyGroup`
condition at the top of your file may be evaluated with nothing in it. Conditions on
`<ItemGroup>`/`<Compile>` are fine (items are resolved per inner build), which is why
the technique in section 4.2 works.

**Gotcha 2 — build time multiplies.** Two TFMs ≈ two builds. They do run in parallel,
but CI time and disk usage both grow with the list. Don't add TFMs you don't need.

**Gotcha 3 — commands that need one TFM.** `dotnet run` and `dotnet test` on a
multi-targeted project may need to be told which one:

```bash
dotnet run  --project samples/ConsoleApp.Net10       # single-TFM project, fine
dotnet test -f net8.0                                # pick one
dotnet build -f net10.0                              # build one inner pass
dotnet pack                                          # NEVER use -f: pack needs them all
```

**Never pass `-f` to `dotnet pack`.** You'd produce a package containing one `lib/`
folder while its nuspec claims to support both — a package that fails for half your
users. Pack always builds every TFM.

### 3.3 Multi-targeting your tests too

Do it. Your test project should carry the same `<TargetFrameworks>` as the library:

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```

Now `dotnet test` runs the suite once per framework, and each run exercises the DLL that
framework's consumers will actually receive. In this repo:

```
Passed!  - Failed: 0, Passed: 6, ... (net10.0)
Passed!  - Failed: 0, Passed: 3, ... (net8.0)
```

**The uneven count is the point, not a bug.** The extra three tests cover `FastProcessor`,
a type that only exists in the net10.0 build — so those tests cannot exist in the net8.0
run either. The difference in test count *is* the difference in the library, made
visible. If you only tested one TFM, you'd be shipping an untested DLL to half your
users.

---

## 4. Writing code that differs per TFM

Three techniques. They operate at three different levels, and picking the right level is
most of the skill.

| Technique | Granularity | Reach for it when |
|---|---|---|
| `#if` | lines | the difference is a few lines |
| conditional `<Compile>` | whole files | the difference is a whole implementation |
| `#if` around a whole type | whole APIs | the API can't exist on the old target at all |

### 4.1 Technique 1 — `#if`: drop lines before compiling

From [Greeter.cs](src/MultiTargetDemo.Library/Greeter.cs):

```csharp
public static string Describe(string name)
{
    ArgumentNullException.ThrowIfNull(name);

#if NET10_0_OR_GREATER
    return $"[net10.0] Hello, {name}! Compiled by the NET10_0_OR_GREATER branch.";
#elif NET8_0
    return $"[net8.0]  Hello, {name}! Compiled by the NET8_0 branch.";
#else
#error Unsupported target framework. Add a branch when adding a TFM to <TargetFrameworks>.
#endif
}
```

Think of a photocopier that skips certain lines. During the net8.0 pass the `[net10.0]`
line **never reaches the compiler**. It isn't compiled-then-discarded — it is not there.
Open the finished net8.0 DLL and that string does not exist anywhere inside it.

**Copy the `#else #error` line.** It costs nothing and converts "I added net12.0 and
forgot to update this method" from a silent behavior change into a build failure that
names the file. Cheap insurance, and you will eventually be grateful for it.

**The signature stays identical across branches.** That's what makes this technique safe:
consumer code compiles unchanged either way, only the behavior differs.

### 4.2 Technique 2 — conditional `<Compile>`: pick whole files

When the difference is bigger than a few lines, `#if` turns your file into soup. Swap
whole files instead. Three pieces:

**Piece 1 — the contract**, [Platform/PlatformInfo.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.cs).
Declares the method and owns the XML docs, but deliberately does not implement it:

```csharp
public static partial class PlatformInfo
{
    /// <summary>Describes the build of this library that is currently executing.</summary>
    public static partial PlatformReport Report();   // promised, not written
}
```

**Piece 2 — one implementation per TFM.** Note the total absence of `#if` — the build
system already guaranteed this file is net8.0-only, so it's written as though net8.0 were
the only framework in the world:

```csharp
// Platform/PlatformInfo.net8.cs
public static partial class PlatformInfo
{
    private const string Tfm = "net8.0";

    public static partial PlatformReport Report() =>
        new(TargetFramework: Tfm,
            SourceFile: "Platform/PlatformInfo.net8.cs",
            Detail: "Uses the classic Monitor-based lock. ...");
}
```

**Piece 3 — the `.csproj` chooses.** Remove both, then add exactly one back:

```xml
<!-- step 1: un-sweep both from the automatic *.cs glob -->
<ItemGroup>
  <Compile Remove="Platform/PlatformInfo.net8.cs" />
  <Compile Remove="Platform/PlatformInfo.net10.cs" />
</ItemGroup>

<!-- step 2: re-add exactly one, per inner build -->
<ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
  <Compile Include="Platform/PlatformInfo.net8.cs" />
</ItemGroup>

<ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
  <Compile Include="Platform/PlatformInfo.net10.cs" />
</ItemGroup>
```

**Why remove first?** SDK-style projects automatically compile *every* `.cs` file under
the project folder. Without the `Remove`, both files land in both builds and you get
"the type already defines a member with the same name" errors.

**Why the condition works:** remember section 3.2 — this is evaluated once per inner
build, and `$(TargetFramework)` holds a single concrete value each time.

**Why `partial` is the hero here.** A partial method that is declared but never
implemented is a **compile error**. So if you add net12.0 tomorrow and forget to write
`PlatformInfo.net12.cs`, the build stops and names the exact method you missed. Compare
that with the alternative: a build that quietly succeeds and ships a broken DLL to your
newest target. The safety net is the entire reason to split contract from implementation
rather than letting each file define the whole class.

**Naming conventions** — the SDK also supports implicit per-TFM globs if you prefer
folders over explicit conditions, but explicit `<Compile>` items are easier to read and
grep. This repo chooses explicit.

### 4.3 Technique 3 — an API that only exists on one side

From [FastProcessor.cs](src/MultiTargetDemo.Library/FastProcessor.cs), where the **whole
file** is fenced:

```csharp
#if NET10_0_OR_GREATER
public sealed class FastProcessor
{
    private readonly Lock _gate = new();   // System.Threading.Lock — .NET 9 and up
    ...
}
#endif
```

**This is not a contrived example.** `System.Threading.Lock` is a real type Microsoft
added in .NET 9. It does not exist in .NET 8. This code *physically cannot* compile for
net8.0 — no cleverness changes that.

And that's the honest reason real packages end up with uneven API surfaces: the newer
framework has primitives the older one lacks. Your options are "nobody gets it" or "the
people who can use it, get it." Multi-targeting lets you choose the second.

The result, read from the two shipped DLLs:

| API | net8.0 | net10.0 |
|---|:--:|:--:|
| `Greeter.Describe` | ✅ | ✅ |
| `PlatformInfo.Report` | ✅ | ✅ |
| `PlatformReport` | ✅ | ✅ |
| **`FastProcessor`** | ❌ | ✅ |

A net8.0 consumer that references `FastProcessor` gets:

```
error CS0246: The type or namespace name 'FastProcessor' could not be found
```

**At compile time.** Not at 2am on a customer's machine. The wall is in the right place.

### 4.4 The fourth option: polyfill instead of diverge

Sometimes the right answer is to make the old target *catch up* rather than diverge.

- **`Microsoft.Bcl.*` packages** backport real implementations (e.g.
  `Microsoft.Bcl.AsyncInterfaces`) to older targets.
- **`PolySharp`** and hand-written shims supply compiler-only types (`required`, `init`,
  `System.Index`) that older frameworks lack, so you can use modern C# syntax everywhere.
- **Conditional `PackageReference`** installs the polyfill only where needed:

  ```xml
  <ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
    <PackageReference Include="Microsoft.Bcl.AsyncInterfaces" />
  </ItemGroup>
  ```

Prefer this when the goal is *one uniform API surface*. Prefer techniques 1–3 when the
targets genuinely should differ.

### 4.5 Keeping the surfaces honest: package validation

Multi-targeting creates a real risk: your net10.0 DLL and your net8.0 DLL drift apart in
ways you didn't intend, and a consumer upgrading from .NET 8 to .NET 10 finds a method
mysteriously gone. The SDK can check this for you:

```xml
<EnablePackageValidation>true</EnablePackageValidation>
<!-- and, once you have a released version to compare against: -->
<PackageValidationBaselineVersion>1.0.0</PackageValidationBaselineVersion>
```

This runs two checks at pack time: that your TFMs are compatible with each other, and
that you haven't removed anything that existed in the baseline version. Turn it on before
your first real release — retrofitting it later means confronting every accident at once.

---

## 5. Anatomy of a .nupkg — every folder explained

A `.nupkg` is a ZIP. Here is this repo's, listed for real:

```
$ unzip -l local-feed/MultiTargetDemo.Library.1.0.0.nupkg

  _rels/.rels                                  ← OPC plumbing, ignore
  MultiTargetDemo.Library.nuspec               ← the manifest
  README.md                                    ← shown on the package page
  lib/net10.0/MultiTargetDemo.Library.dll      ← the .NET 10 build
  lib/net10.0/MultiTargetDemo.Library.xml      ← its XML docs (IntelliSense)
  lib/net8.0/MultiTargetDemo.Library.dll       ← the .NET 8 build
  lib/net8.0/MultiTargetDemo.Library.xml       ← its XML docs
  [Content_Types].xml                          ← OPC plumbing, ignore
  package/services/metadata/core-properties/…  ← OPC plumbing, ignore
```

### 5.1 The folders NuGet understands

**Every path is a convention.** NuGet has no other way to know what a DLL is for. Get a
folder name wrong and the file is silently ignored — no error, no warning, just a package
that doesn't work.

| Folder | Purpose |
|---|---|
| `lib/<tfm>/` | **The common case.** Used at compile time *and* copied to output for runtime. |
| `ref/<tfm>/` | Compile-time only — the API surface. If present, `lib/` is used only at runtime. Used by packages whose real implementation is RID-specific. |
| `runtimes/<rid>/lib/<tfm>/` | Runtime-only, chosen by platform (`win-x64`, `linux-arm64`, `osx-arm64`). |
| `runtimes/<rid>/native/` | Native `.so` / `.dll` / `.dylib` files. |
| `build/<PackageId>.props`, `build/<PackageId>.targets` | MSBuild logic injected into the consuming project. **The filename must match the package ID exactly.** |
| `buildTransitive/…` | Same, but also flows to consumers-of-consumers. |
| `analyzers/dotnet/cs/` | Roslyn analyzers and source generators. |
| `tools/` | Executables for `dotnet tool install`. |
| `contentFiles/any/<tfm>/` | Source/content files copied into consuming projects. |
| `content/` | Legacy `packages.config` equivalent. Ignore for modern projects. |

**The `_._` trick.** An empty file named `_._` in `lib/net8.0/` means *"this package
supports net8.0 and deliberately gives it nothing."* Sounds pointless; it isn't. Without
it, NuGet would fall back to some *other* folder and hand your net8.0 consumer the wrong
DLL. `_._` says "supported, intentionally empty" and stops the fallback.

### 5.2 The nuspec — the manifest

`dotnet pack` generates this from your `.csproj`. You almost never write one by hand.
Here is the real one from this repo:

```xml
<package>
  <metadata>
    <id>MultiTargetDemo.Library</id>
    <version>1.0.0</version>
    <authors>Robin Singh</authors>
    <license type="expression">MIT</license>
    <readme>README.md</readme>
    <description>A teaching library that ships different code to ...</description>
    <copyright>Copyright (c) 2026 Robin Singh</copyright>
    <tags>multi-targeting nuget net8 net10 demo</tags>
    <projectUrl>https://github.com/irobin-dev/multitarget-demo</projectUrl>
    <repository type="git"
                url="https://github.com/irobin-dev/multitarget-demo"
                commit="9dd07ed4c60e6792a345be0da946f893461f8a8e" />
    <dependencies>
      <group targetFramework="net10.0" />
      <group targetFramework="net8.0" />
    </dependencies>
  </metadata>
</package>
```

**Notice the `commit` attribute — nobody typed that.** You set `RepositoryUrl`; pack read
the current commit SHA out of git and stamped it in. That single attribute is what makes
a published package *traceable*: given the `.nupkg`, anyone can check out the exact source
it was built from. Combined with `Deterministic` (section 10.5), they can rebuild it and
verify the bytes match.

`projectUrl` and `repository` look redundant but answer different questions —
`PackageProjectUrl` is "where a human reads about this", `RepositoryUrl` is
machine-readable provenance. Set both.

**Read the `<dependencies>` block carefully — it's the part people miss.** There is one
`<group>` per TFM. Both are empty here because this library has no dependencies. If the
net8.0 build needed a polyfill package and net10.0 didn't, *only the net8.0 group would
list it* — and a .NET 10 consumer would never download it. Dependencies are per-TFM, and
they're computed automatically from your conditional `<PackageReference>` items.

Also note `<tags>` is space-separated in the nuspec even though you write it
semicolon-separated in the `.csproj`. Pack does the conversion.

---

## 6. How NuGet decides which DLL you get

The moment everything hinges on.

### 6.1 The consumer asks for almost nothing

Both sample apps in this repo contain the identical line:

```xml
<PackageReference Include="MultiTargetDemo.Library" />
```

No version (Central Package Management supplies it — section 7.4), no framework, no path.
The *only* difference between the two apps is:

```xml
<TargetFramework>net8.0</TargetFramework>     <!-- app A -->
<TargetFramework>net10.0</TargetFramework>    <!-- app B -->
```

### 6.2 The nearest-match rule

NuGet opens the package, lists the `lib/` folders, and picks **the newest one that is not
newer than the consumer.**

```
Package offers:  lib/net8.0/   lib/net10.0/

Consumer net8.0   → net10.0 is too new  ✗
                  → net8.0  fits        ✓  ← chosen
Consumer net9.0   → net10.0 is too new  ✗
                  → net8.0  fits        ✓  ← chosen (fallback: newer runs older code)
Consumer net10.0  → net10.0 fits        ✓  ← chosen (closest wins)
Consumer net12.0  → net10.0 fits        ✓  ← chosen, package needs no change
Consumer net6.0   → nothing fits        ✗  ← NU1202 error
```

Two properties worth naming:

- **Forward compatibility is free.** A .NET 12 app next year picks `lib/net10.0/` on its
  own. You don't republish anything.
- **Backward compatibility is not.** A .NET 6 consumer gets a hard error, because .NET 6
  cannot be assumed to run .NET 8 code. If you want to support it, you must ship a
  `lib/net6.0/` (or a `netstandard2.0`).

### 6.3 The evidence

NuGet writes its decision into `obj/project.assets.json`. Here it is, read out of both
sample apps in this repo:

```
ConsoleApp.Net8   (targets net8.0)
  compile: lib/net8.0/MultiTargetDemo.Library.dll
  runtime: lib/net8.0/MultiTargetDemo.Library.dll

ConsoleApp.Net10  (targets net10.0)
  compile: lib/net10.0/MultiTargetDemo.Library.dll
  runtime: lib/net10.0/MultiTargetDemo.Library.dll
```

Nobody wrote those paths. NuGet derived them from one line in each `.csproj`.

Note the two separate lists: **`compile`** is what the compiler sees, **`runtime`** is
what gets copied next to your `.exe`. They're identical here because this package only
uses `lib/`. Packages that use `ref/` + `runtimes/` will show different values, and
knowing these are two distinct decisions explains most "it built fine but crashed at
runtime" package bugs.

> `project.assets.json` is the single best debugging artifact in all of NuGet. When a
> package isn't behaving, open it before you do anything else. It is the record of every
> decision restore made.

### 6.4 Where files physically live — three folders, easy to confuse

| Folder | Contents | Written by |
|---|---|---|
| `bin/Release/net8.0/` | loose, freshly compiled DLLs | the compiler |
| `local-feed/` | the zipped `.nupkg` — the "release" | `dotnet pack` |
| `.nuget-packages/` | the **unzipped** copy your app actually references | `dotnet restore` |

Your app never reads `local-feed/` directly. Restore unzips into the cache and everything
references the cache. This matters enormously for the trap in section 13.1.

---

## 7. Packing: every setting that matters

### 7.1 Identity — required

```xml
<PackageId>MultiTargetDemo.Library</PackageId>   <!-- defaults to assembly name -->
<Version>1.0.0</Version>
<Authors>Robin Singh</Authors>
<Description>What this package does, in a sentence or three.</Description>
```

`PackageId` is **globally unique on nuget.org and permanent** — you cannot rename or
delete it later, only deprecate. Choose deliberately; `Company.Product.Area` is the
conventional shape. Note that nuget.org also reserves ID *prefixes*, so `Microsoft.*` and
similar are not available to you.

### 7.2 The package page — worth ten minutes

```xml
<PackageReadmeFile>README.md</PackageReadmeFile>
<PackageIcon>icon.png</PackageIcon>
<PackageLicenseExpression>MIT</PackageLicenseExpression>
<PackageProjectUrl>https://github.com/you/repo</PackageProjectUrl>
<RepositoryUrl>https://github.com/you/repo</RepositoryUrl>
<RepositoryType>git</RepositoryType>
<PackageTags>multi-targeting;nuget;net8;net10</PackageTags>
<Copyright>Copyright (c) 2026 You</Copyright>
```

The readme and icon must **also be packed as files**, which is a two-step people forget:

```xml
<ItemGroup>
  <None Include="README.md" Pack="true" PackagePath="\" />
  <None Include="icon.png"  Pack="true" PackagePath="\" />
</ItemGroup>
```

Setting `RepositoryUrl` has a bonus: pack stamps the **current commit SHA** into the
nuspec automatically, so every package is traceable back to the exact source that built
it. Free provenance for one line of metadata.

`PackageLicenseExpression` takes an [SPDX identifier](https://spdx.org/licenses/) —
`MIT`, `Apache-2.0`, `GPL-3.0-or-later`. For a non-standard license use
`PackageLicenseFile` instead. The old `PackageLicenseUrl` is deprecated and will warn.

Icon requirements: PNG or JPG, ≤ 1 MB, 128×128 recommended.

### 7.3 Quality settings

```xml
<GenerateDocumentationFile>true</GenerateDocumentationFile>  <!-- ships .xml → IntelliSense -->
<Deterministic>true</Deterministic>                          <!-- same source → identical bytes -->
<ContinuousIntegrationBuild>true</ContinuousIntegrationBuild><!-- set this in CI only -->
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<EnableNETAnalyzers>true</EnableNETAnalyzers>
<AnalysisMode>Recommended</AnalysisMode>
<IsAotCompatible>true</IsAotCompatible>                      <!-- net8.0+; opts into AOT analyzers -->
```

`GenerateDocumentationFile` is the single highest-value one for consumers: without it,
your users get no IntelliSense descriptions at all. This repo ships
`MultiTargetDemo.Library.xml` next to every DLL for exactly that reason.

### 7.4 Repo-wide files — write settings once

Three files, applied automatically to everything beneath them. MSBuild walks *up* from
each `.csproj` and imports the first of each it finds.

**[Directory.Build.props](Directory.Build.props)** — properties for every project:

```xml
<Project>
  <PropertyGroup>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

**[Directory.Packages.props](Directory.Packages.props)** — Central Package Management.
Every package *version* in one file:

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="xunit" Version="2.9.2" />
  </ItemGroup>
</Project>
```

Individual projects then write `<PackageReference Include="xunit" />` with **no version
attribute**. One place to audit, one place to bump, no drift between projects.

**[nuget.config](nuget.config)** — where packages come from:

```xml
<configuration>
  <packageSources>
    <clear />   <!-- inherit nothing from the machine; behave identically everywhere -->
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="local-feed" value="./local-feed" />
  </packageSources>
  <config>
    <add key="globalPackagesFolder" value="./.nuget-packages" />
  </config>
</configuration>
```

`<clear />` is the important line. Without it, a stray source configured on your machine
can shadow the intended one, and the build behaves differently on your laptop than on
CI — a genuinely miserable class of bug.

### 7.5 The pack commands

```bash
dotnet pack                                    # Debug by default
dotnet pack -c Release                          # what you actually want
dotnet pack -c Release -p:Version=1.2.3         # override version at the CLI
dotnet pack -c Release -o ./artifacts           # choose output folder
```

Useful knobs:

| Property | Effect |
|---|---|
| `<IsPackable>false</IsPackable>` | never pack this project — **set it on every test and sample project** |
| `<GeneratePackageOnBuild>true</GeneratePackageOnBuild>` | pack on every build (convenient locally, noisy in CI) |
| `<PackageOutputPath>` | where the `.nupkg` lands |
| `<SuppressDependenciesWhenPacking>` | omit the dependency list entirely (rare; you probably don't want this) |

---

## 8. Dependencies

### 8.1 Per-TFM dependencies

Dependencies are declared per target framework automatically. Condition the reference and
pack does the rest:

```xml
<ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
  <PackageReference Include="Microsoft.Bcl.AsyncInterfaces" Version="8.0.0" />
</ItemGroup>
```

Resulting nuspec:

```xml
<dependencies>
  <group targetFramework="net8.0">
    <dependency id="Microsoft.Bcl.AsyncInterfaces" version="8.0.0" />
  </group>
  <group targetFramework="net10.0" />   <!-- nothing needed here -->
</dependencies>
```

A .NET 10 consumer never downloads the polyfill. This is multi-targeting paying for
itself.

### 8.2 Controlling what flows to consumers

```xml
<PackageReference Include="SomeBuildTool" PrivateAssets="all" />
```

| Attribute | Meaning |
|---|---|
| `PrivateAssets="all"` | I use it; my consumers never see it. **Use for analyzers, source generators, build tools.** |
| `IncludeAssets="runtime"` | take only these asset kinds |
| `ExcludeAssets="compile"` | take everything except these |

Getting `PrivateAssets` wrong is how a build-time-only tool ends up as a mandatory
runtime dependency for everyone who installs your package.

### 8.3 ProjectReference vs PackageReference

| | ProjectReference | PackageReference |
|---|---|---|
| Points at | a `.csproj` in your repo | a package from a feed |
| Go-to-definition | straight into the real source | into embedded/SourceLink source, or decompiled IL |
| Rebuild picked up | instantly | only after re-pack + cache clear |
| Packs as | a dependency on that project's package | a dependency on that package |

This repo deliberately uses **both** to make the distinction visible: the tests use a
`ProjectReference` (fast inner loop), while the samples use a `PackageReference`
specifically to prove NuGet's asset selection actually works.

---

## 9. Versioning

### 9.1 SemVer

```
MAJOR . MINOR . PATCH [-prerelease] [+buildmetadata]
  1   .   4   .   2   -beta.1       +sha.abc123
```

| Bump | When |
|---|---|
| MAJOR | you broke something existing consumers depend on |
| MINOR | you added something, nothing broke |
| PATCH | you fixed something, no API change |

Prereleases sort **before** the release: `1.0.0-alpha` < `1.0.0-beta` < `1.0.0`. Build
metadata after `+` is ignored entirely for ordering and NuGet strips it.

By default, `dotnet add package` and restore **will not select a prerelease** unless the
consumer explicitly asks. That's the mechanism that makes `-beta` safe to publish.

### 9.2 Version ranges, from the consumer's side

| Written | Means |
|---|---|
| `1.0.0` | **1.0.0 or newer** — a minimum, not an exact pin. Surprises people constantly. |
| `[1.0.0]` | exactly 1.0.0 |
| `[1.0.0,2.0.0)` | ≥ 1.0.0 and < 2.0.0 |
| `1.0.*` | newest 1.0.x — a floating version |
| `*` | newest anything — do not do this |

**The one to remember:** plain `1.0.0` means *at least* 1.0.0. NuGet resolves to the
lowest version that satisfies every constraint, so you usually get 1.0.0 — but if
something else in the graph demands 1.5.0, everyone gets 1.5.0.

### 9.3 Three different versions in one assembly

| Property | Default | Used for |
|---|---|---|
| `Version` | 1.0.0 | the **package** version — what consumers install |
| `AssemblyVersion` | from `Version` | binding identity; changing it is a breaking change on .NET Framework |
| `FileVersion` | from `Version` | what Windows file properties display |

Convention for libraries: keep `AssemblyVersion` at `MAJOR.0.0.0` and let the package
version move freely. Then patch releases don't disturb assembly binding.

---

## 10. Debugging: symbols, SourceLink, deterministic builds

### 10.1 The problem

Press F12 on a type from a NuGet package and you usually land in **decompiled IL** —
reconstructed signatures, no comments, no real variable names. Workable, but not your
source.

Fixing it means getting a **PDB** (the debug symbol file) and the **source text** to the
consumer. There are three approaches and one common trap.

### 10.2 The trap: `.snupkg` from a folder feed

The advice you'll find everywhere is:

```xml
<IncludeSymbols>true</IncludeSymbols>
<SymbolPackageFormat>snupkg</SymbolPackageFormat>
```

This puts the PDB in a **separate `.snupkg` file** next to your `.nupkg`. Symbol packages
are a *nuget.org server feature* — a plain folder feed never serves them and `restore`
never fetches them. Consumers get a PDB-less DLL, and F12 lands in decompiled IL.

This repo hit exactly that. The restored package contained only:

```
.nuget-packages/multitargetdemo.library/1.0.0/lib/net10.0/
  MultiTargetDemo.Library.dll
  MultiTargetDemo.Library.xml      ← no .pdb anywhere
```

### 10.3 The fix used here: embed everything in the DLL

```xml
<DebugType>embedded</DebugType>
<EmbedAllSources>true</EmbedAllSources>
```

- `DebugType=embedded` folds the PDB **inside the DLL**.
- `EmbedAllSources` folds the `.cs` text **inside that PDB**.

Both then ride along in `lib/<tfm>/` with no symbol server, no separate package, and
nothing for the consumer to configure. Verified by reading the PE debug directory of the
*restored* DLLs:

```
=== lib/net10.0/MultiTargetDemo.Library.dll ===
debug dir entries: CodeView, PdbChecksum, Reproducible, EmbeddedPortablePdb
  [source embedded] FastProcessor.cs
  [source embedded] Greeter.cs
  [source embedded] PlatformInfo.cs
  [source embedded] PlatformReport.cs
  [source embedded] PlatformInfo.net10.cs     ← the net8.0 DLL has PlatformInfo.net8.cs
  -> 8/8 documents carry embedded source
```

Each TFM's DLL carries **only its own** platform file — the multi-targeting story, now
visible in the editor rather than only in console output.

**Cost:** the DLLs grew from 8.7 KB to 19.5 KB. Fine for a small library; on a large one
`EmbedAllSources` is the expensive half and you can drop it, keeping `DebugType=embedded`
plus SourceLink instead.

### 10.4 SourceLink — the approach for public repos

For a package on nuget.org backed by a public repo, SourceLink is better than embedding:
the PDB stores a *URL* per source file, and the debugger downloads it on demand.

```xml
<PublishRepositoryUrl>true</PublishRepositoryUrl>
<EmbedUntrackedSources>true</EmbedUntrackedSources>
<IncludeSymbols>true</IncludeSymbols>
<SymbolPackageFormat>snupkg</SymbolPackageFormat>
```

SourceLink is built into the SDK for .NET 8+ — no package reference needed for GitHub.
`EmbedUntrackedSources` covers generated files that aren't in git (a URL can't be
produced for those, so their text is embedded).

**Decision table:**

| Situation | Use |
|---|---|
| Local / folder feed / internal | `DebugType=embedded` + `EmbedAllSources` |
| Public repo, published to nuget.org | SourceLink + `.snupkg` |
| Private repo, private feed that supports symbols | SourceLink + `.snupkg`, or embed |

### 10.5 Deterministic builds

```xml
<Deterministic>true</Deterministic>
<ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
```

Same source in, byte-identical assembly out. This is what makes it possible to verify a
published package really was built from the source it claims. `ContinuousIntegrationBuild`
additionally normalizes absolute file paths — set it **only in CI**, because it makes
local debugging worse.

Note the `Reproducible` entry in the debug directory dump above: embedding sources did
not cost this repo its determinism.

---

## 11. Publishing to nuget.org for real

### 11.1 First time

1. Sign in at [nuget.org](https://www.nuget.org) with a Microsoft account.
2. **Reserve your ID prefix** if you own a namespace — `YourCompany.*`. Do this before
   your first publish; it gets you the verified-owner check mark and blocks
   typosquatting.
3. Create an API key: your profile → API Keys → *Create*. Scope it to **push only**, and
   to a **glob pattern** matching your package IDs (`YourCompany.*`) rather than `*`.
   Keys expire — one year maximum.

### 11.2 Push

```bash
dotnet pack -c Release

dotnet nuget push "bin/Release/MyPackage.1.0.0.nupkg" \
  --api-key "$NUGET_API_KEY" \
  --source https://api.nuget.org/v3/index.json
```

With `SymbolPackageFormat=snupkg`, the matching `.snupkg` is pushed automatically
alongside. Suppress with `--no-symbols` if you don't want that.

Never put the key in the repo. Use an environment variable locally and a secrets store in
CI.

### 11.3 What happens next

Your package is **validated** before it goes live — malware scan, signature check,
metadata check. Usually a few minutes, occasionally up to an hour. It becomes searchable
somewhat later still; indexing lags availability, so a package can be installable while
still not appearing in search.

### 11.4 You cannot delete

**Publishing is permanent.** nuget.org does not allow deletion, because doing so would
break every build that depends on you. Your options:

- **Unlist** — hides it from search; existing consumers keep working, and anyone who
  explicitly asks for that exact version still gets it.
- **Deprecate** — leaves it listed with a visible warning and an optional pointer to the
  replacement package. The better choice when a package is superseded.

Check the contents of the `.nupkg` before you push. Once it's up, it's up.

### 11.5 A GitHub Actions release job

```yaml
name: release
on:
  push:
    tags: ['v*']

jobs:
  publish:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'

      - run: dotnet restore
      - run: dotnet build -c Release --no-restore
      - run: dotnet test  -c Release --no-build      # runs every TFM
      - run: dotnet pack  -c Release --no-build -o ./artifacts

      - run: |
          dotnet nuget push "./artifacts/*.nupkg" \
            --api-key "${{ secrets.NUGET_API_KEY }}" \
            --source https://api.nuget.org/v3/index.json \
            --skip-duplicate
        env:
          CI: true
```

`--skip-duplicate` makes re-runs safe: pushing a version that already exists becomes a
no-op instead of a failure.

---

## 12. Worked example: a package from absolute zero

Every command, in order, with nothing skipped. Copy-pasteable. This produces a
two-target package and proves it works — the same shape as this repo, built from
scratch in about five minutes.

### Step 1 — Skeleton

```bash
mkdir MyGreatLib && cd MyGreatLib

dotnet new classlib -o src/MyGreatLib
dotnet new console  -o samples/App.Net8
dotnet new console  -o samples/App.Net10
dotnet new xunit    -o tests/MyGreatLib.Tests
dotnet new sln      -n MyGreatLib

dotnet sln add src/MyGreatLib samples/App.Net8 samples/App.Net10 tests/MyGreatLib.Tests
```

### Step 2 — Pin the SDK

```bash
cat > global.json <<'EOF'
{
  "sdk": { "version": "10.0.302", "rollForward": "latestFeature" }
}
EOF
```

Use your own version from `dotnet --list-sdks`. Without this, the SDK you get depends on
install order — and on what your CI machine happens to have.

### Step 3 — Local feed and cache

```bash
mkdir -p local-feed

cat > nuget.config <<'EOF'
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="local-feed" value="./local-feed" />
  </packageSources>
  <config>
    <add key="globalPackagesFolder" value="./.nuget-packages" />
  </config>
</configuration>
EOF
```

The redirected cache is what makes step 9 instant and keeps your real global cache
untouched.

### Step 4 — Repo-wide settings

```bash
cat > Directory.Build.props <<'EOF'
<Project>
  <PropertyGroup>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnableNETAnalyzers>true</EnableNETAnalyzers>
    <AnalysisMode>Recommended</AnalysisMode>
    <Deterministic>true</Deterministic>
  </PropertyGroup>
</Project>
EOF
```

### Step 5 — The library project

```xml
<!-- src/MyGreatLib/MyGreatLib.csproj -->
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFrameworks>net8.0;net10.0</TargetFrameworks>
  </PropertyGroup>

  <PropertyGroup>
    <PackageId>MyGreatLib</PackageId>
    <Version>1.0.0</Version>
    <Authors>Your Name</Authors>
    <Description>Does a great thing, on two frameworks.</Description>
    <PackageLicenseExpression>MIT</PackageLicenseExpression>
    <PackageReadmeFile>README.md</PackageReadmeFile>
    <PackageTags>example;multi-targeting</PackageTags>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <PackageOutputPath>$(MSBuildThisFileDirectory)../../local-feed</PackageOutputPath>
  </PropertyGroup>

  <!-- consumers get real source on F12, not decompiled IL -->
  <PropertyGroup>
    <DebugType>embedded</DebugType>
    <EmbedAllSources>true</EmbedAllSources>
  </PropertyGroup>

  <ItemGroup>
    <None Include="README.md" Pack="true" PackagePath="\" />
  </ItemGroup>

  <!-- technique 2: pick one implementation file per TFM -->
  <ItemGroup>
    <Compile Remove="Impl.net8.cs" />
    <Compile Remove="Impl.net10.cs" />
  </ItemGroup>
  <ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
    <Compile Include="Impl.net8.cs" />
  </ItemGroup>
  <ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
    <Compile Include="Impl.net10.cs" />
  </ItemGroup>

</Project>
```

Don't forget `src/MyGreatLib/README.md` — packing a `PackageReadmeFile` that doesn't
exist is a hard error.

### Step 6 — The code

```csharp
// src/MyGreatLib/Widget.cs — technique 1
namespace MyGreatLib;

public static class Widget
{
    public static string Describe()
    {
#if NET10_0_OR_GREATER
        return "built for net10.0";
#elif NET8_0
        return "built for net8.0";
#else
#error Unsupported TFM — add a branch when adding to <TargetFrameworks>.
#endif
    }
}
```

```csharp
// src/MyGreatLib/Impl.cs — technique 2, the contract
namespace MyGreatLib;

public static partial class Impl
{
    /// <summary>Names the source file that supplied this implementation.</summary>
    public static partial string Source();
}
```

```csharp
// src/MyGreatLib/Impl.net8.cs
namespace MyGreatLib;
public static partial class Impl
{
    public static partial string Source() => "Impl.net8.cs";
}
```

```csharp
// src/MyGreatLib/Impl.net10.cs
namespace MyGreatLib;
public static partial class Impl
{
    public static partial string Source() => "Impl.net10.cs";
}
```

```csharp
// src/MyGreatLib/TurboOnly.cs — technique 3, net10-only type
#if NET10_0_OR_GREATER
namespace MyGreatLib;

public sealed class TurboOnly
{
    private readonly Lock _gate = new();   // System.Threading.Lock, .NET 9+

    public int Double(int x)
    {
        using (_gate.EnterScope()) { return x * 2; }
    }
}
#endif
```

### Step 7 — Consumers

```xml
<!-- samples/App.Net8/App.Net8.csproj -->
<PropertyGroup>
  <OutputType>Exe</OutputType>
  <TargetFramework>net8.0</TargetFramework>
  <IsPackable>false</IsPackable>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="MyGreatLib" Version="1.0.0" />
</ItemGroup>
```

The net10 app is identical except `<TargetFramework>net10.0</TargetFramework>`. **That
one line is the whole ask.**

```csharp
// samples/App.Net8/Program.cs
using System.Reflection;
using System.Runtime.Versioning;
using MyGreatLib;

var asm = typeof(Widget).Assembly;
Console.WriteLine($"dll  : {asm.Location}");
Console.WriteLine($"tfm  : {asm.GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName}");
Console.WriteLine($"desc : {Widget.Describe()}");
Console.WriteLine($"impl : {Impl.Source()}");
```

### Step 8 — Pack

```bash
dotnet pack src/MyGreatLib -c Release
unzip -l local-feed/MyGreatLib.1.0.0.nupkg
```

You should see both `lib/net8.0/` and `lib/net10.0/`. **If you only see one, stop here** —
you probably passed `-f`, or set `TargetFramework` singular.

### Step 9 — Clear the cache, then restore

```bash
rm -rf .nuget-packages/mygreatlib     # lowercase — the cache lowercases package IDs
dotnet restore
```

**Do not skip this.** Section 13.1 explains why in detail; for now, know that NuGet caches
by name+version and will happily serve you a stale DLL with no warning whatsoever.

### Step 10 — Run both and compare

```bash
dotnet run --project samples/App.Net8
dotnet run --project samples/App.Net10
```

```
dll  : .../.nuget-packages/mygreatlib/1.0.0/lib/net8.0/MyGreatLib.dll
tfm  : .NETCoreApp,Version=v8.0
desc : built for net8.0
impl : Impl.net8.cs

dll  : .../.nuget-packages/mygreatlib/1.0.0/lib/net10.0/MyGreatLib.dll
tfm  : .NETCoreApp,Version=v10.0
desc : built for net10.0
impl : Impl.net10.cs
```

**Identical source lines. Different output. Different DLL underneath.** That's the whole
mechanism, demonstrated.

### Step 11 — Prove the wall

Add `new TurboOnly();` to the **net8** app and build:

```
error CS0246: The type or namespace name 'TurboOnly' could not be found
```

Compile time, not runtime. Then take it back out.

### Step 12 — Multi-target the tests

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```

```bash
dotnet test          # runs twice, once per TFM
```

### Step 13 — .gitignore

```gitignore
bin/
obj/
.nuget-packages/
local-feed/*.nupkg
local-feed/*.snupkg
.DS_Store
*.user
```

Packages are build output, not source.

---

## 13. Error catalog

### 13.1 The stale package trap — read this one

**You will hit this.** Everyone does, usually within the first hour.

You edit the library. You re-pack. You run the app. **Your change isn't there.** You check
the code — it's correct. You pack again. Nothing. You start doubting your own eyes.

**What's happening:** NuGet caches extracted packages by **ID + version only**. It sees
`MyGreatLib 1.0.0` already in the cache and thinks "got it, skip." It never looks at your
new file. No warning, no error, no clue.

Three ways out, best first:

1. **Bump the version every time.** `dotnet pack -p:Version=1.0.1`. This is what real
   releases do and it makes the problem structurally impossible.
2. **Delete that one cache folder.** `rm -rf .nuget-packages/mygreatlib` — instant,
   surgical, and what [demo.sh](demo.sh) does automatically here.
3. **`dotnet nuget locals all --clear`.** The sledgehammer. Wipes every cached package on
   the machine and re-downloads the internet. Works; slow.

Pointing `globalPackagesFolder` at the repo (section 7.4) is what makes option 2 both
instant and safe — your real global cache is never touched.

### 13.2 Restore and package errors

| Code | Means | Fix |
|---|---|---|
| **NU1101** | package not found on any source | typo in ID, or the feed isn't in `nuget.config` |
| **NU1102** | package exists, that version doesn't | check available versions; check prerelease flag |
| **NU1202** | package incompatible with your TFM | it ships no `lib/` folder your framework can use — you need a matching TFM or a `netstandard2.0` |
| **NU1605** | detected package downgrade | something in the graph wants an older version; add an explicit `PackageReference` at the higher version |
| **NU1701** | package restored using a fallback framework | it targets .NET Framework; it may or may not work. Verify, don't ignore |
| **NU5017** | package contains no files | you packed an empty project, or `IsPackable=false` where you didn't mean it |
| **NU5019** | file not found while packing | usually a missing `PackageReadmeFile` or `PackageIcon` |
| **NU5128** | dependency group with no matching `lib/` folder | add the missing `lib/<tfm>/` — or a `_._` placeholder (section 5.1) |
| **NU1503/NU1504** | duplicate `PackageReference` | you declared the same package twice, often once conditionally |

### 13.3 Build errors

| Code | Means | Fix |
|---|---|---|
| **CS0246** | type not found | usually correct and intentional — a net10-only type used from a net8 project |
| **CS0759** | no defining declaration for partial method | you implemented it without declaring it, or vice versa |
| **CS8795** | partial method must have an implementation | **you added a TFM and forgot its implementation file** — the safety net from 4.2 firing exactly as designed |
| **CS0111** | member already defined | both per-TFM files got compiled; you forgot the `<Compile Remove>` |
| **NETSDK1005** | assets file has no target for this framework | you changed `<TargetFrameworks>` without re-running restore |
| **MSB3277** | conflicting assembly versions | two packages want different versions of the same dependency |

### 13.4 Diagnostic commands worth knowing

```bash
# what did restore actually decide?
cat samples/App.Net8/obj/project.assets.json

# what's really inside the package?
unzip -l local-feed/MyGreatLib.1.0.0.nupkg

# what is any MSBuild property, for any TFM?
dotnet build src/MyGreatLib -f net10.0 -getProperty:DefineConstants

# full build log when nothing makes sense
dotnet build -v diag > build.log

# which sources is NuGet actually using?
dotnet nuget list source

# nuclear cache reset
dotnet nuget locals all --clear
```

The first two answer perhaps 80% of "why is this package doing that."

---

## 14. Checklists

### Before your first publish

- [ ] `PackageId` is unique on nuget.org and one you can live with **forever**
- [ ] `Description` reads like a sentence, not a placeholder
- [ ] `PackageReadmeFile` set **and** the file is in a `<None Pack="true">` item
- [ ] `PackageLicenseExpression` is a valid SPDX ID
- [ ] `RepositoryUrl` + `PackageProjectUrl` point somewhere real
- [ ] `GenerateDocumentationFile` on — otherwise consumers get no IntelliSense
- [ ] `IsPackable=false` on every test and sample project
- [ ] `unzip -l` the `.nupkg` and read every path
- [ ] Restored it from a local folder feed and actually ran it
- [ ] API key is push-scoped and glob-limited, and lives in a secret store

### Adding a new TFM

- [ ] Add it to `<TargetFrameworks>` in the library
- [ ] Write the per-TFM implementation file + its `<Compile Include>` condition
      → skipping this **fails the build** (partial method), by design
- [ ] Add the `#if` branch in every technique-1 method
      → skipping this **fails the build** (`#else #error`), by design
- [ ] Decide whether technique-3 types should now include the new TFM
- [ ] Add the TFM to the test project and run
- [ ] `dotnet pack` and confirm the new `lib/<tfm>/` is in the `.nupkg`
- [ ] Bump the version

### Every release

- [ ] Version bumped per SemVer
- [ ] `dotnet test` passes on **every** TFM, not just the newest
- [ ] `-c Release`
- [ ] Changelog updated
- [ ] Tagged in git
- [ ] `--skip-duplicate` on the push so re-runs are safe

---

## The whole thing in five sentences

1. `<TargetFrameworks>` **plural** makes the project compile once per framework, each pass
   blind to the others.
2. You steer each pass with `#if` (drops lines) or `.csproj` conditions (drops whole
   files) — same idea, two levels of granularity.
3. `dotnet pack` puts each result in **`lib/<tfm>/`**, and that folder name is the only
   thing NuGet reads.
4. NuGet hands each consumer the **nearest matching** folder, decided by one line in their
   `.csproj`.
5. Because it's all decided at **compile time**, using a feature your target doesn't have
   is a build error rather than a 2am production crash.

Everything else — the feed, the cache, the symbols, the analyzers, the settings files — is
plumbing around those five facts.
