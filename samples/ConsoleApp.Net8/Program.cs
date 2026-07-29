using System.Reflection;
using System.Runtime.Versioning;
using MultiTargetDemo;

// ── .NET 8 CONSUMER ──────────────────────────────────────────────────────────
// Installs MultiTargetDemo.Library 1.0.0 from the local feed. Because this project
// targets net8.0, NuGet hands it lib/net8.0/MultiTargetDemo.Library.dll.

Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
Console.WriteLine("║  CONSUMER: ConsoleApp.Net8   (<TargetFramework>net8.0</...>)  ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
Console.WriteLine();

// Proof of which physical DLL NuGet resolved. The path ends in /lib/net8.0/.
var libraryAssembly = typeof(Greeter).Assembly;
var compiledFor = libraryAssembly
    .GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName ?? "unknown";

Console.WriteLine("Which build of the library did NuGet resolve?");
Console.WriteLine($"  assembly path : {libraryAssembly.Location}");
Console.WriteLine($"  compiled for  : {compiledFor}");
Console.WriteLine();

// Technique 1 — identical call, framework-specific implementation.
Console.WriteLine("Technique 1 — same API, #if-selected implementation:");
Console.WriteLine($"  {Greeter.Describe("Robin")}");
Console.WriteLine();

// Technique 2 — identical call, implementation from a per-TFM source file.
Console.WriteLine("Technique 2 — same API, per-file implementation:");
Console.WriteLine($"  {PlatformInfo.Report()}");
Console.WriteLine();

// Technique 3 — the API that is NOT here.
Console.WriteLine("Technique 3 — net10.0-only API:");
Console.WriteLine("  FastProcessor does not exist in the net8.0 build.");
Console.WriteLine("  Uncommenting the two lines below fails the build with:");
Console.WriteLine();
Console.WriteLine("    error CS0246: The type or namespace name 'FastProcessor'");
Console.WriteLine("                  could not be found");
Console.WriteLine();
Console.WriteLine("  Run ./demo.sh to watch that error happen for real.");

// ── Deliberately commented out. This is not a stylistic choice — these lines
//    genuinely do not compile against lib/net8.0, which is the lesson. ──
//
// var processor = new FastProcessor();
// Console.WriteLine(processor.Process(["alpha", "beta"]));

Console.WriteLine();
