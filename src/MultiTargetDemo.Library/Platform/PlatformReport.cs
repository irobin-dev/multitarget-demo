namespace MultiTargetDemo;

/// <summary>
/// The result of <see cref="PlatformInfo.Report"/>: a description of which build of
/// this library is actually executing.
/// </summary>
/// <param name="TargetFramework">The TFM this assembly was compiled for, e.g. <c>net8.0</c>.</param>
/// <param name="SourceFile">The per-TFM source file that supplied the implementation.</param>
/// <param name="Detail">A framework-specific note describing what that build can do.</param>
public sealed record PlatformReport(string TargetFramework, string SourceFile, string Detail)
{
    /// <summary>Renders the report as a single human-readable line.</summary>
    public override string ToString() =>
        $"[{TargetFramework}] compiled from {SourceFile} — {Detail}";
}
