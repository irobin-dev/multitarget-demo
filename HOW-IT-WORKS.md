# How This Whole Thing Works

A plain-language walkthrough. What every file does, who decides what, and when.

If you read one thing, read **The Big Idea** and **Who Decides What**. The rest is
reference.

> **Looking for NuGet in general rather than this repo?** See
> **[NUGET-GUIDE.md](NUGET-GUIDE.md)** — the complete reference: TFM grammar, package
> anatomy, how NuGet picks a DLL, every pack setting, versioning, publishing to
> nuget.org, an error catalog, and a build-a-package-from-zero walkthrough.

---

## The Big Idea

Think of a book published in two languages.

There is **one book** — one title, one edition number, one thing on the shelf. Inside
the box are two printings: English and Hindi. When you buy it, the shop looks at
which language you read and hands you that printing. You don't ask for it. You don't
even see the other one.

A multi-targeted NuGet package is exactly this:

- **One package**, one ID, one version number: `MultiTargetDemo.Library 1.0.0`
- **Two printings** inside it: one compiled for .NET 8, one for .NET 10
- **NuGet is the shopkeeper.** It looks at your app's .NET version and hands you the
  matching build.

And here's the part that surprises people: **the two printings don't have to say the
same thing.** The .NET 10 printing can have extra chapters the .NET 8 one doesn't.
That's not a bug — that's the whole point.

---

## The One Line That Starts Everything

In [src/MultiTargetDemo.Library/MultiTargetDemo.Library.csproj](src/MultiTargetDemo.Library/MultiTargetDemo.Library.csproj):

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```

Look at the word carefully: **TargetFramework*s*** — plural. Normally it's singular
and you build once. Make it plural and the build tool compiles your project **twice**,
start to finish, once for each version listed.

Two separate compilations. Two separate DLLs. Same source folder.

You can see both in the build log:

```
MultiTargetDemo.Library -> bin/Debug/net8.0/MultiTargetDemo.Library.dll
MultiTargetDemo.Library -> bin/Debug/net10.0/MultiTargetDemo.Library.dll
```

**The crucial bit:** during the .NET 8 pass, the compiler genuinely believes .NET 10
doesn't exist. It cannot see .NET 10 features. It's not "pretending" — it is handed a
different set of reference material and works only from that.

Everything else in this repo is a technique for making those two passes produce
*different* code.

---

## Who Decides What

This is the mental model worth memorizing. Three different actors make decisions at
three different moments:

| Actor | Decides | When | Where you control it |
|---|---|---|---|
| **The preprocessor** | which *lines of code* survive | before compiling | `#if` in a `.cs` file |
| **The build system** | which *files* get compiled | while setting up the build | `Condition` in the `.csproj` |
| **NuGet** | which *DLL* your app gets | when restoring packages | `<TargetFramework>` in the consumer |

They happen in that order — lines, then files, then DLLs. Read that table again after
you finish the doc; it'll land better.

---

## Every File, and Why It Exists

### The library — the package itself

**[src/MultiTargetDemo.Library/MultiTargetDemo.Library.csproj](src/MultiTargetDemo.Library/MultiTargetDemo.Library.csproj)**
The recipe. Declares the two target frameworks, the package name and version, and the
rule for which platform file compiles into which build. Also says *where* the finished
package should be written (`local-feed/`).

**[Greeter.cs](src/MultiTargetDemo.Library/Greeter.cs)** — *Technique 1: same door, different room*
One method, `Describe(name)`. Same name and signature in both builds, so your app code
never changes. But inside, an `#if` picks a different body depending on which version
is being compiled. .NET 8 users get one sentence, .NET 10 users get another.

**[Platform/PlatformInfo.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.cs)** — *the promise*
Declares that a method called `Report()` exists — but deliberately does **not** write
it. Think of it as a form with a blank that must be filled in. It also holds the
documentation, written once.

**[Platform/PlatformInfo.net8.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.net8.cs)** and
**[Platform/PlatformInfo.net10.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.net10.cs)** — *Technique 2: two filled-in forms*
Each fills in that blank differently. Notice there is **no `#if` in either file** —
they're clean, ordinary code. The `.csproj` decides which one gets used. This is the
approach you want when the differences are big; `#if` everywhere becomes unreadable.

