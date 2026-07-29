namespace MultiTargetDemo;

/// <summary>
/// Demonstrates <b>technique 1</b>: one public API whose implementation differs per
/// target framework, expressed with inline <c>#if</c> directives.
/// </summary>
/// <remarks>
/// The signature is identical on net8.0 and net10.0, so consuming code compiles
/// unchanged against either. Only the runtime behaviour differs. This is the right
/// idiom when the divergence is small enough to read at a glance — a few lines. Once
/// it grows past that, prefer the separate-file approach used by
/// <see cref="PlatformInfo"/>.
/// </remarks>
public static class Greeter
{
    /// <summary>
    /// Builds a greeting, using the most capable string API available on the
    /// current target framework.
    /// </summary>
    /// <param name="name">The name to greet. Must not be <see langword="null"/>.</param>
    /// <returns>A greeting that names the framework that produced it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public static string Describe(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

#if NET10_0_OR_GREATER
        // .NET 10 path. Any net10-only BCL API could be used here; the point is
        // that this branch is the ONLY one compiled into lib/net10.0/.
        return $"[net10.0] Hello, {name}! Compiled by the NET10_0_OR_GREATER branch.";
#elif NET8_0
        // .NET 8 path — the only branch compiled into lib/net8.0/.
        return $"[net8.0]  Hello, {name}! Compiled by the NET8_0 branch.";
#else
#error Unsupported target framework. Add a branch when adding a TFM to <TargetFrameworks>.
#endif
    }
}
