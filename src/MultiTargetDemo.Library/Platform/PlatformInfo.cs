namespace MultiTargetDemo;

/// <summary>
/// Demonstrates <b>technique 2</b>: one public API whose implementation lives in a
/// different source file per target framework, with no <c>#if</c> anywhere.
/// </summary>
/// <remarks>
/// <para>
/// This file declares the contract and owns the documentation. The implementation
/// is supplied by exactly one of <c>PlatformInfo.net8.cs</c> or
/// <c>PlatformInfo.net10.cs</c>, chosen by conditional <c>&lt;Compile&gt;</c> items
/// in the .csproj.
/// </para>
/// <para>
/// Because <see cref="Report"/> is declared <see langword="partial"/>, forgetting to
/// implement it for a newly added TFM is a <i>compile error</i>, not a silent
/// fallback. That safety net is the main reason to declare the contract separately
/// rather than letting each file define the whole class.
/// </para>
/// </remarks>
public static partial class PlatformInfo
{
    /// <summary>
    /// Describes the build of this library that is currently executing.
    /// </summary>
    /// <returns>A <see cref="PlatformReport"/> naming the TFM and the source file behind it.</returns>
    public static partial PlatformReport Report();
}