**[FastProcessor.cs](src/MultiTargetDemo.Library/FastProcessor.cs)** — *Technique 3: a room that only exists in one building*
The entire file is wrapped in `#if NET10_0_OR_GREATER`, so this class exists **only**
in the .NET 10 build. A .NET 8 app that tries to use it won't just misbehave — it
won't compile at all.

**[PlatformReport.cs](src/MultiTargetDemo.Library/Platform/PlatformReport.cs)**
A small data holder — three text fields describing which build is running. Identical
in both builds; nothing clever here.

**[README.md](src/MultiTargetDemo.Library/README.md)** *(inside the library folder)*
Gets packed **inside** the `.nupkg`. This is what would show on the package page.

### The two apps — the consumers

**[samples/ConsoleApp.Net8/](samples/ConsoleApp.Net8/)** and
**[samples/ConsoleApp.Net10/](samples/ConsoleApp.Net10/)**

Two nearly identical apps. The `.csproj` files differ by exactly one line:

```xml
<TargetFramework>net8.0</TargetFramework>     <!-- app A -->
<TargetFramework>net10.0</TargetFramework>    <!-- app B -->
```

**That one line is the entire ask.** Everything else — which DLL arrives, which code
runs — follows from it automatically.

Both `Program.cs` files print which physical DLL got loaded, so you're looking at
evidence rather than taking anyone's word for it.

### The tests

**[tests/MultiTargetDemo.Library.Tests/](tests/MultiTargetDemo.Library.Tests/)**
Also multi-targeted, so `dotnet test` runs the suite twice. Result:

```
net10.0 → 6 tests passed
net8.0  → 3 tests passed
```

The gap is not a mistake. The extra three test `FastProcessor`, which doesn't exist in
the .NET 8 build — so those tests can't exist there either. **The difference in test
count is the difference in the library, made visible.**

**[tests/.editorconfig](tests/.editorconfig)**
Turns off one naming rule (`CA1707`, "no underscores") for the tests folder only.
Test names like `Describe_RejectsNull` are good style; the rule was written for public
library names. Turned off *narrowly*, so the library itself is still held to it.

### The settings files

**[global.json](global.json)** — "use SDK 10.0.302". With two SDKs installed, without
this the version you get depends on install order. Pin it and stop guessing.

**[Directory.Build.props](Directory.Build.props)** — settings applied automatically to
*every* project in the folder tree. Warnings become errors, null-safety is on,
analyzers are on. Written once here instead of copy-pasted into four `.csproj` files
where they'd slowly drift apart.

**[Directory.Packages.props](Directory.Packages.props)** — every package *version* used
anywhere in the repo, in one file. The individual projects say "I need xunit" without
saying which version. One place to look, one place to bump.

**[nuget.config](nuget.config)** — two jobs: tells NuGet that the `local-feed` folder
is a valid place to get packages from, and redirects the package cache into this repo
instead of your home directory.

**[demo.sh](demo.sh)** — runs the entire loop in order so you can watch it happen.

