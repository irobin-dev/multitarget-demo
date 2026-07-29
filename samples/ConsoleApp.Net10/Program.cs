using System.Reflection;
using System.Runtime.Versioning;
using MultiTargetDemo;

// ── .NET 10 CONSUMER ─────────────────────────────────────────────────────────
// Installs the SAME package, SAME version as the net8.0 sample. Because this
// project targets net10.0, NuGet hands it lib/net10.0/MultiTargetDemo.Library.dll.

Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
Console.WriteLine("║  CONSUMER: ConsoleApp.Net10  (<TargetFramework>net10.0</...>) ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
Console.WriteLine();

// Same reflection as the net8 sample — note the path ends in /lib/net10.0/.
var libraryAssembly = typeof(Greeter).Assembly;
var compiledFor = libraryAssembly
    .GetCustomAttribute<TargetFrameworkAttribute>()?.FrameworkName ?? "unknown";

Console.WriteLine("Which build of the library did NuGet resolve?");
Console.WriteLine($"  assembly path : {libraryAssembly.Location}");
Console.WriteLine($"  compiled for  : {compiledFor}");
Console.WriteLine();

// Technique 1 — byte-identical source line to the net8 sample, different output.
Console.WriteLine("Technique 1 — same API, #if-selected implementation:");
Console.WriteLine($"  {Greeter.Describe("Robin")}");
Console.WriteLine();

// Technique 2 — byte-identical source line to the net8 sample, different output.
Console.WriteLine("Technique 2 — same API, per-file implementation:");
Console.WriteLine($"  {PlatformInfo.Report()}");
Console.WriteLine();

// Technique 3 — available here, and ONLY here. No #if needed: this project can
// only ever be net10.0, so the type is unconditionally present.
Console.WriteLine("Technique 3 — net10.0-only API:");
var processor = new FastProcessor();
Console.WriteLine($"  FastProcessor exists. Backed by System.Threading.Lock (.NET 9+).");
Console.WriteLine($"  Process([alpha, beta]) -> {processor.Process(["alpha", "beta"])}");
Console.WriteLine($"  Process([gamma])       -> {processor.Process(["gamma"])}");
Console.WriteLine($"  ProcessedCount         -> {processor.ProcessedCount}");
Console.WriteLine();
Console.WriteLine("  The net8.0 consumer cannot compile any of the above.");

Console.WriteLine();
