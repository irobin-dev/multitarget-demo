namespace MultiTargetDemo;

// Compiled ONLY into lib/net10.0/. See the conditional <Compile> item in the .csproj.
// Same public contract as the net8.0 file, different body, zero #if.

public static partial class PlatformInfo
{
    private const string Tfm = "net10.0";

    public static partial PlatformReport Report() =>
        new(
            TargetFramework: Tfm,
            SourceFile: "Platform/PlatformInfo.net10.cs",
            Detail: "System.Threading.Lock is available, so this build additionally " +
                    "exposes the FastProcessor type.");
}
