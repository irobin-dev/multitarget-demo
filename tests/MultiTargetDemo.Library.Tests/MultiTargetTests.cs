using MultiTargetDemo;
using Xunit;

namespace MultiTargetDemo.Tests;

/// <summary>
/// These tests compile once per TFM. The #if blocks assert that each build behaves
/// the way its own target framework demands — the net8.0 run and the net10.0 run
/// assert genuinely different things.
/// </summary>
public class MultiTargetTests
{
    [Fact]
    public void Describe_ReportsTheCompilingFramework()
    {
        var result = Greeter.Describe("world");

        Assert.Contains("world", result, StringComparison.Ordinal);

#if NET10_0_OR_GREATER
        Assert.StartsWith("[net10.0]", result, StringComparison.Ordinal);
#else
        Assert.StartsWith("[net8.0]", result, StringComparison.Ordinal);
#endif
    }

    [Fact]
    public void Describe_RejectsNull() =>
        Assert.Throws<ArgumentNullException>(() => Greeter.Describe(null!));

    [Fact]
    public void Report_ComesFromThePerFrameworkSourceFile()
    {
        var report = PlatformInfo.Report();

#if NET10_0_OR_GREATER
        Assert.Equal("net10.0", report.TargetFramework);
        Assert.Equal("Platform/PlatformInfo.net10.cs", report.SourceFile);
#else
        Assert.Equal("net8.0", report.TargetFramework);
        Assert.Equal("Platform/PlatformInfo.net8.cs", report.SourceFile);
#endif
    }

#if NET10_0_OR_GREATER
    // This entire region exists only in the net10.0 test run. Removing the #if
    // breaks the net8.0 build, which is exactly the boundary being demonstrated.

    [Fact]
    public void FastProcessor_UppercasesAndCounts()
    {
        var processor = new FastProcessor();

        var result = processor.Process(["alpha", "beta"]);

        Assert.Equal("ALPHA, BETA", result);
        Assert.Equal(2, processor.ProcessedCount);
    }

    [Fact]
    public void FastProcessor_AccumulatesAcrossCalls()
    {
        var processor = new FastProcessor();

        processor.Process(["one"]);
        processor.Process(["two", "three"]);

        Assert.Equal(3, processor.ProcessedCount);
    }

    [Fact]
    public void FastProcessor_RejectsNull() =>
        Assert.Throws<ArgumentNullException>(() => new FastProcessor().Process(null!));
#endif
}