**[.gitignore](.gitignore)** — keeps generated stuff out of source control:
`bin/`, `obj/`, the cache, and the `.nupkg` files (they're build output, not source).

---

## The Three Techniques, Explained Simply

### Technique 1 — `#if`: delete lines before compiling

```csharp
#if NET10_0_OR_GREATER
    return $"[net10.0] Hello, {name}!";
#elif NET8_0
    return $"[net8.0]  Hello, {name}!";
#endif
```

Imagine a photocopier that skips certain lines. During the .NET 8 pass, the `[net10.0]`
line **never reaches the compiler at all**. It's not compiled-then-ignored — it simply
isn't there. Open the finished .NET 8 DLL and that text does not exist anywhere inside
it.

**Where do `NET8_0` and `NET10_0_OR_GREATER` come from?** The SDK creates them for you,
from the TFM. You declare nothing.

**Small but important:** prefer `NET10_0_OR_GREATER` over plain `NET10_0`.
`NET10_0` means *exactly* .NET 10. Add .NET 12 later and that branch silently stops
matching, and you'll be hunting the reason for a while. `_OR_GREATER` means "this and
everything newer" — usually what you meant.

**Use it for:** small differences, a few lines. Beyond that it becomes soup.

### Technique 2 — separate files: pick whole files instead

In [the .csproj](src/MultiTargetDemo.Library/MultiTargetDemo.Library.csproj):

```xml
<!-- step 1: exclude BOTH files from the automatic sweep -->
<ItemGroup>
  <Compile Remove="Platform/PlatformInfo.net8.cs" />
  <Compile Remove="Platform/PlatformInfo.net10.cs" />
</ItemGroup>

<!-- step 2: add back exactly one, based on which pass is running -->
<ItemGroup Condition="'$(TargetFramework)' == 'net8.0'">
  <Compile Include="Platform/PlatformInfo.net8.cs" />
</ItemGroup>

<ItemGroup Condition="'$(TargetFramework)' == 'net10.0'">
  <Compile Include="Platform/PlatformInfo.net10.cs" />
</ItemGroup>
```

**Why remove first?** By default the build sweeps up *every* `.cs` file in the folder
automatically. If you don't remove them, both platform files get swept into both
builds, and you get a "this is defined twice" error. So: un-sweep, then re-add one.

**Why `$(TargetFramework)` works here.** Remember there are two separate build passes.
In each one, that variable holds a single value. So the condition is asked twice and
answers differently each time.

**The safety net.** [PlatformInfo.cs](src/MultiTargetDemo.Library/Platform/PlatformInfo.cs)
declares the method as `partial`:

```csharp
public static partial PlatformReport Report();   // promised, not written
```

A promise that nobody keeps is a **compile error**. So if you add .NET 12 tomorrow and
forget to write `PlatformInfo.net12.cs`, the build stops and tells you the exact
method you forgot. Compare that to the alternative: a build that quietly succeeds and
ships broken code to your new target.

**Use it for:** anything bigger than a few lines. The files stay clean and readable.

### Technique 3 — a type that only exists on one side

```csharp
#if NET10_0_OR_GREATER
public sealed class FastProcessor
{
    private readonly Lock _gate = new();   // System.Threading.Lock — .NET 9 and up
    ...
}
#endif
```

The whole class is fenced off, so it's simply absent from the .NET 8 build.

**This is not a made-up example.** `System.Threading.Lock` is a real type Microsoft
added in .NET 9. It does not exist in .NET 8. This code *physically cannot* be
compiled for .NET 8 — no amount of cleverness changes that.

And that's the honest reason real packages end up with uneven features: the newer
framework has tools the older one lacks. Your choice is either "nobody gets it" or
"the people who can use it, get it." Multi-targeting lets you pick the second.

**Proof, read directly from the two shipped DLLs:**

```
net8.0    FastProcessor present: NO
net10.0   FastProcessor present: YES
```

| What's in the package | net8.0 | net10.0 |
|---|:--:|:--:|
| `Greeter.Describe` | ✅ | ✅ |
| `PlatformInfo.Report` | ✅ | ✅ |
| `PlatformReport` | ✅ | ✅ |
| **`FastProcessor`** | ❌ | ✅ |

---

## What Actually Happens, Step by Step

Run `./demo.sh` and this is the sequence.

### Step 1 — Compile (twice)

The library builds once per framework:

```
bin/Release/net8.0/MultiTargetDemo.Library.dll    18,944 bytes
bin/Release/net10.0/MultiTargetDemo.Library.dll   19,456 bytes   ← bigger: extra class
```

Two files. Different contents. The 512-byte difference is `FastProcessor`.

*(Both are larger than you'd expect for this little code because each DLL also carries
its own debug symbols and a copy of the source text — see [Symbols](#symbols-why-f12-lands-on-real-source) below.)*

### Step 2 — Pack (zip them up)

`dotnet pack` puts each build into a folder **named after its framework**:

```
MultiTargetDemo.Library.1.0.0.nupkg
├── lib/net8.0/MultiTargetDemo.Library.dll
├── lib/net8.0/MultiTargetDemo.Library.xml     ← docs → IntelliSense
├── lib/net10.0/MultiTargetDemo.Library.dll
├── lib/net10.0/MultiTargetDemo.Library.xml
├── README.md                                  ← shown on the package page
└── MultiTargetDemo.Library.nuspec
```

> A `.nupkg` is just a ZIP file. Copy it, rename it to `.zip`, and open it — that's
> genuinely all it is.

**Those folder names are the contract.** NuGet has no other way to know what a DLL was
built for. It reads `lib/net8.0/` and concludes "this one is for .NET 8." Get the
folder name wrong and nothing works. This naming convention is what the entire NuGet
ecosystem runs on.

The package lands in **[local-feed/](local-feed/)**, because the `.csproj` says so:

```xml
<PackageOutputPath>.../local-feed</PackageOutputPath>
```

### Step 3 — "Release" it

There is no upload step. **A folder is a valid NuGet feed.** [nuget.config](nuget.config)
says so:

```xml
<add key="local-feed" value="./local-feed" />
```

So for this repo, **packing *is* publishing.** Your apps find the package there exactly
the way they'd find one on nuget.org — same machinery, no special cases. Which means
what you learn here transfers directly to the real thing.

### Step 4 — The apps ask for the package

Both apps say the identical thing:

```xml
<PackageReference Include="MultiTargetDemo.Library" />
```

No version, no framework, no folder path. Just the name.

### Step 5 — NuGet decides (the moment everything hinges on)

NuGet opens the package, sees two `lib/` folders, and picks the **nearest match** —
the newest one that isn't newer than your app.

It writes its decision down, in `obj/project.assets.json`. Here it is, from both apps:

```
ConsoleApp.Net8  (targets net8.0)
   → lib/net8.0/MultiTargetDemo.Library.dll

ConsoleApp.Net10 (targets net10.0)
   → lib/net10.0/MultiTargetDemo.Library.dll
```

Nobody asked for those paths. NuGet worked them out from one line of each `.csproj`.

**Why "nearest" and not "exact"?** Because newer .NET runs older code fine. If a
package only ships `lib/net8.0/`, a .NET 10 app happily uses it — that's the fallback.
But when a closer match exists, the closer one wins.

Nice consequence: build a .NET 12 app next year against this same package and it picks
`lib/net10.0/` on its own. The package needs no change.

### Step 6 — Unzip into the cache

NuGet extracts the package into
**[.nuget-packages/multitargetdemo.library/1.0.0/](.nuget-packages/)** and references
the DLLs from *there*, never from `local-feed/` directly.

*(That folder starts with a dot, so it's hidden. `ls -a` in the terminal, or
`Cmd + Shift + .` in Finder.)*

Three folders, easy to mix up:

| Folder | What's in it | Who writes it |
|---|---|---|
| `bin/Release/net8.0/` etc. | loose DLLs, freshly compiled | the compiler |
| `local-feed/` | the zipped `.nupkg` — the "release" | `dotnet pack` |
| `.nuget-packages/` | the unzipped copy your app uses | `dotnet restore` |

### Step 7 — Run, and see the difference

Both apps contain these identical lines:

```csharp
Console.WriteLine(Greeter.Describe("Robin"));
Console.WriteLine(PlatformInfo.Report());
```

**The .NET 8 app prints:**
```
compiled for : .NETCoreApp,Version=v8.0
[net8.0]  Hello, Robin! Compiled by the NET8_0 branch.
[net8.0] compiled from Platform/PlatformInfo.net8.cs
```

**The .NET 10 app prints:**
```
compiled for : .NETCoreApp,Version=v10.0
[net10.0] Hello, Robin! Compiled by the NET10_0_OR_GREATER branch.
[net10.0] compiled from Platform/PlatformInfo.net10.cs
FastProcessor exists. Process([alpha, beta]) -> ALPHA, BETA
```

Same source lines. Different output. The DLL underneath is different.

### Step 8 — The wall

The demo uncomments the `FastProcessor` lines in the .NET 8 app and tries to build:

```
error CS0246: The type or namespace name 'FastProcessor' could not be found
```

Then it puts the file back.

**This is the best part, and here's why:** the failure happens at **compile time**, not
while running. Your .NET 8 app cannot even be *built* against code that isn't in its
DLL. There's no way to accidentally ship it and have it crash on a customer's machine
at 2am. The wall is in the right place.

---

## Symbols: why F12 lands on real source

Press F12 on a type that came from a NuGet package and you normally land in **decompiled
IL** — reconstructed code with no comments and no real variable names. Readable, but not
your source.

The samples here install the library **as a package**, so by default they'd have that
problem. Two lines in the library `.csproj` fix it:

```xml
<DebugType>embedded</DebugType>
<EmbedAllSources>true</EmbedAllSources>
```

- `DebugType=embedded` folds the debug symbols **inside the DLL**.
- `EmbedAllSources` folds the `.cs` text **inside those symbols**.

Both then travel inside `lib/<framework>/` with nothing extra to configure. Reading the
symbols back out of the restored package:

```
lib/net10.0/MultiTargetDemo.Library.dll
  [source embedded] Greeter.cs
  [source embedded] PlatformInfo.cs
  [source embedded] PlatformInfo.net10.cs     ← the net8.0 DLL has PlatformInfo.net8.cs
  -> 8/8 documents carry embedded source
```

**Look at that last line closely.** Each build carries only *its own* platform file. So
F12 on `PlatformInfo.Report()` opens a **different file** depending on which sample app
you started from. The multi-targeting story, visible in your editor instead of only in
console output.

> **The obvious approach doesn't work here.** The usual advice is `IncludeSymbols` +
> `SymbolPackageFormat=snupkg`, which puts the symbols in a *separate* `.snupkg` file.
> Symbol packages are a nuget.org server feature — a plain folder feed never serves them
> and `restore` never fetches them. You'd get a symbol-less DLL and decompiled IL, with
> no error to tell you why. Embedding sidesteps the whole problem.

---

## The Trap That Will Bite You

You edit the library. You re-pack. You run the app. **Your change isn't there.**

You check the code — it's correct. You re-pack again. Still nothing. You start
doubting your own eyes.

**What's happening:** NuGet caches by *name + version number*. It sees
`MultiTargetDemo.Library 1.0.0` already sitting in the cache and thinks "got it,
skip." It never looks at your new file. No warning, no error. Everything appears fine.

Three ways out, best first:

1. **Bump the version every time.** `-p:Version=1.0.1`. This is what real releases do,
   and it makes the problem impossible.
2. **Delete that one cache folder** — what [demo.sh](demo.sh) does automatically:
   `rm -rf .nuget-packages/multitargetdemo.library`
3. **`dotnet nuget locals all --clear`** — the sledgehammer. Wipes every cached package
   on your machine and re-downloads everything. Works, but slow and heavy-handed.

This repo points the cache at its own folder ([nuget.config](nuget.config)), so
option 2 is instant and your real global cache is never touched.

---

## Adding a Third Framework Later

The design turns this into a checklist instead of a hunt:

1. Add it to `<TargetFrameworks>` in the library `.csproj`.
2. Write `PlatformInfo.net12.cs` and add its `<Compile Include>` condition.
   → **Skip this and the build fails**, because `Report()` was promised as `partial`.
3. Add a branch in `Greeter.Describe`.
   → **Skip this and the build fails**, because of the `#else #error` at the bottom.
4. Decide whether `FastProcessor`'s `#if` should include the new framework.
5. Add the framework to the test project and run.

Steps 2 and 3 shout at you if you forget. That was deliberate. The alternative — a
build that quietly succeeds while shipping wrong code to a new target — is the kind of
bug that surfaces weeks later in someone else's application.

---

## The Whole Thing in Five Sentences

1. `<TargetFrameworks>` **plural** makes the project compile once per framework, each
   pass blind to the others.
2. You steer each pass with `#if` (drops lines) or `.csproj` conditions (drops whole
   files) — same idea, two levels.
3. `pack` puts each result in **`lib/<framework>/`**, and that folder name is the only
   thing NuGet reads.
4. NuGet gives each app the **nearest matching** folder, based on one line in its
   `.csproj`.
5. Because this is decided at **compile time**, using a missing feature is a build
   error — not a crash in production.

Everything else in this repo — the local feed, the cache, the analyzers, the settings
files — is plumbing around those five facts.
