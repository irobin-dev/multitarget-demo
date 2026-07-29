namespace MultiTargetDemo;

// Compiled ONLY into lib/net8.0/. See the conditional <Compile> item in the .csproj.
// Note the complete absence of #if — the build system already guaranteed that this
// file is net8.0-only, so the code inside can be written as if net8.0 were the only
// framework in the world.

public static partial class PlatformInfo
{
    private const string Tfm = "net8.0";

    public static partial PlatformReport Report() =>
        new(
            TargetFramework: Tfm,
            SourceFile: "Platform/PlatformInfo.net8.cs",
            Detail: "Uses the classic Monitor-based lock. System.Threading.Lock " +
                    "does not exist here, so FastProcessor is not part of this build.");
}
